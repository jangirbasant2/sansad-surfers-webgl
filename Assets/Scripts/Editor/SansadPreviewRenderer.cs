using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using SansadSurfers.Player;
using SansadSurfers.Core;

namespace SansadSurfers.EditorTools
{
    public static class SansadPreviewRenderer
    {
        [MenuItem("Tools/Sansad Surfers/Render Character Previews")]
        public static void Render()
        {
            Directory.CreateDirectory("Docs/Screenshots/Character");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.Hex("#8EB8E5");
            RenderSettings.ambientEquatorColor = Palette.Hex("#D9C1A4");
            RenderSettings.ambientGroundColor = Palette.Hex("#79665A");
            var sun = new GameObject("Preview sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Palette.Hex("#FFE0B2");
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Hard;
            sun.transform.rotation = Quaternion.Euler(42f, -34f, 0f);
            var camera = new GameObject("Preview camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Palette.Hex("#B8D1E5");
            camera.fieldOfView = 32f;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.transform.localScale = Vector3.one * 0.6f;
            floor.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_Platform.mat");
            var target = new RenderTexture(768, 768, 24);
            target.Create();
            var angles = new[] { new Vector3(0f, 0.2f, 3.0f), new Vector3(3.0f, 0.2f, 0f), new Vector3(2.1f, 0.5f, 2.2f) };
            string[] views = { "front", "side", "three-quarter" };
            var poses = new[] { RunnerAnimPose.MenuIdle, RunnerAnimPose.Running, RunnerAnimPose.Rolling };
            string[] labels = { "idle", "run", "slide" };
            for (int p = 0; p < poses.Length; p++)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/Char_MitraRunner.prefab");
                var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                var animator = model.GetComponent<ProceduralCharacterAnimator>();
                animator.CacheRigBones();
                animator.SetPoseState(poses[p]);
                for (int i = 0; i < 47; i++) animator.Tick(1f / 60f, 1f, 0f);
                Vector3 focus = p == 2 ? new Vector3(0f, 0.43f, 0.25f) : new Vector3(0f, 0.72f, 0f);
                for (int v = 0; v < angles.Length; v++)
                    Capture(camera, target, focus + angles[v], focus, labels[p] + "-" + views[v]);
                Object.DestroyImmediate(model);
            }
            var autoPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PowerUps/Vehicle_FlyingAuto.prefab");
            var auto = (GameObject)PrefabUtility.InstantiatePrefab(autoPrefab);
            var renderers = auto.GetComponentsInChildren<Renderer>();
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            float distance = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z) * 1.9f;
            for (int v = 0; v < angles.Length; v++)
                Capture(camera, target, bounds.center + angles[v].normalized * distance, bounds.center, "auto-" + views[v]);
            target.Release();
            Object.DestroyImmediate(target);
            Debug.Log("[CharacterPreviews] Saved twelve views.");
        }

        private static void Capture(Camera camera, RenderTexture target, Vector3 position, Vector3 focus, string name)
        {
            camera.transform.position = position;
            camera.transform.LookAt(focus);
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
            if (!RenderPipeline.SupportsRenderRequest(camera, request))
                throw new System.Exception("The active render pipeline cannot render a camera request.");
            RenderPipeline.SubmitRenderRequest(camera, request);
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            File.WriteAllBytes("Docs/Screenshots/Character/" + name + ".png", image.EncodeToPNG());
            Object.DestroyImmediate(image);
            RenderTexture.active = previous;
        }
    }
}
