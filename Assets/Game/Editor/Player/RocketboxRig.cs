using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Shared by the player and the party guests: spawns a Rocketbox person with URP Lit materials from its colour and
    /// normal maps (alpha-clipped hair and lashes), scaled to a height and standing on a given floor, and measures
    /// humanoid clips so blend trees can match their stride to the controller's speed.
    /// </summary>
    public static class RocketboxRig
    {
        public const string MaterialFolder = MaterialLibrary.GeneratedRoot + "/Characters/Materials";

        enum Part { Body, Head, Opacity }

        /// <summary>
        /// Instantiates <paramref name="avatar"/> under <paramref name="parent"/>, <paramref name="height"/> tall, posed
        /// in the first frame of <paramref name="controller"/> with its soles at local <paramref name="groundY"/>.
        /// </summary>
        public static Animator Spawn(string avatar, float height, RuntimeAnimatorController controller, Transform parent, float groundY, int textureSize)
        {
            var inst = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(CharacterImport.AvatarFbx(avatar)));
            inst.name = avatar;
            var skins = inst.GetComponentsInChildren<SkinnedMeshRenderer>();
            inst.transform.localScale = Vector3.one * (height / Bounds(skins).size.y); // the rest pose is a T-pose

            var animator = inst.GetComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Rebind();
            animator.Update(0f);

            float soles = Bounds(skins).min.y;
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = new Vector3(0f, groundY - soles, 0f);

            foreach (var skin in skins)
            {
                var slots = skin.sharedMaterials;
                for (int i = 0; i < slots.Length; i++) slots[i] = Material(avatar, PartOf(slots[i]), textureSize);
                skin.sharedMaterials = slots;
                skin.quality = SkinQuality.Bone4;
                skin.updateWhenOffscreen = true;
                skin.skinnedMotionVectors = false;
                skin.shadowCastingMode = ShadowCastingMode.On;
            }
            return animator;
        }

        static Bounds Bounds(SkinnedMeshRenderer[] skins)
        {
            var b = LifeAssetBuilder.BakedWorldBounds(skins[0]);
            for (int i = 1; i < skins.Length; i++) b.Encapsulate(LifeAssetBuilder.BakedWorldBounds(skins[i]));
            return b;
        }

        static Part PartOf(Material source)
        {
            string n = source != null ? source.name.ToLowerInvariant() : "";
            if (n.Contains("opacity") || n.Contains("hair") || n.Contains("lash")) return Part.Opacity;
            if (n.Contains("head")) return Part.Head;
            return Part.Body;
        }

        static Material Material(string avatar, Part part, int size)
        {
            string dir = Path.GetDirectoryName(CharacterImport.AvatarFbx(avatar)).Replace('\\', '/');
            string path = $"{MaterialFolder}/{avatar}_{part}.mat";
            Directory.CreateDirectory(MaterialFolder);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = m == null;
            if (created) m = MaterialLibrary.NewLit();

            string prefix = part == Part.Head ? "head" : "body";
            string color = part == Part.Opacity ? $"{dir}/opacity_color.png" : $"{dir}/{prefix}_color.jpg";
            TextureTools.Configure(color, TextureTools.Kind.Color, size, size);
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(color));
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Metallic", 0f);
            if (part == Part.Opacity)
            {
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", 0.35f);
                m.SetFloat("_Cull", 2f); // Lit doesn't flip back-face normals, so two-sided cards show black undersides
                m.SetFloat("_Smoothness", 0.3f);
            }
            else
            {
                string normal = $"{dir}/{prefix}_normal.png";
                TextureTools.Configure(normal, TextureTools.Kind.Normal, size, size / 2);
                m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normal));
                m.SetFloat("_BumpScale", 1f);
                m.SetFloat("_Smoothness", part == Part.Head ? 0.42f : 0.3f);
            }
            m.enableInstancing = true;
            MaterialLibrary.Finish(m);
            if (created) AssetDatabase.CreateAsset(m, path);
            else EditorUtility.SetDirty(m);
            return m;
        }

        // ---------------- clip measurements ----------------

        /// <summary>Speed in m/s at which a planted foot slides back in an in-place locomotion clip.</summary>
        public static float StrideSpeed(Animator animator, AnimationClip clip)
        {
            const int steps = 120;
            var feet = SampleFeet(animator, clip, steps, out float floor);
            float dt = clip.length / steps, sum = 0f;
            int count = 0;
            for (int i = 1; i <= steps; i++)
                for (int f = 0; f < 2; f++)
                    if (feet[i - 1, f].y < floor + 0.025f && feet[i, f].y < floor + 0.025f)
                    {
                        sum += -(feet[i, f].z - feet[i - 1, f].z) / dt;
                        count++;
                    }
            return count > 0 ? sum / count : 0f;
        }

        /// <summary>Normalized time at which both feet have risen 5 cm above where they start in a take-off clip.</summary>
        public static float LiftOff(Animator animator, AnimationClip clip)
        {
            const int steps = 60;
            var feet = SampleFeet(animator, clip, steps, out _);
            for (int i = 0; i <= steps; i++)
                if (feet[i, 0].y > feet[0, 0].y + 0.05f && feet[i, 1].y > feet[0, 1].y + 0.05f) return (float)i / steps;
            return 0.3f;
        }

        /// <summary>Toe positions in metres in the character's own frame (+Z forward) at steps + 1 evenly spaced times.</summary>
        static Vector3[,] SampleFeet(Animator animator, AnimationClip clip, int steps, out float floor)
        {
            var graph = PlayableGraph.Create("Measure");
            try
            {
                var playable = AnimationClipPlayable.Create(graph, clip);
                playable.SetApplyFootIK(false);
                AnimationPlayableOutput.Create(graph, "Out", animator).SetSourcePlayable(playable);
                var feet = new[] { Toe(animator, true), Toe(animator, false) };
                var root = animator.transform;
                float scale = root.lossyScale.x;
                var result = new Vector3[steps + 1, 2];
                floor = float.MaxValue;
                graph.Evaluate(); // the first evaluation after binding leaves the bones in the rest pose
                for (int i = 0; i <= steps; i++)
                {
                    playable.SetTime(clip.length * i / steps);
                    graph.Evaluate();
                    for (int f = 0; f < 2; f++)
                    {
                        result[i, f] = root.InverseTransformPoint(feet[f].position) * scale;
                        floor = Mathf.Min(floor, result[i, f].y);
                    }
                }
                return result;
            }
            finally
            {
                graph.Destroy();
                animator.Rebind();
                animator.Update(0f);
            }
        }

        static Transform Toe(Animator a, bool left) =>
            a.GetBoneTransform(left ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes)
            ?? a.GetBoneTransform(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
    }
}
