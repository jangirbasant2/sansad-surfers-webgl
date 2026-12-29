using UnityEngine;

namespace SansadSurfers.Player
{
    public enum RunnerAnimPose
    {
        MenuIdle,
        Running,
        Jumping,
        Falling,
        Rolling,
        Flying,
        Caught
    }

    public class ProceduralCharacterAnimator : MonoBehaviour
    {
        [Header("Motion Tuning")]
        public float stepFrequency = 3.2f;
        public float bobAmplitude = 0.09f;
        public float limbSwingAngle = 48f;
        public float bellyJiggleAmount = 0.14f;

        private Transform _root;
        private Transform _pelvis;
        private Transform _torso;
        private Transform _belly;
        private Transform _head;
        private Transform _armL;
        private Transform _armR;
        private Transform _legL;
        private Transform _legR;
        private Transform _chaiTray;
        private Transform[] _mufflerSegments;

        private RunnerAnimPose _pose = RunnerAnimPose.MenuIdle;
        private float _phase;
        private float _squashTimer;
        private bool _isSquash;
        private Vector3 _baseRootScale = Vector3.one;
        private Vector3 _pelvisRestPos;

        private void Awake()
        {
            CacheRigBones();
        }

        public void CacheRigBones()
        {
            _root = transform.Find("Root") ?? transform;
            _pelvis = FindRecursive(_root, "Pelvis");
            _torso = FindRecursive(_root, "Torso");
            _belly = FindRecursive(_root, "Belly");
            _head = FindRecursive(_root, "Head");
            _armL = FindRecursive(_root, "Arm_L");
            _armR = FindRecursive(_root, "Arm_R");
            _legL = FindRecursive(_root, "Leg_L");
            _legR = FindRecursive(_root, "Leg_R");
            _chaiTray = FindRecursive(_root, "ChaiTray");

            _mufflerSegments = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                _mufflerSegments[i] = FindRecursive(_root, $"Muffler_{i}");
            }

            _baseRootScale = _root.localScale;
            if (_pelvis != null) _pelvisRestPos = _pelvis.localPosition;
        }

        private static Transform FindRecursive(Transform parent, string targetName)
        {
            if (parent == null) return null;
            if (parent.name == targetName) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                var found = FindRecursive(parent.GetChild(i), targetName);
                if (found != null) return found;
            }
            return null;
        }

        public void SetPoseState(RunnerAnimPose pose)
        {
            _pose = pose;
        }

        public void TriggerJumpStretch()
        {
            _squashTimer = 0.16f;
            _isSquash = false;
        }

        public void TriggerLandSquash()
        {
            _squashTimer = 0.14f;
            _isSquash = true;
        }

        public void Tick(float dt, float speedRatio, float bankTiltDeg)
        {
            if (_pelvis == null) CacheRigBones();

            float freq = _pose == RunnerAnimPose.MenuIdle ? 1.15f : stepFrequency * Mathf.Max(0.75f, speedRatio);
            _phase += dt * freq * Mathf.PI * 2f;

            // Squash & stretch on root
            Vector3 targetScale = _baseRootScale;
            if (_squashTimer > 0f)
            {
                _squashTimer -= dt;
                float u = Mathf.Clamp01(_squashTimer / 0.15f);
                if (_isSquash)
                {
                    targetScale = Vector3.Scale(_baseRootScale, new Vector3(1f + 0.18f * u, 1f - 0.22f * u, 1f + 0.18f * u));
                }
                else
                {
                    targetScale = Vector3.Scale(_baseRootScale, new Vector3(1f - 0.12f * u, 1f + 0.16f * u, 1f - 0.12f * u));
                }
            }
            _root.localScale = Vector3.Lerp(_root.localScale, targetScale, dt * 18f);

            switch (_pose)
            {
                case RunnerAnimPose.MenuIdle:
                    AnimateMenuIdle(dt);
                    break;
                case RunnerAnimPose.Running:
                    AnimateRun(dt, bankTiltDeg);
                    break;
                case RunnerAnimPose.Jumping:
                case RunnerAnimPose.Falling:
                    AnimateAirborne(dt, bankTiltDeg);
                    break;
                case RunnerAnimPose.Rolling:
                    AnimateRoll(dt, bankTiltDeg);
                    break;
                case RunnerAnimPose.Flying:
                    AnimateFly(dt, bankTiltDeg);
                    break;
                case RunnerAnimPose.Caught:
                    AnimateCaught(dt);
                    break;
            }
        }

        private void AnimateMenuIdle(float dt)
        {
            float breathe = Mathf.Sin(_phase);
            float wave = Mathf.Sin(_phase * 1.4f);

            if (_pelvis != null)
            {
                _pelvis.localPosition = _pelvisRestPos + new Vector3(0f, breathe * 0.025f, 0f);
                _pelvis.localRotation = Quaternion.Euler(0f, Mathf.Sin(_phase * 0.5f) * 6f, 0f);
            }
            if (_torso != null)
                _torso.localRotation = Quaternion.Euler(breathe * 2.5f, 0f, Mathf.Sin(_phase * 0.5f) * 3f);
            if (_head != null)
                _head.localRotation = Quaternion.Euler(Mathf.Sin(_phase * 0.7f) * 4f, Mathf.Sin(_phase * 0.45f) * 14f, 0f);
            if (_armR != null)
                _armR.localRotation = Quaternion.Euler(-25f, 0f, -125f + wave * 18f);
            if (_armL != null)
                _armL.localRotation = Quaternion.Euler(8f, 0f, 12f + breathe * 4f);
            if (_legL != null) _legL.localRotation = Quaternion.identity;
            if (_legR != null) _legR.localRotation = Quaternion.identity;
            AnimateSecondaryProps(dt, 0.25f);
        }

        private void AnimateRun(float dt, float bankTiltDeg)
        {
            float s = Mathf.Sin(_phase);
            float absS = Mathf.Abs(s);

            if (_pelvis != null)
            {
                _pelvis.localPosition = _pelvisRestPos + new Vector3(0f, absS * bobAmplitude, 0f);
                _pelvis.localRotation = Quaternion.Euler(10f, s * 6f, bankTiltDeg);
            }
            if (_torso != null)
            {
                _torso.localRotation = Quaternion.Euler(8f + absS * 4f, -s * 8f, -s * 4.5f);
                float jiggle = 1f + Mathf.Sin(_phase - 0.5f) * bellyJiggleAmount * 0.25f;
                _torso.localScale = new Vector3(1f + (1f - jiggle) * 0.4f, jiggle, 1f + (1f - jiggle) * 0.4f);
            }
            if (_head != null)
                _head.localRotation = Quaternion.Euler(-6f + Mathf.Sin(_phase * 2f) * 3f, s * 4f, 0f);

            float legSwing = s * limbSwingAngle;
            float armSwing = s * limbSwingAngle * 0.9f;
            if (_legL != null) _legL.localRotation = Quaternion.Euler(legSwing, 0f, 0f);
            if (_legR != null) _legR.localRotation = Quaternion.Euler(-legSwing, 0f, 0f);
            if (_armL != null) _armL.localRotation = Quaternion.Euler(-armSwing, 0f, 14f);
            if (_armR != null)
            {
                float rPitch = _chaiTray != null ? -42f + s * 8f : armSwing;
                _armR.localRotation = Quaternion.Euler(rPitch, 0f, -14f);
            }

            AnimateSecondaryProps(dt, 1f);
        }

        private void AnimateAirborne(float dt, float bankTiltDeg)
        {
            if (_pelvis != null)
            {
                _pelvis.localPosition = _pelvisRestPos;
                _pelvis.localRotation = Quaternion.Euler(-8f, 0f, bankTiltDeg);
            }
            if (_torso != null)
            {
                _torso.localScale = Vector3.one;
                _torso.localRotation = Quaternion.Euler(-6f, 0f, 0f);
            }
            if (_armL != null) _armL.localRotation = Quaternion.Euler(-110f, 0f, 35f);
            if (_armR != null) _armR.localRotation = Quaternion.Euler(_chaiTray != null ? -55f : -110f, 0f, -35f);
            if (_legL != null) _legL.localRotation = Quaternion.Euler(-28f, 0f, 0f);
            if (_legR != null) _legR.localRotation = Quaternion.Euler(22f, 0f, 0f);
            AnimateSecondaryProps(dt, 1.35f);
        }

        private void AnimateRoll(float dt, float bankTiltDeg)
        {
            if (_pelvis != null)
            {
                _pelvis.localPosition = _pelvisRestPos + new Vector3(0f, -0.30f, 0f);
                _pelvis.localRotation = Quaternion.Euler(68f, 0f, bankTiltDeg);
            }
            if (_torso != null)
            {
                _torso.localScale = Vector3.one;
                _torso.localRotation = Quaternion.Euler(20f, 0f, 0f);
            }
            if (_legL != null) _legL.localRotation = Quaternion.Euler(-35f, 0f, 0f);
            if (_legR != null) _legR.localRotation = Quaternion.Euler(-35f, 0f, 0f);
            if (_armL != null) _armL.localRotation = Quaternion.Euler(-45f, 0f, 18f);
            if (_armR != null) _armR.localRotation = Quaternion.Euler(-45f, 0f, -18f);
            AnimateSecondaryProps(dt, 0.8f);
        }

        private void AnimateFly(float dt, float bankTiltDeg)
        {
            if (_pelvis != null)
            {
                _pelvis.localPosition = _pelvisRestPos + new Vector3(0f, Mathf.Sin(_phase * 0.7f) * 0.08f, 0f);
                _pelvis.localRotation = Quaternion.Euler(34f, 0f, bankTiltDeg * 1.4f);
            }
            if (_torso != null) _torso.localScale = Vector3.one;
            if (_armL != null) _armL.localRotation = Quaternion.Euler(-135f, 0f, 20f);
            if (_armR != null) _armR.localRotation = Quaternion.Euler(-135f, 0f, -20f);
            if (_legL != null) _legL.localRotation = Quaternion.Euler(25f, 0f, 0f);
            if (_legR != null) _legR.localRotation = Quaternion.Euler(15f, 0f, 0f);
            AnimateSecondaryProps(dt, 1.8f);
        }

        private void AnimateCaught(float dt)
        {
            if (_pelvis != null)
            {
                _pelvis.localPosition = _pelvisRestPos + new Vector3(0f, -0.18f, 0f);
                _pelvis.localRotation = Quaternion.Euler(-15f, 20f, 18f);
            }
            if (_head != null)
                _head.localRotation = Quaternion.Euler(0f, Mathf.Sin(_phase * 2.2f) * 28f, Mathf.Sin(_phase * 2.2f) * 14f);
            if (_armL != null) _armL.localRotation = Quaternion.Euler(-40f, 0f, 55f);
            if (_armR != null) _armR.localRotation = Quaternion.Euler(-40f, 0f, -55f);
        }

        private void AnimateSecondaryProps(float dt, float intensity)
        {
            if (_mufflerSegments != null)
            {
                for (int i = 0; i < _mufflerSegments.Length; i++)
                {
                    if (_mufflerSegments[i] == null) continue;
                    float wave = Mathf.Sin(_phase * 1.1f - i * 0.9f) * (12f + i * 7f) * intensity;
                    float lift = 18f * intensity;
                    _mufflerSegments[i].localRotation = Quaternion.Euler(lift + wave * 0.5f, wave, 0f);
                }
            }
            if (_chaiTray != null)
            {
                _chaiTray.localRotation = Quaternion.Euler(12f + Mathf.Sin(_phase) * 4f, 0f, Mathf.Cos(_phase) * 5f);
            }
        }
    }
}
