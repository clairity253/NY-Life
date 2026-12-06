using System.Collections.Generic;
using System.IO;
using NycGame.Look;
using UnityEditor;
using UnityEditor.Rendering.Universal.ShaderGUI;
using UnityEngine;

namespace NycGame.EditorTools
{
    public enum Mat
    {
        // Streets
        Asphalt, Sidewalk, Curb, RoadPaint, Roof,
        // Facades
        BrickRed, BrickBrown, Sandstone, ConcreteFacade, CurtainBlue, CurtainBronze, StoneTrim, DarkTrim,
        Window, WindowLitWarm, WindowLitCool, Storefront, WaterTowerWood, Steel,
        // Distant skyline
        FarBrick, FarStone, FarGrey, FarGlass,
        // Interiors
        Marble, MarbleDark, Parquet, Plaster, Leather, Bronze, Gold, ClearGlass, BrushedSteel, Black, LampGlow, WarmLight,
        // Character
        Suit, Shirt, Tie, Skin, Hair, Shoes,
        // Street furniture
        RoadPaintYellow, SafetyOrange, SafetyWhite,
        // Landmarks
        Limestone, StainlessCrown, CrownLight, SpireLight,
        // Facade detail
        InteriorWindow, SignBoard, Mural, Gate, Awning0, Awning1, Awning2, Awning3, Awning4, Awning5,
        // Distant skyline (shader-driven)
        FarFacade, AviationLight,
        // Night-only floodlit stone and matte distant crowns
        FarSlate, FarCopper, LimestoneFlood,
        // Art Deco kit
        MarbleBlack, MarbleWhite, MarbleChecker, Brass, Lacquer, VelvetEmerald, VelvetWine, SmokedMirror,
        WalnutPanel, WalnutParquet, DecoFan, DecoRug, GlassShelfLight, CrystalGlow, LanternGlow, LampShade, Boxwood, BottleGlass,
        // Floodlit Empire State piers and mast (brighter than LimestoneFlood)
        LimestoneWash,
        // Shop finishes
        SubwayTile, PaintSage, PaintBlush, Chalkboard, PaintCream, MirrorSilver,
        // Street decor
        Foliage, FoliageDark, Conifer, Bark, CastIron, KioskGreen, FairyLight, PoolLight, FountainWater,
        FoliageLight, CofferCeiling,
        // Empire State lobby and entrance
        MarbleRose, DecoMural, Flag,
        // Empire State 80th floor
        SepiaPhoto,
        // The horizon: rivers and harbour, far land, Central Park
        FarWater, FarLand, FarPark,
        // Empire State 102nd floor
        CityMap,
    }

    /// <summary>
    /// Builds and caches every URP material the world uses, from the Poly Haven texture sets plus
    /// generated textures. Materials are assets under Assets/Game/Generated/Materials.
    /// </summary>
    public static class MaterialLibrary
    {
        public const string GeneratedRoot = "Assets/Game/Generated";
        public const string MaterialFolder = GeneratedRoot + "/Materials";
        const string TextureRoot = "Assets/ThirdParty/PolyHaven/Textures";
        const string PalettePath = "Assets/Game/Settings/Palette.asset";

        static readonly Dictionary<Mat, Material> cache = new Dictionary<Mat, Material>();
        static Palette palette;

        public static Palette Palette
        {
            get
            {
                if (palette != null) return palette;
                palette = AssetDatabase.LoadAssetAtPath<Palette>(PalettePath);
                if (palette == null)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(PalettePath));
                    palette = ScriptableObject.CreateInstance<Palette>();
                    AssetDatabase.CreateAsset(palette, PalettePath);
                }
                return palette;
            }
        }

        public static Material Get(Mat id)
        {
            if (cache.TryGetValue(id, out var cached) && cached != null) return cached;
            var material = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/{id}.mat");
            if (material == null) material = Create(id);
            cache[id] = material;
            return material;
        }

        public static Material[] Get(IList<Mat> ids)
        {
            var result = new Material[ids.Count];
            for (int i = 0; i < ids.Count; i++) result[i] = Get(ids[i]);
            return result;
        }

        /// <summary>Regenerates every material and generated texture from scratch.</summary>
        public static void RebuildAll()
        {
            cache.Clear();
            foreach (Mat id in System.Enum.GetValues(typeof(Mat)))
            {
                AssetDatabase.DeleteAsset($"{MaterialFolder}/{id}.mat");
                Get(id);
            }
            AssetDatabase.SaveAssets();
        }

        static Material Create(Mat id)
        {
            var p = Palette;
            Material m;
            switch (id)
            {
                case Mat.Asphalt: m = Pbr("asphalt_02", new Color(0.78f, 0.78f, 0.8f)); break;
                case Mat.Sidewalk: m = Pbr("concrete_pavement", new Color(0.92f, 0.9f, 0.86f)); break;
                case Mat.Curb: m = Pbr("granite_tile", new Color(0.85f, 0.85f, 0.85f)); break;
                case Mat.Roof: m = Pbr("asphalt_02", new Color(0.42f, 0.4f, 0.4f)); break;
                case Mat.RoadPaint: m = Solid(p.roadPaint, 0.35f); break;

                case Mat.BrickRed: m = Pbr("red_brick_03", Color.white); break;
                case Mat.BrickBrown: m = Pbr("brick_wall_02", new Color(0.92f, 0.86f, 0.8f)); break;
                case Mat.Sandstone: m = Pbr("white_sandstone_bricks", new Color(0.95f, 0.9f, 0.82f)); break;
                case Mat.ConcreteFacade: m = Pbr("concrete_tile_facade", new Color(0.9f, 0.88f, 0.85f)); break;
                case Mat.StoneTrim: m = Pbr("white_sandstone_bricks", new Color(1f, 0.96f, 0.88f)); break;
                case Mat.DarkTrim: m = Solid(new Color(0.11f, 0.1f, 0.1f), 0.45f, 0.2f); break;
                case Mat.Steel: m = Solid(new Color(0.3f, 0.3f, 0.31f), 0.45f, 0.8f); break;
                case Mat.WaterTowerWood: m = Solid(p.waterTowerWood, 0.15f); break;

                case Mat.CurtainBlue:
                    m = Curtain("curtain_blue", p.curtainGlass, new Color(0.2f, 0.24f, 0.28f), 0.16f, 31);
                    break;
                case Mat.CurtainBronze:
                    m = Curtain("curtain_bronze", new Color(0.36f, 0.3f, 0.24f), new Color(0.22f, 0.18f, 0.14f), 0.14f, 57);
                    break;

                case Mat.Window:
                {
                    var tex = ProceduralTextures.Window("window_dark", p.windowGlass * 1.6f, p.windowGlass * 0.8f, false, out _);
                    m = AlbedoSmooth(tex, Color.white, 0.3f);
                    break;
                }
                case Mat.WindowLitWarm:
                {
                    var tex = ProceduralTextures.Window("window_warm", new Color(1f, 0.86f, 0.62f), new Color(0.62f, 0.42f, 0.26f), true, out var e);
                    m = AlbedoSmooth(tex, Color.white, 0f);
                    Emit(m, e, p.windowGlow, 1.6f);
                    break;
                }
                case Mat.WindowLitCool:
                {
                    var tex = ProceduralTextures.Window("window_cool", new Color(0.9f, 0.94f, 1f), new Color(0.5f, 0.55f, 0.6f), true, out var e);
                    m = AlbedoSmooth(tex, Color.white, 0f);
                    Emit(m, e, Color.white, 1.3f);
                    break;
                }
                case Mat.Storefront:
                {
                    var tex = ProceduralTextures.Storefront(out var e);
                    m = AlbedoSmooth(tex, Color.white, 0f);
                    Emit(m, e, p.windowGlow, 2.2f);
                    break;
                }

                case Mat.FarBrick: m = Far("far_brick", p.farBrick, 0.45f, 0.14f, 1); break;
                case Mat.FarStone: m = Far("far_stone", p.farStone, 0.4f, 0.12f, 2); break;
                case Mat.FarGrey: m = Far("far_grey", p.farGrey, 0.55f, 0.16f, 3); break;
                case Mat.FarGlass: m = Far("far_glass", p.curtainGlass * 0.8f, 0.92f, 0.2f, 4); break;

                case Mat.Marble: m = Pbr("marble_01", Color.white, smoothScale: 1.2f); break;
                case Mat.MarbleDark: m = Pbr("marble_01", new Color(0.18f, 0.17f, 0.17f), smoothScale: 1.2f); break;
                case Mat.Parquet: m = Pbr("herringbone_parquet", Color.white); break;
                case Mat.Plaster: m = Pbr("grey_plaster", new Color(0.95f, 0.92f, 0.87f)); break;
                case Mat.Leather: m = Pbr("fabric_leather_02", new Color(0.35f, 0.22f, 0.15f)); break;
                case Mat.Bronze: m = Solid(new Color(0.24f, 0.17f, 0.11f), 0.6f, 0.9f); break;
                case Mat.Gold: m = Solid(p.brass, 0.75f, 1f); break;
                case Mat.BrushedSteel: m = Solid(new Color(0.62f, 0.62f, 0.63f), 0.6f, 1f); break;
                case Mat.Black: m = Solid(new Color(0.02f, 0.02f, 0.02f), 0.2f); break;
                case Mat.ClearGlass:
                    m = Solid(new Color(0.75f, 0.85f, 0.9f, 0.12f), 0.97f);
                    m.SetFloat("_Surface", 1f);
                    m.SetFloat("_Blend", 0f);
                    m.SetFloat("_BlendModePreserveSpecular", 0f);
                    m.SetFloat("_Cull", 0f);
                    break;
                case Mat.LampGlow:
                    m = Solid(new Color(1f, 0.9f, 0.75f), 0.5f);
                    m.SetColor("_EmissionColor", new Color(1f, 0.82f, 0.6f) * 3f);
                    break;
                case Mat.WarmLight:
                    m = Solid(new Color(1f, 0.92f, 0.8f), 0.5f);
                    m.SetColor("_EmissionColor", new Color(1f, 0.78f, 0.5f) * 1.5f);
                    break;

                case Mat.Suit: m = Solid(p.suit, 0.32f); break;
                case Mat.Shirt: m = Solid(p.shirt, 0.25f); break;
                case Mat.Tie: m = Solid(p.tie, 0.55f); break;
                case Mat.Skin: m = Solid(p.skin, 0.35f); break;
                case Mat.Hair: m = Solid(p.hair, 0.3f); break;
                case Mat.Shoes: m = Solid(p.shoes, 0.85f); break;

                case Mat.RoadPaintYellow: m = Solid(new Color(0.93f, 0.72f, 0.18f), 0.35f); break;
                case Mat.SafetyOrange: m = Solid(new Color(0.95f, 0.38f, 0.06f), 0.45f); break;
                case Mat.SafetyWhite: m = Solid(new Color(0.92f, 0.92f, 0.9f), 0.45f); break;

                case Mat.Limestone: m = Solid(new Color(0.86f, 0.8f, 0.7f), 0.25f); break;
                case Mat.StainlessCrown: m = Solid(new Color(0.78f, 0.79f, 0.8f), 0.75f, 0.9f); break;
                case Mat.CrownLight:
                    m = Solid(new Color(1f, 0.93f, 0.82f), 0.5f);
                    m.SetColor("_EmissionColor", new Color(1f, 0.86f, 0.66f) * 2.5f);
                    break;
                case Mat.SpireLight:
                    m = Solid(Color.white, 0.5f);
                    m.SetColor("_EmissionColor", Color.white * 3f);
                    break;
                case Mat.FarSlate: m = Solid(new Color(0.18f, 0.19f, 0.2f), 0.3f); break;
                case Mat.FarCopper: m = Solid(new Color(0.32f, 0.45f, 0.4f), 0.3f); break;
                case Mat.LimestoneFlood:
                    m = Solid(new Color(0.86f, 0.8f, 0.7f), 0.25f);
                    m.SetColor("_EmissionColor", new Color(1f, 0.86f, 0.66f) * 0.3f);
                    break;
                case Mat.LimestoneWash:
                    m = Solid(new Color(0.86f, 0.8f, 0.7f), 0.25f);
                    m.SetColor("_EmissionColor", new Color(1f, 0.84f, 0.6f) * 0.6f);
                    break;

                case Mat.InteriorWindow:
                    m = new Material(Shader.Find("NycGame/InteriorWindow"));
                    m.SetTexture("_Rooms", InteriorAtlas.Rooms());
                    m.SetTexture("_Palette", InteriorAtlas.Palette());
                    var people = AssetDatabase.LoadAssetAtPath<Texture2D>(PeopleAtlasBuilder.Path);
                    if (people != null) m.SetTexture("_People", people);
                    break;
                case Mat.SignBoard:
                {
                    var signs = InteriorAtlas.Signs();
                    m = Solid(Color.white, 0.3f);
                    m.SetTexture("_BaseMap", signs);
                    Emit(m, signs, Color.white, 0.9f);
                    break;
                }
                case Mat.Mural:
                    m = Solid(Color.white, 0.1f);
                    m.SetTexture("_BaseMap", InteriorAtlas.Murals());
                    break;
                case Mat.Gate: m = Solid(new Color(0.42f, 0.43f, 0.44f), 0.35f, 0.6f); break;
                case Mat.Awning0: m = Solid(new Color(0.12f, 0.28f, 0.16f), 0.15f); break;
                case Mat.Awning1: m = Solid(new Color(0.45f, 0.08f, 0.07f), 0.15f); break;
                case Mat.Awning2: m = Solid(new Color(0.08f, 0.12f, 0.3f), 0.15f); break;
                case Mat.Awning3: m = Solid(new Color(0.06f, 0.06f, 0.06f), 0.15f); break;
                case Mat.Awning4: m = Solid(new Color(0.55f, 0.36f, 0.08f), 0.15f); break;
                case Mat.Awning5: m = Solid(new Color(0.32f, 0.1f, 0.22f), 0.15f); break;
                case Mat.FarFacade:
                    m = new Material(Shader.Find("NycGame/FarFacade"));
                    m.SetColor("_LitColor", p.windowGlow * 0.9f);
                    break;
                case Mat.AviationLight: m = new Material(Shader.Find("NycGame/AviationLight")); break;
                case Mat.MarbleBlack: m = Tiled(ProceduralTextures.Marble("marble_black", ProceduralTextures.BlackStone, ProceduralTextures.BlackVein, 0.85f, 11), 1.2f, 1.2f); break;
                case Mat.MarbleWhite: m = Tiled(ProceduralTextures.Marble("marble_white", ProceduralTextures.WhiteStone, ProceduralTextures.WhiteVein, 0.8f, 23), 1.2f, 1.2f); break;
                case Mat.MarbleChecker: m = Tiled(ProceduralTextures.MarbleChecker(), 1.2f, 1.2f); break;
                case Mat.MarbleRose: m = Tiled(ProceduralTextures.Marble("marble_rose", ProceduralTextures.RoseStone, ProceduralTextures.RoseVein, 0.85f, 37), 1.5f, 1.5f); break;
                case Mat.DecoMural: m = AlbedoSmooth(ProceduralTextures.DecoMural(), Color.white, 0.6f); break;
                case Mat.SepiaPhoto: m = AlbedoSmooth(ProceduralTextures.SepiaPhotos(), Color.white, 0.25f); break;
                case Mat.CityMap:
                {
                    var map = ProceduralTextures.CityMap(WorldBuilder.Layout.CreateGrid());
                    var saved = TextureTools.Save(map.GetPixels(), map.width, map.height, $"{ProceduralTextures.Folder}/city_map.png", TextureTools.Kind.Color, 1024, 512);
                    Object.DestroyImmediate(map);
                    m = AlbedoSmooth(saved, Color.white, 0f);
                    break;
                }
                case Mat.Flag:
                    m = AlbedoSmooth(ProceduralTextures.Flag(), Color.white, 0f);
                    m.SetFloat("_Cull", 0f);
                    break;
                case Mat.WalnutPanel: m = Tiled(ProceduralTextures.WalnutPanel(), 1.2f, 2.4f); break;
                case Mat.WalnutParquet: m = Pbr("herringbone_parquet", new Color(0.62f, 0.45f, 0.33f)); break;
                case Mat.DecoFan: m = AlbedoSmooth(ProceduralTextures.DecoFan(), Color.white, 0.7f); break;
                case Mat.DecoRug: m = AlbedoSmooth(ProceduralTextures.DecoRug(), Color.white, 0f); break;
                case Mat.Brass: m = Solid(new Color(0.78f, 0.6f, 0.3f), 0.8f, 1f); break;
                case Mat.Lacquer: m = Solid(new Color(0.015f, 0.015f, 0.017f), 0.9f); break;
                case Mat.VelvetEmerald: m = Solid(new Color(0.04f, 0.2f, 0.13f), 0.25f); break;
                case Mat.VelvetWine: m = Solid(new Color(0.28f, 0.03f, 0.07f), 0.25f); break;
                case Mat.SmokedMirror: m = Solid(new Color(0.22f, 0.22f, 0.23f), 0.95f, 1f); break;
                case Mat.Boxwood: m = Solid(new Color(0.1f, 0.22f, 0.08f), 0.15f); break;
                case Mat.BottleGlass: m = Solid(new Color(0.06f, 0.16f, 0.08f), 0.92f); break;
                case Mat.GlassShelfLight:
                    m = Solid(new Color(1f, 0.93f, 0.8f), 0.9f);
                    m.SetColor("_EmissionColor", new Color(1f, 0.8f, 0.55f) * 1.2f);
                    break;
                case Mat.CrystalGlow:
                    m = Solid(new Color(1f, 0.97f, 0.92f), 0.95f);
                    m.SetColor("_EmissionColor", new Color(1f, 0.88f, 0.7f) * 2f);
                    break;
                case Mat.LanternGlow:
                    m = Solid(new Color(1f, 0.85f, 0.6f), 0.6f);
                    m.SetColor("_EmissionColor", new Color(1f, 0.75f, 0.45f) * 2.2f);
                    break;
                case Mat.LampShade:
                    m = Solid(new Color(0.95f, 0.9f, 0.8f), 0.2f);
                    m.SetColor("_EmissionColor", new Color(1f, 0.82f, 0.6f) * 0.8f);
                    m.SetFloat("_Cull", 0f);
                    break;
                case Mat.SubwayTile: m = Tiled(ProceduralTextures.SubwayTile(), 0.3f, 0.3f); break;
                case Mat.PaintSage: m = Solid(new Color(0.4f, 0.48f, 0.38f), 0.2f); break;
                case Mat.PaintBlush: m = Solid(new Color(0.9f, 0.72f, 0.7f), 0.2f); break;
                case Mat.Chalkboard: m = AlbedoSmooth(ProceduralTextures.Chalkboard(), Color.white, 0f); break;
                case Mat.PaintCream: m = Solid(new Color(0.86f, 0.81f, 0.7f), 0.2f); break;
                // Shop interiors have no reflection probe, so a real (metallic) mirror would render black.
                case Mat.MirrorSilver: m = Solid(new Color(0.66f, 0.68f, 0.7f), 0.92f); break;
                case Mat.Foliage: m = Solid(new Color(0.17f, 0.3f, 0.1f), 0.12f); break;
                case Mat.FoliageDark: m = Solid(new Color(0.11f, 0.22f, 0.08f), 0.12f); break;
                case Mat.Conifer: m = Solid(new Color(0.04f, 0.15f, 0.07f), 0.15f); break;
                case Mat.Bark: m = Solid(new Color(0.2f, 0.15f, 0.11f), 0.1f); break;
                case Mat.CastIron: m = Solid(new Color(0.05f, 0.055f, 0.05f), 0.35f, 0.4f); break;
                case Mat.KioskGreen: m = Solid(new Color(0.06f, 0.22f, 0.14f), 0.45f); break;
                // Night only: lit with the ripple like the floodlights.
                case Mat.FairyLight:
                    m = Solid(new Color(1f, 0.85f, 0.6f), 0.6f);
                    m.SetColor("_EmissionColor", new Color(1f, 0.78f, 0.45f) * 3.6f);
                    break;
                case Mat.PoolLight:
                    m = Solid(new Color(0.8f, 0.92f, 1f), 0.8f);
                    m.SetColor("_EmissionColor", new Color(0.55f, 0.85f, 1f) * 1.8f);
                    break;
                case Mat.FountainWater: m = Tiled(ProceduralTextures.Water(), 1.2f, 1.2f); break;
                case Mat.FoliageLight: m = Solid(new Color(0.27f, 0.42f, 0.14f), 0.12f); break;
                // The lobby lights hang below the coffer beams, so the coffers glow softly on their own.
                case Mat.CofferCeiling:
                    m = Solid(new Color(0.86f, 0.81f, 0.7f), 0.2f);
                    m.SetColor("_EmissionColor", new Color(1f, 0.9f, 0.75f) * 0.2f);
                    break;
                case Mat.FarWater: m = Solid(new Color(0.07f, 0.11f, 0.13f), 0.9f); break;
                case Mat.FarLand: m = Solid(new Color(0.27f, 0.27f, 0.26f), 0.1f); break;
                case Mat.FarPark: m = Solid(new Color(0.15f, 0.25f, 0.09f), 0.05f); break;
                default: m = Solid(Color.magenta, 0.5f); break;
            }

            m.name = id.ToString();
            m.enableInstancing = true;
            if (m.shader.name == "Universal Render Pipeline/Lit") Finish(m);
            Directory.CreateDirectory(MaterialFolder);
            AssetDatabase.CreateAsset(m, $"{MaterialFolder}/{id}.mat");
            return m;
        }

        // ---------- material recipes ----------

        public static Material NewLit()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            return new Material(shader);
        }

        static Material Solid(Color color, float smoothness, float metallic = 0f)
        {
            var m = NewLit();
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            return m;
        }

        /// <summary>Poly Haven texture set: diffuse, OpenGL normal, roughness converted to URP smoothness.</summary>
        static Material Pbr(string id, Color tint, float smoothScale = 1f)
        {
            string dir = $"{TextureRoot}/{id}";
            string diff = $"{dir}/{id}_diff.jpg", nor = $"{dir}/{id}_nor.jpg", rough = $"{dir}/{id}_rough.jpg";
            TextureTools.Configure(diff, TextureTools.Kind.Color, 2048, 1024);
            TextureTools.Configure(nor, TextureTools.Kind.Normal, 2048, 1024);

            string msPath = $"{ProceduralTextures.Folder}/{id}_ms.png";
            var ms = AssetDatabase.LoadAssetAtPath<Texture2D>(msPath) ?? TextureTools.BuildMetalSmoothness(rough, null, msPath, 1024);

            var m = NewLit();
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(diff));
            m.SetColor("_BaseColor", tint);
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(nor));
            m.SetFloat("_BumpScale", 1f);
            m.SetTexture("_MetallicGlossMap", ms);
            m.SetFloat("_Smoothness", Mathf.Clamp01(0.85f * smoothScale));
            return m;
        }

        static Material AlbedoSmooth(Texture2D tex, Color tint, float metallic)
        {
            var m = NewLit();
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_SmoothnessTextureChannel", 1f);
            m.SetFloat("_Smoothness", 1f);
            m.SetFloat("_Metallic", metallic);
            return m;
        }

        /// <summary><see cref="AlbedoSmooth"/> repeated every <paramref name="width"/> by <paramref name="height"/> metres on metric UVs.</summary>
        static Material Tiled(Texture2D tex, float width, float height)
        {
            var m = AlbedoSmooth(tex, Color.white, 0f);
            m.SetTextureScale("_BaseMap", new Vector2(1f / width, 1f / height));
            return m;
        }

        static void Emit(Material m, Texture2D map, Color color, float intensity)
        {
            m.SetTexture("_EmissionMap", map);
            m.SetColor("_EmissionColor", color * intensity);
        }

        static Material Curtain(string name, Color glass, Color spandrel, float lit, int seed)
        {
            var tex = ProceduralTextures.CurtainWall(name, glass, spandrel, lit, seed, out var e);
            var m = AlbedoSmooth(tex, Color.white, 0.45f);
            Emit(m, e, Color.white, 1.4f);
            // Atlas covers 8 bays x 8 floors at 1.5 m x 3.6 m; meshes use metric UVs.
            m.SetTextureScale("_BaseMap", new Vector2(1f / 12f, 1f / 28.8f));
            return m;
        }

        static Material Far(string name, Color wall, float windowWidth, float lit, int seed)
        {
            var tex = ProceduralTextures.FarFacade(name, wall, windowWidth, lit, seed, out var e);
            var m = AlbedoSmooth(tex, Color.white, 0f);
            Emit(m, e, Color.white, 1.5f);
            // Atlas covers 8 bays x 8 floors at 3 m x 3.5 m; meshes use metric UVs.
            m.SetTextureScale("_BaseMap", new Vector2(1f / 24f, 1f / 28f));
            return m;
        }

        /// <summary>
        /// Sets URP keywords. URP keeps _EMISSION only for materials flagged realtime or baked emissive
        /// (it recomputes this on every import), and a new material is flagged EmissiveIsBlack, so glowing
        /// materials are flagged realtime emissive first. The project bakes no GI, so the flag costs nothing.
        /// </summary>
        public static void Finish(Material m)
        {
            bool glows = (m.HasProperty("_EmissionColor") && m.GetColor("_EmissionColor").maxColorComponent > 0f)
                || (m.HasProperty("_EmissionMap") && m.GetTexture("_EmissionMap") != null);
            if (glows) m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            BaseShaderGUI.SetMaterialKeywords(m, LitGUI.SetMaterialKeywords);
        }

        /// <summary>Re-applies <see cref="Finish"/> to every generated Lit material in place, keeping asset GUIDs.</summary>
        public static void RefinishAll()
        {
            foreach (Mat id in System.Enum.GetValues(typeof(Mat)))
            {
                var m = Get(id);
                if (m.shader.name != "Universal Render Pipeline/Lit") continue;
                Finish(m);
                EditorUtility.SetDirty(m);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
