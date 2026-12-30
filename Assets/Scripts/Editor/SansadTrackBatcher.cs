using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SansadSurfers.EditorTools
{
    public static class SansadTrackBatcher
    {
        private static readonly string[] Models =
        {
            "Assets/Models/Environment/Env_TrackSegment.fbx",
            "Assets/Models/Environment/Env_OHE_Gantry.fbx",
            "Assets/Models/Environment/Env_StationPlatform.fbx",
            "Assets/Models/Environment/Env_ChaiTapri.fbx",
            "Assets/Models/Environment/Env_KmPost.fbx"
        };

        [MenuItem("Tools/Sansad Surfers/Batch Static Track Visuals")]
        public static void Build()
        {
            var restore = new List<string>();
            GameObject root = null;
            try
            {
                foreach (string path in Models)
                {
                    var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                    if (importer == null || importer.isReadable) continue;
                    restore.Add(path);
                    importer.isReadable = true;
                    importer.SaveAndReimport();
                }
                const string prefab = "Assets/Prefabs/Environment/TrackChunk.prefab";
                root = PrefabUtility.LoadPrefabContents(prefab);
                Batch(root.transform, root.transform, false, "StaticTrackVisuals");
                var station = root.transform.Find("StationGroup");
                if (station != null) Batch(station, station, true, "StaticStationVisuals");
                PrefabUtility.SaveAsPrefabAsset(root, prefab);
            }
            finally
            {
                if (root != null) PrefabUtility.UnloadPrefabContents(root);
                foreach (string path in restore)
                {
                    var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                    importer.isReadable = false;
                    importer.SaveAndReimport();
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[SansadTrackBatcher] Static track and station visuals combined.");
        }

        private static void Batch(Transform parent, Transform coordinateRoot, bool station, string name)
        {
            var previous = parent.Find(name);
            if (previous != null) Object.DestroyImmediate(previous.gameObject);
            var sources = new List<MeshRenderer>();
            for (int i = 0; i < parent.childCount; i++)
            {
                var child = parent.GetChild(i);
                string n = child.name;
                bool include = station
                    ? n.StartsWith("StationPlatform_") || n == "ChaiTapri"
                    : n.StartsWith("TrackSeg_") || n.StartsWith("OHE_Gantry_") || n == "EmbankmentPaving_R" || n.StartsWith("KmPost_");
                if (!include) continue;
                foreach (var r in child.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (station && r.name.StartsWith("StationBoardFace")) continue;
                    sources.Add(r);
                }
            }
            var parts = new Dictionary<Material, List<CombineInstance>>();
            foreach (var renderer in sources)
            {
                var filter = renderer.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null || !filter.sharedMesh.isReadable)
                    throw new System.InvalidOperationException("Track mesh is not readable: " + renderer.name);
                var mesh = filter.sharedMesh;
                var materials = renderer.sharedMaterials;
                if (materials.Length < mesh.subMeshCount)
                    throw new System.InvalidOperationException("Missing track material: " + renderer.name);
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    var material = materials[sub];
                    if (material == null) throw new System.InvalidOperationException("Null track material.");
                    if (!parts.TryGetValue(material, out var list)) parts[material] = list = new List<CombineInstance>();
                    list.Add(new CombineInstance
                    {
                        mesh = mesh,
                        subMeshIndex = sub,
                        transform = coordinateRoot.worldToLocalMatrix * filter.transform.localToWorldMatrix
                    });
                }
            }
            if (parts.Count == 0) return;
            var temporary = new List<Mesh>();
            var combinedParts = new List<CombineInstance>();
            var outputMaterials = new List<Material>();
            try
            {
                foreach (var pair in parts)
                {
                    var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
                    mesh.CombineMeshes(pair.Value.ToArray(), true, true);
                    temporary.Add(mesh);
                    combinedParts.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.identity });
                    outputMaterials.Add(pair.Key);
                }
                var combined = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
                combined.CombineMeshes(combinedParts.ToArray(), false, false);
                string path = "Assets/Generated/Scenery/" + name + ".asset";
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing == null) AssetDatabase.CreateAsset(combined, path);
                else
                {
                    EditorUtility.CopySerialized(combined, existing);
                    Object.DestroyImmediate(combined);
                    combined = existing;
                    EditorUtility.SetDirty(existing);
                }
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = combined;
                go.AddComponent<MeshRenderer>().sharedMaterials = outputMaterials.ToArray();
                foreach (var renderer in sources)
                {
                    renderer.enabled = false;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                }
            }
            finally
            {
                foreach (var mesh in temporary) Object.DestroyImmediate(mesh);
            }
        }
    }
}
