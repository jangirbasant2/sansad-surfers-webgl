using System.Collections.Generic;
using UnityEngine;
using SansadSurfers.Core;

namespace SansadSurfers.World
{
    [RequireComponent(typeof(Rigidbody))]
    public class TrainMover : MonoBehaviour
    {
        public bool isMoving;
        public float moveSpeed = 12f;
        public float activationDistance = 120f;
        public float hornDistance = 68f;
        public TrainVariant variant = TrainVariant.VandeBharatBlue;

        private readonly List<Transform> _axles = new List<Transform>();
        private Rigidbody _rb;
        private Transform _player;
        private bool _hornPlayed;
        private Vector3 _startLocalPos;
        private GameObject _warning;
        private static Mesh _warningMesh;
        private static Material _warningMaterial;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            if (_rb == null) _rb = gameObject.AddComponent<Rigidbody>();
            _rb.isKinematic = true;
            _rb.useGravity = false;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.constraints = RigidbodyConstraints.FreezeRotation;
            CacheAxles(transform);
            CreateWarning();
        }

        private void CreateWarning()
        {
            if (_warningMesh == null)
            {
                var vertices = new List<Vector3>();
                var triangles = new List<int>();
                for (int i = 0; i < 3; i++)
                {
                    float z = -8.1f - i * 1.5f;
                    int n = vertices.Count;
                    vertices.AddRange(new[] { new Vector3(-0.8f, 0.08f, z + 0.5f), new Vector3(0, 0.08f, z - 0.3f),
                        new Vector3(0, 0.08f, z + 0.08f), new Vector3(-0.8f, 0.08f, z + 0.88f),
                        new Vector3(0.8f, 0.08f, z + 0.5f), new Vector3(0.8f, 0.08f, z + 0.88f) });
                    triangles.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3,
                        n + 1, n + 4, n + 5, n + 1, n + 5, n + 2 });
                }
                _warningMesh = new Mesh { name = "Train warning arrows" };
                _warningMesh.SetVertices(vertices);
                _warningMesh.SetTriangles(triangles, 0);
                _warningMesh.RecalculateNormals();
                Shader warnShader = Shader.Find("SansadSurfers/PBRCurved");
                if (warnShader == null) warnShader = Shader.Find("SansadSurfers/ToonCurved");
                if (warnShader == null) warnShader = Shader.Find("Universal Render Pipeline/Unlit");
                if (warnShader == null) warnShader = Shader.Find("Sprites/Default");
                _warningMaterial = new Material(warnShader);
                _warningMaterial.SetColor("_BaseColor", Palette.StationYellow);
                _warningMaterial.SetColor("_EmissionColor", Palette.MarigoldGold * 0.3f);
                _warningMaterial.SetFloat("_Smoothness", 0.25f);
                _warningMaterial.SetFloat("_RimStrength", 0f);
            }
            _warning = new GameObject("Oncoming train arrows");
            _warning.transform.SetParent(transform, false);
            _warning.AddComponent<MeshFilter>().sharedMesh = _warningMesh;
            var renderer = _warning.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _warningMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _warning.SetActive(false);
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
            if (_warning != null) _warning.SetActive(moving);
            _startLocalPos = localPos;
            transform.localPosition = localPos;
            if (_rb != null)
            {
                _rb.position = transform.position;
            }
        }

        private void FixedUpdate()
        {
            if (!isMoving || _player == null) return;
            if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing) return;

            float dz = transform.position.z - _player.position.z;
            if (dz < activationDistance && dz > -22f)
            {
                float step = moveSpeed * Time.fixedDeltaTime;
                Vector3 nextWorld = (_rb != null ? _rb.position : transform.position) + Vector3.back * step;
                if (_rb != null)
                    _rb.MovePosition(nextWorld);
                else
                    transform.position = nextWorld;

                if (!_hornPlayed && dz <= hornDistance && dz > 0f)
                {
                    _hornPlayed = true;
                    GameManager.Instance?.NotifyTrainHorn(transform.position);
                }
            }
        }

        private void Update()
        {
            if (!isMoving || _player == null) return;
            if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing) return;

            float dz = transform.position.z - _player.position.z;
            if (dz < activationDistance && dz > -22f)
            {
                float wheelSpin = (moveSpeed / 0.30f) * Mathf.Rad2Deg * Time.deltaTime;
                for (int i = 0; i < _axles.Count; i++)
                {
                    if (_axles[i] != null) _axles[i].Rotate(-wheelSpin, 0f, 0f, Space.Self);
                }
            }
        }
    }
}
