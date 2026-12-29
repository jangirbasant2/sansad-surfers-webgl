using UnityEngine;
using SansadSurfers.Core;

namespace SansadSurfers.World
{
    public class RoadsideVehicle : MonoBehaviour
    {
        public float speed = 4f;
        public float wheelRadius = 0.28f;
        public Transform[] wheels;
        private Vector3 _start;
        private float _distance;
        private bool _passed;

        private void Awake()
        {
            _start = transform.localPosition;
        }

        private void Update()
        {
            float step = speed * Time.deltaTime;
            _distance = Mathf.Repeat(_distance + step, 42f);
            Vector3 p = _start;
            p.z = Mathf.Repeat(_start.z + _distance + 3f, 42f) - 3f;
            p.y += Mathf.Sin(_distance * 4f) * 0.018f;
            transform.localPosition = p;
            var game = GameManager.Instance;
            if (game != null && game.State == GameState.Playing && game.runner != null)
            {
                float dz = transform.position.z - game.runner.transform.position.z;
                if (!_passed && Mathf.Abs(dz) < 4f)
                {
                    _passed = true;
                    game.audioManager?.PlayTrafficPass(transform.position);
                }
                else if (Mathf.Abs(dz) > 12f) _passed = false;
            }
            float angle = step / Mathf.Max(0.1f, wheelRadius) * Mathf.Rad2Deg;
            if (wheels == null) return;
            for (int i = 0; i < wheels.Length; i++)
                if (wheels[i] != null) wheels[i].Rotate(angle, 0f, 0f, Space.Self);
        }
    }
}
