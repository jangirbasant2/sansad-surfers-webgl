using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
#endif

namespace SansadSurfers.Player
{
    public enum BufferedAction
    {
        Left,
        Right,
        Jump,
        Roll,
        Shield
    }

    public class RunnerInput : MonoBehaviour
    {
        [Header("Buffering & Swipe")]
        public float bufferWindowSeconds = 0.18f;
        public float swipeThresholdPixels = 36f;
        public float doubleTapWindowSeconds = 0.30f;

        private struct QueuedAction
        {
            public BufferedAction action;
            public float expiresAt;
            public int frame;
        }

        private readonly Queue<QueuedAction> _queue = new Queue<QueuedAction>();
        private Vector2 _pointerStart;
        private bool _pointerDown;
        private bool _swipeConsumed;
        private float _lastTapTime = -10f;

        public event Action PausePressed;
        public event Action<BufferedAction> ActionEntered;

        private void OnEnable()
        {
#if ENABLE_INPUT_SYSTEM
            EnhancedTouchSupport.Enable();
#endif
        }

        private void OnDisable()
        {
#if ENABLE_INPUT_SYSTEM
            EnhancedTouchSupport.Disable();
#endif
        }

        private void Update()
        {
            PollKeyboard();
            PollTouchAndMouse();
            PruneExpired();
        }

        public void TriggerLeft() => Enqueue(BufferedAction.Left);
        public void TriggerRight() => Enqueue(BufferedAction.Right);
        public void TriggerJump() => Enqueue(BufferedAction.Jump);
        public void TriggerRoll() => Enqueue(BufferedAction.Roll);
        public void TriggerShield() => Enqueue(BufferedAction.Shield);

        public void ClearBuffer()
        {
            _queue.Clear();
            _pointerDown = false;
            _swipeConsumed = false;
        }

        public bool TryConsume(out BufferedAction action)
        {
            PruneExpired();
            if (_queue.Count > 0)
            {
                action = _queue.Dequeue().action;
                return true;
            }
            action = default;
            return false;
        }

        private void Enqueue(BufferedAction action)
        {
            ActionEntered?.Invoke(action);
            if (_queue.Count >= 4) _queue.Dequeue();
            _queue.Enqueue(new QueuedAction
            {
                action = action,
                expiresAt = Time.unscaledTime + bufferWindowSeconds,
                frame = Time.frameCount
            });
        }

        private void PruneExpired()
        {
            float now = Time.unscaledTime;
            // Give the next physics step a chance to consume input even when a
            // single WebGL frame takes longer than the time-based buffer.
            while (_queue.Count > 0 && _queue.Peek().expiresAt < now &&
                   Time.frameCount > _queue.Peek().frame + 1)
            {
                _queue.Dequeue();
            }
        }

        private void PollKeyboard()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame)
                    TriggerLeft();
                if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame)
                    TriggerRight();
                if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame)
                    TriggerJump();
                if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame)
                    TriggerRoll();
                if (kb.spaceKey.wasPressedThisFrame)
                    TriggerShield();
                if (kb.pKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)
                    PausePressed?.Invoke();
                return;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) TriggerLeft();
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) TriggerRight();
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) TriggerJump();
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) TriggerRoll();
            if (Input.GetKeyDown(KeyCode.Space)) TriggerShield();
            if (Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.Escape)) PausePressed?.Invoke();
#endif
        }

        private void PollTouchAndMouse()
        {
#if ENABLE_INPUT_SYSTEM
            if (Touch.activeTouches.Count > 0)
            {
                var touch = Touch.activeTouches[0];
                if (touch.phase == UnityEngine.InputSystem.TouchPhase.Began)
                {
                    BeginPointer(touch.screenPosition);
                }
                else if (touch.phase == UnityEngine.InputSystem.TouchPhase.Moved && _pointerDown && !_swipeConsumed)
                {
                    CheckSwipe(touch.screenPosition);
                }
                else if (touch.phase == UnityEngine.InputSystem.TouchPhase.Ended ||
                         touch.phase == UnityEngine.InputSystem.TouchPhase.Canceled)
                {
                    EndPointer();
                }
                return;
            }

            var mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    BeginPointer(mouse.position.ReadValue());
                }
                else if (mouse.leftButton.isPressed && _pointerDown && !_swipeConsumed)
                {
                    CheckSwipe(mouse.position.ReadValue());
                }
                else if (mouse.leftButton.wasReleasedThisFrame)
                {
                    EndPointer();
                }
            }
#endif
        }

        private void BeginPointer(Vector2 pos)
        {
            _pointerStart = pos;
            _pointerDown = true;
            _swipeConsumed = false;
        }

        private void CheckSwipe(Vector2 pos)
        {
            Vector2 delta = pos - _pointerStart;
            float threshold = Mathf.Clamp(Mathf.Min(Screen.width, Screen.height) * 0.045f, swipeThresholdPixels, 80f);
            if (delta.sqrMagnitude < threshold * threshold) return;

            _swipeConsumed = true;
            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
            {
                if (delta.x > 0f) TriggerRight();
                else TriggerLeft();
            }
            else
            {
                if (delta.y > 0f) TriggerJump();
                else TriggerRoll();
            }
        }

        private void EndPointer()
        {
            if (_pointerDown && !_swipeConsumed)
            {
                float now = Time.unscaledTime;
                if (now - _lastTapTime <= doubleTapWindowSeconds)
                {
                    TriggerShield();
                    _lastTapTime = -10f;
                }
                else
                {
                    _lastTapTime = now;
                }
            }
            _pointerDown = false;
        }
    }
}
