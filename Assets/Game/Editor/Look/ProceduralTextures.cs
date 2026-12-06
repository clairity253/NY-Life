using System.Collections.Generic;
using System.Linq;
using NycGame.City;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Generates the textures no free asset provides well: windows, storefronts, curtain walls and the
    /// distant-skyline facades. Color textures carry smoothness in alpha.
    /// </summary>
    public static class ProceduralTextures
    {
        public const string Folder = "Assets/Game/Generated/Textures";

        static readonly Color Frame = new Color(0.82f, 0.8f, 0.75f, 0.35f);
        static readonly Color DarkFrame = new Color(0.07f, 0.07f, 0.075f, 0.55f);

        /// <summary>Double-hung window: painted frame, central meeting rail, dark reflective glass.</summary>
        public static Texture2D Window(string name, Color glassTop, Color glassBottom, bool lit, out Texture2D emission)
        {
            const int w = 128, h = 256;
            var color = new Color[w * h];
            var emit = new Color[w * h];
            var rng = new System.Random(name.GetHashCode());
            float blinds = lit ? (float)rng.NextDouble() * 0.35f : 0f;

            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w, v = (y + 0.5f) / h;
                bool frame = u < 0.07f || u > 0.93f || v < 0.05f || v > 0.95f || Mathf.Abs(v - 0.53f) < 0.025f || Mathf.Abs(u - 0.5f) < 0.012f;
                Color c, e = Color.black;
                if (frame) c = Frame;
                else
                {
                    c = Color.Lerp(glassBottom, glassTop, v);
                    if (lit && v > 1f - blinds)
                    {
                        float slat = Mathf.Repeat(v * 60f, 1f) < 0.25f ? 0.85f : 1f;
                        c = new Color(0.95f, 0.88f, 0.74f) * slat;
                    }
                    c.a = 0.93f;
                    if (lit) e = c;
                }
                color[y * w + x] = c;
                emit[y * w + x] = new Color(e.r, e.g, e.b, 1f);
            }

            var tex = TextureTools.Save(color, w, h, $"{Folder}/{name}.png", TextureTools.Kind.Color, 256, 256);
            emission = lit ? TextureTools.Save(emit, w, h, $"{Folder}/{name}_e.png", TextureTools.Kind.Color, 256, 256) : null;
            return tex;
        }

        /// <summary>Shop window: dark metal frame, transom, warmly lit interior with shelves.</summary>
        public static Texture2D Storefront(out Texture2D emission)
        {
            const int s = 256;
            var color = new Color[s * s];
            var emit = new Color[s * s];
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float u = (x + 0.5f) / s, v = (y + 0.5f) / s;
                bool frame = u < 0.035f || u > 0.965f || v < 0.12f || v > 0.97f || Mathf.Abs(v - 0.78f) < 0.015f || Mathf.Abs(u - 0.5f) < 0.01f;
                Color c, e = Color.black;
                if (frame) c = DarkFrame;
                else if (v > 0.78f)
                {
                    c = new Color(0.9f, 0.82f, 0.66f, 0.9f);
                    e = c * 0.8f;
                }
                else
                {
                    float shelf = Mathf.Repeat(v * 6f, 1f) < 0.06f ? 0.55f : 1f;
                    float vignette = 1f - Mathf.Pow(Mathf.Abs(u - 0.5f) * 2f, 3f) * 0.4f;
                    var interior = Color.Lerp(new Color(0.55f, 0.36f, 0.22f), new Color(1f, 0.82f, 0.58f), v) * shelf * vignette;
                    c = new Color(interior.r, interior.g, interior.b, 0.93f);
                    e = c;
                }
                color[y * s + x] = c;
                emit[y * s + x] = new Color(e.r, e.g, e.b, 1f);
            }
            var tex = TextureTools.Save(color, s, s, $"{Folder}/storefront.png", TextureTools.Kind.Color, 256, 256);
            emission = TextureTools.Save(emit, s, s, $"{Folder}/storefront_e.png", TextureTools.Kind.Color, 256, 256);
            return tex;
        }

        /// <summary>
        /// Curtain wall atlas of 8 bays x 8 floors. Each cell is glass with a spandrel panel at its base;
        /// a random share of cells glow as lit offices.
        /// </summary>
        public static Texture2D CurtainWall(string name, Color glass, Color spandrel, float litShare, int seed, out Texture2D emission)
        {
            const int s = 1024, cells = 8, cell = s / cells;
            var color = new Color[s * s];
            var emit = new Color[s * s];
            var rng = new System.Random(seed);
            var lit = new bool[cells, cells];
            var warm = new bool[cells, cells];
            for (int cy = 0; cy < cells; cy++)
            for (int cx = 0; cx < cells; cx++)
            {
                lit[cx, cy] = rng.NextDouble() < litShare;
                warm[cx, cy] = rng.NextDouble() < 0.6;
            }

            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                int cx = x / cell, cy = y / cell;
                float u = (x % cell + 0.5f) / cell, v = (y % cell + 0.5f) / cell;
                bool mullion = u < 0.03f || u > 0.97f;
                bool transom = v < 0.02f || Mathf.Abs(v - 0.28f) < 0.012f;
                Color c, e = Color.black;
                if (mullion || transom) c = new Color(0.16f, 0.17f, 0.18f, 0.6f);
                else if (v < 0.28f) c = new Color(spandrel.r, spandrel.g, spandrel.b, 0.75f);
                else
                {
                    float streak = Mathf.PerlinNoise(x * 0.004f + seed, y * 0.02f) * 0.12f;
                    c = Color.Lerp(glass * 0.75f, glass * 1.15f, (v - 0.28f) / 0.72f) + new Color(streak, streak, streak) * 0.3f;
                    c.a = 0.96f;
                    if (lit[cx, cy])
                    {
                        var interior = warm[cx, cy] ? new Color(1f, 0.82f, 0.56f) : new Color(0.85f, 0.92f, 1f);
                        float ceiling = Mathf.Lerp(0.55f, 1f, (v - 0.28f) / 0.72f);
                        e = interior * ceiling;
                        c = Color.Lerp(c, e, 0.6f);
                        c.a = 0.9f;
                    }
                }
                color[y * s + x] = c;
                emit[y * s + x] = new Color(e.r, e.g, e.b, 1f);
            }
            var tex = TextureTools.Save(color, s, s, $"{Folder}/{name}.png", TextureTools.Kind.Color, 1024, 1024);
            emission = TextureTools.Save(emit, s, s, $"{Folder}/{name}_e.png", TextureTools.Kind.Color, 1024, 512);
            return tex;
        }

        /// <summary>Distant-building facade atlas, 8 bays x 8 floors: tinted wall, punched windows, some lit.</summary>
        public static Texture2D FarFacade(string name, Color wall, float windowWidth, float litShare, int seed, out Texture2D emission)
        {
            const int s = 512, cells = 8, cell = s / cells;
            var color = new Color[s * s];
            var emit = new Color[s * s];
            var rng = new System.Random(seed);
            var lit = new float[cells, cells];
            for (int cy = 0; cy < cells; cy++)
            for (int cx = 0; cx < cells; cx++)
                lit[cx, cy] = rng.NextDouble() < litShare ? 0.6f + 0.4f * (float)rng.NextDouble() : 0f;

            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                int cx = x / cell, cy = y / cell;
                float u = (x % cell + 0.5f) / cell, v = (y % cell + 0.5f) / cell;
                float noise = (Mathf.PerlinNoise(x * 0.05f + seed, y * 0.05f) - 0.5f) * 0.12f;
                bool window = Mathf.Abs(u - 0.5f) < windowWidth * 0.5f && v > 0.25f && v < 0.85f;
                Color c, e = Color.black;
                if (window)
                {
                    c = new Color(0.07f, 0.085f, 0.1f, 0.9f);
                    if (lit[cx, cy] > 0f)
                    {
                        e = new Color(1f, 0.8f, 0.55f) * lit[cx, cy];
                        c = new Color(e.r, e.g, e.b, 0.8f);
                    }
                }
                else c = new Color(wall.r + noise, wall.g + noise, wall.b + noise, 0.15f);
                color[y * s + x] = c;
                emit[y * s + x] = new Color(e.r, e.g, e.b, 1f);
            }
            var tex = TextureTools.Save(color, s, s, $"{Folder}/{name}.png", TextureTools.Kind.Color, 512, 512);
            emission = TextureTools.Save(emit, s, s, $"{Folder}/{name}_e.png", TextureTools.Kind.Color, 512, 256);
            return tex;
        }

        public static readonly Color BlackStone = new Color(0.05f, 0.05f, 0.055f), BlackVein = new Color(0.8f, 0.8f, 0.78f);
        public static readonly Color WhiteStone = new Color(0.9f, 0.89f, 0.86f), WhiteVein = new Color(0.45f, 0.45f, 0.47f);
        public static readonly Color RoseStone = new Color(0.52f, 0.3f, 0.22f), RoseVein = new Color(0.86f, 0.74f, 0.62f);

        /// <summary>Polished marble slab: base colour with soft clouding, thin veins and a grout line at the edges; smoothness in alpha.</summary>
        public static Texture2D Marble(string name, Color stone, Color vein, float smoothness, int seed)
        {
            const int s = 512;
            var color = new Color[s * s];
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
                color[y * s + x] = MarblePixel(x, y, s, stone, vein, smoothness, seed);
            return TextureTools.Save(color, s, s, $"{Folder}/{name}.png", TextureTools.Kind.Color, 512, 512);
        }

        /// <summary>Black and white marble checkerboard: one texture is 2 x 2 tiles (1.2 m at metric UVs).</summary>
        public static Texture2D MarbleChecker()
        {
            const int s = 512, half = s / 2;
            var color = new Color[s * s];
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                bool dark = (x < half) == (y < half);
                color[y * s + x] = dark
                    ? MarblePixel(x % half, y % half, half, BlackStone, BlackVein, 0.85f, 11 + x / half)
                    : MarblePixel(x % half, y % half, half, WhiteStone, WhiteVein, 0.8f, 23 + y / half);
            }
            return TextureTools.Save(color, s, s, $"{Folder}/marble_checker.png", TextureTools.Kind.Color, 512, 512);
        }

        static Color MarblePixel(int x, int y, int s, Color stone, Color vein, float smoothness, int seed)
        {
            float u = (x + 0.5f) / s, v = (y + 0.5f) / s;
            // Veins run diagonally, wander a little and fade in and out, with fainter cross-veins.
            float warp = (Fbm(u * 4f + seed, v * 4f) - 0.5f) * 0.9f + (Fbm(u * 14f, v * 14f + seed) - 0.5f) * 0.12f;
            float main = Mathf.Pow(1f - Mathf.Abs(Mathf.Sin((u * 1.3f + v * 0.8f + warp) * Mathf.PI * 2.2f)), 30f);
            main *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.38f, 0.62f, Fbm(u * 3f + 11f, v * 3f + seed)));
            float cross = Mathf.Pow(1f - Mathf.Abs(Mathf.Sin((u * 0.4f - v * 1.1f + warp * 1.6f) * Mathf.PI * 5f)), 60f) * 0.35f;
            float veins = Mathf.Max(main, cross);
            float cloud = (Fbm(u * 6f, v * 6f + seed) - 0.5f) * 0.12f;
            var c = Color.Lerp(stone + new Color(cloud, cloud, cloud), vein, veins * 0.7f);
            bool grout = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v)) < 0.004f;
            if (grout) c *= 0.6f;
            c.a = grout ? 0.3f : smoothness;
            return c;
        }

        static float Fbm(float x, float y)
        {
            float sum = 0f, amp = 0.5f, freq = 1f;
            for (int i = 0; i < 4; i++) { sum += Mathf.PerlinNoise(x * freq, y * freq) * amp; amp *= 0.5f; freq *= 2f; }
            return sum;
        }

        /// <summary>Walnut panelling 1.2 m wide by 2.4 m tall: four vertical boards with grain and a dado moulding at 0.9 m.</summary>
        public static Texture2D WalnutPanel()
        {
            const int w = 256, h = 512;
            var walnut = new Color(0.27f, 0.16f, 0.1f);
            var color = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w, v = (y + 0.5f) / h;
                int board = Mathf.FloorToInt(u * 4f);
                float bu = u * 4f - board;
                float grain = Mathf.PerlinNoise(bu * 3f + board * 7.3f, v * 40f) * 0.5f + Mathf.PerlinNoise(bu * 20f + board, v * 4f) * 0.5f;
                bool seam = bu < 0.015f || bu > 0.985f;
                bool moulding = Mathf.Abs(v - 0.375f) < 0.01f;
                var c = walnut * (0.8f + grain * 0.4f);
                if (seam) c = walnut * 0.45f;
                if (moulding) c = walnut * 1.35f;
                c.a = seam ? 0.2f : 0.55f;
                color[y * w + x] = c;
            }
            return TextureTools.Save(color, w, h, $"{Folder}/walnut_panel.png", TextureTools.Kind.Color, 512, 512);
        }

        /// <summary>White glazed subway tiles (15 x 7.5 cm, running bond) with grey grout; the texture spans 30 cm.</summary>
        public static Texture2D SubwayTile()
        {
            const int size = 256;
            var tile = new Color(0.93f, 0.93f, 0.9f);
            var grout = new Color(0.62f, 0.61f, 0.58f);
            var color = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
                int row = Mathf.FloorToInt(v * 4f);
                float tu = Mathf.Repeat(u * 2f + (row % 2) * 0.5f, 1f), tv = v * 4f - row;
                float edge = Mathf.Min(Mathf.Min(tu, 1f - tu) * 2f, Mathf.Min(tv, 1f - tv));
                Color c;
                if (edge < 0.03f) { c = grout; c.a = 0.1f; }
                else
                {
                    c = tile * (0.97f + 0.03f * Mathf.PerlinNoise(x * 0.05f + row, y * 0.05f)) * Mathf.Lerp(0.9f, 1f, Mathf.InverseLerp(0.03f, 0.1f, edge));
                    c.a = 0.85f;
                }
                color[y * size + x] = c;
            }
            return TextureTools.Save(color, size, size, $"{Folder}/subway_tile.png", TextureTools.Kind.Color, 256, 256);
        }

        /// <summary>Tileable teal water with soft ripple highlights; alpha is smoothness (glossy).</summary>
        public static Texture2D Water()
        {
            const int size = 256;
            var deep = new Color(0.08f, 0.26f, 0.3f);
            var crest = new Color(0.45f, 0.68f, 0.7f);
            var color = new Color[size * size];
            float Tau(float t) => t * Mathf.PI * 2f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (float)x / size, v = (float)y / size;
                float w = Mathf.Sin(Tau(u * 3f + Mathf.Sin(Tau(v * 2f)) * 0.15f))
                        + Mathf.Sin(Tau(v * 4f + Mathf.Sin(Tau(u * 1f)) * 0.2f))
                        + 0.5f * Mathf.Sin(Tau(u * 5f + v * 3f));
                float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.2f, 2.4f, w));
                var c = Color.Lerp(deep, crest, k);
                c.a = 0.95f;
                color[y * size + x] = c;
            }
            return TextureTools.Save(color, size, size, $"{Folder}/fountain_water.png", TextureTools.Kind.Color, 256, 256);
        }

        /// <summary>Slate menu board in a walnut frame: a chalk title and rows of chalk "words" with prices on the right.</summary>
        public static Texture2D Chalkboard()
        {
            const int w = 512, h = 256, frame = 10;
            var slate = new Color(0.07f, 0.08f, 0.075f);
            var chalk = new Color(0.86f, 0.85f, 0.8f);
            var wood = new Color(0.27f, 0.16f, 0.1f);
            var strokes = new List<RectInt>();
            var rng = new System.Random(7);
            strokes.Add(new RectInt(w / 2 - 90, h - 52, 180, 14));
            for (int line = 0; line < 6; line++)
            {
                int y = h - 84 - line * 26;
                for (int x = 34; x < w - 150;)
                {
                    int word = 18 + rng.Next(40);
                    strokes.Add(new RectInt(x, y, word, 5));
                    x += word + 10;
                    if (rng.NextDouble() < 0.3) break;
                }
                strokes.Add(new RectInt(w - 84, y, 44, 5));
            }
            var color = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color c;
                if (x < frame || y < frame || x >= w - frame || y >= h - frame) { c = wood * (0.85f + 0.3f * Mathf.PerlinNoise(x * 0.3f, y * 0.02f)); c.a = 0.4f; }
                else
                {
                    float dust = Mathf.PerlinNoise(x * 0.02f, y * 0.03f) * 0.06f;
                    c = slate + new Color(dust, dust, dust);
                    foreach (var s in strokes)
                        if (s.Contains(new Vector2Int(x, y)) && Mathf.PerlinNoise(x * 0.4f, y * 0.9f) > 0.25f) { c = chalk * (0.75f + 0.25f * Mathf.PerlinNoise(x * 0.2f, y)); break; }
                    c.a = 0.12f;
                }
                color[y * w + x] = c;
            }
            return TextureTools.Save(color, w, h, $"{Folder}/chalkboard.png", TextureTools.Kind.Color, 512, 512);
        }

        /// <summary>Gold Art Deco sunburst fan on black, centred on the bottom edge, with a gold border.</summary>
        public static Texture2D DecoFan()
        {
            const int w = 512, h = 256;
            var gold = new Color(0.83f, 0.66f, 0.32f, 0.85f);
            var black = new Color(0.02f, 0.02f, 0.02f, 0.9f);
            var color = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float px = (x + 0.5f) / w * 2f - 1f, py = (y + 0.5f) / h;
                float r = Mathf.Sqrt(px * px + py * py), a = Mathf.Atan2(py, px) / Mathf.PI;
                bool ray = Mathf.Repeat(a * 24f, 1f) < 0.18f && r > 0.18f && r < 0.92f;
                bool arc = Mathf.Abs(r - 0.18f) < 0.012f || Mathf.Abs(r - 0.55f) < 0.008f || Mathf.Abs(r - 0.92f) < 0.012f;
                bool border = x < 6 || x >= w - 6 || y < 6 || y >= h - 6;
                color[y * w + x] = ray || arc || border ? gold : black;
            }
            return TextureTools.Save(color, w, h, $"{Folder}/deco_fan.png", TextureTools.Kind.Color, 512, 512);
        }

        /// <summary>
        /// One panel of the lobby's machine-age ceiling: a gold sun with rays and gear rings on deep blue, a gold border.
        /// Repeats along the hall; alpha is smoothness.
        /// </summary>
        public static Texture2D DecoMural()
        {
            const int s = 512;
            var gold = new Color(0.8f, 0.62f, 0.3f, 0.75f);
            var blue = new Color(0.05f, 0.09f, 0.16f, 0.35f);
            var color = new Color[s * s];
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float px = (x + 0.5f) / s * 2f - 1f, py = (y + 0.5f) / s * 2f - 1f;
                float r = Mathf.Sqrt(px * px + py * py), a = Mathf.Atan2(py, px) / Mathf.PI;
                bool sun = r < 0.16f;
                bool rays = Mathf.Repeat(a * 16f, 1f) < 0.22f && r > 0.22f && r < 0.62f;
                bool teeth = Mathf.Abs(r - 0.74f) < 0.035f && Mathf.Repeat(a * 36f, 1f) < 0.5f;
                bool rings = Mathf.Abs(r - 0.19f) < 0.01f || Mathf.Abs(r - 0.68f) < 0.008f || Mathf.Abs(r - 0.8f) < 0.008f;
                float edge = Mathf.Min(Mathf.Min(x, s - 1 - x), Mathf.Min(y, s - 1 - y));
                bool border = edge < 10 || (edge > 18 && edge < 22);
                float n = (Fbm(px * 3f + 5f, py * 3f) - 0.5f) * 0.05f;
                color[y * s + x] = sun || rays || teeth || rings || border ? gold : blue + new Color(n, n, n, 0f);
            }
            return TextureTools.Save(color, s, s, $"{Folder}/deco_mural.png", TextureTools.Kind.Color, 512, 512);
        }

        /// <summary>
        /// Four sepia photographs of the building going up, 2 x 2 in one texture (cell = column + 2 x row, from the bottom
        /// left): steelworkers resting on a girder high over the city, the steel frame with a derrick, the finished tower
        /// and its mast, and a riveter on a sloping beam. Each has a cream border; alpha is smoothness.
        /// </summary>
        public static Texture2D SepiaPhotos()
        {
            const int s = 512, cell = s / 2;
            var dark = new Color(0.2f, 0.14f, 0.09f);
            var light = new Color(0.86f, 0.77f, 0.6f);
            var cream = new Color(0.93f, 0.9f, 0.82f);
            var color = new Color[s * s];
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                int k = (y / cell) * 2 + x / cell;
                float u = (x % cell + 0.5f) / cell, v = (y % cell + 0.5f) / cell;
                float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                Color c;
                if (edge < 0.05f) c = cream;
                else
                {
                    float pu = (u - 0.05f) / 0.9f, pv = (v - 0.05f) / 0.9f;
                    float d = Vector2.Distance(new Vector2(pu, pv), new Vector2(0.5f, 0.5f)) * 1.4f;
                    float grain = (Fbm(x * 0.35f, y * 0.35f) - 0.5f) * 0.12f;
                    c = Color.Lerp(dark, light, Mathf.Clamp01(Photo(k, pu, pv) * (1f - 0.5f * d * d) + grain));
                }
                c.a = 0.25f;
                color[y * s + x] = c;
            }
            return TextureTools.Save(color, s, s, $"{Folder}/sepia_photos.png", TextureTools.Kind.Color, 512, 512);
        }

        /// <summary>The city from above for the 102nd floor's map table, north up: water, far land, the park, blocks and streets.</summary>
        public static Texture2D CityMap(CityGrid g)
        {
            const int w = 512, h = 768;
            var area = EmpireTopFloorPlan.MapArea(g);
            var streets = g.StreetRects().ToList();
            var water = new Color(0.32f, 0.45f, 0.5f);
            var land = new Color(0.84f, 0.78f, 0.62f);
            var park = new Color(0.48f, 0.6f, 0.38f);
            var block = new Color(0.66f, 0.58f, 0.46f);
            var street = new Color(0.93f, 0.89f, 0.78f);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var p = new Vector2(area.xMin + (x + 0.5f) / w * area.width, area.yMin + (y + 0.5f) / h * area.height);
                Color c;
                switch (HorizonPlan.At(g, p))
                {
                    case HorizonPlan.Surface.Water: c = water; break;
                    case HorizonPlan.Surface.Park: c = park; break;
                    case HorizonPlan.Surface.City: c = streets.Any(r => r.Contains(p)) ? street : block; break;
                    default: c = land; break;
                }
                c.a = 0.3f;
                px[y * w + x] = c;
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "CityMap" };
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        /// <summary>Brightness of photograph <paramref name="k"/> at (u, v), v up: 0 is the darkest print tone.</summary>
        static float Photo(int k, float u, float v)
        {
            float sky = 0.55f + 0.4f * v + (Fbm(u * 4f + k, v * 2f) - 0.5f) * 0.15f;
            var p = new Vector2(u, v);
            switch (k)
            {
                case 0:
                {
                    if (v < PhotoSkyline(u, 0.2f, 3)) return Mathf.Repeat(u * 50f, 1f) < 0.3f ? 0.5f : 0.4f;
                    if (PhotoBox(p, 0f, 0.42f, 1f, 0.47f)) return 0.12f;
                    for (int i = 0; i < 7; i++)
                    {
                        float cu = 0.12f + i * 0.125f;
                        if (PhotoBox(p, cu - 0.025f, 0.47f, cu + 0.025f, 0.56f) || PhotoBox(p, cu - 0.02f, 0.36f, cu + 0.02f, 0.47f)
                            || (p - new Vector2(cu, 0.585f)).sqrMagnitude < 0.022f * 0.022f) return 0.1f;
                    }
                    return sky;
                }
                case 1:
                {
                    if (v < 0.12f) return 0.3f;
                    bool frame = u > 0.18f && u < 0.82f && v < 0.85f;
                    bool column = frame && Mathf.Repeat((u - 0.18f) / 0.12f, 1f) < 0.1f;
                    bool beam = frame && Mathf.Repeat((v - 0.12f) / 0.08f, 1f) < 0.12f;
                    bool derrick = PhotoSegment(p, new Vector2(0.72f, 0.85f), new Vector2(0.95f, 0.62f)) < 0.007f
                        || PhotoSegment(p, new Vector2(0.72f, 0.85f), new Vector2(0.72f, 0.7f)) < 0.006f;
                    return column || beam || derrick ? 0.14f : sky;
                }
                case 2:
                {
                    float half = v < 0.15f ? 0.2f : v < 0.55f ? 0.15f : v < 0.7f ? 0.11f : v < 0.78f ? 0.08f : v < 0.88f ? 0.025f : v < 0.95f ? 0.006f : 0f;
                    if (Mathf.Abs(u - 0.5f) < half) return Mathf.Repeat(u * 60f, 1f) < 0.3f ? 0.42f : 0.3f;
                    return sky;
                }
                default:
                {
                    if (v < PhotoSkyline(u, 0.15f, 11)) return 0.38f;
                    if (PhotoSegment(p, new Vector2(0.1f, 0.3f), new Vector2(0.9f, 0.5f)) < 0.025f) return 0.12f;
                    float at = Mathf.Lerp(0.3f, 0.5f, 0.5625f) + 0.025f;
                    if (PhotoBox(p, 0.53f, at, 0.57f, at + 0.14f) || (p - new Vector2(0.55f, at + 0.17f)).sqrMagnitude < 0.02f * 0.02f) return 0.1f;
                    if (Mathf.Abs(u - 0.62f) < 0.003f && v > Mathf.Lerp(0.3f, 0.5f, 0.65f)) return 0.2f;
                    return sky;
                }
            }
        }

        static bool PhotoBox(Vector2 p, float u0, float v0, float u1, float v1) => p.x >= u0 && p.x <= u1 && p.y >= v0 && p.y <= v1;

        static float PhotoSkyline(float u, float height, int seed)
        {
            int i = Mathf.FloorToInt(u * 18f);
            return height + Mathf.Repeat(Mathf.Sin((i + seed) * 12.9898f) * 43758.5453f, 1f) * 0.18f;
        }

        static float PhotoSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        /// <summary>The Stars and Stripes, 2:1: thirteen stripes and a blue canton with rows of white stars, hoist on the left.</summary>
        public static Texture2D Flag()
        {
            const int w = 256, h = 128;
            var red = new Color(0.62f, 0.08f, 0.12f, 0.1f);
            var white = new Color(0.92f, 0.92f, 0.9f, 0.1f);
            var blue = new Color(0.1f, 0.14f, 0.34f, 0.1f);
            float cantonBottom = h - h * 7f / 13f;
            var color = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int stripe = (h - 1 - y) * 13 / h;
                var c = stripe % 2 == 0 ? red : white;
                if (x < w * 0.4f && y >= cantonBottom)
                {
                    float cx = x / (w * 0.4f) * 6f, cy = (y - cantonBottom) / (h - cantonBottom) * 5f;
                    float dx = Mathf.Repeat(cx, 1f) - 0.5f, dy = Mathf.Repeat(cy, 1f) - 0.5f;
                    c = dx * dx + dy * dy < 0.045f ? white : blue;
                }
                color[y * w + x] = c;
            }
            return TextureTools.Save(color, w, h, $"{Folder}/flag.png", TextureTools.Kind.Color, 256, 256);
        }

        /// <summary>Deco rug: navy field with stepped gold diamonds and a gold-and-cream border; matte.</summary>
        public static Texture2D DecoRug()
        {
            const int s = 512;
            var field = new Color(0.04f, 0.09f, 0.12f, 0.08f);
            var gold = new Color(0.72f, 0.56f, 0.28f, 0.1f);
            var cream = new Color(0.86f, 0.8f, 0.68f, 0.08f);
            var color = new Color[s * s];
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float u = (x + 0.5f) / s, v = (y + 0.5f) / s;
                float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                Color c;
                if (edge < 0.04f) c = field;
                else if (edge < 0.055f) c = gold;
                else if (edge < 0.09f) c = cream;
                else if (edge < 0.1f) c = gold;
                else
                {
                    float d = (Mathf.Abs(u - 0.5f) + Mathf.Abs(v - 0.5f)) * 14f;
                    c = Mathf.Repeat(Mathf.Floor(d), 3f) < 1f ? gold : field;
                    if (Mathf.Repeat(d, 1f) < 0.08f) c = cream;
                }
                color[y * s + x] = c;
            }
            return TextureTools.Save(color, s, s, $"{Folder}/deco_rug.png", TextureTools.Kind.Color, 512, 512);
        }
    }
}
