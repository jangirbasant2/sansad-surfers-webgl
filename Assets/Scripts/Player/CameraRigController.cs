using UnityEngine;
using SansadSurfers.Core;

namespace SansadSurfers.Player
{
    public class CameraRigController : MonoBehaviour
    {
        [Header("Follow Offsets")]
        public Transform target;
        public Vector3 gameplayOffset = new Vector3(0f, 4.35f, -6.4f);
        public Vector3 lookOffset = new Vector3(0f, 1.45f, 6.0f);
        public float lateralFollowRatio = 0.42f;
        public float aerialHeightBonus = 1.8f;

        [Header("Title Orbit")]
        public Vector3 titleFocusOffset = new Vector3(0.15f, 0.92f, 0.1f);
        public float titleOrbitRadius = 3.8f;
        public float titleOrbitHeight = 1.85f;
        public float titleOrbitSpeed = 0.20f;

        [Header("FOV & Shake")]
        public float baseFov = 56f;
        public float maxFov = 67f;

        public bool IsShowcaseMode { get; set; }

        private Camera _cam;
        private RunnerController _runner;
        private Transform _cachedTarget;
        private float _shakeTrauma;
        private float _orbitTime;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam == null) _cam = Camera.main;
        }

        public void AddShake(float amount)
        {
            if (!SaveData.Current.screenShake) return;
            _shakeTrauma = Mathf.Clamp01(_shakeTrauma + amount);
        }

        public void ResetCameraImmediate()
        {
            _shakeTrauma = 0f;
            _orbitTime = 0f;
            if (target == null) return;
            var state = GameManager.Instance != null ? GameManager.Instance.State : GameState.Title;
            if (state == GameState.Title)
            {
                transform.position = target.position + new Vector3(0.55f, titleOrbitHeight, titleOrbitRadius);
                transform.LookAt(target.position + titleFocusOffset);
            }
            else
            {
                transform.position = target.position + gameplayOffset;
                transform.LookAt(target.position + lookOffset);
            }
        }

        private void LateUpdate()
        {
            if (target == null) return;

            var state = GameManager.Instance != null ? GameManager.Instance.State : GameState.Title;
            if (state == GameState.Title)
            {
                UpdateTitleCamera();
                return;
            }

            UpdateGameplayCamera();
        }

        private void UpdateTitleCamera()
        {
            _orbitTime += Time.unscaledDeltaTime * (IsShowcaseMode ? 0.55f : titleOrbitSpeed);
            if (IsShowcaseMode)
            {
                Vector3 focus = target.position + new Vector3(-0.92f, 0.86f, 0f);
                Vector3 desiredPos = target.position + new Vector3(-0.92f + Mathf.Sin(_orbitTime) * 0.45f, 1.48f, 3.35f);
                transform.position = Vector3.Lerp(transform.position, desiredPos, Time.unscaledDeltaTime * 6f);
                transform.LookAt(focus);
                if (_cam != null) _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, 44f, Time.unscaledDeltaTime * 6f);
                return;
            }

            // Gentle front-3/4 arc strictly in front of the runner (+Z in Unity) so camera never goes behind head!
            Vector3 titleFocus = target.position + titleFocusOffset;
            float cx = Mathf.Sin(_orbitTime) * 1.1f + 0.35f;
            float cz = Mathf.Lerp(titleOrbitRadius - 0.35f, titleOrbitRadius + 0.45f, 0.5f + 0.5f * Mathf.Cos(_orbitTime * 0.7f));
            Vector3 desired = target.position + new Vector3(cx, titleOrbitHeight, cz);

            transform.position = Vector3.Lerp(transform.position, desired, Time.unscaledDeltaTime * 5f);
            transform.LookAt(titleFocus);

            if (_cam != null)
            {
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, 48f, Time.unscaledDeltaTime * 5f);
            }
        }

        private void UpdateGameplayCamera()
        {
            if (_cachedTarget != target)
            {
                _cachedTarget = target;
                _runner = target.GetComponent<RunnerController>();
            }
            var runner = _runner;
            float followX = target.position.x * lateralFollowRatio;
            float followY = target.position.y * 0.72f + (runner != null && runner.IsJetpackActive ? aerialHeightBonus : 0f);
            Vector3 desiredPos = new Vector3(followX, followY, target.position.z) + gameplayOffset;

            transform.position = new Vector3(
                Mathf.Lerp(transform.position.x, desiredPos.x, Time.deltaTime * 10f),
                Mathf.Lerp(transform.position.y, desiredPos.y, Time.deltaTime * 8f),
                desiredPos.z
            );

            Vector3 lookTarget = new Vector3(followX * 0.65f, target.position.y * 0.6f, target.position.z) + lookOffset;
            transform.LookAt(lookTarget);

            if (_shakeTrauma > 0f)
            {
                float shake = _shakeTrauma * _shakeTrauma * 0.35f;
                transform.position += new Vector3(
                    (Mathf.PerlinNoise(Time.unscaledTime * 32f, 0f) - 0.5f) * shake,
                    (Mathf.PerlinNoise(0f, Time.unscaledTime * 32f) - 0.5f) * shake,
                    0f
                );
                _shakeTrauma = Mathf.Max(0f, _shakeTrauma - Time.unscaledDeltaTime * 2.4f);
            }

            if (_cam != null && runner != null)
            {
                float speedNorm = Mathf.InverseLerp(runner.baseSpeed, runner.maxSpeed * runner.jetpackSpeedMultiplier, runner.CurrentSpeed);
                float targetFov = Mathf.Lerp(baseFov, maxFov, speedNorm);
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, Time.deltaTime * 6f);
            }
        }
    }
}
