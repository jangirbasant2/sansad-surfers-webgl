using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SansadSurfers.EditorTools
{
    public static class SansadSceneMetrics
    {
        [Serializable]
        private class Metrics
        {
            public int enabledRenderers;
            public int materialSlots;
            public long triangles;
            public long vertices;
        }

        [Serializable]
        private class Comparison
        {
            public Metrics originalChunk;
            public Metrics currentChunk;
            public string scope = "Enabled renderers in one prefab before camera culling and batching. Material slots are an upper-bound draw estimate.";
        }

        [MenuItem("Tools/Sansad Surfers/Measure Track Geometry")]
        public static void Measure()
        {
            const string temporary = "Assets/SansadMetricsTemporary.prefab";
            if (File.Exists(temporary)) throw new IOException("Temporary metrics path already exists.");
            var start = new System.Diagnostics.ProcessStartInfo("git", "show a225169:Assets/Prefabs/Environment/TrackChunk.prefab")
            {
                UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true
            };
            string original;
            using (var process = System.Diagnostics.Process.Start(start))
            {
                original = process.StandardOutput.ReadToEnd();
                process.WaitForExit();
                if (process.ExitCode != 0 || !original.StartsWith("%YAML")) throw new IOException("Original prefab unavailable.");
            }
            try
            {
                File.WriteAllText(temporary, original);
                AssetDatabase.ImportAsset(temporary, ImportAssetOptions.ForceSynchronousImport);
                var comparison = new Comparison
                {
                    originalChunk = Count(AssetDatabase.LoadAssetAtPath<GameObject>(temporary)),
                    currentChunk = Count(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Environment/TrackChunk.prefab"))
                };
                string json = JsonUtility.ToJson(comparison, true);
                File.WriteAllText("Docs/SCENE_METRICS.json", json);
                Debug.Log("[SansadSceneMetrics] " + json);
            }
            finally
            {
                AssetDatabase.DeleteAsset(temporary);
            }
        }

        private static Metrics Count(GameObject root)
        {
            if (root == null) throw new IOException("Prefab could not be loaded.");
            var result = new Metrics();
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var renderer = renderers[i];
                if (!renderer.enabled || !ActiveInPrefab(renderer.transform, root.transform)) continue;
                Mesh mesh = null;
                var skin = renderer as SkinnedMeshRenderer;
                if (skin != null) mesh = skin.sharedMesh;
                else
                {
                    var filter = renderer.GetComponent<MeshFilter>();
                    if (filter != null) mesh = filter.sharedMesh;
                }
                if (mesh == null) continue;
                result.enabledRenderers++;
                result.materialSlots += renderer.sharedMaterials.Length;
                result.vertices += mesh.vertexCount;
                for (int s = 0; s < mesh.subMeshCount; s++)
                    if (mesh.GetTopology(s) == MeshTopology.Triangles)
                        result.triangles += (long)mesh.GetIndexCount(s) / 3;
            }
            return result;
        }

        private static bool ActiveInPrefab(Transform node, Transform root)
        {
            while (node != null)
            {
                if (!node.gameObject.activeSelf) return false;
                if (node == root) return true;
                node = node.parent;
            }
            return false;
        }
    }
}
