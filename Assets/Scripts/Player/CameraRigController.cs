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
        public Vector3 titleFocusOffset = new Vector3(0.45f, 1.05f, 0.2f);
        public float titleOrbitRadius = 4.2f;
        public float titleOrbitHeight = 2.0f;
        public float titleOrbitSpeed = 0.16f;

        [Header("FOV & Shake")]
        public float baseFov = 56f;
        public float maxFov = 67f;

        public bool IsShowcaseMode { get; set; }

        private Camera _cam;
        private float _shakeTrauma;
        private float _orbitAngle = -2.45f;
        private Vector3 _smoothedPos;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam == null) _cam = Camera.main;
        }

        public void AddShake(float amount)
        {
            _shakeTrauma = Mathf.Clamp01(_shakeTrauma + amount);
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
            _orbitAngle += Time.unscaledDeltaTime * (IsShowcaseMode ? 0.45f : titleOrbitSpeed);
            if (IsShowcaseMode)
            {
                // Shift target focus right (-X in cam looking -Z moves model onto left screen third!)
                Vector3 focus = target.position + new Vector3(-0.92f, 0.86f, 0f);
                Vector3 desiredPos = target.position + new Vector3(-0.92f + Mathf.Sin(_orbitAngle) * 0.35f, 1.42f, 3.25f);
                _smoothedPos = Vector3.Lerp(transform.position, desiredPos, Time.unscaledDeltaTime * 6f);
                transform.position = _smoothedPos;
                transform.LookAt(focus);
                if (_cam != null) _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, 44f, Time.unscaledDeltaTime * 6f);
                return;
            }

            Vector3 titleFocus = target.position + titleFocusOffset;
            float cx = Mathf.Sin(_orbitAngle) * 1.15f + 0.55f;
            float cz = Mathf.Abs(Mathf.Cos(_orbitAngle)) * titleOrbitRadius;
            Vector3 desired = target.position + new Vector3(cx, titleOrbitHeight, cz);

            _smoothedPos = Vector3.Lerp(transform.position, desired, Time.unscaledDeltaTime * 5f);
            transform.position = _smoothedPos;
            transform.LookAt(titleFocus);

            if (_cam != null)
            {
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, 48f, Time.unscaledDeltaTime * 5f);
            }
        }

        private void UpdateGameplayCamera()
        {
            var runner = target.GetComponent<RunnerController>();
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
