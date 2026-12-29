using System.Collections.Generic;
using UnityEngine;
using SansadSurfers.Core;

namespace SansadSurfers.World
{
    public class TrainMover : MonoBehaviour
    {
        public bool isMoving;
        public float moveSpeed = 12f;
        public float activationDistance = 120f;
        public float hornDistance = 68f;
        public TrainVariant variant = TrainVariant.VandeBharatBlue;

        private readonly List<Transform> _axles = new List<Transform>();
        private Transform _player;
        private bool _hornPlayed;
        private Vector3 _startLocalPos;

        private void Awake()
        {
            CacheAxles(transform);
        }

        private void CacheAxles(Transform parent)
        {
            if (parent.name.StartsWith("Axle_")) _axles.Add(parent);
            for (int i = 0; i < parent.childCount; i++)
            {
                CacheAxles(parent.GetChild(i));
            }
        }

        public void Configure(Transform player, bool moving, float speed, Vector3 localPos)
        {
            _player = player;
            isMoving = moving;
            moveSpeed = speed;
            _hornPlayed = false;
            _startLocalPos = localPos;
            transform.localPosition = localPos;
        }

        private void Update()
        {
            if (!isMoving || _player == null) return;
            if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing) return;

            float dz = transform.position.z - _player.position.z;
            if (dz < activationDistance && dz > -20f)
            {
                transform.localPosition += Vector3.back * (moveSpeed * Time.deltaTime);

                float wheelSpin = (moveSpeed / 0.30f) * Mathf.Rad2Deg * Time.deltaTime;
                for (int i = 0; i < _axles.Count; i++)
                {
                    if (_axles[i] != null) _axles[i].Rotate(-wheelSpin, 0f, 0f, Space.Self);
                }

                if (!_hornPlayed && dz <= hornDistance && dz > 0f)
                {
                    _hornPlayed = true;
                    GameManager.Instance?.NotifyTrainHorn();
                }
            }
        }
    }
}
