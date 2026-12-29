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
        public float magnetPullRadius = 15f;
        public float magnetPullSpeed = 32f;

        private Vector3 _baseLocalPos;
        private bool _collected;
        private float _phase;
        private Transform _magnetTarget;

        public void Initialize(Vector3 localPos, bool coin, PowerUpType pType = PowerUpType.None)
        {
            isCoin = coin;
            powerUpType = pType;
            _baseLocalPos = localPos;
            transform.localPosition = localPos;
            _collected = false;
            _magnetTarget = null;
            _phase = (localPos.z + localPos.x) * 0.6f;
            gameObject.SetActive(true);
        }

        public void SetMagnetTarget(Transform target)
        {
            if (isCoin && !_collected)
            {
                _magnetTarget = target;
            }
        }

        private void Update()
        {
            if (_collected) return;

            transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);

            if (_magnetTarget != null)
            {
                Vector3 targetPos = _magnetTarget.position + Vector3.up * 0.9f;
                transform.position = Vector3.MoveTowards(transform.position, targetPos, magnetPullSpeed * Time.deltaTime);
                if (Vector3.Distance(transform.position, targetPos) < 0.75f)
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
