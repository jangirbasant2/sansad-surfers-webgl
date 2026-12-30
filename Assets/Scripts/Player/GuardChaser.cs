using UnityEngine;

namespace SansadSurfers.Player
{
    public class GuardChaser : MonoBehaviour
    {
        public RunnerController targetRunner;
        public float closeDistanceZ = -2.35f;
        public float farDistanceZ = -9.5f;
        public float chaseAlertSeconds = 8.0f;
        public float startChaseSeconds = 2.4f;

        private ProceduralCharacterAnimator _anim;
        private float _alertTimer;
        private float _currentOffsetZ;
        private float _currentX;
        private bool _catching;
        private float _catchElapsed;

        public bool IsClose => _alertTimer > 0f;

        private void Awake()
        {
            _anim = GetComponent<ProceduralCharacterAnimator>();
            if (_anim == null) _anim = gameObject.AddComponent<ProceduralCharacterAnimator>();
        }

        public void ResetChaser()
        {
            _alertTimer = startChaseSeconds;
            _currentOffsetZ = closeDistanceZ;
            _currentX = 0f;
            _catching = false;
            _catchElapsed = 0f;
            transform.rotation = Quaternion.identity;
            bool isTitle = Core.GameManager.Instance != null && Core.GameManager.Instance.State == Core.GameState.Title;
            if (isTitle && targetRunner != null)
            {
                Vector3 rp = targetRunner.transform.position;
                transform.position = new Vector3(-2.65f, 0.0f, rp.z - 5.2f);
                transform.rotation = Quaternion.Euler(0f, 22f, 0f);
                if (_anim != null)
                {
                    _anim.SetPoseState(RunnerAnimPose.MenuIdle);
                    _anim.Tick(0f, 0f, 0f);
                }
                return;
            }
            SyncTransform(0f);
            _anim.SetPoseState(RunnerAnimPose.MenuIdle);
        }

        public void TriggerStumbleChase()
        {
            _alertTimer = chaseAlertSeconds;
        }

        public void CatchRunner()
        {
            _catching = true;
            _catchElapsed = 0f;
            _alertTimer = 10f;
        }

        public void TickChaser(float dt, bool isPlaying)
        {
            if (targetRunner == null) return;

            if (!isPlaying)
            {
                if (_catching)
                {
                    _catchElapsed += dt;
                    float lunge = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_catchElapsed / 0.55f));
                    _currentOffsetZ = Mathf.Lerp(closeDistanceZ, -0.65f, lunge);
                    _currentX = Mathf.Lerp(_currentX, targetRunner.transform.position.x, lunge);
                    Vector3 p = targetRunner.transform.position;
                    transform.position = new Vector3(_currentX, p.y * 0.85f, p.z + _currentOffsetZ);
                    transform.rotation = Quaternion.identity;
                    _anim.SetPoseState(RunnerAnimPose.GuardLunge);
                    _anim.Tick(dt, 0f, 0f);
                    return;
                }
                Vector3 rp = targetRunner.transform.position;
                bool isEnded = Core.GameManager.Instance != null && Core.GameManager.Instance.State == Core.GameState.Ended;
                if (!isEnded)
                {
                    // Stage RPF Guard cleanly on right-side outer track (-2.65, z - 5.2) framed inside screen without overlapping hero
                    transform.position = new Vector3(-2.65f, 0.0f, rp.z - 5.2f);
                    transform.rotation = Quaternion.Euler(0f, 22f, 0f);
                }
                _anim.SetPoseState(RunnerAnimPose.MenuIdle);
                _anim.Tick(dt, 0f, 0f);
                return;
            }

            transform.rotation = Quaternion.identity;

            if (_alertTimer > 0f && !targetRunner.IsDead)
            {
                _alertTimer -= dt;
                if (_alertTimer <= 0f)
                {
                    targetRunner.SetStumbled(false);
                }
            }

            float targetOffset = (_alertTimer > 0f || targetRunner.IsDead) ? closeDistanceZ : farDistanceZ;
            _currentOffsetZ = Mathf.Lerp(_currentOffsetZ, targetOffset, dt * 4.5f);
            _currentX = Mathf.Lerp(_currentX, targetRunner.transform.position.x, dt * 9f);

            SyncTransform(dt);
        }

        private void SyncTransform(float dt)
        {
            if (targetRunner == null) return;
            Vector3 p = targetRunner.transform.position;
            float targetY = targetRunner.IsJetpackActive ? 0f : p.y * 0.85f;
            transform.position = new Vector3(_currentX, targetY, p.z + _currentOffsetZ);
            if (_anim != null)
            {
                _anim.SetPoseState(RunnerAnimPose.Running);
                _anim.Tick(dt, 1.05f, 0f);
            }
        }
    }
}
