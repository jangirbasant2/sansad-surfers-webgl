using System;
using UnityEngine;
using SansadSurfers.Player;

namespace SansadSurfers.World
{
    public class VehicleVisualMotion : MonoBehaviour
    {
        private Transform[] _wheels;
        private RunnerController _runner;
        private Quaternion _restRotation;

        private void Awake()
        {
            _restRotation = transform.localRotation;
            _runner = GetComponentInParent<RunnerController>();
            var nodes = GetComponentsInChildren<Transform>(true);
            int count = 0;
            for (int i = 1; i < nodes.Length; i++)
                if (IsWheel(nodes[i].name)) count++;
            _wheels = new Transform[count];
            int index = 0;
            for (int i = 1; i < nodes.Length; i++)
                if (IsWheel(nodes[i].name)) _wheels[index++] = nodes[i];
        }

        private static bool IsWheel(string name)
        {
            return name.IndexOf("wheel", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("axle", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void Update()
        {
            float speed = _runner != null ? _runner.CurrentSpeed : 14f;
            float angle = speed * Time.deltaTime / 0.28f * Mathf.Rad2Deg;
            for (int i = 0; i < _wheels.Length; i++)
                if (_wheels[i] != null) _wheels[i].Rotate(angle, 0f, 0f, Space.Self);
            float tilt = _runner != null && _runner.IsJetpackActive ? -12f : -3f;
            transform.localRotation = Quaternion.Slerp(transform.localRotation,
                _restRotation * Quaternion.Euler(tilt, 0f, Mathf.Sin(Time.time * 8f) * 1.5f), Time.deltaTime * 8f);
        }
    }
}
