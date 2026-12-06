using System.Linq;
using UnityEditor;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Import rules for the character files: Rocketbox people and clips and the Quaternius Universal Animation Library
    /// as Humanoid, the Blender-made corgi as Generic. Only the Rocketbox "hipoly" mesh is kept, clip loops follow their
    /// names, and root height and rotation are baked into the pose so the in-place clips keep their bob and crouch.
    /// </summary>
    public class CharacterImport : AssetPostprocessor
    {
        public const string RocketboxRoot = "Assets/ThirdParty/Rocketbox";
        public const string UalPath = "Assets/ThirdParty/Quaternius/Animation/UAL1_Standard.fbx";
        public const string CorgiRoot = "Assets/ThirdParty/Corgi";
        public static readonly string[] UalClips = { "Jump_Start", "Jump_Loop", "Jump_Land" };
        static readonly string[] LoopWords = { "idle", "walk", "run", "trot", "clap", "loop", "gestic", "cell_phone" };

        public static string AvatarFbx(string avatar) => $"{RocketboxRoot}/Avatars/{avatar}/{avatar}.fbx";
        public static string AnimationFbx(string clip) => $"{RocketboxRoot}/Animations/{clip}.fbx";

        enum Kind { None, Person, PersonClip, Ual, Corgi }

        static Kind KindOf(string path)
        {
            if (!path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase)) return Kind.None;
            if (path.StartsWith(RocketboxRoot + "/Avatars/")) return Kind.Person;
            if (path.StartsWith(RocketboxRoot + "/Animations/")) return Kind.PersonClip;
            if (path == UalPath) return Kind.Ual;
            if (path.StartsWith(CorgiRoot + "/")) return Kind.Corgi;
            return Kind.None;
        }

        void OnPreprocessModel()
        {
            var kind = KindOf(assetPath);
            if (kind == Kind.None) return;
            var m = (ModelImporter)assetImporter;
            m.importCameras = false;
            m.importLights = false;
            m.importVisibility = false;
            m.importBlendShapes = false;
            m.importTangents = ModelImporterTangents.CalculateMikk; // the FBX tangents break the mirrored face halves
            m.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription; // slot names only; builders replace them
            m.animationType = kind == Kind.Corgi ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.Human;
            m.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            m.importAnimation = kind != Kind.Person;
        }

        void OnPreprocessAnimation()
        {
            var kind = KindOf(assetPath);
            if (kind == Kind.None || kind == Kind.Person) return;
            var m = (ModelImporter)assetImporter;
            var clips = m.defaultClipAnimations;
            if (kind == Kind.Ual) clips = clips.Where(c => UalClips.Contains(Short(c.name))).ToArray();
            foreach (var c in clips)
            {
                if (kind == Kind.PersonClip) c.name = System.IO.Path.GetFileNameWithoutExtension(assetPath); // 3ds Max calls every take "Take 001"
                string n = Short(c.name).ToLowerInvariant();
                bool loop = LoopWords.Any(n.Contains);
                c.loopTime = loop;
                c.loopPose = loop && kind != Kind.Corgi; // the corgi's loops are keyed seamless
                c.lockRootRotation = true;
                c.lockRootPositionXZ = true;
                c.lockRootHeightY = true; // unbaked, Humanoid drops the body by the root's height (0.4 m in Jump_Start)
                c.keepOriginalOrientation = kind != Kind.Ual; // the library's root faces away from the body
                c.keepOriginalPositionXZ = true;
                c.keepOriginalPositionY = true;
            }
            m.clipAnimations = clips;
        }

        void OnPostprocessModel(GameObject root)
        {
            if (KindOf(assetPath) != Kind.Person) return;
            foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                string n = skin.name.ToLowerInvariant();
                if (n.Contains("poly") && !n.Contains("hipoly")) Object.DestroyImmediate(skin.gameObject);
            }
        }

        static string Short(string clipName)
        {
            int bar = clipName.LastIndexOf('|');
            return bar >= 0 ? clipName.Substring(bar + 1) : clipName;
        }

        /// <summary>The clip named <paramref name="name"/> in a model (Blender and glTF prefix it with "Armature|"); the only clip if no name.</summary>
        public static AnimationClip FindClip(string modelPath, string name = null)
        {
            var clips = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToArray();
            if (name == null && clips.Length == 1) return clips[0];
            foreach (var c in clips)
                if (c.name == name || Short(c.name) == name) return c;
            throw new System.InvalidOperationException($"{modelPath} has no animation clip named {name ?? "(single)"}; found {string.Join(", ", clips.Select(c => c.name))}");
        }
    }
}
