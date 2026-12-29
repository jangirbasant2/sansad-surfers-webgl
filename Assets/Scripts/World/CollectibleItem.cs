using UnityEngine;
using SansadSurfers.Core;
using SansadSurfers.Player;

namespace SansadSurfers.World
{
    public class CollectibleItem : MonoBehaviour
    {
        public bool isCoin = true;
        public PowerUpType powerUpType = PowerUpType.None;
        public float spinSpeed = 160f;
        public float bobAmplitude = 0.14f;
        public float magnetPullRadius = 18f;
        public float magnetPullSpeed = 34f;
        public float microMagnetRadius = 1.65f;

        private SphereCollider _collider;
        private Vector3 _baseLocalPos;
        private bool _collected;
        private float _phase;
        private Transform _magnetTarget;
        private float _activePullSpeed;

        private void Awake()
        {
            _collider = GetComponent<SphereCollider>();
            if (_collider == null) _collider = gameObject.AddComponent<SphereCollider>();
        }

        public void Initialize(Vector3 localPos, bool coin, PowerUpType pType = PowerUpType.None)
        {
            if (_collider == null) _collider = GetComponent<SphereCollider>();
            isCoin = coin;
            powerUpType = pType;
            gameObject.layer = coin ? GameLayers.Coin : GameLayers.Powerup;
            GameLayers.TrySetTag(gameObject, coin ? GameLayers.TagCoin : GameLayers.TagPowerup);
            _baseLocalPos = localPos;
            transform.localPosition = localPos;
            _collected = false;
            _magnetTarget = null;
            _activePullSpeed = magnetPullSpeed;
            _phase = (localPos.z + localPos.x) * 0.6f;

            if (_collider != null)
            {
                _collider.isTrigger = true;
                _collider.radius = Mathf.Max(_collider.radius, 1.0f);
                _collider.enabled = true;
            }
            gameObject.SetActive(true);
        }

        public void SetMagnetTarget(Transform target, float customSpeed = -1f)
        {
            if (!_collected && target != null)
            {
                _magnetTarget = target;
                _activePullSpeed = customSpeed > 0f ? customSpeed : magnetPullSpeed;
            }
        }

        private void Update()
        {
            if (_collected) return;

            transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);

            if (_magnetTarget != null)
            {
                Vector3 targetPos = _magnetTarget.position + Vector3.up * 0.85f;
                transform.position = Vector3.MoveTowards(transform.position, targetPos, _activePullSpeed * Time.deltaTime);
                if (Vector3.Distance(transform.position, targetPos) < 0.85f)
                {
                    var runner = _magnetTarget.GetComponent<RunnerController>();
                    if (runner != null) Collect(runner);
                }
                return;
            }

            Vector3 lp = _baseLocalPos;
            lp.y += Mathf.Sin(Time.time * 3.5f + _phase) * bobAmplitude;
            transform.localPosition = lp;
        }

        public void Collect(RunnerController runner)
        {
            if (_collected) return;
            _collected = true;
            if (_collider != null) _collider.enabled = false;
            gameObject.SetActive(false);

            if (GameManager.Instance != null)
            {
                if (isCoin)
                    GameManager.Instance.NotifyCoinCollected(transform.position);
                else
                    GameManager.Instance.NotifyPowerUpCollected(powerUpType, transform.position);
            }
        }
    }
}
