using UnityEngine;
using SansadSurfers.Core;

namespace SansadSurfers.World
{
    public sealed class DeathEffects : MonoBehaviour
    {
        private readonly Transform[] _stars = new Transform[5];
        private readonly Transform[] _props = new Transform[2];
        private Transform _root;
        private Material _gold;
        private Material _dark;
        private float _elapsed = 2f;
        private DeathCause _cause;

        public void Initialize(Material template)
        {
            _gold = new Material(template) { color = Palette.MarigoldGold, mainTexture = Texture2D.whiteTexture };
            _dark = new Material(template) { color = new Color(0.18f, 0.10f, 0.08f), mainTexture = Texture2D.whiteTexture };
            _root = new GameObject("Comedy reaction effects").transform;
            Mesh starMesh = MakeStar();
            for (int i = 0; i < _stars.Length; i++)
            {
                var go = new GameObject("Dizzy star " + i, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(_root, false);
                go.GetComponent<MeshFilter>().sharedMesh = starMesh;
                go.GetComponent<MeshRenderer>().sharedMaterial = _gold;
                _stars[i] = go.transform;
            }
            _props[0] = MakeProp("Flying glasses", true);
            _props[1] = MakeProp("Flying chappal", false);
            _root.gameObject.SetActive(false);
        }

        private static Mesh MakeStar()
        {
            var vertices = new Vector3[11];
            var triangles = new int[30];
            for (int i = 0; i < 10; i++)
            {
                float angle = (90f + i * 36f) * Mathf.Deg2Rad;
                float radius = i % 2 == 0 ? 0.16f : 0.065f;
                vertices[i + 1] = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = (i + 1) % 10 + 1;
                triangles[i * 3 + 2] = i + 1;
            }
            var mesh = new Mesh { name = "Five point star", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            return mesh;
        }

        private Transform MakeProp(string name, bool glasses)
        {
            var prop = new GameObject(name).transform;
            prop.SetParent(_root, false);
            if (glasses)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var line = new GameObject("Frame", typeof(LineRenderer)).GetComponent<LineRenderer>();
                    line.transform.SetParent(prop, false);
                    line.sharedMaterial = _dark;
                    line.useWorldSpace = false;
                    line.loop = true;
                    line.startWidth = line.endWidth = 0.035f;
                    line.positionCount = 12;
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i * Mathf.PI / 6f;
                        line.SetPosition(i, new Vector3(side * 0.12f + Mathf.Cos(a) * 0.10f, Mathf.Sin(a) * 0.075f, 0f));
                    }
                }
            }
            else
            {
                var sole = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sole.transform.SetParent(prop, false);
                sole.transform.localScale = new Vector3(0.16f, 0.34f, 0.06f);
                sole.GetComponent<Renderer>().sharedMaterial = _gold;
                Destroy(sole.GetComponent<Collider>());
                var strap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                strap.transform.SetParent(prop, false);
                strap.transform.localPosition = new Vector3(0f, 0.035f, -0.04f);
                strap.transform.localScale = new Vector3(0.14f, 0.05f, 0.04f);
                strap.GetComponent<Renderer>().sharedMaterial = _dark;
                Destroy(strap.GetComponent<Collider>());
            }
            return prop;
        }

        public void Play(DeathCause cause, Vector3 pos)
        {
            if (_root == null) return;
            _cause = cause;
            _elapsed = 0f;
            _root.position = pos;
            _root.gameObject.SetActive(true);
            for (int i = 0; i < _stars.Length; i++)
            {
                _stars[i].localScale = Vector3.one;
                _stars[i].gameObject.SetActive(cause == DeathCause.OverheadGantry ||
                    (cause == DeathCause.FrontTrain && i == 0));
            }
            for (int i = 0; i < _props.Length; i++) _props[i].gameObject.SetActive(cause == DeathCause.FrontTrain);
        }

        private void Update()
        {
            if (_root == null || !_root.gameObject.activeSelf) return;
            _elapsed += Time.unscaledDeltaTime;
            if (_elapsed > 1.15f)
            {
                _root.gameObject.SetActive(false);
                return;
            }
            if (_cause == DeathCause.OverheadGantry)
            {
                for (int i = 0; i < _stars.Length; i++)
                {
                    float a = _elapsed * 7f + i * Mathf.PI * 2f / _stars.Length;
                    _stars[i].localPosition = new Vector3(Mathf.Cos(a) * 0.47f, 1.95f + Mathf.Sin(a) * 0.14f, Mathf.Sin(a) * 0.34f);
                    _stars[i].localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                }
            }
            if (_cause == DeathCause.FrontTrain)
            {
                float flash = Mathf.Clamp01(_elapsed / 0.22f);
                _stars[0].gameObject.SetActive(flash < 1f);
                _stars[0].localPosition = new Vector3(0f, 1.15f, 0.16f);
                _stars[0].localRotation = Quaternion.Euler(0f, 0f, 15f);
                _stars[0].localScale = Vector3.one * (1f + 5f * Mathf.Sin(flash * Mathf.PI));
                for (int i = 0; i < _props.Length; i++)
                {
                    float side = i == 0 ? -1f : 1f;
                    _props[i].localPosition = new Vector3(side * _elapsed * 1.9f, 1.4f + 3.2f * _elapsed - 4.8f * _elapsed * _elapsed, -_elapsed * 0.7f);
                    _props[i].localRotation = Quaternion.Euler(_elapsed * 260f, 0f, side * _elapsed * 350f);
                }
            }
        }
    }
}
