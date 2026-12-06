using UnityEngine;

namespace NycGame.Look
{
    /// <summary>
    /// The night sky's moving parts, drawn by the SkyCycle shader: the constellations it outlines and the shooting
    /// stars that streak across it. Stars and meteors only show as far as <see cref="DayCycle.StarLevel"/> allows.
    /// Directions are world space: +z north, +x east.
    /// </summary>
    public class NightSky : MonoBehaviour
    {
        public const int MaxMeteors = 4, MaxConstellationStars = 40, MaxConstellationLines = 32;

        static readonly int MeteorsId = Shader.PropertyToID("_NycMeteors");
        static readonly int StarsId = Shader.PropertyToID("_NycConstStars");
        static readonly int LinesId = Shader.PropertyToID("_NycConstLines");
        static readonly int CountsId = Shader.PropertyToID("_NycConstCounts");
        static readonly int MaskId = Shader.PropertyToID("_NycMeteorMask");
        static readonly int MaskRightId = Shader.PropertyToID("_NycMeteorMaskRight");
        static readonly int MaskUpId = Shader.PropertyToID("_NycMeteorMaskUp");

        /// <summary>
        /// The patch of sky a firework message covers, as seen from its viewer: shooting stars passing behind it are
        /// dimmed there. Half extents are tangents of the half angles along right and up.
        /// </summary>
        public struct MessageMask
        {
            public Vector3 forward, right, up;
            public Vector2 half;

            public static MessageMask Frame(Vector3 eye, Vector3 center, Vector3 right, Vector2 halfSize)
            {
                var d = center - eye;
                float distance = Mathf.Max(1f, d.magnitude);
                var f = d / distance;
                var r = Vector3.ProjectOnPlane(right, f).normalized;
                return new MessageMask { forward = f, right = r, up = Vector3.Cross(f, r), half = halfSize / distance };
            }

            /// <summary>Whether direction <paramref name="w"/> lies behind the message (the shader softens the edge).</summary>
            public bool Inside(Vector3 w)
            {
                float fw = Vector3.Dot(w, forward);
                return fw > 0f && Mathf.Abs(Vector3.Dot(w, right)) / fw <= half.x && Mathf.Abs(Vector3.Dot(w, up)) / fw <= half.y;
            }
        }

        MessageMask mask;
        float maskStart, maskEnd = -1f;

        [Tooltip("Seconds between random shooting stars at full night (min, max).")]
        public Vector2 meteorInterval = new Vector2(3f, 8f);

        public static NightSky Instance { get; private set; }

        struct Meteor
        {
            public Vector3 from, to;
            public float start, seconds, brightness, tail;
        }

        readonly Meteor[] meteors = new Meteor[MaxMeteors];
        readonly Vector4[] meteorData = new Vector4[MaxMeteors * 3];
        System.Random rng = new System.Random(1225);
        float nextMeteor;

        /// <summary>A star of a constellation: tangent-plane offset in degrees and brightness.</summary>
        public struct Star
        {
            public float x, y, brightness;
            public Star(float x, float y, float brightness) { this.x = x; this.y = y; this.brightness = brightness; }
        }

        /// <summary>A constellation laid out on the tangent plane around (azimuth, elevation), turned by roll degrees.</summary>
        public struct Constellation
        {
            public float azimuth, elevation, roll, scale;
            public Star[] stars;
            public int[] lines;   // pairs of indices into stars
        }

        /// <summary>December evening favourites, placed where a player on the terrace or the street can find them.</summary>
        public static readonly Constellation[] Constellations =
        {
            new Constellation   // Orion, rising in the south-east with its belt of three
            {
                azimuth = 150f, elevation = 28f, roll = 0f, scale = 0.7f,
                stars = new[]
                {
                    new Star(-4f, 6f, 1f),      // Betelgeuse
                    new Star(3.5f, 5f, 0.8f),   // Bellatrix
                    new Star(0f, 8.5f, 0.45f),  // Meissa
                    new Star(-1.5f, -0.4f, 0.8f),// Alnitak
                    new Star(0f, 0f, 0.85f),    // Alnilam
                    new Star(1.5f, 0.4f, 0.75f),// Mintaka
                    new Star(-3f, -6.5f, 0.7f), // Saiph
                    new Star(4.2f, -6f, 1f),    // Rigel
                },
                lines = new[] { 0, 2, 2, 1, 0, 3, 1, 5, 3, 4, 4, 5, 3, 6, 5, 7 },
            },
            new Constellation   // The Big Dipper, low in the north
            {
                azimuth = 345f, elevation = 26f, roll = 10f, scale = 0.55f,
                stars = new[]
                {
                    new Star(5f, 2f, 0.9f),     // Dubhe
                    new Star(5.5f, -3.4f, 0.75f),// Merak
                    new Star(-2.5f, -4.5f, 0.7f),// Phecda
                    new Star(-3f, 0.5f, 0.55f), // Megrez
                    new Star(-8f, 1f, 0.85f),   // Alioth
                    new Star(-12.5f, 0f, 0.8f), // Mizar
                    new Star(-19f, -3.5f, 0.85f),// Alkaid
                },
                lines = new[] { 0, 1, 1, 2, 2, 3, 3, 0, 3, 4, 4, 5, 5, 6 },
            },
            new Constellation   // Cassiopeia's W, high in the north-east
            {
                azimuth = 40f, elevation = 52f, roll = 0f, scale = 0.65f,
                stars = new[]
                {
                    new Star(-8f, 2f, 0.75f),   // Caph
                    new Star(-4f, -1.5f, 0.85f),// Schedar
                    new Star(0f, 1.5f, 0.8f),   // Navi
                    new Star(4f, -1.5f, 0.7f),  // Ruchbah
                    new Star(8f, 1.5f, 0.6f),   // Segin
                },
                lines = new[] { 0, 1, 1, 2, 2, 3, 3, 4 },
            },
            new Constellation   // The Pleiades, a tight sparkle in the east
            {
                azimuth = 95f, elevation = 42f, roll = 0f, scale = 0.7f,
                stars = new[]
                {
                    new Star(0f, 0f, 0.7f), new Star(-0.9f, 0.3f, 0.55f), new Star(0.7f, 0.6f, 0.5f),
                    new Star(-0.4f, -0.8f, 0.5f), new Star(1.1f, -0.4f, 0.45f), new Star(-1.5f, -0.5f, 0.45f),
                    new Star(0.3f, 1.1f, 0.4f),
                },
                lines = new int[0],
            },
        };

        /// <summary>Unit direction for an azimuth (degrees clockwise from north, +z) and an elevation in degrees.</summary>
        public static Vector3 Direction(float azimuth, float elevation)
        {
            float a = azimuth * Mathf.Deg2Rad, e = elevation * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Cos(a) * Mathf.Cos(e));
        }

        /// <summary>World direction of each star of <paramref name="c"/>.</summary>
        public static Vector3[] StarDirections(in Constellation c)
        {
            var f = Direction(c.azimuth, c.elevation);
            var right = Vector3.Cross(Vector3.up, f).normalized;
            var up = Vector3.Cross(f, right);
            float s = Mathf.Sin(c.roll * Mathf.Deg2Rad), k = Mathf.Cos(c.roll * Mathf.Deg2Rad);
            var dirs = new Vector3[c.stars.Length];
            for (int i = 0; i < dirs.Length; i++)
            {
                float x = (c.stars[i].x * k - c.stars[i].y * s) * c.scale, y = (c.stars[i].x * s + c.stars[i].y * k) * c.scale;
                dirs[i] = (f + right * Mathf.Tan(x * Mathf.Deg2Rad) + up * Mathf.Tan(y * Mathf.Deg2Rad)).normalized;
            }
            return dirs;
        }

        void Awake()
        {
            Instance = this;
            nextMeteor = Time.time + 2f;
            UploadConstellations();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            for (int i = 0; i < meteorData.Length; i++) meteorData[i] = Vector4.zero;
            Shader.SetGlobalVectorArray(MeteorsId, meteorData);
            Shader.SetGlobalVector(CountsId, Vector4.zero);
            Shader.SetGlobalVector(MaskId, Vector4.zero);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        static void UploadConstellations()
        {
            var stars = new Vector4[MaxConstellationStars];
            var lines = new Vector4[MaxConstellationLines * 2];
            int starCount = 0, lineCount = 0;
            foreach (var c in Constellations)
            {
                var dirs = StarDirections(c);
                for (int i = 0; i < dirs.Length && starCount < MaxConstellationStars; i++)
                    stars[starCount++] = new Vector4(dirs[i].x, dirs[i].y, dirs[i].z, c.stars[i].brightness);
                for (int i = 0; i + 1 < c.lines.Length && lineCount < MaxConstellationLines; i += 2)
                {
                    lines[lineCount * 2] = dirs[c.lines[i]];
                    lines[lineCount * 2 + 1] = dirs[c.lines[i + 1]];
                    lineCount++;
                }
            }
            Shader.SetGlobalVectorArray(StarsId, stars);
            Shader.SetGlobalVectorArray(LinesId, lines);
            Shader.SetGlobalVector(CountsId, new Vector4(starCount, lineCount, 0f, 0f));
        }

        /// <summary>
        /// Streaks a shooting star from direction <paramref name="from"/> to <paramref name="to"/> after
        /// <paramref name="delay"/> seconds. Brightness 1 is an ordinary meteor; the busiest slot is reused when full.
        /// </summary>
        public void Shoot(Vector3 from, Vector3 to, float seconds, float brightness = 1f, float delay = 0f, float tail = 0.35f)
        {
            int slot = 0;
            float oldest = float.MaxValue;
            for (int i = 0; i < meteors.Length; i++)
            {
                if (meteors[i].seconds <= 0f) { slot = i; break; }
                if (meteors[i].start < oldest) { oldest = meteors[i].start; slot = i; }
            }
            meteors[slot] = new Meteor
            {
                from = from.normalized, to = to.normalized, start = Time.time + delay,
                seconds = Mathf.Max(0.1f, seconds), brightness = brightness, tail = Mathf.Clamp(tail, 0.05f, 1f),
            };
        }

        /// <summary>
        /// A bright golden shooting star that crosses behind a sky message centred on <paramref name="center"/>, as seen
        /// from <paramref name="eye"/>: in above its top-left corner, out past its lower right. The message, laid out
        /// along <paramref name="right"/> with <paramref name="halfSize"/> metres, hides it for <paramref name="hold"/> seconds.
        /// </summary>
        public void ShootBehind(Vector3 eye, Vector3 center, Vector3 right, Vector2 halfSize, float delay, float hold)
        {
            BehindPath(eye, center, out var from, out var to);
            Shoot(from, to, 1.8f, 3f, delay, 0.5f);
            mask = MessageMask.Frame(eye, center, right, halfSize);
            maskStart = Time.time;
            maskEnd = Time.time + hold;
        }

        /// <summary>Where the golden shooting star of <see cref="ShootBehind"/> starts and ends.</summary>
        public static void BehindPath(Vector3 eye, Vector3 center, out Vector3 from, out Vector3 to)
        {
            var d = center - eye;
            float azimuth = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float elevation = Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            from = Direction(azimuth - 30f, elevation + 9f);
            to = Direction(azimuth + 34f, elevation - 6f);
        }

        void UploadMask(float now)
        {
            float strength = now > maskEnd ? 0f : Mathf.Clamp01((now - maskStart) / 0.25f) * Mathf.Clamp01((maskEnd - now) / 0.6f);
            Shader.SetGlobalVector(MaskId, new Vector4(mask.forward.x, mask.forward.y, mask.forward.z, strength));
            Shader.SetGlobalVector(MaskRightId, new Vector4(mask.right.x, mask.right.y, mask.right.z, mask.half.x));
            Shader.SetGlobalVector(MaskUpId, new Vector4(mask.up.x, mask.up.y, mask.up.z, mask.half.y));
        }

        void Update()
        {
            float now = Time.time, level = DayCycle.StarLevel(DayCycle.Instance != null ? DayCycle.Instance.Day : 0f);
            if (level > 0.5f && now >= nextMeteor)
            {
                float azimuth = Range(0f, 360f), elevation = Range(28f, 68f), length = Range(14f, 32f), heading = Range(0f, 360f);
                var from = Direction(azimuth, elevation);
                float h = heading * Mathf.Deg2Rad;
                var to = Direction(azimuth + Mathf.Cos(h) * length / Mathf.Cos(elevation * Mathf.Deg2Rad), Mathf.Clamp(elevation - Mathf.Abs(Mathf.Sin(h)) * length, 8f, 85f));
                Shoot(from, to, Range(0.6f, 1.1f), Range(0.7f, 1.4f));
            }
            if (now >= nextMeteor) nextMeteor = now + Range(meteorInterval.x, meteorInterval.y);

            for (int i = 0; i < meteors.Length; i++)
            {
                ref var m = ref meteors[i];
                float p = m.seconds > 0f ? (now - m.start) / m.seconds : -1f;
                if (p > 1f + m.tail) m.seconds = 0f;
                bool live = m.seconds > 0f && p >= 0f;
                meteorData[i * 3] = live ? new Vector4(m.from.x, m.from.y, m.from.z, m.brightness) : Vector4.zero;
                meteorData[i * 3 + 1] = live ? new Vector4(m.to.x, m.to.y, m.to.z, p) : Vector4.zero;
                meteorData[i * 3 + 2] = new Vector4(m.tail, 0f, 0f, 0f);
            }
            Shader.SetGlobalVectorArray(MeteorsId, meteorData);
            UploadMask(now);
        }

        float Range(float a, float b) => a + (float)rng.NextDouble() * (b - a);
    }
}
