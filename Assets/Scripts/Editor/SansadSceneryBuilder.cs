using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using SansadSurfers.World;

namespace SansadSurfers.EditorTools
{
    public static class SansadSceneryBuilder
    {
        private const string Folder = "Assets/Generated/Scenery";
        private const string ChunkPath = "Assets/Prefabs/Environment/TrackChunk.prefab";
        private static Mesh _cube, _round, _ball, _dome, _leafCard, _shopQuad;
        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

        private sealed class Batch
        {
            private readonly Dictionary<string, List<CombineInstance>> _parts = new Dictionary<string, List<CombineInstance>>();

            public void Add(Mesh mesh, string material, Vector3 position, Vector3 scale, Quaternion? rotation = null)
            {
                Quaternion q = rotation ?? Quaternion.identity;
                if (q.x == 0f && q.y == 0f && q.z == 0f && q.w == 0f) q = Quaternion.identity;
                if (!_parts.TryGetValue(material, out var list))
                    _parts[material] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(position, q, scale) });
            }

            public void Box(string material, float x, float y, float z, float sx, float sy, float sz)
            {
                Add(_cube, material, new Vector3(x, y, z), new Vector3(sx, sy, sz));
            }

            public void Beam(string material, Vector3 a, Vector3 b, float width)
            {
                Vector3 delta = b - a;
                Add(_cube, material, (a + b) * 0.5f, new Vector3(width, delta.magnitude, width),
                    Quaternion.FromToRotation(Vector3.up, delta));
            }

            public void Attach(GameObject root, string assetName)
            {
                if (_parts.Count == 0) return;
                var temporary = new List<Mesh>();
                var submeshes = new List<CombineInstance>();
                var materials = new List<Material>();
                foreach (var pair in _parts)
                {
                    var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
                    mesh.CombineMeshes(pair.Value.ToArray(), true, true);
                    temporary.Add(mesh);
                    submeshes.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.identity });
                    materials.Add(Materials[pair.Key]);
                }
                var combined = new Mesh { name = assetName, indexFormat = IndexFormat.UInt32 };
                combined.CombineMeshes(submeshes.ToArray(), false, false);
                for (int i = 0; i < temporary.Count; i++) Object.DestroyImmediate(temporary[i]);
                string path = Folder + "/" + assetName + ".asset";
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing != null)
                {
                    EditorUtility.CopySerialized(combined, existing);
                    Object.DestroyImmediate(combined);
                    combined = existing;
                    EditorUtility.SetDirty(existing);
                }
                else AssetDatabase.CreateAsset(combined, path);
                root.AddComponent<MeshFilter>().sharedMesh = combined;
                var renderer = root.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = materials.ToArray();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        [MenuItem("Tools/Sansad Surfers/Build Roadside Scenery")]
        public static void Build()
        {
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            LoadMaterials();
            var cubeObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _cube = Object.Instantiate(cubeObject.GetComponent<MeshFilter>().sharedMesh);
            Object.DestroyImmediate(cubeObject);
            _round = Lathe("Cylinder", false);
            _dome = Lathe("Dome", true);
            _ball = MakeBall();
            _leafCard = MakeLeafClusterMesh();
            _shopQuad = MakeSignQuadMesh();

            var root = PrefabUtility.LoadPrefabContents(ChunkPath);
            try
            {
                for (int i = root.transform.childCount - 1; i >= 0; i--)
                {
                    var child = root.transform.GetChild(i);
                    string n = child.name;
                    if (n.StartsWith("TreeTrunk_") || n.StartsWith("TreeCrown_") ||
                        n.StartsWith("HeritageBlock_") || n.StartsWith("Roadside_") || n.StartsWith("Details_"))
                        Object.DestroyImmediate(child.gameObject);
                }
                var chunk = root.GetComponent<TrackChunk>();
                chunk.sceneryVariants = new GameObject[3];
                chunk.sceneryDetails = new GameObject[3];
                for (int v = 0; v < 3; v++)
                {
                    var scenery = Child(root.transform, "Roadside_" + v);
                    var detail = Child(root.transform, "Details_" + v);
                    chunk.sceneryVariants[v] = scenery;
                    chunk.sceneryDetails[v] = detail;
                    var world = new Batch();
                    var extras = new Batch();
                    for (int side = -1; side <= 1; side += 2)
                        BuildSide(world, extras, side, v);
                    world.Attach(scenery, "Street_" + v);
                    extras.Attach(detail, "StreetDetails_" + v);

                    AddShopSignPanel(scenery.transform, 1, 13.28f, 2.75f, 4.5f, v % 4);
                    AddShopSignPanel(scenery.transform, 1, 13.28f, 2.75f, 28.5f, (v + 2) % 4);
                    AddShopSignPanel(scenery.transform, -1, -13.28f, 2.75f, 16.5f, (v + 1) % 4);
                    AddVehicle(scenery.transform, v % 4, 10.6f, 5f, 4f);
                    AddVehicle(scenery.transform, (v + 2) % 4, -10.6f, 23f, -3.5f);
                    AddVehicle(detail.transform, (v + 1) % 4, 10.6f, 24f, 3f);
                    scenery.SetActive(v == 0);
                    detail.SetActive(false);
                }
                PrefabUtility.SaveAsPrefabAsset(root, ChunkPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
                Object.DestroyImmediate(_cube);
                Object.DestroyImmediate(_round);
                Object.DestroyImmediate(_ball);
                Object.DestroyImmediate(_dome);
                Object.DestroyImmediate(_leafCard);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SansadScenery] Upgraded PBR street variants, foliage clusters, and pooled traffic saved.");
        }

        private static GameObject Child(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void LoadMaterials()
        {
            Materials.Clear();
            foreach (string n in new[] { "Sandstone", "SandstoneDark", "Terracotta", "RoofGrey", "WindowDark",
                "CreamBand", "Wood", "BogieDark", "AutoGreen", "HazardYellow", "CanopyBlue",
                "Marigold", "Saffron", "SteelGrey", "White", "CoralAccent", "TealSweater", "GoldTrim",
                "Platform", "HeadlightGlow", "AsphaltRoad", "Bark", "TireRubber", "TreeFoliage",
                "ShopSign", "ShopSign_0", "ShopSign_1", "ShopSign_2", "ShopSign_3" })
                Materials[n] = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_" + n + ".mat");
            foreach (string n in new[] { "Mint", "Blue", "Mustard", "Rose" })
                Materials[n] = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/" + n + ".mat");
        }

        private static void BuildSide(Batch b, Batch detail, int side, int variant)
        {
            float s = side;
            // Realistic cracked asphalt street + sandstone curbs + proud painted lane dashes
            b.Box("AsphaltRoad", s * 10.6f, -0.14f, 18f, 3.2f, 0.12f, 36f);
            b.Box("SandstoneDark", s * 8.8f, 0.23f, 18f, 0.28f, 0.65f, 36f);
            b.Box("Sandstone", s * 12.35f, 0.05f, 18f, 0.35f, 0.25f, 36f);
            for (int z = 1; z < 36; z += 4)
                b.Box("CreamBand", s * 10.6f, -0.055f, z, 0.08f, 0.025f, 1.6f);

            string[] colors = { "Terracotta", "Mustard", "Blue", "Mint", "Rose" };
            for (int i = 0; i < 3; i++)
            {
                float z = 4.5f + 12f * i;
                float h = 4.6f + ((variant + i + (side > 0 ? 1 : 0)) % 3) * 0.8f;
                string color = colors[(variant * 2 + i + (side > 0 ? 1 : 0)) % colors.Length];
                b.Box(color, s * 17f, h * 0.5f, z, 5.2f, h, 9f);
                b.Box("CreamBand", s * 17f, h + 0.06f, z, 5.6f, 0.22f, 9.4f);
                b.Box(color, s * 14.4f, h + 0.39f, z, 0.22f, 0.6f, 9.2f);
                b.Box(color, s * 19.6f, h + 0.39f, z, 0.22f, 0.6f, 9.2f);
                b.Box(color, s * 17f, h + 0.39f, z - 4.5f, 5.2f, 0.6f, 0.22f);
                b.Box(color, s * 17f, h + 0.39f, z + 4.5f, 5.2f, 0.6f, 0.22f);

                // Rooftop water tank
                b.Add(_round, "BogieDark", new Vector3(s * 18f, h + 0.8f, z + 2f), new Vector3(1.4f, 1.4f, 1.4f));
                b.Add(_round, "CanopyBlue", new Vector3(s * 18f, h + 1.54f, z + 2f), new Vector3(1.5f, 0.12f, 1.5f));

                float front = s * 14.34f;
                for (int w = -1; w <= 1; w++)
                {
                    float wz = z + w * 2.7f;
                    b.Box("CreamBand", front, h * 0.72f, wz, 0.16f, 1.48f, 1.5f);
                    b.Box("WindowDark", front - s * 0.12f, h * 0.72f, wz, 0.12f, 1.2f, 1.23f);
                    b.Box("Wood", front - s * 0.20f, h * 0.72f, wz, 0.09f, 1.2f, 0.08f);
                }
                b.Box("Platform", front - s * 0.43f, h * 0.53f, z, 1.1f, 0.18f, 7.6f);
                b.Box("Wood", front - s * 0.95f, h * 0.53f + 0.65f, z, 0.12f, 0.12f, 7.4f);
                for (int w = -3; w <= 3; w++)
                    b.Box("Wood", front - s * 0.95f, h * 0.53f + 0.33f, z + w * 1.1f, 0.08f, 0.65f, 0.08f);
                b.Box("Wood", front - s * 0.05f, 1.05f, z, 0.18f, 2.1f, 1.7f);
                for (int stripe = -3; stripe <= 3; stripe++)
                    b.Box(stripe % 2 == 0 ? "Saffron" : "CreamBand", front - s * 0.55f, 2.38f,
                        z + stripe * 0.75f, 1.3f, 0.13f, 0.74f);
                b.Box("HazardYellow", front - s * 0.16f, 3.05f, z, 0.18f, 0.52f, 3.7f);

                detail.Beam("BogieDark", new Vector3(s * 15f, h + 1.3f, z - 3.5f),
                    new Vector3(s * 15f, h + 1.3f, z + 3.5f), 0.04f);
                for (int cloth = -1; cloth <= 1; cloth++)
                    detail.Box(cloth == 0 ? "Blue" : "Rose", s * 15f, h + 1f, z + cloth * 1.4f, 0.06f, 0.55f, 0.8f);
            }

            // Sandstone fort rampart & domed chhatri
            b.Box("SandstoneDark", s * 32f, 2.2f, 18f, 2f, 4.4f, 36f);
            for (int z = 1; z < 36; z += 3)
                b.Box("Sandstone", s * 32f, 4.75f, z, 2.1f, 0.8f, 1.5f);
            float hz = variant == 1 ? 10f : 24f;
            b.Box("Sandstone", s * 27f, 0.4f, hz, 6f, 0.8f, 7f);
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    b.Add(_round, "Sandstone", new Vector3(s * 27f + x * 1.8f, 2.8f, hz + z * 2.2f),
                        new Vector3(0.55f, 4.2f, 0.55f));
            b.Box("Sandstone", s * 27f, 4.9f, hz, 5.4f, 0.4f, 6.3f);
            b.Add(_dome, "Sandstone", new Vector3(s * 27f, 5.1f, hz), new Vector3(4.8f, 2.8f, 5.4f));
            b.Add(_ball, "GoldTrim", new Vector3(s * 27f, 8.0f, hz), new Vector3(0.55f, 0.8f, 0.55f));

            // Carved Torana archway with marigold garlands
            float az = variant == 0 ? 8f : 29f;
            for (int end = -1; end <= 1; end += 2)
            {
                b.Add(_round, "Sandstone", new Vector3(s * 13.1f, 1.65f, az + end * 2.6f), new Vector3(0.65f, 3.3f, 0.65f));
                b.Box("SandstoneDark", s * 13.1f, 0.22f, az + end * 2.6f, 0.95f, 0.44f, 0.95f);
            }
            for (int segment = 0; segment < 8; segment++)
            {
                float a = segment * Mathf.PI / 8f;
                float c = (segment + 1) * Mathf.PI / 8f;
                var from = new Vector3(s * 13.1f, 3.25f + Mathf.Sin(a) * 1.8f, az + Mathf.Cos(a) * 2.6f);
                var to = new Vector3(s * 13.1f, 3.25f + Mathf.Sin(c) * 1.8f, az + Mathf.Cos(c) * 2.6f);
                b.Beam("Sandstone", from, to, 0.58f);
                var flower = (from + to) * 0.5f;
                flower.x -= s * 0.35f;
                b.Add(_ball, "Marigold", flower, new Vector3(0.28f, 0.28f, 0.28f));
            }

            // Distant shikhara temple silhouette
            float tz = variant == 2 ? 6f : 32f;
            for (int tier = 0; tier < 5; tier++)
                b.Box("SandstoneDark", s * 39f, 1.1f + tier * 1.8f, tz,
                    7f - tier * 1.1f, 2f, 7f - tier * 1.1f);
            b.Add(_ball, "GoldTrim", new Vector3(s * 39f, 10f, tz), new Vector3(0.7f, 1f, 0.7f));

            // Realistic bark trunks + alpha-cutout crossed leaf clusters
            for (int z = 2; z < 36; z += 12)
            {
                b.Add(_round, "Bark", new Vector3(s * 13.2f, 1.45f, z), new Vector3(0.42f, 2.9f, 0.42f));
                b.Add(_leafCard, "TreeFoliage", new Vector3(s * 13.2f, 3.35f, z), new Vector3(2.8f, 2.5f, 2.8f));
                b.Add(_leafCard, "TreeFoliage", new Vector3(s * 13.2f, 4.15f, z), new Vector3(2.1f, 1.9f, 2.1f), Quaternion.Euler(0f, 30f, 0f));
            }

            // Warm glowing streetlamps (High detail tier)
            for (int lz = 10; lz < 34; lz += 16)
            {
                detail.Add(_round, "BogieDark", new Vector3(s * 8.95f, 2.3f, lz), new Vector3(0.14f, 4.6f, 0.14f));
                detail.Box("BogieDark", s * 9.35f, 4.55f, lz, 0.9f, 0.12f, 0.12f);
                detail.Box("HeadlightGlow", s * 9.75f, 4.44f, lz, 0.34f, 0.14f, 0.24f);
            }
        }

        private static void AddShopSignPanel(Transform parent, int side, float x, float y, float z, int shopIdx)
        {
            var go = Child(parent, "ShopSignPanel");
            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localRotation = Quaternion.Euler(0f, side > 0 ? 90f : -90f, 0f);
            go.transform.localScale = new Vector3(3.45f, 0.48f, 1f);
            go.AddComponent<MeshFilter>().sharedMesh = _shopQuad;
            var r = go.AddComponent<MeshRenderer>();
            string key = "ShopSign_" + (shopIdx % 4);
            r.sharedMaterial = Materials.TryGetValue(key, out var signMat) && signMat != null ? signMat : Materials["ShopSign"];
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void AddVehicle(Transform parent, int type, float x, float z, float speed)
        {
            var go = Child(parent, "Traffic_" + type);
            go.transform.localPosition = new Vector3(x, 0f, z);
            var body = new Batch();
            if (type == 0)
            {
                body.Box("AutoGreen", 0, 0.56f, 0.08f, 0.96f, 0.52f, 1.85f);
                body.Box("HazardYellow", 0, 0.60f, -0.82f, 0.84f, 0.44f, 0.36f);
                body.Box("HazardYellow", 0, 1.44f, 0.05f, 1.02f, 0.16f, 1.65f);
                body.Box("WindowDark", 0, 1.06f, -0.78f, 0.82f, 0.48f, 0.09f);
                body.Box("BogieDark", -0.43f, 1.08f, -0.76f, 0.06f, 0.62f, 0.08f);
                body.Box("BogieDark", 0.43f, 1.08f, -0.76f, 0.06f, 0.62f, 0.08f);
                body.Box("BogieDark", -0.44f, 1.08f, 0.72f, 0.06f, 0.62f, 0.08f);
                body.Box("BogieDark", 0.44f, 1.08f, 0.72f, 0.06f, 0.62f, 0.08f);
            }
            else if (type == 2)
            {
                body.Box("Saffron", 0, 0.7f, 0.1f, 1.15f, 0.7f, 2.5f);
                body.Box("CanopyBlue", 0, 1.2f, 0.55f, 1.1f, 0.75f, 1.4f);
                body.Box("WindowDark", 0, 1.25f, -0.85f, 0.95f, 0.55f, 0.55f);
                body.Box("HazardYellow", 0, 1.62f, -0.85f, 1.15f, 0.15f, 0.7f);
            }
            else
            {
                body.Box(type == 1 ? "CanopyBlue" : "Terracotta", 0, 0.5f, 0, 0.35f, 0.32f, 1.35f);
                body.Box("BogieDark", 0, 0.72f, 0.23f, 0.38f, 0.13f, 0.55f);
                body.Box("SteelGrey", 0, 0.86f, -0.54f, 0.72f, 0.09f, 0.1f);
            }
            body.Box("HeadlightGlow", 0, 0.72f, -0.96f, 0.32f, 0.18f, 0.1f);
            body.Attach(go, "Vehicle_" + type);
            var vehicle = go.AddComponent<RoadsideVehicle>();
            vehicle.speed = speed;
            vehicle.wheelRadius = 0.25f;
            int count = type == 0 || type == 2 ? 4 : 2;
            vehicle.wheels = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                var wheel = Child(go.transform, "Wheel");
                float wx = count == 4 ? (i % 2 == 0 ? -0.49f : 0.49f) : 0f;
                float wz = (i < count / 2 ? -0.64f : 0.64f);
                wheel.transform.localPosition = new Vector3(wx, 0.19f, wz);
                var filter = wheel.AddComponent<MeshFilter>();
                filter.sharedMesh = WheelMesh();
                var renderer = wheel.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = Materials["TireRubber"] != null ? Materials["TireRubber"] : Materials["BogieDark"];
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                vehicle.wheels[i] = wheel.transform;
            }
        }

        private static Mesh WheelMesh()
        {
            string path = Folder + "/Wheel.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) AssetDatabase.DeleteAsset(path);
            var mesh = new Mesh { name = "Wheel" };
            mesh.CombineMeshes(new[] { new CombineInstance { mesh = _round,
                transform = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0, 0, 90), new Vector3(0.50f, 0.15f, 0.50f)) } });
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static Mesh MakeLeafClusterMesh()
        {
            var mesh = new Mesh { name = "LeafCluster" };
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float[] angles = { 0f, 60f, 120f };
            for (int i = 0; i < angles.Length; i++)
            {
                Quaternion rot = Quaternion.Euler(0f, angles[i], (i - 1) * 14f);
                int baseIdx = verts.Count;
                verts.Add(rot * new Vector3(-0.5f, -0.5f, 0f));
                verts.Add(rot * new Vector3(0.5f, -0.5f, 0f));
                verts.Add(rot * new Vector3(0.5f, 0.5f, 0f));
                verts.Add(rot * new Vector3(-0.5f, 0.5f, 0f));
                uvs.Add(new Vector2(0f, 0f));
                uvs.Add(new Vector2(1f, 0f));
                uvs.Add(new Vector2(1f, 1f));
                uvs.Add(new Vector2(0f, 1f));
                tris.AddRange(new[] { baseIdx, baseIdx + 2, baseIdx + 1, baseIdx, baseIdx + 3, baseIdx + 2 });
            }
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh MakeSignQuadMesh()
        {
            string path = Folder + "/ShopSignQuad.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) AssetDatabase.DeleteAsset(path);
            var mesh = new Mesh { name = "ShopSignQuad" };
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3(0.5f, -0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f),
                new Vector3(-0.5f, 0.5f, 0f)
            };
            mesh.uv = new[]
            {
                new Vector2(0.008f, 0.01f),
                new Vector2(0.992f, 0.01f),
                new Vector2(0.992f, 0.99f),
                new Vector2(0.008f, 0.99f)
            };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static Mesh Lathe(string name, bool dome)
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            int rings = dome ? 4 : 1;
            int segs = 14;
            for (int y = 0; y <= rings; y++)
            {
                float t = (float)y / rings;
                float radius = dome ? Mathf.Cos(t * Mathf.PI * 0.5f) * 0.5f : 0.5f;
                float height = dome ? Mathf.Sin(t * Mathf.PI * 0.5f) : t - 0.5f;
                for (int i = 0; i <= segs; i++)
                {
                    float a = (float)i / segs * Mathf.PI * 2f;
                    vertices.Add(new Vector3(Mathf.Cos(a) * radius, height, Mathf.Sin(a) * radius));
                    uvs.Add(new Vector2((float)i / segs * 2f, t));
                }
            }
            int stride = segs + 1;
            for (int y = 0; y < rings; y++)
            {
                for (int i = 0; i < segs; i++)
                {
                    int a = y * stride + i;
                    int c = a + 1;
                    triangles.AddRange(new[] { a, a + stride, c, c, a + stride, c + stride });
                }
            }
            if (!dome)
            {
                for (int i = 1; i < segs - 1; i++)
                    triangles.AddRange(new[] { 0, i + 1, i, stride, stride + i, stride + i + 1 });
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh MakeBall()
        {
            var mesh = new Mesh { name = "LowPolyBall" };
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var v = new[] { new Vector3(-1,t,0), new Vector3(1,t,0), new Vector3(-1,-t,0), new Vector3(1,-t,0),
                new Vector3(0,-1,t), new Vector3(0,1,t), new Vector3(0,-1,-t), new Vector3(0,1,-t),
                new Vector3(t,0,-1), new Vector3(t,0,1), new Vector3(-t,0,-1), new Vector3(-t,0,1) };
            var uv = new Vector2[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                Vector3 n = v[i].normalized;
                v[i] = n * 0.5f;
                uv[i] = new Vector2(Mathf.Atan2(n.z, n.x) / (Mathf.PI * 2f) + 0.5f, n.y * 0.5f + 0.5f);
            }
            mesh.vertices = v;
            mesh.uv = uv;
            mesh.triangles = new[] { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4,
                11,10,2, 10,7,6, 7,1,8, 3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
                4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
