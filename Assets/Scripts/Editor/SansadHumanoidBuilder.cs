using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SansadSurfers.EditorTools
{
    public static class SansadHumanoidBuilder
    {
        private const string Folder = "Assets/Generated/Characters";
        private static readonly string[] Characters =
        {
            "Char_MitraRunner", "Char_PadyatraPal", "Char_MegaSeth", "Char_MufflerUncle", "Char_ChaiBhaiya", "Char_GuardWhistle"
        };

        [MenuItem("Tools/Sansad Surfers/Build Humanoid Rigs")]
        public static void Build()
        {
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            for (int i = 0; i < Characters.Length; i++) BuildCharacter(Characters[i]);
            AssetDatabase.SaveAssets();
            Debug.Log("[HumanoidRig] All five character avatars built.");
        }

        private static Transform Find(Transform root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var result = Find(root.GetChild(i), name);
                if (result != null) return result;
            }
            return null;
        }

        private static Transform Joint(string name, Transform parent, Vector3 worldPosition)
        {
            var joint = new GameObject(name).transform;
            joint.SetParent(parent, true);
            joint.position = worldPosition;
            joint.rotation = Quaternion.identity;
            return joint;
        }

        private static void Map(List<HumanBone> bones, HumanBodyBones human, Transform joint)
        {
            bones.Add(new HumanBone
            {
                boneName = joint.name,
                humanName = HumanTrait.BoneName[(int)human],
                limit = new HumanLimit { useDefaultValues = true }
            });
        }

        private static void BuildCharacter(string name)
        {
            string path = "Assets/Prefabs/Characters/" + name + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (Find(root.transform, "ChestJoint") != null) return;
                var model = Find(root.transform, "Root") ?? root.transform;
                if (model != root.transform && PrefabUtility.IsPartOfPrefabInstance(model.gameObject))
                    PrefabUtility.UnpackPrefabInstance(model.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                var hips = Find(root.transform, "Pelvis");
                var spine = Find(root.transform, "Torso");
                var head = Find(root.transform, "Head");
                if (hips == null || spine == null || head == null) throw new System.Exception("Missing body joints: " + name);
                var chest = Joint("ChestJoint", spine, spine.position + Vector3.up * 0.23f);
                var neck = Joint("NeckJoint", chest, head.position - Vector3.up * 0.07f);
                head.SetParent(neck, true);
                var bones = new List<HumanBone>();
                Map(bones, HumanBodyBones.Hips, hips);
                Map(bones, HumanBodyBones.Spine, spine);
                Map(bones, HumanBodyBones.Chest, chest);
                Map(bones, HumanBodyBones.Neck, neck);
                Map(bones, HumanBodyBones.Head, head);
                var arms = new Transform[2];
                var elbows = new Transform[2];
                var sleeves = new Transform[2];
                for (int side = 0; side < 2; side++)
                {
                    bool left = side == 0;
                    string suffix = left ? "_L" : "_R";
                    var arm = Find(root.transform, "Arm" + suffix);
                    var hand = Find(root.transform, "Hand" + suffix);
                    var sleeve = Find(root.transform, "Sleeve" + suffix);
                    var leg = Find(root.transform, "Leg" + suffix);
                    var shoe = Find(root.transform, "Shoe" + suffix);
                    var sole = Find(root.transform, "ShoeSole" + suffix);
                    if (arm == null || hand == null || sleeve == null || leg == null || shoe == null)
                        throw new System.Exception("Missing limb joints: " + name);
                    Vector3 handCenter = hand.TransformPoint(hand.GetComponent<MeshFilter>().sharedMesh.bounds.center);
                    var shoulder = Joint("Clavicle" + suffix, chest, Vector3.Lerp(chest.position, arm.position, 0.65f));
                    arm.SetParent(shoulder, true);
                    var elbow = Joint("LowerArmJoint" + suffix, arm, Vector3.Lerp(arm.position, handCenter, 0.50f));
                    var wrist = Joint("HandJoint" + suffix, elbow, Vector3.Lerp(arm.position, handCenter, 0.88f));
                    var cuffRoll = Find(arm, "CuffRoll" + suffix);
                    if (cuffRoll != null) cuffRoll.SetParent(elbow, true);
                    var forearmSkin = Find(arm, "ForearmSkin" + suffix);
                    if (forearmSkin != null) forearmSkin.SetParent(elbow, true);
                    hand.SetParent(wrist, true);
                    var lowerLeg = Joint("LowerLegJoint" + suffix, leg, leg.position + Vector3.down * 0.19f);
                    var foot = Joint("FootJoint" + suffix, lowerLeg, leg.position + Vector3.down * 0.36f);
                    shoe.SetParent(foot, true);
                    if (sole != null) sole.SetParent(foot, true);
                    Map(bones, left ? HumanBodyBones.LeftShoulder : HumanBodyBones.RightShoulder, shoulder);
                    Map(bones, left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm, arm);
                    Map(bones, left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm, elbow);
                    Map(bones, left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand, wrist);
                    Map(bones, left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg, leg);
                    Map(bones, left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg, lowerLeg);
                    Map(bones, left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot, foot);
                    arms[side] = arm;
                    elbows[side] = elbow;
                    sleeves[side] = sleeve;
                }
                // The source parts hang down. Rotate them into a straight T-pose for the Avatar.
                arms[0].localRotation = Quaternion.Euler(0f, 0f, -74f);
                arms[1].localRotation = Quaternion.Euler(0f, 0f, 74f);
                var transforms = root.GetComponentsInChildren<Transform>(true);
                var skeleton = new SkeletonBone[transforms.Length];
                for (int i = 0; i < transforms.Length; i++)
                {
                    var t = transforms[i];
                    skeleton[i] = new SkeletonBone { name = t.name, position = t.localPosition,
                        rotation = t.localRotation, scale = t.localScale };
                }
                var description = new HumanDescription
                {
                    human = bones.ToArray(), skeleton = skeleton, upperArmTwist = 0.5f, lowerArmTwist = 0.5f,
                    upperLegTwist = 0.5f, lowerLegTwist = 0.5f, armStretch = 0.05f, legStretch = 0.05f
                };
                var avatar = AvatarBuilder.BuildHumanAvatar(root, description);
                if (avatar == null || !avatar.isValid || !avatar.isHuman)
                {
                    if (avatar != null) Object.DestroyImmediate(avatar);
                    throw new System.Exception("Unity could not validate the Humanoid Avatar for " + name);
                }
                string avatarPath = Folder + "/" + name + "Avatar.asset";
                var oldAvatar = AssetDatabase.LoadAssetAtPath<Avatar>(avatarPath);
                if (oldAvatar != null)
                {
                    EditorUtility.CopySerialized(avatar, oldAvatar);
                    Object.DestroyImmediate(avatar);
                    avatar = oldAvatar;
                }
                else AssetDatabase.CreateAsset(avatar, avatarPath);
                var animator = root.GetComponent<Animator>();
                if (animator == null) animator = root.AddComponent<Animator>();
                animator.avatar = avatar;
                animator.enabled = false;
                for (int i = 0; i < 2; i++)
                    SkinSleeve(sleeves[i], arms[i], elbows[i], name + (i == 0 ? "_L" : "_R"));
                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log("[HumanoidRig] " + name + " valid=" + avatar.isValid + " human=" + avatar.isHuman);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void SkinSleeve(Transform sleeve, Transform arm, Transform elbow, string name)
        {
            var filter = sleeve.GetComponent<MeshFilter>();
            var renderer = sleeve.GetComponent<MeshRenderer>();
            if (filter == null || renderer == null) return;
            var mesh = Object.Instantiate(filter.sharedMesh);
            var vertices = mesh.vertices;
            var weights = new BoneWeight[vertices.Length];
            Vector3 axis = (elbow.position - arm.position).normalized;
            float length = Vector3.Distance(elbow.position, arm.position);
            for (int i = 0; i < vertices.Length; i++)
            {
                float along = Vector3.Dot(sleeve.TransformPoint(vertices[i]) - arm.position, axis) / Mathf.Max(0.01f, length);
                float w = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.38f, along));
                weights[i] = new BoneWeight { boneIndex0 = 0, weight0 = 1f - w, boneIndex1 = 1, weight1 = w };
            }
            mesh.boneWeights = weights;
            mesh.bindposes = new[] { arm.worldToLocalMatrix * sleeve.localToWorldMatrix,
                elbow.worldToLocalMatrix * sleeve.localToWorldMatrix };
            string path = Folder + "/" + name + "Sleeve.asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null)
                AssetDatabase.DeleteAsset(path);
            mesh.name = name + "_Sleeve";
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            var materials = renderer.sharedMaterials;
            Object.DestroyImmediate(renderer);
            Object.DestroyImmediate(filter);
            var skin = sleeve.gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = mesh;
            skin.sharedMaterials = materials;
            skin.bones = new[] { arm, elbow };
            skin.rootBone = arm;
            skin.localBounds = mesh.bounds;
        }
    }
}
