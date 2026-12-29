using UnityEditor;
using UnityEngine;

namespace SansadSurfers.EditorTools
{
    public static class SansadCharacterAudit
    {
        [MenuItem("Tools/Sansad Surfers/Inspect Character Rig")]
        public static void Inspect()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/Char_MitraRunner.prefab");
            if (prefab == null) throw new System.Exception("Character prefab missing.");
            var nodes = prefab.GetComponentsInChildren<Transform>(true);
            int meshes = prefab.GetComponentsInChildren<MeshRenderer>(true).Length;
            int skins = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length;
            Debug.Log($"[CharacterRig] nodes={nodes.Length}, meshRenderers={meshes}, skinned={skins}");
            for (int i = 0; i < nodes.Length; i++)
            {
                var t = nodes[i];
                Debug.Log($"[CharacterRig] {t.name} parent={(t.parent != null ? t.parent.name : "-")} pos={t.localPosition} rot={t.localEulerAngles}");
                var filter = t.GetComponent<MeshFilter>();
                if (filter != null)
                    Debug.Log($"[CharacterBounds] {t.name} center={t.TransformPoint(filter.sharedMesh.bounds.center)} size={filter.sharedMesh.bounds.size}");
            }
        }
    }
}
