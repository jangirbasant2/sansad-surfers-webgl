using System;
using System.Collections.Generic;
using UnityEngine;
using SansadSurfers.Core;
using SansadSurfers.World;

namespace SansadSurfers.Player
{
    [RequireComponent(typeof(RunnerInput))]
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(CapsuleCollider))]
    public class RunnerController : MonoBehaviour
    {
        [Header("Lane & Speed")]
        public float laneWidth = 2.6f;
        public float laneSwitchSpeed = 20f;
        public float baseSpeed = 8f;
        public float maxSpeed = 24f;
        public float paceRampSeconds = 110f;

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
        public Transform shadowBlob;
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
        private Rigidbody _rb;
        private CapsuleCollider _hitCollider;
        private ProceduralCharacterAnimator _animator;
        private float _rollTimer;
        private float _lastGroundedTime;
        private float _invulnerableTimer;
        private float _groundFloorY;
        private float _dashTilt;
        private float _stumbleVisualTimer;
        private float _shieldExitTimer;
        private float _paceTime;
        private float _paceSpeed;
        private DeathCause _deathCause;

        public static float CalculatePace(float elapsed, float duration, float start, float maximum)
        {
            float t = Mathf.Clamp01(elapsed / Mathf.Max(1f, duration));
            return Mathf.Lerp(start, maximum, Mathf.SmoothStep(0f, 1f, t));
        }

        private readonly HashSet<Collider> _ignoredObstacles = new HashSet<Collider>();
        private readonly Collider[] _collectBuffer = new Collider[24];
        private readonly RaycastHit[] _obstacleHits = new RaycastHit[32];
        private readonly RaycastHit[] _supportHits = new RaycastHit[16];
        private readonly RaycastHit[] _coinHits = new RaycastHit[24];
        private readonly Collider[] _nearBuffer = new Collider[16];
        private readonly List<NearMissCandidate> _nearMisses = new List<NearMissCandidate>(8);
        private float _nearScanTimer;

        private struct NearMissCandidate
        {
            public Collider collider;
            public TrainMover train;
            public float passZ;
        }

        private void Awake()
        {
            _input = GetComponent<RunnerInput>();

            // Ensure single unambiguous collision architecture: Kinematic Rigidbody + Trigger CapsuleCollider
            var oldBox = GetComponent<BoxCollider>();
            if (oldBox != null) Destroy(oldBox);

            _rb = GetComponent<Rigidbody>();
            if (_rb == null) _rb = gameObject.AddComponent<Rigidbody>();
            _rb.isKinematic = true;
            _rb.useGravity = false;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            _rb.constraints = RigidbodyConstraints.FreezeRotation;

            _hitCollider = GetComponent<CapsuleCollider>();
            if (_hitCollider == null) _hitCollider = gameObject.AddComponent<CapsuleCollider>();
            _hitCollider.isTrigger = true;
            _hitCollider.direction = 1;
            SetStandingCollider();

            gameObject.layer = GameLayers.Player;
            GameLayers.TrySetTag(gameObject, GameLayers.TagPlayer);
            if (flyingAutoVisual != null && flyingAutoVisual.GetComponent<VehicleVisualMotion>() == null)
                flyingAutoVisual.AddComponent<VehicleVisualMotion>();
            if (pushpakKettleVisual != null && pushpakKettleVisual.GetComponent<VehicleVisualMotion>() == null)
                pushpakKettleVisual.AddComponent<VehicleVisualMotion>();
            if (shadowBlob == null) shadowBlob = transform.Find("ShadowBlob");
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
            _paceSpeed = baseSpeed;
            _paceTime = 0f;
            _deathCause = DeathCause.FrontTrain;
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
            _lastGroundedTime = Time.time;
            _invulnerableTimer = 0f;
            _groundFloorY = 0f;
            _dashTilt = 0f;
            _stumbleVisualTimer = 0f;
            _shieldExitTimer = 0f;
            _ignoredObstacles.Clear();
            _nearMisses.Clear();
            _nearScanTimer = 0f;

            transform.position = Vector3.zero;
            if (_rb != null) _rb.position = Vector3.zero;
            SetStandingCollider();
            Physics.SyncTransforms();

            _input.ClearBuffer();
            SyncPowerUpVisuals();
            if (_animator != null) _animator.SetPoseState(RunnerAnimPose.MenuIdle);
        }

        public void StartRun()
        {
            IsDead = false;
            IsStumbled = false;
            _ignoredObstacles.Clear();
            CurrentSpeed = baseSpeed;
            _paceSpeed = baseSpeed;
            _paceTime = 0f;
            _lastGroundedTime = Time.time;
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
                return;
            }

            if (_invulnerableTimer > 0f)
            {
                _invulnerableTimer -= dt;
                if (_invulnerableTimer <= 0f) _ignoredObstacles.Clear();
            }
            if (_stumbleVisualTimer > 0f) _stumbleVisualTimer -= dt;
            if (_shieldExitTimer > 0f) _shieldExitTimer -= dt;

            // Speed ramp
            _paceTime += dt;
            float targetPace = CalculatePace(_paceTime, paceRampSeconds, baseSpeed, maxSpeed);
            _paceSpeed = Mathf.MoveTowards(_paceSpeed, targetPace, 1.4f * dt);
            float targetMax = IsJetpackActive ? maxSpeed * jetpackSpeedMultiplier : maxSpeed;
            CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, _paceSpeed * (IsJetpackActive ? jetpackSpeedMultiplier : 1f), 16f * dt);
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

            Vector3 pos = _rb != null ? _rb.position : transform.position;
            float dz = CurrentSpeed * dt;
            float targetX = CurrentLane * laneWidth;
            float nextX = Mathf.MoveTowards(pos.x, targetX, laneSwitchSpeed * dt);
            float vx = (nextX - pos.x) / Mathf.Max(0.0001f, dt);
            _dashTilt = Mathf.Lerp(_dashTilt, Mathf.Clamp(-vx * 1.4f, -18f, 18f), dt * 16f);

            Vector3 probePos = new Vector3(nextX, pos.y, pos.z + dz);
            _groundFloorY = SampleSupportHeight(probePos);

            float nextY = pos.y;
            if (IsJetpackActive)
            {
                nextY = Mathf.Lerp(pos.y, jetpackHeight, dt * 5.5f);
                VerticalVelocity = 0f;
                IsGrounded = false;
            }
            else
            {
                bool wasGrounded = IsGrounded;
                if (nextY <= _groundFloorY + 0.05f && VerticalVelocity <= 0.15f)
                {
                    nextY = _groundFloorY;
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
                    nextY += VerticalVelocity * dt;
                    if (nextY <= _groundFloorY)
                    {
                        nextY = _groundFloorY;
                        VerticalVelocity = 0f;
                        IsGrounded = true;
                        _lastGroundedTime = Time.time;
                        Landed?.Invoke();
                        if (_animator != null) _animator.TriggerLandSquash();
                    }
                }
            }

            Vector3 nextPos = new Vector3(nextX, nextY, pos.z + dz);

            // Anti-tunneling swept obstacle check across full step (including oncoming trains)
            SweepObstacles(pos, ref nextPos);
            if (IsDead) return;

            // Apply swept collectible check alongside trigger events
            SweepCollectibles(pos, nextPos);
            UpdateNearMisses(nextPos, dt);

            DistanceRun += nextPos.z - pos.z;

            if (_rb != null)
                _rb.MovePosition(nextPos);
            else
                transform.position = nextPos;
        }

        public void StepVisualAnimator(float dt, bool isPlaying)
        {
            if (shadowBlob != null)
            {
                Vector3 rp = _rb != null ? _rb.position : transform.position;
                float air = Mathf.Max(0f, rp.y - _groundFloorY);
                shadowBlob.position = new Vector3(rp.x, _groundFloorY + 0.025f, rp.z);
                float sc = Mathf.Clamp(1.05f - air * 0.11f, 0.42f, 1.05f);
                shadowBlob.localScale = new Vector3(sc, sc, 1f);
            }
            if (_animator == null) return;
            if (!isPlaying && !IsDead)
            {
                _animator.SetPoseState(RunnerAnimPose.MenuIdle);
                _animator.Tick(dt, 0f, _dashTilt);
                return;
            }
            if (IsDead)
            {
                _animator.SetPoseState(DeathPose(_deathCause));
                _animator.Tick(dt, 0f, 0f);
                return;
            }

            RunnerAnimPose pose = RunnerAnimPose.Running;
            if (IsJetpackActive) pose = RunnerAnimPose.Flying;
            else if (_shieldExitTimer > 0f) pose = RunnerAnimPose.ShieldExit;
            else if (_stumbleVisualTimer > 0f) pose = RunnerAnimPose.Stumbling;
            else if (IsRolling) pose = RunnerAnimPose.Rolling;
            else if (!IsGrounded) pose = VerticalVelocity >= 0f ? RunnerAnimPose.Jumping : RunnerAnimPose.Falling;

            _animator.SetPoseState(pose);
            _animator.Tick(dt, CurrentSpeed / baseSpeed, _dashTilt);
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
            Vector3 rayStart = new Vector3(pos.x, pos.y + 1.25f, pos.z);
            int count = Physics.SphereCastNonAlloc(rayStart, 0.24f, Vector3.down, _supportHits, 14f, GameLayers.SupportMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                var obs = _supportHits[i].collider.GetComponent<ObstacleCollider>();
                if (obs == null) continue;
                if (obs.kind == ObstacleKind.TrainRoofWalkable || obs.kind == ObstacleKind.RampSlope)
                {
                    if (_supportHits[i].point.y > support && _supportHits[i].point.y <= pos.y + 1.35f)
                    {
                        support = _supportHits[i].point.y;
                    }
                }
            }
            return support;
        }

        private void SweepObstacles(Vector3 fromPos, ref Vector3 toPos)
        {
            if (IsDead || IsJetpackActive || _invulnerableTimer > 0f) return;

            GetWorldCapsule(fromPos, 0.27f, out Vector3 p1, out Vector3 p2);
            Vector3 delta = toPos - fromPos;
            float dist = delta.magnitude;
            Vector3 dir = dist > 0.0001f ? delta / dist : Vector3.forward;

            // Extra lookahead handles relative speed of oncoming trains (-13.5 m/s) without skipping
            float sweepLen = dist + 0.3f;
            int count = Physics.CapsuleCastNonAlloc(p1, p2, 0.27f, dir, _obstacleHits, sweepLen, GameLayers.ObstacleMask, QueryTriggerInteraction.Collide);
            // Unity does not order non-allocating cast results.
            for (int i = 1; i < count; i++)
            {
                RaycastHit hit = _obstacleHits[i];
                int j = i - 1;
                while (j >= 0 && _obstacleHits[j].distance > hit.distance)
                {
                    _obstacleHits[j + 1] = _obstacleHits[j];
                    j--;
                }
                _obstacleHits[j + 1] = hit;
            }
            for (int i = 0; i < count; i++)
            {
                Collider col = _obstacleHits[i].collider;
                if (col == null || col == _hitCollider) continue;
                if (EvaluateObstacleCollider(col, ref toPos, _obstacleHits[i].distance <= 0.01f))
                {
                    break;
                }
            }
        }

        private void SweepCollectibles(Vector3 fromPos, Vector3 toPos)
        {
            Vector3 delta = toPos - fromPos;
            float distance = delta.magnitude;
            if (distance > 0.0001f)
            {
                GetWorldCapsule(fromPos, 0.34f, out Vector3 a, out Vector3 b);
                int hits = Physics.CapsuleCastNonAlloc(a, b, 0.34f, delta / distance, _coinHits, distance, GameLayers.CollectibleMask, QueryTriggerInteraction.Collide);
                for (int i = 0; i < hits; i++)
                {
                    var item = _coinHits[i].collider.GetComponent<CollectibleItem>();
                    if (item != null) item.Collect(this);
                }
            }
            GetWorldCapsule(toPos, 0.55f, out Vector3 p1, out Vector3 p2);
            int count = Physics.OverlapCapsuleNonAlloc(p1, p2, 0.62f, _collectBuffer, GameLayers.CollectibleMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                var c = _collectBuffer[i];
                if (c == null) continue;
                var item = c.GetComponent<CollectibleItem>();
                if (item != null)
                {
                    item.Collect(this);
                }
            }
        }

        private void UpdateNearMisses(Vector3 position, float dt)
        {
            if (_invulnerableTimer > 0f || IsJetpackActive)
            {
                _nearMisses.Clear();
                return;
            }
            for (int i = _nearMisses.Count - 1; i >= 0; i--)
            {
                var candidate = _nearMisses[i];
                if (candidate.collider == null || !candidate.collider.enabled)
                    _nearMisses.RemoveAt(i);
                else if (position.z > (candidate.train != null
                    ? candidate.train.transform.position.z + 6.2f : candidate.passZ) + 0.35f)
                {
                    _nearMisses.RemoveAt(i);
                    GameManager.Instance?.NotifyNearMiss();
                }
            }
            _nearScanTimer -= dt;
            if (_nearScanTimer > 0f) return;
            _nearScanTimer = 0.08f;
            GetWorldCapsule(position, 0.3f, out Vector3 a, out Vector3 b);
            int count = Physics.OverlapCapsuleNonAlloc(a, b, 0.95f, _nearBuffer, GameLayers.ObstacleMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                var col = _nearBuffer[i];
                if (col == null) continue;
                var obs = col.GetComponent<ObstacleCollider>();
                if (obs == null || (obs.kind != ObstacleKind.TrainFrontFatal &&
                    obs.kind != ObstacleKind.BarrierLowJump && obs.kind != ObstacleKind.BarrierHighRoll)) continue;
                bool found = false;
                for (int j = 0; j < _nearMisses.Count; j++)
                    if (_nearMisses[j].collider == col) { found = true; break; }
                if (found) continue;
                var train = col.GetComponentInParent<TrainMover>();
                float passZ = train != null ? train.transform.position.z + 6.2f : col.bounds.max.z;
                _nearMisses.Add(new NearMissCandidate { collider = col, train = train, passZ = passZ });
            }
        }

        private void GetWorldCapsule(Vector3 basePos, float radiusOverride, out Vector3 p1, out Vector3 p2)
        {
            float h = _hitCollider != null ? _hitCollider.height : 1.54f;
            float r = Mathf.Min(radiusOverride, h * 0.45f);
            float centerY = _hitCollider != null ? _hitCollider.center.y : 0.77f;
            float halfSpan = Mathf.Max(0.05f, h * 0.5f - r);
            p1 = new Vector3(basePos.x, basePos.y + centerY - halfSpan, basePos.z);
            p2 = new Vector3(basePos.x, basePos.y + centerY + halfSpan, basePos.z);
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

            Vector3 pos = _rb != null ? _rb.position : transform.position;
            EvaluateObstacleCollider(other, ref pos, false);
            if (!IsDead && _rb != null && pos != _rb.position)
            {
                _rb.position = pos;
                transform.position = pos;
                Physics.SyncTransforms();
            }
        }

        private bool EvaluateObstacleCollider(Collider other, ref Vector3 currentPos, bool alreadyOverlapping)
        {
            if (other == null || IsDead || IsJetpackActive || _invulnerableTimer > 0f) return false;
            if (_ignoredObstacles.Contains(other)) return false;

            var obs = other.GetComponent<ObstacleCollider>();
            if (obs == null) return false;

            if (obs.kind == ObstacleKind.TrainRoofWalkable || obs.kind == ObstacleKind.RampSlope)
                return false;

            if (obs.kind == ObstacleKind.BarrierLowJump)
            {
                if (currentPos.y >= other.bounds.max.y - 0.22f) return false;
                HandleImpact(obs, other, isFatalDirect: true, ref currentPos);
                return true;
            }

            if (obs.kind == ObstacleKind.BarrierHighRoll)
            {
                if ((IsRolling && currentPos.y < 0.35f) || currentPos.y >= other.bounds.max.y - 0.25f) return false;
                HandleImpact(obs, other, isFatalDirect: true, ref currentPos);
                return true;
            }

            if (obs.kind == ObstacleKind.TrainFrontFatal)
            {
                // Keep roof runners safe cleanly above front hurtbox top
                if (currentPos.y >= other.bounds.max.y - 0.28f) return false;
                HandleImpact(obs, other, isFatalDirect: true, ref currentPos);
                return true;
            }

            if (obs.kind == ObstacleKind.TrainSideStumble)
            {
                if (currentPos.y >= other.bounds.max.y - 0.28f) return false;
                HandleImpact(obs, other, isFatalDirect: false, ref currentPos);
                return true;
            }

            return false;
        }

        private void HandleImpact(ObstacleCollider obs, Collider col, bool isFatalDirect, ref Vector3 currentPos)
        {
            if (IsAutoShieldActive)
            {
                IsAutoShieldActive = false;
                _invulnerableTimer = 1.2f;
                IgnoreParentObstacleGroup(col);
                ClearObstacleGroup(col);
                SyncPowerUpVisuals();
                IsGrounded = false;
                VerticalVelocity = 9f;
                _shieldExitTimer = 0.55f;
                _animator?.SetPoseState(RunnerAnimPose.ShieldExit);
                GameManager.ReportWebEvent(8, (int)RunnerAnimPose.ShieldExit);
                _animator?.TriggerJumpStretch();
                ShieldBroken?.Invoke();
                GameManager.Instance?.NotifyAutoShieldBroken(currentPos);
                return;
            }

            if (!isFatalDirect && !IsStumbled)
            {
                // Side train scrape -> Stumble, bounce back to previous lane cleanly outside coach flank
                int bounceLane = PreviousLane != CurrentLane
                    ? PreviousLane
                    : (currentPos.x >= col.bounds.center.x ? Mathf.Min(1, CurrentLane + 1) : Mathf.Max(-1, CurrentLane - 1));
                CurrentLane = bounceLane;
                float safeSideX = bounceLane * laneWidth;
                if (Mathf.Abs(safeSideX - col.bounds.center.x) > 0.2f)
                {
                    currentPos.x = Mathf.MoveTowards(currentPos.x, safeSideX, 0.9f);
                }

                _invulnerableTimer = 0.85f;
                _stumbleVisualTimer = 0.55f;
                IgnoreParentObstacleGroup(col);
                CurrentSpeed = Mathf.Max(baseSpeed * 0.82f, CurrentSpeed * 0.78f);
                _paceSpeed = Mathf.Min(_paceSpeed, CurrentSpeed);
                if (_animator != null) _animator.TriggerJumpStretch();
                Stumbled?.Invoke();
                GameManager.Instance?.NotifyStumble();
                return;
            }

            // Fatal collision OR second stumble while guard is right behind
            IsDead = true;
            _deathCause = !isFatalDirect ? DeathCause.GuardCatch :
                obs.kind == ObstacleKind.BarrierLowJump ? DeathCause.LowBarrier :
                obs.kind == ObstacleKind.BarrierHighRoll ? DeathCause.OverheadGantry : DeathCause.FrontTrain;
            if (_animator != null) _animator.SetPoseState(DeathPose(_deathCause));
            GameManager.ReportWebEvent(8, (int)DeathPose(_deathCause));
            Crashed?.Invoke(obs.headlineCause);
            GameManager.Instance?.NotifyCrash(obs.headlineCause, _deathCause);
        }

        private static RunnerAnimPose DeathPose(DeathCause cause)
        {
            switch (cause)
            {
                case DeathCause.LowBarrier: return RunnerAnimPose.Trip;
                case DeathCause.OverheadGantry: return RunnerAnimPose.HeadBonk;
                case DeathCause.GuardCatch: return RunnerAnimPose.Surrender;
                default: return RunnerAnimPose.TrainRecoil;
            }
        }

        private void IgnoreParentObstacleGroup(Collider col)
        {
            if (col == null) return;
            _ignoredObstacles.Add(col);
            var parent = col.transform.parent;
            if (parent != null)
            {
                var allCols = parent.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < allCols.Length; i++)
                {
                    if (allCols[i] != null) _ignoredObstacles.Add(allCols[i]);
                }
            }
        }

        private static void ClearObstacleGroup(Collider col)
        {
            Transform parent = col.transform.parent;
            if (parent == null)
            {
                col.enabled = false;
                return;
            }
            var obstacles = parent.GetComponentsInChildren<ObstacleCollider>(true);
            for (int i = 0; i < obstacles.Length; i++)
            {
                var hitbox = obstacles[i].GetComponent<Collider>();
                if (hitbox != null) hitbox.enabled = false;
            }
        }

        private void SetStandingCollider()
        {
            if (_hitCollider == null) return;
            _hitCollider.radius = 0.34f;
            _hitCollider.height = 1.54f;
            _hitCollider.center = new Vector3(0f, 0.77f, 0f);
        }

        private void SetRollingCollider()
        {
            if (_hitCollider == null) return;
            _hitCollider.radius = 0.32f;
            _hitCollider.height = 0.68f;
            _hitCollider.center = new Vector3(0f, 0.34f, 0f);
        }
    }
}
