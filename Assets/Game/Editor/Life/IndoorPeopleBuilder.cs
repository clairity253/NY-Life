using System.Collections.Generic;
using System.IO;
using NycGame.Life;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The people who stand about indoors: the six Rocketbox business avatars, each in its own clothes and in two dyed
    /// outfits (18 looks), with men's and women's controllers of idle, talk, listen, phone, look-around, drink and walk loops.
    /// </summary>
    public static class IndoorPeopleBuilder
    {
        public const string Folder = LifeAssetBuilder.Folder + "/Indoor";
        public const int Avatars = 6, Variants = 3, Looks = Avatars * Variants;
        const int OutfitTexture = 512;

        static readonly (string avatar, float height)[] People =
        {
            ("Business_Female_01", 1.70f), ("Business_Male_02", 1.84f), ("Business_Female_02", 1.67f),
            ("Business_Male_03", 1.80f), ("Business_Female_03", 1.68f), ("Business_Male_05", 1.79f),
        };

        static readonly Color[] Outfits =
        {
            new Color(0.12f, 0.16f, 0.3f), new Color(0.55f, 0.42f, 0.28f), new Color(0.4f, 0.1f, 0.14f), new Color(0.14f, 0.28f, 0.2f),
            new Color(0.32f, 0.36f, 0.42f), new Color(0.32f, 0.16f, 0.34f), new Color(0.6f, 0.56f, 0.5f), new Color(0.18f, 0.18f, 0.2f),
        };

        static readonly string[] MenSingles = { "Idle", "Idle2", "Phone", "Look", "Drink" };
        static readonly string[] WomenSingles = { "Idle", "Idle2", "Phone", "Look", "Drink", "Bag" };

        public static string PrefabPath(int look) => $"{Folder}/Person_{look}.prefab";
        public static GameObject Load(int look) => AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(look));

        public static void BuildAll()
        {
            Directory.CreateDirectory(Folder);
            AssetDatabase.DeleteAsset(Folder + "/Anim");
            AssetDatabase.DeleteAsset(Folder + "/Outfits");
            Directory.CreateDirectory(Folder + "/Outfits");
            AssetDatabase.Refresh();
            var men = BuildController(false);
            var women = BuildController(true);
            float menStride = 0f, womenStride = 0f;
            int layer = LayerMask.NameToLayer("Ignore Raycast");

            for (int look = 0; look < Looks; look++)
            {
                int a = look % Avatars, v = look / Avatars;
                var (avatar, height) = People[a];
                bool female = avatar.Contains("Female");
                var root = new GameObject($"Person_{look}");
                var animator = RocketboxRig.Spawn(avatar, height, female ? women.controller : men.controller, root.transform, 0f, 1024);
                if (v > 0) Dress(animator.gameObject, avatar, v, Outfits[(a * 2 + v - 1) % Outfits.Length]);

                ref float stride = ref (female ? ref womenStride : ref menStride);
                if (stride <= 0f)
                {
                    stride = RocketboxRig.StrideSpeed(animator, female ? women.walk : men.walk);
                    if (stride < 0.8f || stride > 2f) { Debug.LogWarning($"[NYC] {avatar} walk stride measured {stride:F2} m/s, using 1.3"); stride = 1.3f; }
                }
                // set after measuring: a culled Animator doesn't pose its off-screen bones for the stride sampling
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

                var person = root.AddComponent<IndoorPerson>();
                person.animator = animator;
                person.walkStride = stride;
                person.singleStates = female ? WomenSingles : MenSingles;
                var capsule = root.AddComponent<CapsuleCollider>();
                capsule.center = new Vector3(0f, 0.875f, 0f);
                capsule.height = 1.75f;
                capsule.radius = 0.25f;
                root.layer = layer;
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(look));
                Object.DestroyImmediate(root);
            }
            AssetDatabase.SaveAssets();
            // An unchanged prefab isn't rewritten, so a copy loaded before the controllers were deleted would keep pointing
            // at the deleted ones (a null controller) until it is imported again.
            for (int look = 0; look < Looks; look++) AssetDatabase.ImportAsset(PrefabPath(look), ImportAssetOptions.ForceUpdate);
        }

        static (AnimatorController controller, AnimationClip walk) BuildController(bool female)
        {
            string p = female ? "f" : "m", name = female ? "Women" : "Men", anim = Folder + "/Anim";
            Directory.CreateDirectory(anim);
            var states = new List<(string state, string clip)>
            {
                ("Idle", $"{p}_idle_neutral_01"), ("Idle2", $"{p}_idle_neutral_02"),
                ("Talk", $"{p}_gestic_talk_neutral_01"), ("Talk2", $"{p}_gestic_talk_neutral_02"),
                ("Listen", $"{p}_gestic_listen_neutral_01"), ("Listen2", $"{p}_gestic_listen_neutral_02"),
                ("Phone", $"{p}_cell_phone_textmessage"), ("Look", $"{p}_idle_look_around_01"), ("Drink", $"{p}_drink_idle"),
            };
            if (female) states.Add(("Bag", "f_hold_bag_idle_01"));

            var controller = AnimatorController.CreateAnimatorControllerAtPath($"{anim}/{name}.controller");
            controller.AddParameter(new AnimatorControllerParameter { name = "WalkScale", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            var machine = controller.layers[0].stateMachine;
            int row = 0;
            foreach (var (state, clip) in states)
            {
                var copy = PlayerRigBuilder.CopyClip(CharacterImport.FindClip(CharacterImport.AnimationFbx(clip)), $"{anim}/{name}_{state}.anim", true);
                var s = machine.AddState(state, new Vector3(250f, 60f * row++, 0f));
                s.motion = copy;
                if (state == "Idle") machine.defaultState = s;
            }
            var walk = PlayerRigBuilder.CopyClip(CharacterImport.FindClip(CharacterImport.AnimationFbx($"{p}_walk_neutral_01")), $"{anim}/{name}_Walk.anim", true, inPlace: true);
            var walkState = machine.AddState("Walk", new Vector3(500f, 0f, 0f));
            walkState.motion = walk;
            walkState.speedParameterActive = true;
            walkState.speedParameter = "WalkScale";
            AssetDatabase.SaveAssets();
            return (controller, walk);
        }

        /// <summary>Swaps the avatar's body material for one whose clothes are dyed <paramref name="tint"/>.</summary>
        static void Dress(GameObject avatarRoot, string avatar, int variant, Color tint)
        {
            string png = $"{Folder}/Outfits/{avatar}_{variant}.png", mat = $"{Folder}/Outfits/{avatar}_{variant}.mat";
            string source = Path.GetDirectoryName(CharacterImport.AvatarFbx(avatar)).Replace('\\', '/') + "/body_color.jpg";
            var original = new Texture2D(2, 2);
            original.LoadImage(File.ReadAllBytes(source));
            var px = new Color[OutfitTexture * OutfitTexture];
            for (int y = 0; y < OutfitTexture; y++)
            for (int x = 0; x < OutfitTexture; x++)
                px[y * OutfitTexture + x] = original.GetPixelBilinear((x + 0.5f) / OutfitTexture, (y + 0.5f) / OutfitTexture);
            float sum = 0f;
            int count = 0;
            foreach (var c in px) if (IsCloth(c) && Luminance(c) > 0.03f) { sum += Luminance(c); count++; } // not the black between UV islands
            float clothLum = count > 0 ? sum / count : 0.15f;
            for (int i = 0; i < px.Length; i++) px[i] = Dye(px[i], tint, clothLum);
            var dyed = new Texture2D(OutfitTexture, OutfitTexture, TextureFormat.RGB24, false);
            dyed.SetPixels(px);
            File.WriteAllBytes(png, dyed.EncodeToPNG());
            Object.DestroyImmediate(original);
            Object.DestroyImmediate(dyed);
            AssetDatabase.ImportAsset(png);
            TextureTools.Configure(png, TextureTools.Kind.Color, OutfitTexture, OutfitTexture);

            foreach (var skin in avatarRoot.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var slots = skin.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    if (slots[i] == null || slots[i].name != $"{avatar}_Body") continue;
                    var m = AssetDatabase.LoadAssetAtPath<Material>(mat);
                    if (m == null)
                    {
                        m = new Material(slots[i]);
                        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(png));
                        AssetDatabase.CreateAsset(m, mat);
                    }
                    slots[i] = m;
                }
                skin.sharedMaterials = slots;
            }
        }

        static float Luminance(Color c) => c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;

        static bool IsCloth(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            // the burgundy jacket (hue 0.02), taupe suit (sat 0.28, value 0.46) and brown trousers (value 0.16) fall outside
            bool skin = h > 0.035f && h < 0.11f && s > 0.2f && s < 0.75f && v > 0.3f && (s > 0.34f || v > 0.6f);
            bool white = s < 0.2f && v > 0.45f;
            return !skin && !white;
        }

        /// <summary>Recolours a clothing pixel to <paramref name="tint"/>, keeping its shading; skin and white shirts are left alone.</summary>
        public static Color Dye(Color c, Color tint, float clothLum)
        {
            if (!IsCloth(c)) return c;
            var dyed = tint * Mathf.Clamp(Luminance(c) / Mathf.Max(clothLum, 0.02f), 0f, 2.5f);
            dyed.a = c.a;
            return dyed;
        }
    }
}
