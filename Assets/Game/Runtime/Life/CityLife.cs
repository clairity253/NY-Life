using System.Collections.Generic;
using System.Diagnostics;
using NycGame.City;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace NycGame.Life
{
    [System.Serializable]
    public class CarModel
    {
        public GameObject prefab;
        public float length = 4.6f;
        public float weight = 1f;
    }

    /// <summary>Runs the living city: signals, traffic, pedestrians and their visuals.</summary>
    public class CityLife : MonoBehaviour
    {
        [SerializeField] CityLayout layout;
        [SerializeField] Transform player;
        [SerializeField] CarModel[] carModels = System.Array.Empty<CarModel>();
        [SerializeField] GameObject[] peoplePrefabs = System.Array.Empty<GameObject>();
        /// <summary>Indexed by intersection; null where an intersection has no signals.</summary>
        [SerializeField] Renderer[] signalBulbs = System.Array.Empty<Renderer>();
        [SerializeField] ParticleSystem[] steam = System.Array.Empty<ParticleSystem>();
        [SerializeField] int[] carCounts = { 20, 40, 55 };
        [SerializeField] int[] peopleCounts = { 25, 60, 85 };

        const float SidewalkTop = 0.15f;
        const float WalkClipSpeed = 1.35f;
        const float FullRateAnimation = 40f;
        const float SignalVisualRange = 150f;
        const float SteamRange = 80f;
        const int SpawnsPerFrame = 3;
        const float MaxStep = 0.1f;

        public TrafficSim Traffic { get; private set; }
        public PedestrianSim People { get; private set; }
        public RoadNetwork Network { get; private set; }
        public SignalController Signals { get; private set; }
        public float SimMilliseconds { get; private set; }
        public int CarCount => Traffic?.Cars.Count ?? 0;
        public int PeopleCount => People?.People.Count ?? 0;

        /// <summary>Raised every frame after the simulations tick, while <see cref="TrafficSim.Honks"/> is valid.</summary>
        public event System.Action AfterTick;

        class PersonView
        {
            public GameObject go;
            public int prefab;
            public Animator animator;
            public Renderer renderer;
            public bool walking = true;
        }

        readonly Dictionary<int, Stack<GameObject>> carPool = new Dictionary<int, Stack<GameObject>>();
        readonly Dictionary<int, Stack<PersonView>> personPool = new Dictionary<int, Stack<PersonView>>();
        readonly List<Car> carScratch = new List<Car>();
        readonly List<Pedestrian> pedScratch = new List<Pedestrian>();
        readonly Stopwatch stopwatch = new Stopwatch();
        SpawnRing carRing, walkRing;
        System.Random rng;
        MaterialPropertyBlock block;
        int[] shownRow;
        float totalWeight;
        Camera cam;
        int quality = -1;

        void Start()
        {
            if (layout == null)
            {
                Debug.LogWarning("[CityLife] No city layout; the city stays empty.");
                enabled = false;
                return;
            }
            Network = RoadNetwork.Build(layout.CreateGrid(), layout.sidewalkWidth);
            if (Network.LaneCount == 0 || carModels.Length == 0 || peoplePrefabs.Length == 0)
            {
                Debug.LogWarning("[CityLife] No lanes or no agent prefabs; the city stays empty.");
                enabled = false;
                return;
            }

            rng = new System.Random(layout.seed);
            var timing = new SignalTiming();
            Signals = new SignalController(timing, Network.GreenWaveOffsets(RoadNetwork.AvenueSpeed, timing.Cycle));
            Traffic = new TrafficSim(Network, Signals, layout.seed);
            People = new PedestrianSim(Network, Signals, layout.seed + 1);
            Traffic.Pedestrians = People;
            carRing = new SpawnRing(SpawnRing.LanePoints(Network, 8f), layout.seed + 2);
            walkRing = new SpawnRing(SpawnRing.WalkPoints(Network, 5f), layout.seed + 3);
            foreach (var m in carModels) totalWeight += Mathf.Max(0f, m.weight);
            block = new MaterialPropertyBlock();
            shownRow = new int[signalBulbs.Length];
            for (int i = 0; i < shownRow.Length; i++) shownRow[i] = -1;

            ApplyQuality();
            Prewarm();
            Seed();
            SyncVisuals(0f, true);
            UpdateSignals(true);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, MaxStep);
            if (QualitySettings.GetQualityLevel() != quality) ApplyQuality();

            var p = PlayerPosition3;
            var flat = new Vector2(p.x, p.z);
            Traffic.PlayerPosition = flat;
            Traffic.PlayerOnRoad = p.y < 0.08f;
            People.PlayerPosition = flat;
            People.PlayerPresent = p.y < 1f;

            stopwatch.Restart();
            Signals.Tick(dt);
            Traffic.Tick(dt);
            People.Tick(dt);
            stopwatch.Stop();
            SimMilliseconds = (float)stopwatch.Elapsed.TotalMilliseconds;
            AfterTick?.Invoke();

            Recycle(flat);
            SpawnUpTo(flat, SpawnsPerFrame, false);
            SyncVisuals(dt, false);
            UpdateSignals(false);
            UpdateSteam(flat);
        }

        Vector3 PlayerPosition3
        {
            get
            {
                if (player != null) return player.position;
                if (cam == null) cam = Camera.main;
                return cam != null ? cam.transform.position : Vector3.zero;
            }
        }

        int TargetCars => carCounts[Mathf.Clamp(quality, 0, carCounts.Length - 1)];
        int TargetPeople => peopleCounts[Mathf.Clamp(quality, 0, peopleCounts.Length - 1)];

        void ApplyQuality()
        {
            quality = Mathf.Clamp(QualitySettings.GetQualityLevel(), 0, 2);
            var shadows = quality == 0 ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
            if (People == null) return;
            foreach (var ped in People.People)
                if (ped.tag is PersonView view && view.renderer != null) view.renderer.shadowCastingMode = shadows;
        }

        // ---------------- spawning ----------------

        void Prewarm()
        {
            for (int i = 0; i < TargetCars; i++) ReturnCar(PickCarModel(), null);
            for (int i = 0; i < TargetPeople; i++) ReturnPerson(NewPerson(rng.Next(peoplePrefabs.Length)));
        }

        void Seed()
        {
            // Nothing is on screen yet at load, so the seed may use close and visible points.
            var flat = new Vector2(PlayerPosition3.x, PlayerPosition3.z);
            SpawnUpTo(flat, TargetCars + TargetPeople, true);
        }

        void SpawnUpTo(Vector2 player, int budget, bool seeding)
        {
            System.Func<Vector2, bool> visible = seeding ? (System.Func<Vector2, bool>)(_ => false) : IsVisible;
            float minOverride = seeding ? 8f : -1f;
            for (int tries = 0; budget > 0 && tries < budget * 3 && Traffic.Cars.Count < TargetCars; tries++)
            {
                if (!carRing.TryPick(player, visible, sp => Traffic.IsFree(sp.index, sp.distance, 10f), out var point, minOverride)) continue;
                int model = PickCarModel();
                var car = Traffic.Spawn(point.index, point.distance, model, carModels[model].length);
                car.speed = Network.segments[point.index].speedLimit * 0.6f;
                car.tag = TakeCar(model);
                budget--;
            }
            for (int tries = 0; budget > 0 && tries < budget * 3 && People.People.Count < TargetPeople; tries++)
            {
                if (!walkRing.TryPick(player, visible, sp => People.CountWithin(sp.position, 1.5f) == 0, out var point, minOverride)) continue;
                int prefab = rng.Next(peoplePrefabs.Length);
                var ped = People.Spawn(point.index, point.distance, prefab, 1.15f + (float)rng.NextDouble() * 0.45f);
                ped.tag = TakePerson(prefab);
                budget--;
            }
        }

        bool IsVisible(Vector2 p)
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return false;
            var v = cam.WorldToViewportPoint(new Vector3(p.x, 1f, p.y));
            return v.z > 0f && v.x > -0.15f && v.x < 1.15f && v.y > -0.3f && v.y < 1.3f;
        }

        void Recycle(Vector2 player)
        {
            carScratch.Clear();
            foreach (var car in Traffic.Stuck) if (!car.pinned) carScratch.Add(car);
            foreach (var car in Traffic.Cars)
                if (!car.pinned && carRing.ShouldRecycle(player, car.position)) carScratch.Add(car);
            foreach (var car in carScratch)
            {
                if (!Traffic.Cars.Contains(car)) continue;
                Traffic.Despawn(car);
                ReturnCar(car.model, car.tag as GameObject);
            }

            pedScratch.Clear();
            pedScratch.AddRange(People.Stuck);
            foreach (var ped in People.People)
                if (walkRing.ShouldRecycle(player, ped.position)) pedScratch.Add(ped);
            foreach (var ped in pedScratch)
            {
                if (!People.People.Contains(ped)) continue;
                People.Despawn(ped);
                if (ped.tag is PersonView view) ReturnPerson(view);
            }
        }

        int PickCarModel()
        {
            float pick = (float)rng.NextDouble() * totalWeight;
            for (int i = 0; i < carModels.Length; i++)
            {
                pick -= Mathf.Max(0f, carModels[i].weight);
                if (pick <= 0f) return i;
            }
            return carModels.Length - 1;
        }

        GameObject TakeCar(int model)
        {
            if (carPool.TryGetValue(model, out var stack) && stack.Count > 0)
            {
                var go = stack.Pop();
                go.SetActive(true);
                return go;
            }
            return Instantiate(carModels[model].prefab, transform);
        }

        void ReturnCar(int model, GameObject go)
        {
            if (go == null) go = Instantiate(carModels[model].prefab, transform);
            go.SetActive(false);
            if (!carPool.TryGetValue(model, out var stack)) carPool[model] = stack = new Stack<GameObject>();
            stack.Push(go);
        }

        PersonView NewPerson(int prefab)
        {
            var go = Instantiate(peoplePrefabs[prefab], transform);
            var view = new PersonView
            {
                go = go,
                prefab = prefab,
                animator = go.GetComponentInChildren<Animator>(),
                renderer = go.GetComponentInChildren<Renderer>(),
            };
            if (view.renderer != null && quality == 0) view.renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return view;
        }

        PersonView TakePerson(int prefab)
        {
            var view = personPool.TryGetValue(prefab, out var stack) && stack.Count > 0 ? stack.Pop() : NewPerson(prefab);
            view.go.SetActive(true);
            view.walking = true;
            if (view.animator != null)
            {
                view.animator.enabled = true;
                view.animator.Play("Walk", 0, (float)rng.NextDouble());
            }
            return view;
        }

        void ReturnPerson(PersonView view)
        {
            view.go.SetActive(false);
            if (!personPool.TryGetValue(view.prefab, out var stack)) personPool[view.prefab] = stack = new Stack<PersonView>();
            stack.Push(view);
        }

        // ---------------- visuals ----------------

        void SyncVisuals(float dt, bool snap)
        {
            foreach (var car in Traffic.Cars)
            {
                if (!(car.tag is GameObject go)) continue;
                var target = new Vector3(car.position.x, 0f, car.position.y);
                var rotation = Quaternion.LookRotation(new Vector3(car.forward.x, 0f, car.forward.y));
                go.transform.SetPositionAndRotation(target, rotation);
            }

            var playerPos = PlayerPosition3;
            float follow = snap ? 1f : 1f - Mathf.Exp(-12f * dt);
            float turn = snap ? 1f : 1f - Mathf.Exp(-8f * dt);
            int frame = Time.frameCount;
            foreach (var ped in People.People)
            {
                if (!(ped.tag is PersonView view)) continue;
                var edge = Network.edges[ped.edge];
                bool inRoadway = edge.IsCrosswalk && ped.distance > Network.CurbDistance && ped.distance < edge.length - Network.CurbDistance;
                var target = new Vector3(ped.position.x, inRoadway ? 0f : SidewalkTop, ped.position.y);
                var t = view.go.transform;
                var pos = (t.position - target).sqrMagnitude > 4f ? target : Vector3.Lerp(t.position, target, follow);
                var heading = Quaternion.LookRotation(new Vector3(ped.forward.x, 0f, ped.forward.y));
                t.SetPositionAndRotation(pos, Quaternion.Slerp(t.rotation, heading, turn));

                if (view.animator == null) continue;
                bool walking = ped.speed > 0.1f;
                if (walking != view.walking)
                {
                    view.walking = walking;
                    view.animator.CrossFade(walking ? "Walk" : "Idle", 0.2f);
                }
                view.animator.speed = walking ? ped.speed / WalkClipSpeed : 1f;

                bool near = (pos - playerPos).sqrMagnitude < FullRateAnimation * FullRateAnimation;
                if (near)
                {
                    if (!view.animator.enabled) view.animator.enabled = true;
                }
                else
                {
                    if (view.animator.enabled) view.animator.enabled = false;
                    if ((frame + ped.id) % 3 == 0) view.animator.Update(dt * 3f);
                }
            }
        }

        void UpdateSignals(bool force)
        {
            var p = PlayerPosition3;
            var flat = new Vector2(p.x, p.z);
            bool handOn = Mathf.Repeat(Time.time, 1f) < 0.5f;
            for (int i = 0; i < signalBulbs.Length && i < Network.IntersectionCount; i++)
            {
                var bulbs = signalBulbs[i];
                if (bulbs == null) continue;
                if (!force && (Network.IntersectionCenter(i) - flat).sqrMagnitude > SignalVisualRange * SignalVisualRange) continue;
                int row = SignalController.VisualRow(
                    Signals.CarLight(i, Approach.Avenue), Signals.CarLight(i, Approach.Street),
                    WalkCode(Signals.Walk(i, Approach.Avenue), handOn), WalkCode(Signals.Walk(i, Approach.Street), handOn));
                if (row == shownRow[i]) continue;
                shownRow[i] = row;
                bulbs.GetPropertyBlock(block);
                block.SetVector("_BaseMap_ST", new Vector4(1f, 1f, 0f, row / (float)SignalController.VisualRows));
                bulbs.SetPropertyBlock(block);
            }
        }

        static int WalkCode(WalkSignal walk, bool handOn) =>
            walk == WalkSignal.Walk ? 0 : walk == WalkSignal.DontWalk ? 1 : handOn ? 1 : 2;

        void UpdateSteam(Vector2 player)
        {
            foreach (var ps in steam)
            {
                if (ps == null) continue;
                var pos = ps.transform.position;
                bool near = (new Vector2(pos.x, pos.z) - player).sqrMagnitude < SteamRange * SteamRange;
                var emission = ps.emission;
                if (emission.enabled != near) emission.enabled = near;
            }
        }
    }
}
