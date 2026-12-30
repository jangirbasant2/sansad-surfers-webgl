using System.Collections.Generic;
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
            var sky = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sky_SansadDay.mat");
            if (sky != null) RenderSettings.skybox = sky;
            var sun = new GameObject("Preview sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Palette.Hex("#FFE0B2");
            sun.intensity = 1.45f;
            sun.shadows = LightShadows.Soft;
            sun.shadowBias = 0.04f;
            sun.shadowNormalBias = 0.25f;
            sun.transform.rotation = Quaternion.Euler(42f, -34f, 0f);
            var camera = new GameObject("Preview camera").AddComponent<Camera>();
            camera.clearFlags = sky != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            camera.backgroundColor = Palette.Hex("#B8D1E5");
            camera.fieldOfView = 32f;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.transform.localScale = Vector3.one * 0.6f;
            floor.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_Platform.mat");
            var target = new RenderTexture(768, 768, 24);
            target.antiAliasing = 4;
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
            var chaiPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/Char_ChaiBhaiya.prefab");
            if (chaiPrefab != null)
            {
                var chai = (GameObject)PrefabUtility.InstantiatePrefab(chaiPrefab);
                var anim = chai.GetComponent<ProceduralCharacterAnimator>();
                anim.CacheRigBones();
                anim.SetPoseState(RunnerAnimPose.MenuIdle);
                for (int i = 0; i < 47; i++) anim.Tick(1f / 60f, 1f, 0f);
                var shMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_ShadowBlob.mat");
                var sh = GameObject.CreatePrimitive(PrimitiveType.Quad);
                sh.transform.SetPositionAndRotation(new Vector3(0f, 0.022f, 0f), Quaternion.Euler(90f, 0f, 0f));
                sh.transform.localScale = new Vector3(1.05f, 1.05f, 1f);
                sh.GetComponent<Renderer>().sharedMaterial = shMat;
                Vector3 cFocus = new Vector3(0f, 0.72f, 0f);
                Capture(camera, target, cFocus + angles[0], cFocus, "chai-front");
                Capture(camera, target, cFocus + angles[2], cFocus, "chai-three-quarter");
                Object.DestroyImmediate(sh);
                Object.DestroyImmediate(chai);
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

        [MenuItem("Tools/Sansad Surfers/Render Realism Verification Suite")]
        public static void RenderRealismSuite()
        {
            Directory.CreateDirectory("Docs/Screenshots/Realism");
            EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
            WorldLighting.Apply();
            Shader.SetGlobalFloat("_CurvatureX", 0.0012f);
            Shader.SetGlobalFloat("_CurvatureY", -0.0016f);
            Shader.SetGlobalFloat("_CurveOriginZ", 6f);

            var camera = new GameObject("RealismVerifyCamera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.fieldOfView = 45f;
            camera.nearClipPlane = 0.2f;
            camera.farClipPlane = 260f;

            var target = new RenderTexture(1280, 720, 24);
            target.antiAliasing = 4;
            target.Create();
            var temp = new List<GameObject>();
            var sceneRunner = GameObject.Find("Runner");
            var sceneGuard = GameObject.Find("GuardChaser");
            bool hadRunner = sceneRunner != null && sceneRunner.activeSelf;
            bool hadGuard = sceneGuard != null && sceneGuard.activeSelf;
            if (sceneRunner != null) sceneRunner.SetActive(false);
            if (sceneGuard != null) sceneGuard.SetActive(false);

            GameObject Spawn(string assetPath, Vector3 pos, Quaternion? rot = null)
            {
                Quaternion q = rot ?? Quaternion.identity;
                if (q.x == 0f && q.y == 0f && q.z == 0f && q.w == 0f) q = Quaternion.identity;
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                if (src == null) return null;
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
                inst.transform.SetPositionAndRotation(pos, q);
                temp.Add(inst);
                return inst;
            }

            try
            {
                // 01: Station, ballast, sleepers, Chai Tapri, cow cameo & Sansad Junction board
                for (int i = 0; i < 4; i++)
                {
                    var ch = Spawn("Assets/Prefabs/Environment/TrackChunk.prefab", new Vector3(0f, 0f, i * 36f));
                    var tc = ch != null ? ch.GetComponent<SansadSurfers.World.TrackChunk>() : null;
                    if (tc != null)
                    {
                        tc.SetScenery(i % 3, true);
                        tc.SetStationVisuals(i == 0, i == 0 ? "SANSAD JUNCTION" : "", "", i == 0);
                    }
                }
                CaptureToPath(camera, target, new Vector3(2.4f, 2.85f, -2.5f), new Vector3(-4.6f, 2.2f, 9.0f), "Docs/Screenshots/Realism/01_track_ballast_station.png");

                // 02: Vande Bharat Blue & Saffron side-by-side closeup
                Spawn("Assets/Prefabs/Trains/Train_VandeBharatBlue.prefab", new Vector3(-3.0f, 0f, 14f));
                Spawn("Assets/Prefabs/Trains/Train_VandeBharatSaffron.prefab", new Vector3(3.0f, 0f, 16f));
                CaptureToPath(camera, target, new Vector3(0.4f, 3.1f, -2.0f), new Vector3(0.0f, 1.9f, 12f), "Docs/Screenshots/Realism/02_train_vande_bharat.png");

                // Clear trains for shot 03
                for (int i = temp.Count - 1; i >= 4; i--) { Object.DestroyImmediate(temp[i]); temp.RemoveAt(i); }

                // 03: ICF Blue, Rajdhani LHB & Ramp closeup
                Spawn("Assets/Prefabs/Trains/Train_ICFBlue.prefab", new Vector3(-3.0f, 0f, 16f));
                Spawn("Assets/Prefabs/Trains/Train_RajdhaniLHB.prefab", new Vector3(3.0f, 0f, 16f));
                Spawn("Assets/Prefabs/Trains/Train_Ramp.prefab", new Vector3(0f, 0f, 7f));
                CaptureToPath(camera, target, new Vector3(2.8f, 3.3f, -1.5f), new Vector3(-0.2f, 1.8f, 12f), "Docs/Screenshots/Realism/03_train_icf_rajdhani.png");

                // Clear trains for shot 04
                for (int i = temp.Count - 1; i >= 4; i--) { Object.DestroyImmediate(temp[i]); temp.RemoveAt(i); }

                // 04: Mumbai Local + Barriers + Coins
                Spawn("Assets/Prefabs/Trains/Train_MumbaiLocal.prefab", new Vector3(0f, 0f, 18f));
                Spawn("Assets/Prefabs/Environment/Env_BarrierLow.prefab", new Vector3(-3.0f, 0f, 7.5f));
                Spawn("Assets/Prefabs/Environment/Env_BarrierHigh.prefab", new Vector3(3.0f, 0f, 9.5f));
                for (int c = 0; c < 4; c++) Spawn("Assets/Prefabs/PowerUps/Prop_KursiCoin.prefab", new Vector3(0f, 1.0f, 3f + c * 2.2f));
                CaptureToPath(camera, target, new Vector3(2.5f, 2.7f, -1.8f), new Vector3(0f, 1.7f, 12f), "Docs/Screenshots/Realism/04_train_mumbai_local.png");

                // 05: Roadside mohalla houses, shop signs, sandstone arches, banyan trees & traffic
                CaptureToPath(camera, target, new Vector3(4.5f, 3.2f, -1.0f), new Vector3(14.5f, 2.4f, 16f), "Docs/Screenshots/Realism/05_mohalla_houses_road.png");

                // 06: Active gameplay chase view with scene Runner & Guard posed cleanly
                Spawn("Assets/Prefabs/Trains/Train_VandeBharatBlue.prefab", new Vector3(3.0f, 0f, 24f));
                Spawn("Assets/Prefabs/Trains/Train_RajdhaniLHB.prefab", new Vector3(-3.0f, 0f, 44f));
                Spawn("Assets/Prefabs/Environment/Env_BarrierLow.prefab", new Vector3(-3.0f, 0f, 13f));
                for (int c = 0; c < 5; c++) Spawn("Assets/Prefabs/PowerUps/Prop_KursiCoin.prefab", new Vector3(0f, 0.95f, 5f + c * 2.2f));
                if (sceneRunner != null)
                {
                    sceneRunner.SetActive(true);
                    var anim = sceneRunner.GetComponentInChildren<ProceduralCharacterAnimator>();
                    if (anim != null)
                    {
                        anim.CacheRigBones();
                        anim.SetPoseState(RunnerAnimPose.Running);
                        for (int k = 0; k < 20; k++) anim.Tick(1f / 60f, 1f, 0f);
                    }
                }
                if (sceneGuard != null)
                {
                    sceneGuard.SetActive(true);
                    var gAnim = sceneGuard.GetComponentInChildren<ProceduralCharacterAnimator>();
                    if (gAnim != null)
                    {
                        gAnim.CacheRigBones();
                        gAnim.SetPoseState(RunnerAnimPose.Running);
                        for (int k = 0; k < 20; k++) gAnim.Tick(1f / 60f, 1f, 0f);
                    }
                }
                CaptureToPath(camera, target, new Vector3(0f, 3.65f, -5.8f), new Vector3(0f, 1.35f, 18f), "Docs/Screenshots/Realism/06_gameplay_chase_view.png");

                // 07: Exact 3D Main Menu staging camera (+Z looking -Z toward hero ChaiBhaiya, Guard on Platform 1, FOB, OHE wires, Dome & passing train)
                Directory.CreateDirectory("Docs/Screenshots/Overhaul");
                for (int i = temp.Count - 1; i >= 0; i--) { if (temp[i] != null) Object.DestroyImmediate(temp[i]); temp.RemoveAt(i); }
                Shader.SetGlobalFloat("_CurvatureX", 0f);
                Shader.SetGlobalFloat("_CurvatureY", 0f);
                for (int i = 0; i < 4; i++)
                {
                    float cz = -90f + i * 36f;
                    var ch = Spawn("Assets/Prefabs/Environment/TrackChunk.prefab", new Vector3(0f, 0f, cz));
                    var tc = ch != null ? ch.GetComponent<SansadSurfers.World.TrackChunk>() : null;
                    if (tc != null)
                    {
                        tc.SetScenery(i % 3, true);
                        tc.SetStationVisuals(Mathf.Abs(cz - (-18f)) < 1f, "SANSAD JUNCTION", "", Mathf.Abs(cz - (-18f)) < 1f);
                    }
                }
                Spawn("Assets/Prefabs/Environment/Env_FootOverbridge.prefab", new Vector3(0f, 0f, -44f));
                Spawn("Assets/Prefabs/Trains/Train_VandeBharatBlue.prefab", new Vector3(2.6f, 0f, -15f), Quaternion.Euler(0f, 180f, 0f));
                var dome = GameObject.Find("SansadDomeHorizon");
                Vector3 oldDomePos = dome != null ? dome.transform.position : Vector3.zero;
                if (dome != null) dome.transform.position = new Vector3(0f, -4f, -142f);
                var chaiMenu = Spawn("Assets/Prefabs/Characters/Char_ChaiBhaiya.prefab", Vector3.zero);
                if (chaiMenu != null)
                {
                    var ca = chaiMenu.GetComponent<ProceduralCharacterAnimator>();
                    if (ca != null) { ca.CacheRigBones(); ca.SetPoseState(RunnerAnimPose.MenuIdle); for (int k = 0; k < 40; k++) ca.Tick(1f / 60f, 0f, 0f); }
                }
                if (sceneRunner != null) sceneRunner.SetActive(false);
                if (sceneGuard != null)
                {
                    sceneGuard.SetActive(true);
                    sceneGuard.transform.SetPositionAndRotation(new Vector3(-2.65f, 0.0f, -5.2f), Quaternion.Euler(0f, 22f, 0f));
                    var ga = sceneGuard.GetComponentInChildren<ProceduralCharacterAnimator>();
                    if (ga != null) { ga.CacheRigBones(); ga.SetPoseState(RunnerAnimPose.MenuIdle); for (int k = 0; k < 20; k++) ga.Tick(1f / 60f, 0f, 0f); }
                }
                camera.fieldOfView = 48f;
                CaptureToPath(camera, target, new Vector3(0.35f, 1.85f, 3.8f), new Vector3(0.15f, 0.92f, 0.1f), "Docs/Screenshots/Overhaul/menu_scene_3d.png");
                if (dome != null) dome.transform.position = oldDomePos;
            }
            finally
            {
                if (sceneRunner != null) sceneRunner.SetActive(hadRunner);
                if (sceneGuard != null) sceneGuard.SetActive(hadGuard);
                for (int i = temp.Count - 1; i >= 0; i--)
                    if (temp[i] != null) Object.DestroyImmediate(temp[i]);
                target.Release();
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(camera.gameObject);
            }
            Debug.Log("[RealismSuite] Saved 6 realism verification screenshots under Docs/Screenshots/Realism/.");
        }

        [MenuItem("Tools/Sansad Surfers/Rebuild Scene And Render Previews")]
        public static void RebuildAndRenderAll()
        {
            SansadSceneBuilder.BuildAll();
            Render();
            RenderRealismSuite();
        }

        private static void Capture(Camera camera, RenderTexture target, Vector3 position, Vector3 focus, string name)
        {
            CaptureToPath(camera, target, position, focus, "Docs/Screenshots/Character/" + name + ".png");
        }

        private static void CaptureToPath(Camera camera, RenderTexture target, Vector3 position, Vector3 focus, string path)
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
            File.WriteAllBytes(path, image.EncodeToPNG());
            Object.DestroyImmediate(image);
            RenderTexture.active = previous;
        }
    }
}
