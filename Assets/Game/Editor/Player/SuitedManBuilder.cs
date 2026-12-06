using NycGame.Interaction;
using NycGame.Player;
using NycGame.World;
using UnityEditor;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Builds the player prefab: controller, camera target, interaction and area tracking, and the rigged man in a black
    /// suit from <see cref="PlayerRigBuilder"/> with his <see cref="PlayerAnimator"/>, and his corgi (<see cref="CorgiCompanion"/>).
    /// </summary>
    public static class SuitedManBuilder
    {
        public const string PrefabPath = MaterialLibrary.GeneratedRoot + "/Player.prefab";

        public static GameObject BuildPrefab()
        {
            int playerLayer = LayerMask.NameToLayer("Player");
            var root = new GameObject("Player");

            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.28f;
            cc.center = new Vector3(0f, 0.92f, 0f);
            cc.stepOffset = 0.35f;
            cc.slopeLimit = 50f;
            cc.skinWidth = 0.04f;
            cc.minMoveDistance = 0f;

            var cameraTarget = new GameObject("CameraTarget").transform;
            cameraTarget.SetParent(root.transform, false);
            cameraTarget.localPosition = new Vector3(0f, 1.58f, 0f);

            var controller = root.AddComponent<PlayerController>();
            SerializedTools.Set(controller, "cameraTarget", cameraTarget);
            root.AddComponent<AreaTracker>();
            root.AddComponent<Interactor>();
            var companion = root.AddComponent<CorgiCompanion>();
            SerializedTools.Set(companion, "corgiPrefab", CorgiBuilder.BuildPrefab());

            // The controller rests skinWidth above whatever it stands on, so the soles sit that far below its capsule.
            PlayerRigBuilder.Build(root, cc.center.y - cc.height * 0.5f - cc.skinWidth);

            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = playerLayer;

            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(PrefabPath));
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            // As in CorgiBuilder: reimport so a copy loaded before the controller was rebuilt doesn't keep the deleted one.
            AssetDatabase.ImportAsset(PrefabPath, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        }
    }
}
