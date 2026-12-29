using System;
using UnityEngine;
using SansadSurfers.Core;
using SansadSurfers.World;

namespace SansadSurfers.Player
{
    [RequireComponent(typeof(RunnerInput))]
    public class RunnerController : MonoBehaviour
    {
        [Header("Lane & Speed")]
        public float laneWidth = 2.6f;
        public float laneSwitchSpeed = 18f;
        public float baseSpeed = 14.5f;
        public float maxSpeed = 28.5f;
        public float speedRampPerSecond = 0.22f;

        [Header("Vertical Physics")]
        public float gravity = -36f;
        public float jumpVelocity = 13.4f;
        public float springJumpVelocity = 17.8f;
        public float fastFallSpeed = -28f;
        public float rollDuration = 0.65f;
        public float coyoteTime = 0.10f;
        public float jetpackHeight = 6.5f;
        public float jetpackSpeedMultiplier = 1.45f;

        [Header("Runtime Visual References")]
        public Transform visualRoot;
        public GameObject flyingAutoVisual;
        public GameObject pushpakKettleVisual;
        public GameObject jumlaSpringsVisual;
        public GameObject voteMagnetVisual;

        public int CurrentLane { get; private set; }
        public int PreviousLane { get; private set; }
        public float CurrentSpeed { get; private set; }
        public float VerticalVelocity { get; private set; }
        public bool IsGrounded { get; private set; }
        public bool IsRolling { get; private set; }
        public bool IsJetpackActive { get; private set; }
        public bool IsSpringActive { get; private set; }
        public bool IsMagnetActive { get; private set; }
        public bool IsAutoShieldActive { get; private set; }
        public bool IsStumbled { get; private set; }
        public bool IsDead { get; private set; }
        public float DistanceRun { get; private set; }

        public event Action Jumped;
        public event Action Landed;
        public event Action Rolled;
        public event Action LaneSwitched;
        public event Action Stumbled;
        public event Action ShieldBroken;
        public event Action<string> Crashed;

        private RunnerInput _input;
        private ProceduralCharacterAnimator _animator;
        private BoxCollider _hitCollider;
        private float _rollTimer;
        private float _lastGroundedTime;
        private float _invulnerableTimer;
        private float _groundFloorY;
        private float _dashTilt;

        private void Awake()
        {
            _input = GetComponent<RunnerInput>();
            _hitCollider = GetComponent<BoxCollider>();
            if (_hitCollider == null)
            {
                _hitCollider = gameObject.AddComponent<BoxCollider>();
            }
            _hitCollider.isTrigger = true;
            SetStandingCollider();
        }

        public void SetAnimator(ProceduralCharacterAnimator anim)
        {
            _animator = anim;
        }

        public void ResetRunner()
        {
            CurrentLane = 0;
            PreviousLane = 0;
            CurrentSpeed = baseSpeed;
            VerticalVelocity = 0f;
            IsGrounded = true;
            IsRolling = false;
            IsJetpackActive = false;
            IsSpringActive = false;
            IsMagnetActive = false;
            IsAutoShieldActive = false;
            IsStumbled = false;
            IsDead = false;
            DistanceRun = 0f;
            _rollTimer = 0f;
            _invulnerableTimer = 0f;
            _groundFloorY = 0f;
            _dashTilt = 0f;

            transform.position = Vector3.zero;
            SetStandingCollider();
            _input.ClearBuffer();
            SyncPowerUpVisuals();
            if (_animator != null) _animator.SetPoseState(RunnerAnimPose.MenuIdle);
        }

        public void StartRun()
        {
            IsDead = false;
            CurrentSpeed = baseSpeed;
            if (_animator != null) _animator.SetPoseState(RunnerAnimPose.Running);
        }

        public void SetPowerUpFlags(bool magnet, bool jetpack, bool springs, bool autoShield)
        {
            bool wasJetpack = IsJetpackActive;
            IsMagnetActive = magnet;
            IsJetpackActive = jetpack;
            IsSpringActive = springs;
            IsAutoShieldActive = autoShield;
            if (wasJetpack && !jetpack)
            {
                VerticalVelocity = -2f;
            }
            SyncPowerUpVisuals();
        }

        public void SetStumbled(bool stumbled)
        {
            IsStumbled = stumbled;
        }

        private void SyncPowerUpVisuals()
        {
            if (flyingAutoVisual != null) flyingAutoVisual.SetActive(IsAutoShieldActive && !IsJetpackActive);
            if (pushpakKettleVisual != null) pushpakKettleVisual.SetActive(IsJetpackActive);
            if (jumlaSpringsVisual != null) jumlaSpringsVisual.SetActive(IsSpringActive);
            if (voteMagnetVisual != null) voteMagnetVisual.SetActive(IsMagnetActive);
        }

        public void StepSimulation(float dt, bool isPlaying)
        {
            if (!isPlaying || IsDead)
            {
                if (_animator != null && !IsDead)
                {
                    _animator.SetPoseState(RunnerAnimPose.MenuIdle);
                    _animator.Tick(dt, 0f, _dashTilt);
                }
                return;
            }

            if (_invulnerableTimer > 0f) _invulnerableTimer -= dt;

            // Speed ramp
            float targetMax = IsJetpackActive ? maxSpeed * jetpackSpeedMultiplier : maxSpeed;
            float baseCap = Mathf.Min(maxSpeed, CurrentSpeed + speedRampPerSecond * dt);
            CurrentSpeed = IsJetpackActive ? Mathf.Lerp(CurrentSpeed, baseCap * jetpackSpeedMultiplier, dt * 5f) : baseCap;
            CurrentSpeed = Mathf.Min(CurrentSpeed, targetMax);

            // Process buffered inputs
            if (_input.TryConsume(out var action))
            {
                ExecuteAction(action);
            }

            // Roll timer
            if (IsRolling)
            {
                _rollTimer -= dt;
                if (_rollTimer <= 0f)
                {
                    IsRolling = false;
                    SetStandingCollider();
                }
            }

            // Advance Z
            float dz = CurrentSpeed * dt;
            Vector3 pos = transform.position;
            pos.z += dz;
            DistanceRun += dz;

            // Lateral lane interpolation
            float targetX = CurrentLane * laneWidth;
            float prevX = pos.x;
            pos.x = Mathf.MoveTowards(pos.x, targetX, laneSwitchSpeed * dt);
            float vx = (pos.x - prevX) / Mathf.Max(0.0001f, dt);
            _dashTilt = Mathf.Lerp(_dashTilt, Mathf.Clamp(-vx * 1.4f, -18f, 18f), dt * 16f);

            // Sample support floor (ground y=0, ramp slope, or train roof y=3.20)
            _groundFloorY = SampleSupportHeight(pos);

            if (IsJetpackActive)
            {
                pos.y = Mathf.Lerp(pos.y, jetpackHeight, dt * 5.5f);
                VerticalVelocity = 0f;
                IsGrounded = false;
            }
            else
            {
                bool wasGrounded = IsGrounded;
                if (pos.y <= _groundFloorY + 0.04f && VerticalVelocity <= 0.1f)
                {
                    pos.y = _groundFloorY;
                    VerticalVelocity = 0f;
                    IsGrounded = true;
                    _lastGroundedTime = Time.time;
                    if (!wasGrounded)
                    {
                        Landed?.Invoke();
                        if (_animator != null) _animator.TriggerLandSquash();
                    }
                }
                else
                {
                    IsGrounded = false;
                    VerticalVelocity += gravity * dt;
                    pos.y += VerticalVelocity * dt;
                    if (pos.y <= _groundFloorY)
                    {
                        pos.y = _groundFloorY;
                        VerticalVelocity = 0f;
                        IsGrounded = true;
                        _lastGroundedTime = Time.time;
                        Landed?.Invoke();
                        if (_animator != null) _animator.TriggerLandSquash();
                    }
                }
            }

            transform.position = pos;

            if (_animator != null)
            {
                RunnerAnimPose pose = RunnerAnimPose.Running;
                if (IsJetpackActive) pose = RunnerAnimPose.Flying;
                else if (IsRolling) pose = RunnerAnimPose.Rolling;
                else if (!IsGrounded) pose = VerticalVelocity >= 0f ? RunnerAnimPose.Jumping : RunnerAnimPose.Falling;

                _animator.SetPoseState(pose);
                _animator.Tick(dt, CurrentSpeed / baseSpeed, _dashTilt);
            }
        }

        private void ExecuteAction(BufferedAction action)
        {
            switch (action)
            {
                case BufferedAction.Left:
                    TryChangeLane(-1);
                    break;
                case BufferedAction.Right:
                    TryChangeLane(1);
                    break;
                case BufferedAction.Jump:
                    TryJump();
                    break;
                case BufferedAction.Roll:
                    TryRoll();
                    break;
                case BufferedAction.Shield:
                    if (!IsAutoShieldActive && !IsJetpackActive)
                    {
                        GameManager.Instance?.TryActivateAutoShield();
                    }
                    break;
            }
        }

        public bool TryChangeLane(int delta)
        {
            int next = Mathf.Clamp(CurrentLane + delta, -1, 1);
            if (next == CurrentLane) return false;
            PreviousLane = CurrentLane;
            CurrentLane = next;
            LaneSwitched?.Invoke();
            return true;
        }

        public bool TryJump()
        {
            if (IsJetpackActive) return false;
            bool canCoyote = (Time.time - _lastGroundedTime) <= coyoteTime;
            if (!IsGrounded && !canCoyote) return false;

            IsGrounded = false;
            IsRolling = false;
            SetStandingCollider();
            VerticalVelocity = IsSpringActive ? springJumpVelocity : jumpVelocity;
            _lastGroundedTime = -10f;
            Jumped?.Invoke();
            if (_animator != null) _animator.TriggerJumpStretch();
            return true;
        }

        public void TryRoll()
        {
            if (IsJetpackActive) return;
            IsRolling = true;
            _rollTimer = rollDuration;
            SetRollingCollider();
            if (!IsGrounded)
            {
                VerticalVelocity = Mathf.Min(VerticalVelocity, fastFallSpeed);
            }
            Rolled?.Invoke();
        }

        private float SampleSupportHeight(Vector3 pos)
        {
            float support = 0f;
            Vector3 rayStart = new Vector3(pos.x, pos.y + 1.15f, pos.z);
            RaycastHit[] hits = Physics.RaycastAll(rayStart, Vector3.down, 12f, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < hits.Length; i++)
            {
                var obs = hits[i].collider.GetComponent<ObstacleCollider>();
                if (obs == null) continue;
                if (obs.kind == ObstacleKind.TrainRoofWalkable || obs.kind == ObstacleKind.RampSlope)
                {
                    if (hits[i].point.y > support && hits[i].point.y <= pos.y + 1.2f)
                    {
                        support = hits[i].point.y;
                    }
                }
            }
            return support;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (IsDead || GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
                return;

            var collectible = other.GetComponent<CollectibleItem>();
            if (collectible != null)
            {
                collectible.Collect(this);
                return;
            }

            if (IsJetpackActive || _invulnerableTimer > 0f) return;

            var obs = other.GetComponent<ObstacleCollider>();
            if (obs == null) return;

            if (obs.kind == ObstacleKind.TrainRoofWalkable || obs.kind == ObstacleKind.RampSlope)
                return;

            if (obs.kind == ObstacleKind.BarrierLowJump)
            {
                // Cleared cleanly if high enough
                if (transform.position.y >= other.bounds.max.y - 0.25f) return;
                HandleImpact(obs, other, isFatalDirect: true);
                return;
            }

            if (obs.kind == ObstacleKind.BarrierHighRoll)
            {
                // Cleared cleanly if rolling or flying above
                if (IsRolling || transform.position.y >= other.bounds.max.y - 0.2f) return;
                HandleImpact(obs, other, isFatalDirect: true);
                return;
            }

            if (obs.kind == ObstacleKind.TrainFrontFatal)
            {
                // If already above the train roof level, let roof landing handle it
                if (transform.position.y >= other.bounds.max.y - 0.35f) return;
                HandleImpact(obs, other, isFatalDirect: true);
                return;
            }

            if (obs.kind == ObstacleKind.TrainSideStumble)
            {
                if (transform.position.y >= other.bounds.max.y - 0.35f) return;
                HandleImpact(obs, other, isFatalDirect: false);
            }
        }

        private void HandleImpact(ObstacleCollider obs, Collider col, bool isFatalDirect)
        {
            if (IsAutoShieldActive)
            {
                IsAutoShieldActive = false;
                _invulnerableTimer = 1.6f;
                SyncPowerUpVisuals();
                ShieldBroken?.Invoke();
                GameManager.Instance.NotifyAutoShieldBroken(transform.position);
                return;
            }

            if (!isFatalDirect && !IsStumbled)
            {
                // Soft side clip -> stumble + push back to previous lane
                CurrentLane = PreviousLane;
                _invulnerableTimer = 0.85f;
                CurrentSpeed = Mathf.Max(baseSpeed * 0.82f, CurrentSpeed * 0.78f);
                if (_animator != null) _animator.TriggerJumpStretch();
                Stumbled?.Invoke();
                GameManager.Instance.NotifyStumble();
                return;
            }

            // Fatal collision or second stumble while guard is right behind
            IsDead = true;
            if (_animator != null) _animator.SetPoseState(RunnerAnimPose.Caught);
            Crashed?.Invoke(obs.headlineCause);
            GameManager.Instance.NotifyCrash(obs.headlineCause);
        }

        private void SetStandingCollider()
        {
            if (_hitCollider == null) return;
            _hitCollider.center = new Vector3(0f, 0.82f, 0f);
            _hitCollider.size = new Vector3(0.65f, 1.52f, 0.65f);
        }

        private void SetRollingCollider()
        {
            if (_hitCollider == null) return;
            _hitCollider.center = new Vector3(0f, 0.38f, 0f);
            _hitCollider.size = new Vector3(0.65f, 0.68f, 0.65f);
        }
    }
}
