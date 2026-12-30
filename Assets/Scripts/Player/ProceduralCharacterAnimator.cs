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
        Stumbling,
        Caught,
        TrainRecoil,
        Trip,
        HeadBonk,
        Surrender,
        GuardLunge,
        ShieldExit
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
        private Transform _elbowL;
        private Transform _elbowR;
        private Transform _handL;
        private Transform _handR;
        private Transform _kneeL;
        private Transform _kneeR;
        private Transform _legL;
        private Transform _legR;
        private Transform _chaiTray;
        private Transform[] _mufflerSegments;
        private bool _isGuard;

        private RunnerAnimPose _pose = RunnerAnimPose.MenuIdle;
        public RunnerAnimPose CurrentPose => _pose;
        private float _phase;
        private float _squashTimer;
        private bool _isSquash;
        private Vector3 _baseRootScale = Vector3.one;
        private Vector3 _pelvisRestPos;
        private bool _rigCached;
        private Transform[] _blendNodes;
        private Quaternion[] _blendRotations;
        private Vector3[] _blendPositions;
        private float _poseBlendRemaining;
        private float _deathElapsed;
        private Vector3 _deathRootPosition;
        private Quaternion _deathRootRotation;
        private const float PoseBlendDuration = 0.12f;

        private void Awake()
        {
            CacheRigBones();
        }

        public void CacheRigBones()
        {
            _rigCached = true;
            _root = transform.Find("Root") ?? transform;
            _pelvis = FindRecursive(_root, "Pelvis");
            _torso = FindRecursive(_root, "Torso");
            _belly = FindRecursive(_root, "Belly");
            _head = FindRecursive(_root, "Head");
            _armL = FindRecursive(_root, "Arm_L");
            _armR = FindRecursive(_root, "Arm_R");
            _elbowL = FindRecursive(_root, "LowerArmJoint_L");
            _elbowR = FindRecursive(_root, "LowerArmJoint_R");
            _handL = FindRecursive(_root, "HandJoint_L");
            _handR = FindRecursive(_root, "HandJoint_R");
            _kneeL = FindRecursive(_root, "LowerLegJoint_L");
            _kneeR = FindRecursive(_root, "LowerLegJoint_R");
            _legL = FindRecursive(_root, "Leg_L");
            _legR = FindRecursive(_root, "Leg_R");
            _chaiTray = FindRecursive(_root, "ChaiTray");
            _isGuard = GetComponentInParent<GuardChaser>() != null || gameObject.name.Contains("Guard");

            _mufflerSegments = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                _mufflerSegments[i] = FindRecursive(_root, $"Muffler_{i}");
            }

            _baseRootScale = _root.localScale;
            if (_pelvis != null) _pelvisRestPos = _pelvis.localPosition;
            _blendNodes = new[] { _pelvis, _torso, _head, _legL, _legR };
            _blendRotations = new Quaternion[_blendNodes.Length];
            _blendPositions = new Vector3[_blendNodes.Length];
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
            if (_pose == pose) return;
            if (IsDeathPose(_pose) && _root != null)
            {
                _root.localPosition = _deathRootPosition;
                _root.localRotation = _deathRootRotation;
            }
            if (IsDeathPose(pose) && _root != null)
            {
                _deathElapsed = 0f;
                _deathRootPosition = _root.localPosition;
                _deathRootRotation = _root.localRotation;
            }
            if (_blendNodes != null)
            {
                for (int i = 0; i < _blendNodes.Length; i++)
                {
                    if (_blendNodes[i] == null) continue;
                    _blendRotations[i] = _blendNodes[i].localRotation;
                    _blendPositions[i] = _blendNodes[i].localPosition;
                }
                _poseBlendRemaining = PoseBlendDuration;
            }
            _pose = pose;
        }

        private static bool IsDeathPose(RunnerAnimPose pose)
        {
            return pose == RunnerAnimPose.TrainRecoil || pose == RunnerAnimPose.Trip ||
                   pose == RunnerAnimPose.HeadBonk || pose == RunnerAnimPose.Surrender;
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
            if (!_rigCached) CacheRigBones();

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
                case RunnerAnimPose.Stumbling:
                    AnimateStumble(dt, bankTiltDeg);
                    break;
                case RunnerAnimPose.Caught:
                    AnimateCaught(dt);
                    break;
                case RunnerAnimPose.TrainRecoil:
                case RunnerAnimPose.Trip:
                case RunnerAnimPose.HeadBonk:
                case RunnerAnimPose.Surrender:
                    AnimateDeath(dt);
                    break;
                case RunnerAnimPose.GuardLunge:
                    PoseArm(_armL, _elbowL, _handL, -110f, -45f, dt);
                    PoseArm(_armR, _elbowR, _handR, -135f, 55f, dt);
                    break;
                case RunnerAnimPose.ShieldExit:
                    AnimateShieldExit(dt);
                    break;
            }
            if (_poseBlendRemaining > 0f && _blendNodes != null)
            {
                _poseBlendRemaining = Mathf.Max(0f, _poseBlendRemaining - dt);
                float t = Mathf.SmoothStep(0f, 1f, 1f - _poseBlendRemaining / PoseBlendDuration);
                for (int i = 0; i < _blendNodes.Length; i++)
                {
                    if (_blendNodes[i] == null) continue;
                    _blendNodes[i].localRotation = Quaternion.Slerp(_blendRotations[i], _blendNodes[i].localRotation, t);
                    _blendNodes[i].localPosition = Vector3.Lerp(_blendPositions[i], _blendNodes[i].localPosition, t);
                }
            }
        }

        private void AnimateDeath(float dt)
        {
            _deathElapsed += dt;
            float t = Mathf.Clamp01(_deathElapsed / 0.95f);
            float eased = Mathf.SmoothStep(0f, 1f, t);
            float arc = Mathf.Sin(t * Mathf.PI);
            float pitch = 0f;
            float lift = 0f;
            float travel = 0f;
            switch (_pose)
            {
                case RunnerAnimPose.TrainRecoil:
                    pitch = -85f * eased;
                    lift = arc * 0.8f + eased * 0.18f;
                    travel = -0.85f * eased;
                    PoseArm(_armL, _elbowL, _handL, -125f, -60f, dt);
                    PoseArm(_armR, _elbowR, _handR, -125f, 60f, dt);
                    break;
                case RunnerAnimPose.Trip:
                    pitch = 105f * eased;
                    lift = arc * 0.35f + eased * 0.25f;
                    travel = 0.7f * eased;
                    PoseArm(_armL, _elbowL, _handL, -135f, -35f, dt);
                    PoseArm(_armR, _elbowR, _handR, -135f, 35f, dt);
                    break;
                case RunnerAnimPose.HeadBonk:
                    pitch = -68f * eased;
                    lift = arc * 0.45f + eased * 0.16f;
                    travel = -0.4f * eased;
                    PoseArm(_armL, _elbowL, _handL, -80f, -50f, dt);
                    PoseArm(_armR, _elbowR, _handR, -80f, 50f, dt);
                    break;
                case RunnerAnimPose.Surrender:
                    pitch = -5f;
                    PoseArm(_armL, _elbowL, _handL, -145f, -85f, dt);
                    PoseArm(_armR, _elbowR, _handR, -145f, 85f, dt);
                    break;
            }
            if (_root != null)
            {
                _root.localPosition = _deathRootPosition + new Vector3(0f, lift, travel);
                _root.localRotation = _deathRootRotation * Quaternion.Euler(pitch, 0f, 0f);
            }
            if (_legL != null) _legL.localRotation = Quaternion.Euler(20f * arc, 0f, 0f);
            if (_legR != null) _legR.localRotation = Quaternion.Euler(-20f * arc, 0f, 0f);
            PoseKnees(18f * arc, 25f * arc, dt);
        }

        private void AnimateShieldExit(float dt)
        {
            if (_torso != null) _torso.localRotation = Quaternion.Euler(-18f, 0f, 0f);
            if (_legL != null) _legL.localRotation = Quaternion.Euler(-55f, 0f, 0f);
            if (_legR != null) _legR.localRotation = Quaternion.Euler(-55f, 0f, 0f);
            PoseKnees(85f, 85f, dt);
            PoseArm(_armL, _elbowL, _handL, -85f, -45f, dt);
            PoseArm(_armR, _elbowR, _handR, -85f, 45f, dt);
        }

        private void AnimateMenuIdle(float dt)
        {
            float breathe = Mathf.Sin(_phase);
            float wave = Mathf.Sin(_phase * 1.4f);

            if (_pelvis != null)
            {
                _pelvis.localPosition = _pelvisRestPos + new Vector3(0f, breathe * 0.012f, 0f);
                _pelvis.localRotation = Quaternion.Euler(0f, Mathf.Sin(_phase * 0.45f) * 4f, 0f);
            }
            if (_torso != null)
                _torso.localRotation = Quaternion.Euler(breathe * 2.0f, 0f, Mathf.Sin(_phase * 0.45f) * 2.2f);
            if (_head != null)
                _head.localRotation = Quaternion.Euler(Mathf.Sin(_phase * 0.7f) * 3.5f, Mathf.Sin(_phase * 0.45f) * (_isGuard ? 18f : 11f), 0f);

            if (_isGuard)
            {
                // Relaxed suspicious platform lookout stance with lathi held low (never waving behind hero's head)
                PoseArm(_armL, _elbowL, _handL, 8f, -18f, dt);
                PoseArm(_armR, _elbowR, _handR, -20f, 20f, dt);
            }
            else if (_chaiTray != null)
            {
                // Chai Bhaiya holds aluminum chai carrier comfortably forward-right with natural idle sway
                PoseArm(_armR, _elbowR, _handR, -32f + wave * 3f, 22f, dt);
                PoseArm(_armL, _elbowL, _handL, 8f, -18f - breathe * 2f, dt);
            }
            else
            {
                PoseArm(_armR, _elbowR, _handR, -18f + wave * 7f, 28f + wave * 4f, dt);
                PoseArm(_armL, _elbowL, _handL, 8f, -18f - breathe * 2f, dt);
            }

            if (_legL != null) _legL.localRotation = Quaternion.identity;
            if (_legR != null) _legR.localRotation = Quaternion.identity;
            PoseKnees(0f, 0f, dt);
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
            PoseKnees(18f + Mathf.Max(0f, -s) * 35f, 18f + Mathf.Max(0f, s) * 35f, dt);
            PoseArm(_armL, _elbowL, _handL, -armSwing, -20f, dt);
            float rPitch = _chaiTray != null ? -42f + s * 8f : armSwing;
            PoseArm(_armR, _elbowR, _handR, rPitch, 20f, dt);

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
            PoseArm(_armL, _elbowL, _handL, -110f, -28f, dt);
            PoseArm(_armR, _elbowR, _handR, _chaiTray != null ? -55f : -110f, 28f, dt);
            if (_legL != null) _legL.localRotation = Quaternion.Euler(-28f, 0f, 0f);
            if (_legR != null) _legR.localRotation = Quaternion.Euler(22f, 0f, 0f);
            PoseKnees(25f, 35f, dt);
            AnimateSecondaryProps(dt, 1.35f);
        }

        private void AnimateRoll(float dt, float bankTiltDeg)
        {
            if (_pelvis != null)
            {
                _pelvis.localPosition = _pelvisRestPos + new Vector3(0f, -0.17f, 0f);
                _pelvis.localRotation = Quaternion.Euler(8f, 0f, bankTiltDeg);
            }
            if (_torso != null)
            {
                _torso.localScale = Vector3.one;
                _torso.localRotation = Quaternion.Euler(28f, 0f, 0f);
            }
            if (_legL != null) _legL.localRotation = Quaternion.Euler(-65f, 0f, 0f);
            if (_legR != null) _legR.localRotation = Quaternion.Euler(-65f, 0f, 0f);
            PoseKnees(95f, 95f, dt);
            PoseArm(_armL, _elbowL, _handL, -45f, -24f, dt);
            PoseArm(_armR, _elbowR, _handR, -45f, 24f, dt);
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
            PoseArm(_armL, _elbowL, _handL, -135f, -22f, dt);
            PoseArm(_armR, _elbowR, _handR, -135f, 22f, dt);
            if (_legL != null) _legL.localRotation = Quaternion.Euler(25f, 0f, 0f);
            if (_legR != null) _legR.localRotation = Quaternion.Euler(15f, 0f, 0f);
            PoseKnees(15f, 15f, dt);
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
            PoseArm(_armL, _elbowL, _handL, -40f, -55f, dt);
            PoseArm(_armR, _elbowR, _handR, -40f, 55f, dt);
        }

        private void AnimateStumble(float dt, float bankTiltDeg)
        {
            if (_pelvis != null)
                _pelvis.localRotation = Quaternion.Euler(-8f, 0f, bankTiltDeg + Mathf.Sin(_phase * 2f) * 12f);
            PoseArm(_armL, _elbowL, _handL, -55f, -55f, dt);
            PoseArm(_armR, _elbowR, _handR, 25f, 50f, dt);
        }

        private static void PoseArm(Transform arm, Transform elbow, Transform hand, float pitch, float spread, float dt)
        {
            if (arm == null) return;
            float blend = 1f - Mathf.Exp(-dt / 0.10f);
            var target = Quaternion.Euler(Mathf.Clamp(pitch, -145f, 70f), 0f, Mathf.Clamp(spread, -140f, 140f));
            arm.localRotation = Quaternion.Slerp(arm.localRotation, target, blend);
            if (elbow != null)
                elbow.localRotation = Quaternion.Slerp(elbow.localRotation, Quaternion.Euler(-12f, 0f, 0f), blend);
            if (hand != null)
                hand.localRotation = Quaternion.Slerp(hand.localRotation, Quaternion.identity, blend);
        }

        private void PoseKnees(float left, float right, float dt)
        {
            float blend = 1f - Mathf.Exp(-dt / 0.10f);
            if (_kneeL != null) _kneeL.localRotation = Quaternion.Slerp(_kneeL.localRotation, Quaternion.Euler(left, 0f, 0f), blend);
            if (_kneeR != null) _kneeR.localRotation = Quaternion.Slerp(_kneeR.localRotation, Quaternion.Euler(right, 0f, 0f), blend);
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
                Quaternion armInv = _chaiTray.parent != null ? Quaternion.Inverse(_chaiTray.parent.localRotation) : Quaternion.identity;
                Quaternion sway = Quaternion.Euler(Mathf.Sin(_phase) * 3.5f, 0f, Mathf.Cos(_phase) * 4f);
                _chaiTray.localRotation = armInv * sway;
            }
        }
    }
}
