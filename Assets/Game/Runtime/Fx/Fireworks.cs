using System.Collections.Generic;
using NycGame.Audio;
using NycGame.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace NycGame.Fx
{
    /// <summary>One shell in a show, placed in the show's own frame. See <see cref="Fireworks.Schedule"/>.</summary>
    [System.Serializable]
    public struct ShowEvent
    {
        /// <summary>Launch time in seconds from the start of the show.</summary>
        public float time;
        /// <summary>Burst style, one of the <see cref="Fireworks"/> style constants.</summary>
        public int style;
        /// <summary>Burst point from the show centre in metres: x to the viewer's right, y up, z away from the viewer.</summary>
        public Vector3 offset;
        /// <summary>Main colour, an index into <see cref="Fireworks.ShowColors"/>.</summary>
        public int color;
        /// <summary>Accent colour (peony pistils, ring cores, palm beads), an index into <see cref="Fireworks.ShowColors"/>.</summary>
        public int accent;
        /// <summary>Burst radius multiplier.</summary>
        public float scale;
    }

    /// <summary>
    /// Firework shells and bursts for the finale. Eight world-space particle layers are built once in Awake and fed
    /// with <see cref="ParticleSystem.Emit(ParticleSystem.EmitParams, int)"/>; rising shells, delayed sub-bursts and
    /// distance-delayed sounds live in fixed arrays, so a burst allocates nothing. Sizes are in metres for a show
    /// watched from about 450 m away; <see cref="PlayShow"/> scales a farther show up to match.
    /// </summary>
    public class Fireworks : MonoBehaviour
    {
        public const int Peony = 0, Chrysanthemum = 1, Willow = 2, Ring = 3, Crossette = 4, Palm = 5, Crackle = 6,
            Heart = 7, StarShape = 8, Snowflake = 9, XmasTree = 10, Rainbow = 11, Saturn = 12, StyleCount = 13;

        /// <summary>Shells that burst into one of the <see cref="Messages"/>; outside the random styles.</summary>
        public const int MerryChristmas = 100, HappyNewYear = 101;
        public static readonly string[] Messages = { "MERRY CHRISTMAS", "HAPPY NEW YEAR" };

        /// <summary>
        /// The show's colours: the house gold, champagne white, rose, deep teal, cyan, violet, crimson,
        /// emerald, tangerine, magenta and ice blue.
        /// </summary>
        public static readonly Color[] ShowColors =
        {
            new Color(0.86f, 0.69f, 0.38f),
            new Color(1f, 0.93f, 0.8f),
            new Color(1f, 0.46f, 0.62f),
            new Color(0.1f, 0.82f, 0.76f),
            new Color(0.32f, 0.78f, 1f),
            new Color(0.62f, 0.4f, 1f),
            new Color(0.92f, 0.12f, 0.2f),
            new Color(0.12f, 0.9f, 0.32f),
            new Color(1f, 0.5f, 0.1f),
            new Color(1f, 0.22f, 0.85f),
            new Color(0.7f, 0.9f, 1f),
        };

        static readonly float[] ColorWeights = { 2.5f, 2f, 1.5f, 1.2f, 1.2f, 1.5f, 1.5f, 1.5f, 1.2f, 1.2f, 1f };
        static readonly int[] OpeningStyles = { Peony, Ring, Chrysanthemum, Willow, Heart, StarShape, Rainbow, Snowflake };
        static readonly int[] BuildStyles =
            { Peony, Chrysanthemum, Ring, Crossette, Palm, Willow, Rainbow, Saturn, Heart, StarShape, Snowflake, XmasTree };
        static readonly Color TreeGreen = new Color(0.1f, 0.9f, 0.3f);
        static readonly Color HollyRed = new Color(0.95f, 0.1f, 0.15f);
        static readonly Color WillowGold = new Color(1f, 0.7f, 0.34f);
        static readonly Color SparkGold = new Color(1f, 0.74f, 0.42f);

        const float SpeedOfSound = 343f;
        const float MaxSoundDelay = 2.5f;
        const float FlashDecay = 0.1f;          // e-folding time: the flash is gone in about 0.3 s
        const float SparkRate = 110f;           // trail sparks per second behind a rising shell
        const float GoldenAngle = 2.39996323f;

        // Shells rise on a stylised arc: with this gravity a shell bursts at a quarter of its launch speed.
        const float ShellGravity = 36f;

        // Burst sizes, star sizes and gravity are tuned for a show this far away. A show placed farther out is scaled up
        // whole (offsets, radii, star sizes and gravity alike), so it keeps its shape and fills the same part of the sky.
        const float DesignDistance = 450f;

        /// <summary>Ring shows: bursts this far from the tower axis, at this height plus the event's y offset.</summary>
        public const float RingInner = 250f, RingOuter = 400f, RingHeight = 230f;
        // Radians per second the ring show's heading turns, so every side keeps getting shells.
        const float RingSpin = 0.9f;
        /// <summary>Extra copies of each ring shell, spaced evenly around the tower in other styles and colours.</summary>
        public const int RingEchoes = 2;

        enum Layer { Shell, Spark, Star, Streak, Willow, Glitter, Flash, Letter }

        // Per layer: gravity (m/s^2) and linear drag (1/s). A star launched at speed v coasts out to v / drag metres,
        // so bursts set v = radius * drag. Sub-bursts predict positions with the same numbers. Letters float without
        // gravity so the words hold their shape until they sparkle down.
        static readonly float[] LayerGravity = { ShellGravity, 9f, 4f, 5f, 11f, 4f, 0f, 0f };
        static readonly float[] LayerDrag = { 0f, 2.2f, 1.6f, 1.3f, 1f, 1.9f, 0f, 3f };
        // Caps add up to about 16k live particles, the WebGL budget with ring echoes at the finale peak.
        static readonly int[] LayerCapacity = { 128, 1200, 4200, 2600, 2600, 4000, 64, 900 };
        // HDR gain applied through _BaseColor so the stars clear the bloom threshold of 1.1.
        static readonly float[] LayerGain = { 2.6f, 2.4f, 4.2f, 3.4f, 2.8f, 6f, 1.6f, 4.6f };

        /// <summary>Grid spacing of the message letters in metres (at the design distance) and how long they hold.</summary>
        public const float LetterPitch = 5f, TextHold = 3f;
        const float LetterSize = 4f;

        const byte SubCross = 0, SubTip = 1;
        const byte SoundBoom = 0, SoundWhoosh = 1, SoundCrackle = 2;

        struct Flight
        {
            public Vector3 from, velocity;
            public float age, duration, sparkDebt, scale, gravity;
            public int style;
            public Color color, accent;
        }

        struct SubBurst
        {
            public Vector3 origin, velocity;
            public float age, due, drag, gravity, scale;
            public byte kind;
            public Color color;
        }

        struct DelayedSound
        {
            public Vector3 at;
            public float due;
            public byte kind;
        }

        /// <summary>A message in the sky, due to dissolve into falling sparkles.</summary>
        struct TextFall
        {
            public Vector3 at, right;
            public float due, pitch;
            public int message;
        }

        [SerializeField] Material starMaterial;
        [SerializeField] Material trailMaterial;
        [Tooltip("World height the shells launch from (barges on the river).")]
        [SerializeField] float launchHeight = 0f;
        [Tooltip("Particle count multiplier; the Low and Medium quality levels scale it further.")]
        [SerializeField, Range(0.25f, 1.5f)] float density = 1f;
        [SerializeField, Range(0.2f, 3f)] float brightness = 1f;
        [SerializeField] int seed = 1931;

        readonly ParticleSystem[] layers = new ParticleSystem[LayerCapacity.Length];
        readonly ParticleSystem.Particle[] dragBuffer = new ParticleSystem.Particle[Mathf.Max(LayerCapacity)];
        readonly Flight[] flights = new Flight[96];
        readonly SubBurst[] subs = new SubBurst[768];
        readonly DelayedSound[] sounds = new DelayedSound[96];
        readonly TextFall[] falls = new TextFall[4];
        int flightCount, subCount, soundCount, fallCount;

        List<ShowEvent> overlay;
        int overlayIndex;
        float overlayClock;
        Vector3 overlayCenter, overlayRight, overlayForward, overlayEye;
        ParticleSystem.EmitParams emit;
        System.Random rng;

        List<ShowEvent> show;
        int showIndex, shows;
        float showClock;
        bool showRunning;
        Vector3 showCenter, showRight, showForward;
        Vector3[] ringPoints;
        Vector3 ringAxis;
        float ringCurtain;
        float reach = 1f;

        float flash, lingerUntil;
        Color flashColor = Color.white;
        AudioListener listener;
        float nextListenerSearch;

        public static Fireworks Instance { get; private set; }

        /// <summary>True while a show is scheduled or shells, sub-bursts or burning stars remain.</summary>
        public bool Playing => showRunning || overlay != null || flightCount > 0 || subCount > 0 || fallCount > 0 || Time.time < lingerUntil;

        /// <summary>0..1: jumps on each burst and fades in about 0.3 s, for flashing the sky and ambient light.</summary>
        public float Flash => flash;

        /// <summary>Colour of the recent bursts, weighted by their strength.</summary>
        public Color FlashColor => flashColor;

        void Awake()
        {
            Instance = this;
            rng = new System.Random(seed);
            emit = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            int baseColorId = Shader.PropertyToID("_BaseColor");
            var block = new MaterialPropertyBlock();
            for (int i = 0; i < layers.Length; i++) layers[i] = BuildLayer((Layer)i, block, baseColorId);
        }

        void Start() => EveningSounds.Warm();

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        /// <summary>
        /// Plays a choreographed show centred on <paramref name="center"/>: opening singles, building volleys and a
        /// dense finale ending in a curtain of gold willows. The first burst lands about 3 s in (shell flight time).
        /// </summary>
        public void PlayShow(Vector3 center, float seconds)
        {
            var forward = center - ViewerPosition();
            forward.y = 0f;
            showForward = forward.sqrMagnitude > 1f ? forward.normalized : Vector3.forward;
            showRight = Vector3.Cross(Vector3.up, showForward);
            showCenter = center;
            FitToDistance((center - ViewerPosition()).magnitude);
            show = Schedule(seed + shows++, seconds);
            showIndex = 0;
            showClock = 0f;
            showRunning = show.Count > 0;
            ringPoints = null;
        }

        /// <summary>
        /// Plays the same choreography wrapped all the way around <paramref name="axis"/> (a point on the tower's
        /// vertical axis; only x and z are used). See <see cref="RingLayout"/>.
        /// </summary>
        public void PlayRing(Vector3 axis, float seconds)
        {
            show = Schedule(seed + shows++, seconds);
            ringPoints = RingLayout(show, axis);
            ringAxis = new Vector3(axis.x, 0f, axis.z);
            ringCurtain = show.Count > 0 ? show[show.Count - 1].time : 0f;
            float middle = (RingInner + RingOuter) * 0.5f;
            FitToDistance(new Vector2(middle, RingHeight - ViewerPosition().y).magnitude);
            showIndex = 0;
            showClock = 0f;
            showRunning = show.Count > 0;
        }

        /// <summary>
        /// Plays <see cref="GrandOpening"/> in front of a camera at <paramref name="eye"/> looking at
        /// <paramref name="lookAt"/>, <see cref="DesignDistance"/> away, alongside any running show.
        /// </summary>
        public void PlayGrandOpening(Vector3 eye, Vector3 lookAt)
        {
            var forward = lookAt - eye;
            forward.y = 0f;
            overlayForward = forward.sqrMagnitude > 1f ? forward.normalized : Vector3.forward;
            overlayRight = Vector3.Cross(Vector3.up, overlayForward);
            overlayCenter = eye + overlayForward * DesignDistance;
            overlayEye = eye;
            overlay = GrandOpening();
            overlayIndex = 0;
            overlayClock = 0f;
        }

        /// <summary>
        /// A salvo of seven shells fanned across the frame, a wave of festive shapes, then the two messages, one
        /// above the other, with crackle either side. Offsets are from a point level with the camera.
        /// </summary>
        public static List<ShowEvent> GrandOpening()
        {
            var events = new List<ShowEvent>();
            int[] salvo = { Peony, Chrysanthemum, Rainbow, Saturn, Rainbow, Chrysanthemum, Peony };
            int[] colors = { 6, 0, 0, 1, 0, 7, 9 };
            for (int k = 0; k < salvo.Length; k++)
                events.Add(new ShowEvent
                {
                    time = Mathf.Abs(k - 3) * 0.14f, style = salvo[k], offset = new Vector3((k - 3) * 105f, 30f + (k % 2) * 40f, 0f),
                    color = colors[k], accent = (colors[k] + 4) % ShowColors.Length, scale = 1.1f,
                });
            int[] shapes = { Snowflake, XmasTree, Heart, StarShape };
            for (int k = 0; k < shapes.Length; k++)
                events.Add(new ShowEvent
                {
                    time = 1.2f + k * 0.18f, style = shapes[k], offset = new Vector3((k - 1.5f) * 170f, 80f + (k % 2) * 15f, 30f),
                    color = k == 2 ? 6 : 10, accent = 0, scale = 1f,
                });
            events.Add(new ShowEvent { time = 3f, style = MerryChristmas, offset = new Vector3(0f, 105f, 0f), color = 6, accent = 7, scale = 1f });
            events.Add(new ShowEvent { time = 3.3f, style = HappyNewYear, offset = new Vector3(0f, 50f, 0f), color = 0, accent = 1, scale = 1f });
            events.Add(new ShowEvent { time = 3.6f, style = Crackle, offset = new Vector3(-300f, 80f, 0f), color = 1, accent = 0, scale = 1f });
            events.Add(new ShowEvent { time = 3.6f, style = Crackle, offset = new Vector3(300f, 80f, 0f), color = 1, accent = 0, scale = 1f });
            events.Sort((a, b) => a.time.CompareTo(b.time));
            return events;
        }

        /// <summary>
        /// Burst points for a ring show. The heading turns with time and alternate shells go to the opposite side;
        /// an event's x offset becomes an angle along the ring, its z offset the distance between
        /// <see cref="RingInner"/> and <see cref="RingOuter"/>. The curtain (the events at the last time) is
        /// spread evenly around the circle.
        /// </summary>
        public static Vector3[] RingLayout(List<ShowEvent> show, Vector3 axis)
        {
            var points = new Vector3[show.Count];
            if (show.Count == 0) return points;
            float curtain = show[show.Count - 1].time, middle = (RingInner + RingOuter) * 0.5f;
            int curtainCount = 0, curtainIndex = 0;
            foreach (var e in show) if (e.time >= curtain) curtainCount++;
            for (int i = 0; i < show.Count; i++)
            {
                var e = show[i];
                float angle = e.time >= curtain
                    ? curtainIndex++ * 2f * Mathf.PI / curtainCount
                    : e.time * RingSpin + e.offset.x / middle + (i % 2) * Mathf.PI;
                float distance = Mathf.Lerp(RingInner, RingOuter, Mathf.InverseLerp(-90f, 90f, e.offset.z));
                points[i] = new Vector3(axis.x + Mathf.Sin(angle) * distance, RingHeight + e.offset.y, axis.z + Mathf.Cos(angle) * distance);
            }
            return points;
        }

        /// <summary>
        /// Scales gravity and brightness to a show <paramref name="distance"/> metres away. The gain makes up what the
        /// scene's fog takes: without it a show past the city shrinks to faint dots, while real shells cut through haze.
        /// </summary>
        void FitToDistance(float distance)
        {
            reach = Mathf.Max(1f, distance / DesignDistance);
            float clear = 1f;
            if (RenderSettings.fog)
            {
                float d = RenderSettings.fogDensity * distance;
                clear = RenderSettings.fogMode == FogMode.Exponential ? Mathf.Exp(-d)
                    : RenderSettings.fogMode == FogMode.ExponentialSquared ? Mathf.Exp(-d * d)
                    : Mathf.Clamp01((RenderSettings.fogEndDistance - distance) / Mathf.Max(1f, RenderSettings.fogEndDistance - RenderSettings.fogStartDistance));
            }
            var block = new MaterialPropertyBlock();
            int baseColorId = Shader.PropertyToID("_BaseColor");
            for (int i = 0; i < layers.Length; i++)
            {
                if (layers[i] == null) continue;
                var main = layers[i].main;
                main.gravityModifier = LayerGravity[i] * reach / Mathf.Max(0.01f, -Physics.gravity.y);
                float gain = LayerGain[i] * brightness / Mathf.Max(0.25f, clear);
                block.SetVector(baseColorId, new Vector4(gain, gain, gain, 1f));
                layers[i].GetComponent<ParticleSystemRenderer>().SetPropertyBlock(block);
            }
        }

        /// <summary>Launches one shell from <paramref name="from"/> that bursts at <paramref name="burstAt"/>.</summary>
        public void Shell(Vector3 from, Vector3 burstAt, int style, Color color) =>
            Launch(from, burstAt, style, color, ShowColors[rng.Next(ShowColors.Length)], 1f, ListenerPosition());

        /// <summary>
        /// The show's timeline as a pure function of the seed: singles for the opening (a quarter, at most 40 s),
        /// volleys of two to four shells that come faster, a barrage (at most 30 s), then the willow curtain. Every launch time lies in
        /// [0, seconds]; the list is sorted by time.
        /// </summary>
        public static List<ShowEvent> Schedule(int seed, float seconds)
        {
            var events = new List<ShowEvent>();
            if (!(seconds > 0f)) return events;
            var r = new System.Random(seed);
            // Long shows stretch the build only: the opening tops out at 40 s, the barrage at 30 s and the
            // pause before the curtain at 2 s. Up to 45 s these give exactly the old fractions.
            float openingEnd = Mathf.Min(seconds * 0.25f, 40f);
            float curtain = Mathf.Max(seconds * 0.96f, seconds - 2f);
            float finaleStart = Mathf.Max(seconds * 0.72f, curtain - 30f);

            // Opening: one generous shell at a time, near the centre, never the same style twice in a row.
            int last = -1;
            float t = Mathf.Min(0.3f, seconds * 0.05f);
            while (t < openingEnd)
            {
                int pick = r.Next(OpeningStyles.Length);
                if (OpeningStyles[pick] == last) pick = (pick + 1) % OpeningStyles.Length;
                last = OpeningStyles[pick];
                events.Add(Event(r, t, last, new Vector3(R(r, -70f, 70f), R(r, -10f, 30f), R(r, -40f, 40f)), R(r, 1.05f, 1.25f)));
                t += R(r, 1.7f, 2.4f);
            }

            // Build: mirrored pairs, rising fans and sweeps of two to four shells, coming faster.
            while (t < finaleStart)
            {
                float u = Mathf.Clamp01((t - openingEnd) / Mathf.Max(0.01f, finaleStart - openingEnd));
                int count = Mathf.Min(4, 2 + (int)(u * 3f));
                int style = BuildStyles[r.Next(BuildStyles.Length)];
                int color = PickColor(r), accent = PickColor(r);
                int pattern = r.Next(3);
                float spacing = R(r, 80f, 120f), height = R(r, -5f, 35f), scale = R(r, 0.9f, 1.15f);
                for (int k = 0; k < count; k++)
                {
                    float x = (k - (count - 1) * 0.5f) * spacing, when, y;
                    switch (pattern)
                    {
                        case 0: when = t + Mathf.Abs(x) / spacing * 0.08f; y = height; break;
                        case 1: when = t + k * 0.22f; y = height - 15f + k * 16f; break;
                        default: when = t + k * 0.3f; y = height + (k % 2) * 25f; x = -x; break;
                    }
                    if (when > seconds) break;
                    events.Add(new ShowEvent { time = when, style = style, offset = new Vector3(x, y, R(r, -50f, 50f)), color = color, accent = accent, scale = scale });
                }
                t += Mathf.Lerp(1.9f, 1.2f, u) + R(r, 0f, 0.3f);
            }

            // Finale: a wide barrage that keeps accelerating, with the odd mirrored pair.
            while (t < curtain - 0.2f)
            {
                float u = Mathf.Clamp01((t - finaleStart) / Mathf.Max(0.01f, curtain - finaleStart));
                var e = Event(r, t, FinaleStyle(r), new Vector3(R(r, -230f, 230f), R(r, -15f, 75f), R(r, -90f, 90f)), R(r, 0.85f, 1.15f));
                events.Add(e);
                if (r.NextDouble() < 0.3)
                {
                    e.time = t + 0.05f;
                    e.offset.x = -e.offset.x;
                    events.Add(e);
                }
                t += Mathf.Lerp(0.32f, 0.14f, u) * R(r, 0.75f, 1.25f);
            }

            // Curtain: a row of gold willows with crackle between them.
            for (int k = 0; k < 5; k++)
                events.Add(new ShowEvent { time = curtain, style = Willow, offset = new Vector3((k - 2) * 110f, 30f + R(r, -8f, 8f), R(r, -20f, 20f)), color = 0, accent = 1, scale = 1.15f });
            events.Add(new ShowEvent { time = curtain, style = Crackle, offset = new Vector3(-55f, 62f, 0f), color = 1, accent = 0, scale = 1.1f });
            events.Add(new ShowEvent { time = curtain, style = Crackle, offset = new Vector3(55f, 62f, 0f), color = 1, accent = 0, scale = 1.1f });

            events.Sort((a, b) => a.time.CompareTo(b.time));
            return events;
        }

        static ShowEvent Event(System.Random r, float time, int style, Vector3 offset, float scale) =>
            new ShowEvent { time = time, style = style, offset = offset, color = PickColor(r), accent = PickColor(r), scale = scale };

        static float R(System.Random r, float min, float max) => min + (max - min) * (float)r.NextDouble();

        static int PickColor(System.Random r)
        {
            float total = 0f;
            foreach (float w in ColorWeights) total += w;
            float x = (float)r.NextDouble() * total;
            for (int i = 0; i < ColorWeights.Length; i++)
            {
                x -= ColorWeights[i];
                if (x < 0f) return i;
            }
            return 0;
        }

        static int FinaleStyle(System.Random r)
        {
            double x = r.NextDouble();
            return x < 0.18 ? Crackle : x < 0.32 ? Peony : x < 0.46 ? Chrysanthemum : x < 0.56 ? Crossette : x < 0.66 ? Palm
                : x < 0.74 ? Willow : x < 0.8 ? Ring : x < 0.9 ? Rainbow : Saturn;
        }

        /// <summary>Proportional drag, v' = -drag * v, so a star launched at radius * drag coasts out to the radius.</summary>
        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            for (int i = 0; i < layers.Length; i++)
            {
                if (LayerDrag[i] <= 0f || layers[i] == null || layers[i].particleCount == 0) continue;
                int n = layers[i].GetParticles(dragBuffer);
                float keep = Mathf.Exp(-LayerDrag[i] * dt);
                for (int k = 0; k < n; k++) dragBuffer[k].velocity *= keep;
                layers[i].SetParticles(dragBuffer, n);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime, now = Time.time;
            flash *= Mathf.Exp(-dt / FlashDecay);
            if (dt <= 0f) return;
            var ear = ListenerPosition();

            if (showRunning)
            {
                showClock += dt;
                while (showIndex < show.Count && show[showIndex].time <= showClock) { LaunchEvent(showIndex, ear); showIndex++; }
                if (showIndex >= show.Count) showRunning = false;
            }

            if (overlay != null)
            {
                overlayClock += dt;
                while (overlayIndex < overlay.Count && overlay[overlayIndex].time <= overlayClock)
                {
                    var e = overlay[overlayIndex++];
                    LaunchTo(overlayCenter + overlayRight * e.offset.x + Vector3.up * e.offset.y + overlayForward * e.offset.z, e, 1f, ear);
                }
                if (overlayIndex >= overlay.Count) overlay = null;
            }

            for (int i = fallCount - 1; i >= 0; i--)
            {
                if (now < falls[i].due) continue;
                var fall = falls[i];
                falls[i] = falls[--fallCount];
                SparkleDown(fall, ear);
            }

            // Iterating backwards keeps swap-removal safe: the element moved into slot i was already visited.
            for (int i = flightCount - 1; i >= 0; i--)
            {
                ref var f = ref flights[i];
                float before = f.age;
                f.age = Mathf.Min(f.duration, f.age + dt);
                f.sparkDebt += dt * SparkRate * (f.style == Palm ? 2f : 1f) * Density;
                int sparks = (int)f.sparkDebt;
                f.sparkDebt -= sparks;
                for (int k = 0; k < sparks; k++)
                {
                    float t = Mathf.Lerp(before, f.age, (k + Next()) / sparks);
                    var v = ShellVelocity(f, t);
                    EmitOne(Layer.Spark, ShellPosition(f, t), v * -0.04f + RandomSphere() * 5f + Vector3.down * 2f, Range(1f, 1.5f), Range(0.45f, 0.85f), SparkGold);
                }
                if (f.age < f.duration) continue;
                var done = f;
                flights[i] = flights[--flightCount];
                Burst(done.style, ShellPosition(done, done.duration), done.color, done.accent, done.scale, ear);
            }

            for (int i = subCount - 1; i >= 0; i--)
            {
                if (now < subs[i].due) continue;
                var sub = subs[i];
                subs[i] = subs[--subCount];
                Resolve(sub);
            }

            for (int i = soundCount - 1; i >= 0; i--)
            {
                if (now < sounds[i].due) continue;
                var s = sounds[i];
                sounds[i] = sounds[--soundCount];
                if (s.kind == SoundBoom) EveningSounds.Boom(s.at);
                else if (s.kind == SoundWhoosh) EveningSounds.Whoosh(s.at);
                else EveningSounds.Crackle(s.at);
            }
        }

        void LaunchEvent(int index, Vector3 ear)
        {
            var e = show[index];
            var burst = ringPoints != null
                ? ringPoints[index]
                : showCenter + (showRight * e.offset.x + Vector3.up * e.offset.y + showForward * e.offset.z) * reach;
            LaunchTo(burst, e, reach, ear);
            if (ringPoints == null || e.time >= ringCurtain) return;
            for (int k = 1; k <= RingEchoes; k++)
            {
                var turn = Quaternion.Euler(0f, k * 360f / (RingEchoes + 1), 0f);
                LaunchTo(ringAxis + turn * (burst - ringAxis), RingEcho(e, k), reach, ear);
            }
        }

        /// <summary>The <paramref name="k"/>th echo of a ring shell: same timing and size, a different style and palette.</summary>
        public static ShowEvent RingEcho(in ShowEvent e, int k)
        {
            var echo = e;
            echo.style = ((e.style + 4 * k) % StyleCount + StyleCount) % StyleCount;
            echo.color = e.color + 3 * k;
            echo.accent = e.accent + 5 * k;
            return echo;
        }

        void LaunchTo(Vector3 burst, in ShowEvent e, float size, Vector3 ear)
        {
            float drift = 18f * size;
            var from = new Vector3(burst.x + Range(-drift, drift), Mathf.Min(launchHeight, burst.y - 40f * size), burst.z + Range(-drift, drift));
            Launch(from, burst, e.style, ColorAt(e.color), ColorAt(e.accent), e.scale * size, ear);
        }

        void Launch(Vector3 from, Vector3 burstAt, int style, Color color, Color accent, float scale, Vector3 ear)
        {
            if (style < MerryChristmas) style = ((style % StyleCount) + StyleCount) % StyleCount;
            if (flightCount >= flights.Length)
            {
                Burst(style, burstAt, color, accent, scale, ear);
                return;
            }
            float gravity = ShellGravity * reach;
            float rise = Mathf.Max(20f, burstAt.y - from.y);
            float duration = Mathf.Sqrt(1.2f * rise / gravity);
            var velocity = (burstAt - from) / duration;
            velocity.y += 0.5f * gravity * duration;   // reaches burstAt.y exactly at t = duration
            flights[flightCount++] = new Flight { from = from, velocity = velocity, duration = duration, style = style, color = color, accent = accent, scale = scale, gravity = gravity };
            EmitOne(Layer.Shell, from, velocity, 2.6f, duration, Color.Lerp(SparkGold, color, style == Palm ? 0.1f : 0.3f));
            QueueSound(SoundWhoosh, from, 0f, ear);
        }

        static Vector3 ShellPosition(in Flight f, float t) => f.from + f.velocity * t + Vector3.down * (0.5f * f.gravity * t * t);

        static Vector3 ShellVelocity(in Flight f, float t) => f.velocity + Vector3.down * (f.gravity * t);

        void Burst(int style, Vector3 at, Color color, Color accent, float scale, Vector3 ear)
        {
            float d = Density, radius;
            switch (style)
            {
                case Peony:
                    radius = 80f * scale;
                    Sphere(Layer.Star, at, Count(170, d), radius, color, 1.9f, 2.5f, 2.8f, 0.05f);
                    if (Next() < 0.65f) Sphere(Layer.Star, at, Count(50, d), radius * 0.42f, accent, 1.6f, 2.1f, 2.4f, 0.05f);
                    break;
                case Chrysanthemum:
                    radius = 92f * scale;
                    Sphere(Layer.Streak, at, Count(120, d), radius, color, 2f, 2.6f, 2.3f, 0.07f, 0.5f);
                    QueueSound(SoundCrackle, at, 1.25f, ear);
                    break;
                case Willow:
                    radius = 75f * scale;
                    Sphere(Layer.Willow, at, Count(95, d), radius, Color.Lerp(WillowGold, color, 0.15f), 4.2f, 5.4f, 2.1f, 0.1f);
                    break;
                case Ring:
                    radius = 72f * scale;
                    RingBurst(at, Count(90, d), radius, color);
                    Sphere(Layer.Star, at, Count(30, d), radius * 0.3f, accent, 1.4f, 1.8f, 2.2f, 0.1f);
                    break;
                case Crossette:
                    radius = 48f * scale;
                    CrossetteBurst(at, Count(14, d), radius, color, scale, ear);
                    break;
                case Palm:
                    radius = 85f * scale;
                    PalmBurst(at, Count(10, d), radius, color, accent, d);
                    break;
                case Heart:
                    radius = 62f * scale;
                    color = Next() < 0.5f ? ShowColors[6] : ShowColors[2];
                    Outline(at, Count(90, d), radius, color, HeartShape);
                    Sphere(Layer.Glitter, at, Count(40, d), radius * 0.25f, ShowColors[1], 0.8f, 1.4f, 1.6f, 0.4f);
                    break;
                case StarShape:
                    radius = 66f * scale;
                    Outline(at, Count(100, d), radius, color, StarOutline);
                    Sphere(Layer.Star, at, Count(24, d), radius * 0.22f, accent, 1.4f, 1.8f, 2.2f, 0.1f);
                    break;
                case Snowflake:
                    radius = 64f * scale;
                    SnowflakeBurst(at, d, radius, Color.Lerp(ShowColors[10], Color.white, 0.3f));
                    break;
                case XmasTree:
                    radius = 70f * scale;
                    XmasTreeBurst(at, d, radius);
                    break;
                case Rainbow:
                    radius = 85f * scale;
                    RainbowBurst(at, Count(190, d), radius);
                    break;
                case Saturn:
                    radius = 78f * scale;
                    Sphere(Layer.Star, at, Count(80, d), radius * 0.45f, color, 1.8f, 2.3f, 2.6f, 0.06f);
                    RingBurst(at, Count(110, d), radius, accent, 38f, 58f);
                    break;
                case MerryChristmas:
                case HappyNewYear:
                    radius = 90f * scale;
                    color = style == MerryChristmas ? HollyRed : ShowColors[0];
                    TextBurst(style - MerryChristmas, at, scale, ear);
                    break;
                default:
                    radius = 60f * scale;
                    Sphere(Layer.Glitter, at, Count(280, d), radius, Color.Lerp(ShowColors[1], color, 0.35f), 0.9f, 1.6f, 1.8f, 0.45f);
                    QueueSound(SoundCrackle, at, 0.35f, ear);
                    break;
            }

            // A brief bright core, then the director's flash.
            EmitOne(Layer.Flash, at, Vector3.zero, radius * 1.5f, 0.35f, Color.Lerp(color, Color.white, 0.55f));
            float strength = style == Willow ? 0.65f : Mathf.Clamp01(0.75f + 0.25f * scale);
            flashColor = Color.Lerp(flashColor, color, strength / (flash + strength));
            flash = Mathf.Max(flash, strength);
            lingerUntil = Mathf.Max(lingerUntil, Time.time + 6f);
            QueueSound(SoundBoom, at, 0f, ear);
        }

        /// <summary>Stars spread evenly over a sphere (a Fibonacci lattice under a random rotation).</summary>
        void Sphere(Layer layer, Vector3 at, int count, float radius, Color color, float lifeMin, float lifeMax, float size, float jitter, float tipChance = 0f)
        {
            float speed = radius * LayerDrag[(int)layer];
            var rotation = RandomRotation();
            float spin = Next() * 2f * Mathf.PI;
            for (int i = 0; i < count; i++)
            {
                var v = rotation * Lattice(i, count, spin) * (speed * (1f + (Next() * 2f - 1f) * jitter)) + RandomSphere() * (speed * 0.02f);
                float life = Range(lifeMin, lifeMax);
                EmitOne(layer, at, v, size * Range(0.85f, 1.15f), life, color);
                if (tipChance > 0f && Next() < tipChance) AddSub(SubTip, at, v, layer, life * Range(0.5f, 0.65f), color, 1f);
            }
        }

        /// <summary>A flat ring that faces the camera, tilted a little so it reads as a slightly open ellipse.</summary>
        void RingBurst(Vector3 at, int count, float radius, Color color, float tiltMin = 0f, float tiltMax = 22f)
        {
            var normal = ViewerPosition() - at;
            normal = normal.sqrMagnitude > 1f ? normal.normalized : Vector3.forward;
            var u = Vector3.Cross(normal, Vector3.up);
            u = u.sqrMagnitude > 1e-4f ? u.normalized : Vector3.right;
            normal = Quaternion.AngleAxis(Range(tiltMin, tiltMax) * (Next() < 0.5f ? -1f : 1f), u) * normal;
            var w = Vector3.Cross(normal, u).normalized;
            float speed = radius * LayerDrag[(int)Layer.Star], spin = Next() * 2f * Mathf.PI;
            for (int i = 0; i < count; i++)
            {
                float a = spin + i * 2f * Mathf.PI / count;
                var dir = u * Mathf.Cos(a) + w * Mathf.Sin(a);
                EmitOne(Layer.Star, at, dir * (speed * Range(0.98f, 1.02f)), 2.8f * Range(0.9f, 1.1f), Range(1.8f, 2.3f), color);
            }
        }

        static readonly float[] BranchAt = { 0.45f, 0.72f }, Sides = { -1f, 1f }, SwagHeights = { 0.45f, 0.05f, -0.32f };
        static readonly Color[] Baubles = { HollyRed, ShowColors[4], ShowColors[9], ShowColors[1] };
        static readonly System.Func<float, Vector2> HeartShape = HeartPoint, StarOutline = StarPoint;
        /// <summary>Screen right and up for a flat burst at <paramref name="at"/> facing the viewer.</summary>
        void ViewPlane(Vector3 at, out Vector3 right, out Vector3 up)
        {
            var toViewer = ViewerPosition() - at;
            toViewer = toViewer.sqrMagnitude > 1f ? toViewer.normalized : Vector3.back;
            right = Vector3.Cross(toViewer, Vector3.up);
            right = right.sqrMagnitude > 1e-4f ? right.normalized : Vector3.right;
            up = Vector3.Cross(right, toViewer).normalized;
        }

        /// <summary>Stars that coast out to a flat outline; <paramref name="point"/> maps 0..1 round the outline to a unit shape.</summary>
        void Outline(Vector3 at, int count, float radius, Color color, System.Func<float, Vector2> point)
        {
            ViewPlane(at, out var right, out var up);
            float drag = LayerDrag[(int)Layer.Star];
            for (int i = 0; i < count; i++)
            {
                var p = point((i + 0.5f) / count);
                var v = (right * p.x + up * p.y) * (radius * drag) + RandomSphere() * (radius * drag * 0.015f);
                EmitOne(Layer.Star, at, v, 2.6f * Range(0.9f, 1.1f), Range(2f, 2.5f), color);
            }
        }

        public static Vector2 HeartPoint(float t)
        {
            float a = t * 2f * Mathf.PI, s = Mathf.Sin(a);
            return new Vector2(16f * s * s * s, 13f * Mathf.Cos(a) - 5f * Mathf.Cos(2f * a) - 2f * Mathf.Cos(3f * a) - Mathf.Cos(4f * a) + 3f) / 17f;
        }

        /// <summary>Five-pointed star outline, point up, walked evenly along its ten edges.</summary>
        public static Vector2 StarPoint(float t)
        {
            float edge = t * 10f;
            int k = Mathf.Min(9, (int)edge);
            return Vector2.Lerp(StarVertex(k), StarVertex(k + 1), edge - k);
        }

        static Vector2 StarVertex(int k)
        {
            float a = Mathf.PI * 0.5f + k * Mathf.PI / 5f, r = k % 2 == 0 ? 1f : 0.42f;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
        }

        /// <summary>Six arms, each with two pairs of branches, glittering at the tips.</summary>
        void SnowflakeBurst(Vector3 at, float d, float radius, Color color)
        {
            ViewPlane(at, out var right, out var up);
            float drag = LayerDrag[(int)Layer.Star], spin = Next() * Mathf.PI / 3f;
            int perArm = Mathf.Max(4, Mathf.RoundToInt(7 * d)), perBranch = Mathf.Max(2, Mathf.RoundToInt(3 * d));
            void Dot(Vector2 p, float size)
            {
                var v = (right * p.x + up * p.y) * (radius * drag);
                EmitOne(Layer.Star, at, v, size, Range(2f, 2.5f), color);
            }
            for (int arm = 0; arm < 6; arm++)
            {
                float a = spin + arm * Mathf.PI / 3f;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                for (int i = 1; i <= perArm; i++) Dot(dir * (i / (float)perArm), 2.4f);
                foreach (float at01 in BranchAt)
                    foreach (float side in Sides)
                    {
                        float b = a + side * 0.9f;
                        var branch = new Vector2(Mathf.Cos(b), Mathf.Sin(b));
                        for (int i = 1; i <= perBranch; i++) Dot(dir * at01 + branch * (0.28f * (1f - at01 * 0.4f) * i / perBranch), 2.1f);
                    }
                var tip = (right * dir.x + up * dir.y) * (radius * LayerDrag[(int)Layer.Glitter]);
                EmitOne(Layer.Glitter, at, tip, 2f, Range(1.6f, 2.2f), Color.white);
            }
        }

        /// <summary>A green tree outline with garland swags, coloured baubles, a trunk and a gold star on top.</summary>
        void XmasTreeBurst(Vector3 at, float d, float radius)
        {
            ViewPlane(at, out var right, out var up);
            float drag = LayerDrag[(int)Layer.Star];
            void Dot(Vector2 p, float size, Color c, float life)
            {
                var v = (right * p.x + up * p.y) * (radius * drag);
                EmitOne(Layer.Star, at, v, size, life, c);
            }
            Vector2 apex = new Vector2(0f, 1f), left = new Vector2(-0.7f, -0.55f), rightBase = new Vector2(0.7f, -0.55f);
            int side = Count(26, d), baseDots = Count(14, d);
            for (int i = 0; i < side; i++)
            {
                float t = (i + 0.5f) / side;
                Dot(Vector2.Lerp(apex, left, t), 2.5f, TreeGreen, Range(2.2f, 2.6f));
                Dot(Vector2.Lerp(apex, rightBase, t), 2.5f, TreeGreen, Range(2.2f, 2.6f));
            }
            for (int i = 0; i < baseDots; i++) Dot(Vector2.Lerp(left, rightBase, (i + 0.5f) / baseDots), 2.5f, TreeGreen, Range(2.2f, 2.6f));
            // Garland swags across the tree, sagging between the sides.
            foreach (float h in SwagHeights)
            {
                float half = 0.7f * (1f - h) / 1.55f;
                int n = Count(9, d);
                for (int i = 0; i < n; i++)
                {
                    float s = (i + 0.5f) / n, x = Mathf.Lerp(-half, half, s);
                    Dot(new Vector2(x, h - 0.12f * Mathf.Sin(s * Mathf.PI) + 0.05f), 1.8f, ShowColors[0], Range(2f, 2.4f));
                }
            }
            int bauble = Count(12, d);
            for (int i = 0; i < bauble; i++)
            {
                float y = Range(-0.5f, 0.75f), half = 0.7f * (1f - y) / 1.55f * 0.8f;
                Dot(new Vector2(Range(-half, half), y), 2.8f, Baubles[i % Baubles.Length], Range(1.9f, 2.4f));
            }
            for (int i = 0; i < 3; i++) Dot(new Vector2(0f, -0.62f - i * 0.09f), 2.4f, ShowColors[8], Range(2f, 2.4f));
            for (int k = 0; k < 10; k++) Dot(new Vector2(0f, 1.12f) + StarVertex(k) * 0.14f, 2.6f, ShowColors[0], Range(2.2f, 2.6f));
            EmitOne(Layer.Glitter, at + up * (radius * 1.12f), Vector3.zero, 3f, 2.2f, Color.white);
        }

        /// <summary>A peony whose stars run through the rainbow from pole to pole.</summary>
        void RainbowBurst(Vector3 at, int count, float radius)
        {
            float speed = radius * LayerDrag[(int)Layer.Star], spin = Next() * 2f * Mathf.PI, offset = Next();
            var rotation = RandomRotation();
            for (int i = 0; i < count; i++)
            {
                var v = rotation * Lattice(i, count, spin) * (speed * Range(0.96f, 1.04f));
                var c = Color.HSVToRGB(Mathf.Repeat(offset + i / (float)count * 0.9f, 1f), 0.85f, 1f);
                EmitOne(Layer.Star, at, v, 2.7f * Range(0.85f, 1.15f), Range(2f, 2.6f), c);
            }
        }

        // ---------------- messages ----------------

        // 5 x 7 capitals, top row first; only the letters the messages use.
        static readonly Dictionary<char, string[]> Glyphs = new Dictionary<char, string[]>
        {
            ['A'] = new[] { "01110", "10001", "10001", "11111", "10001", "10001", "10001" },
            ['C'] = new[] { "01110", "10001", "10000", "10000", "10000", "10001", "01110" },
            ['E'] = new[] { "11111", "10000", "10000", "11110", "10000", "10000", "11111" },
            ['H'] = new[] { "10001", "10001", "10001", "11111", "10001", "10001", "10001" },
            ['I'] = new[] { "01110", "00100", "00100", "00100", "00100", "00100", "01110" },
            ['M'] = new[] { "10001", "11011", "10101", "10101", "10001", "10001", "10001" },
            ['N'] = new[] { "10001", "11001", "10101", "10011", "10001", "10001", "10001" },
            ['P'] = new[] { "11110", "10001", "10001", "11110", "10000", "10000", "10000" },
            ['R'] = new[] { "11110", "10001", "10001", "11110", "10100", "10010", "10001" },
            ['S'] = new[] { "01111", "10000", "10000", "01110", "00001", "00001", "11110" },
            ['T'] = new[] { "11111", "00100", "00100", "00100", "00100", "00100", "00100" },
            ['W'] = new[] { "10001", "10001", "10001", "10101", "10101", "10101", "01010" },
            ['Y'] = new[] { "10001", "10001", "01010", "00100", "00100", "00100", "00100" },
        };

        // Declared after Glyphs: static fields initialise in order.
        static readonly List<Vector3>[] MessageDots = { TextDots(Messages[0]), TextDots(Messages[1]) };

        public static bool HasGlyph(char c) => c == ' ' || Glyphs.ContainsKey(c);

        /// <summary>
        /// The lit dots of <paramref name="text"/> in letter-grid units, centred on the origin (x right, y up);
        /// z is the index of the letter the dot belongs to, counting letters only.
        /// </summary>
        public static List<Vector3> TextDots(string text)
        {
            var dots = new List<Vector3>();
            float width = text.Length * 6f - 1f;
            int letter = 0;
            for (int c = 0; c < text.Length; c++)
            {
                if (!Glyphs.TryGetValue(text[c], out var rows)) continue;
                for (int row = 0; row < 7; row++)
                    for (int col = 0; col < 5; col++)
                        if (rows[row][col] == '1')
                            dots.Add(new Vector3(c * 6f + col - (width - 1f) * 0.5f, 3f - row, letter));
                letter++;
            }
            return dots;
        }

        /// <summary>Half width and height in metres of a burst <paramref name="message"/>, its letters' glow included.</summary>
        public static Vector2 MessageHalfSize(int message, float scale, float reach)
        {
            float x = 0f, y = 0f;
            foreach (var dot in MessageDots[message]) { x = Mathf.Max(x, Mathf.Abs(dot.x)); y = Mathf.Max(y, Mathf.Abs(dot.y)); }
            float pitch = LetterPitch * scale, glow = LetterSize * 0.6f * reach;
            return new Vector2(x * pitch + glow, y * pitch + glow);
        }

        /// <summary>Christmas letters alternate holly red and green; New Year letters cycle gold, champagne and ice.</summary>
        static Color LetterColor(int message, int letter)
        {
            if (message == 0) return letter % 2 == 0 ? HollyRed : TreeGreen;
            int k = letter % 3;
            return k == 0 ? new Color(1f, 0.76f, 0.3f) : k == 1 ? ShowColors[1] : ShowColors[4];
        }

        /// <summary>The message pops out from the shell into its letters and holds; <see cref="SparkleDown"/> follows.</summary>
        void TextBurst(int message, Vector3 at, float scale, Vector3 ear)
        {
            bool framed = overlayRight.sqrMagnitude > 0.5f;
            var right = framed ? overlayRight : Vector3.Cross(Vector3.up, at - ViewerPosition());
            right = right.sqrMagnitude > 1e-4f ? right.normalized : Vector3.right;
            if (message == 0)
                NycGame.Look.NightSky.Instance?.ShootBehind(framed ? overlayEye : ViewerPosition(), at, right, MessageHalfSize(message, scale, reach), 0.15f, TextHold + 0.7f);
            float pitch = LetterPitch * scale, drag = LayerDrag[(int)Layer.Letter];
            foreach (var dot in MessageDots[message])
            {
                var offset = right * (dot.x * pitch) + Vector3.up * (dot.y * pitch);
                EmitOne(Layer.Letter, at, offset * drag, LetterSize * Range(0.9f, 1.1f), TextHold + 0.7f, LetterColor(message, (int)dot.z));
            }
            Sphere(Layer.Glitter, at, Count(120, Density), 60f * scale, ShowColors[1], 0.7f, 1.2f, 1.6f, 0.5f);
            if (fallCount < falls.Length)
                falls[fallCount++] = new TextFall { at = at, right = right, pitch = pitch, message = message, due = Time.time + TextHold };
            QueueSound(SoundCrackle, at, 0.4f, ear);
        }

        /// <summary>Each letter dot drips gold and twinkles as the words fade, so the message sparkles down the sky.</summary>
        void SparkleDown(in TextFall fall, Vector3 ear)
        {
            float d = Density;
            foreach (var dot in MessageDots[fall.message])
            {
                var p = fall.at + fall.right * (dot.x * fall.pitch) + Vector3.up * (dot.y * fall.pitch);
                var c = LetterColor(fall.message, (int)dot.z);
                EmitOne(Layer.Willow, p, Vector3.down * Range(1f, 4f) + RandomSphere() * 1.5f, 2.6f, Range(3f, 4.5f), Color.Lerp(c, WillowGold, 0.35f));
                EmitOne(Layer.Glitter, p, Vector3.down * Range(0.5f, 2f) + RandomSphere() * 3f, 2.4f, Range(2f, 3.4f), Color.Lerp(c, Color.white, 0.5f));
                if (Next() < d) EmitOne(Layer.Glitter, p, Vector3.down * Range(2f, 5f) + RandomSphere() * 2f, 2f, Range(2.5f, 4f), Color.Lerp(WillowGold, Color.white, 0.4f));
            }
            QueueSound(SoundCrackle, fall.at, 0f, ear);
        }

        /// <summary>Streaking stars that each split into a cross of four, with a crackle of glitter at the split.</summary>
        void CrossetteBurst(Vector3 at, int count, float radius, Color color, float scale, Vector3 ear)
        {
            var rotation = RandomRotation();
            float speed = radius * LayerDrag[(int)Layer.Streak], spin = Next() * 2f * Mathf.PI, split = Range(0.7f, 0.9f);
            for (int i = 0; i < count; i++)
            {
                var v = rotation * Lattice(i, count, spin) * (speed * Range(0.95f, 1.05f));
                float life = split * Range(0.97f, 1.03f);
                EmitOne(Layer.Streak, at, v, 2.6f, life, color);
                AddSub(SubCross, at, v, Layer.Streak, life, color, scale);
            }
            QueueSound(SoundCrackle, at, split, ear);
        }

        /// <summary>Heavy drooping fronds from the top of a bright trunk, each beaded with glitter.</summary>
        void PalmBurst(Vector3 at, int fronds, float radius, Color color, Color accent, float d)
        {
            float spin = Next() * 2f * Mathf.PI;
            float streakSpeed = radius * LayerDrag[(int)Layer.Streak], glitterSpeed = radius * LayerDrag[(int)Layer.Glitter];
            var bead = Color.Lerp(accent, Color.white, 0.4f);
            int beads = Count(10, d);
            for (int f = 0; f < fronds; f++)
            {
                float a = spin + f * 2f * Mathf.PI / fronds + Range(-0.15f, 0.15f);
                var dir = new Vector3(Mathf.Cos(a), Range(-0.1f, 0.65f), Mathf.Sin(a)).normalized;
                EmitOne(Layer.Streak, at, dir * (streakSpeed * Range(0.95f, 1.05f)), 3.4f, Range(2.4f, 2.9f), color);
                for (int b = 0; b < beads; b++)
                    EmitOne(Layer.Glitter, at, (dir + RandomSphere() * 0.03f).normalized * (glitterSpeed * Range(0.4f, 0.95f)), 1.6f, Range(1.2f, 2f), bead);
            }
        }

        void Resolve(in SubBurst s)
        {
            Predict(s.origin, s.velocity, s.drag, s.gravity, s.age, out var p, out var v);
            if (s.kind == SubCross)
            {
                var d = v.sqrMagnitude > 1e-4f ? v.normalized : Vector3.up;
                var a = Vector3.Cross(d, Vector3.up);
                a = a.sqrMagnitude > 1e-4f ? a.normalized : Vector3.right;
                a = Quaternion.AngleAxis(Next() * 90f, d) * a;
                var b = Vector3.Cross(d, a);
                float speed = 32f * s.scale * LayerDrag[(int)Layer.Streak];
                for (int k = 0; k < 4; k++)
                {
                    var dir = k == 0 ? a : k == 1 ? -a : k == 2 ? b : -b;
                    EmitOne(Layer.Streak, p, dir * speed + v * 0.25f, 2.1f, Range(1.1f, 1.5f), s.color);
                }
                for (int k = 0; k < 6; k++) EmitOne(Layer.Glitter, p, RandomSphere() * 20f + v * 0.2f, 1.6f, Range(0.4f, 0.8f), ShowColors[1]);
            }
            else
            {
                var tip = Color.Lerp(s.color, Color.white, 0.6f);
                for (int k = 0; k < 2; k++) EmitOne(Layer.Glitter, p, v * 0.6f + RandomSphere() * 4f, 1.5f, Range(0.5f, 1f), tip);
            }
        }

        /// <summary>Position and velocity after <paramref name="t"/> seconds under linear drag and gravity.</summary>
        static void Predict(Vector3 p0, Vector3 v0, float drag, float gravity, float t, out Vector3 p, out Vector3 v)
        {
            var terminal = new Vector3(0f, -gravity / drag, 0f);
            float e = Mathf.Exp(-drag * t);
            v = terminal + (v0 - terminal) * e;
            p = p0 + terminal * t + (v0 - terminal) * ((1f - e) / drag);
        }

        static Vector3 Lattice(int i, int count, float spin)
        {
            float y = 1f - 2f * (i + 0.5f) / count, r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)), a = i * GoldenAngle + spin;
            return new Vector3(r * Mathf.Cos(a), y, r * Mathf.Sin(a));
        }

        void EmitOne(Layer layer, Vector3 position, Vector3 velocity, float size, float lifetime, Color color)
        {
            emit.position = position;
            emit.velocity = velocity;
            emit.startSize = layer == Layer.Flash ? size : size * reach;   // the flash is sized from the already scaled radius
            emit.startLifetime = lifetime;
            emit.startColor = color;
            layers[(int)layer].Emit(emit, 1);
        }

        void AddSub(byte kind, Vector3 origin, Vector3 velocity, Layer layer, float age, Color color, float scale)
        {
            if (subCount >= subs.Length) return;
            subs[subCount++] = new SubBurst
            {
                kind = kind, origin = origin, velocity = velocity, age = age, due = Time.time + age,
                drag = LayerDrag[(int)layer], gravity = LayerGravity[(int)layer] * reach, color = color, scale = scale,
            };
        }

        /// <summary>Queues a sound to play when it would reach the listener (343 m/s, capped at 2.5 s).</summary>
        void QueueSound(byte kind, Vector3 at, float after, Vector3 ear)
        {
            if (soundCount >= sounds.Length) return;
            float delay = Mathf.Min(MaxSoundDelay, Vector3.Distance(at, ear) / SpeedOfSound);
            sounds[soundCount++] = new DelayedSound { kind = kind, at = at, due = Time.time + after + delay };
        }

        float Density
        {
            get
            {
                int quality = GameServices.Settings.Quality;
                return density * (quality <= 0 ? 0.55f : quality == 1 ? 0.8f : 1f);
            }
        }

        static int Count(int n, float density) => Mathf.Max(4, Mathf.RoundToInt(n * density));

        static Color ColorAt(int index) => ShowColors[((index % ShowColors.Length) + ShowColors.Length) % ShowColors.Length];

        float Next() => (float)rng.NextDouble();

        float Range(float min, float max) => min + (max - min) * Next();

        Quaternion RandomRotation() => Quaternion.Euler(Next() * 360f, Next() * 360f, Next() * 360f);

        Vector3 RandomSphere()
        {
            for (int i = 0; i < 4; i++)
            {
                var p = new Vector3(Next() * 2f - 1f, Next() * 2f - 1f, Next() * 2f - 1f);
                if (p.sqrMagnitude <= 1f) return p;
            }
            return Vector3.zero;
        }

        Vector3 ListenerPosition()
        {
            if (listener == null && Time.unscaledTime >= nextListenerSearch)
            {
                listener = FindAnyObjectByType<AudioListener>();
                nextListenerSearch = Time.unscaledTime + 1f;
            }
            return listener != null ? listener.transform.position : ViewerPosition();
        }

        Vector3 ViewerPosition()
        {
            var cam = Camera.main;
            return cam != null ? cam.transform.position : transform.position;
        }

        // ---------------- particle layers ----------------

        ParticleSystem BuildLayer(Layer layer, MaterialPropertyBlock block, int baseColorId)
        {
            int i = (int)layer;
            var go = new GameObject("Fireworks" + layer);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 10f;
            main.loop = true;
            main.playOnAwake = false;
            main.maxParticles = LayerCapacity[i];
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.gravityModifier = LayerGravity[i] / Mathf.Max(0.01f, -Physics.gravity.y);

            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;

            // Drag is applied in LateUpdate: the Limit Velocity module's drag takes a fixed number of m/s off each
            // second (or scales with speed squared), not the proportional drag the burst maths assumes.

            var colour = ps.colorOverLifetime;
            colour.enabled = true;
            colour.color = new ParticleSystem.MinMaxGradient(LayerGradient(layer));
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, LayerSize(layer));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = starMaterial;
            renderer.sortMode = ParticleSystemSortMode.None;
            renderer.minParticleSize = 0f;
            renderer.maxParticleSize = 1f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;

            float trail = layer == Layer.Shell ? 0.14f : layer == Layer.Streak ? 0.34f : layer == Layer.Willow ? 0.6f : 0f;
            if (trail > 0f && trailMaterial != null)
            {
                var trails = ps.trails;
                trails.enabled = true;
                trails.mode = ParticleSystemTrailMode.PerParticle;
                trails.ratio = 1f;
                trails.lifetime = trail;   // a fraction of each particle's lifetime
                trails.minVertexDistance = layer == Layer.Willow ? 2f : layer == Layer.Shell ? 4f : 3f;
                trails.worldSpace = true;
                trails.dieWithParticles = false;
                trails.textureMode = ParticleSystemTrailTextureMode.Stretch;
                trails.sizeAffectsWidth = true;
                trails.sizeAffectsLifetime = false;
                trails.inheritParticleColor = true;
                trails.generateLightingData = false;
                trails.widthOverTrail = new ParticleSystem.MinMaxCurve(layer == Layer.Shell ? 0.5f : 0.65f, AnimationCurve.Linear(0f, 1f, 1f, 0.15f));
                trails.colorOverTrail = new ParticleSystem.MinMaxGradient(Ramp(Color.white, (0f, 1f), (1f, 0f)));
                renderer.trailMaterial = trailMaterial;
            }

            // Shared material assets stay untouched: the HDR gain goes in per renderer.
            float gain = LayerGain[i] * brightness;
            block.SetVector(baseColorId, new Vector4(gain, gain, gain, 1f));
            renderer.SetPropertyBlock(block);
            ps.Play();
            return ps;
        }

        static Gradient LayerGradient(Layer layer)
        {
            switch (layer)
            {
                case Layer.Spark: return Ramp(new Color(1f, 0.55f, 0.3f), (0f, 1f), (0.6f, 0.8f), (1f, 0f));
                // Stars burn steadily, then sputter out.
                case Layer.Star: return Ramp(Color.white, (0f, 1f), (0.62f, 1f), (0.72f, 0.35f), (0.8f, 1f), (0.88f, 0.3f), (0.94f, 0.8f), (1f, 0f));
                case Layer.Streak: return Ramp(Color.white, (0f, 1f), (0.7f, 0.9f), (1f, 0f));
                case Layer.Willow: return Ramp(new Color(1f, 0.6f, 0.3f), (0f, 1f), (0.55f, 0.85f), (1f, 0f));
                // Strobing; random lifetimes put every glitter star out of phase.
                case Layer.Glitter: return Ramp(Color.white, (0f, 1f), (0.14f, 0.12f), (0.28f, 1f), (0.42f, 0.1f), (0.56f, 1f), (0.7f, 0.12f), (0.84f, 0.8f), (1f, 0f));
                case Layer.Flash: return Ramp(Color.white, (0f, 1f), (0.2f, 0.55f), (1f, 0f));
                // Letters burn steady with a soft shimmer, then fade as they sparkle down.
                case Layer.Letter: return Ramp(Color.white, (0f, 1f), (0.4f, 0.85f), (0.55f, 1f), (0.8f, 0.9f), (1f, 0f));
                default: return Ramp(Color.white, (0f, 1f), (1f, 1f));
            }
        }

        static Gradient Ramp(Color end, params (float time, float alpha)[] alphas)
        {
            var keys = new GradientAlphaKey[alphas.Length];
            for (int i = 0; i < keys.Length; i++) keys[i] = new GradientAlphaKey(alphas[i].alpha, alphas[i].time);
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 0.25f), new GradientColorKey(end, 1f) }, keys);
            return g;
        }

        static AnimationCurve LayerSize(Layer layer)
        {
            switch (layer)
            {
                case Layer.Spark: return AnimationCurve.Linear(0f, 1f, 1f, 0.3f);
                case Layer.Star: return new AnimationCurve(new Keyframe(0f, 1.6f), new Keyframe(0.08f, 1f), new Keyframe(0.85f, 0.75f), new Keyframe(1f, 0.3f));
                case Layer.Streak: return new AnimationCurve(new Keyframe(0f, 1.4f), new Keyframe(0.1f, 1f), new Keyframe(1f, 0.4f));
                case Layer.Willow: return new AnimationCurve(new Keyframe(0f, 1.3f), new Keyframe(0.15f, 1f), new Keyframe(1f, 0.45f));
                case Layer.Glitter: return AnimationCurve.Linear(0f, 1f, 1f, 0.5f);
                case Layer.Flash: return new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.25f, 1f), new Keyframe(1f, 1.1f));
                case Layer.Letter: return new AnimationCurve(new Keyframe(0f, 1.8f), new Keyframe(0.1f, 1f), new Keyframe(0.8f, 1f), new Keyframe(1f, 0.4f));
                default: return AnimationCurve.Linear(0f, 1f, 1f, 1f);
            }
        }
    }
}
