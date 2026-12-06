using NycGame.Life;
using NycGame.World;
using UnityEngine;

namespace NycGame.Audio
{
    /// <summary>
    /// Spatial engine loops on the cars nearest the listener, horns for honking cars, occasional distant
    /// horns and a crowd murmur scaled by nearby pedestrians, all ducked by the player's area.
    /// </summary>
    public class TrafficAudio : MonoBehaviour
    {
        const int EngineVoices = 6;
        const float CarHeight = 0.7f;
        const float SpeedLimit = 11f;
        const float RepickInterval = 0.25f;
        const float VoiceFadeSpeed = 4f;
        const float MaxDistance = 60f;

        [SerializeField] CityLife life;
        [SerializeField] AreaTracker areaTracker;
        [SerializeField] Transform listener;
        [SerializeField] float engineVolume = 0.35f;
        [SerializeField, Range(0f, 1f)] float idleEngineLevel = 0.25f;
        [SerializeField] float hornVolume = 0.6f;
        [SerializeField] float hornRange = 60f;
        [SerializeField] float distantHornVolume = 0.08f;
        [SerializeField] Vector2 distantHornInterval = new Vector2(8f, 20f);
        [SerializeField] float crowdVolume = 0.3f;
        [SerializeField] float crowdRadius = 25f;
        [SerializeField] int crowdFullCount = 12;
        [SerializeField] float areaFadeTime = 0.5f;

        class EngineVoice
        {
            public AudioSource source;
            public Car car;
            public float gain, level;
        }

        readonly EngineVoice[] engines = new EngineVoice[EngineVoices];
        readonly Car[] nearest = new Car[EngineVoices];
        readonly float[] nearestDist = new float[EngineVoices];
        readonly AudioSource[] horns = new AudioSource[2];
        readonly Car[] hornCars = new Car[2];
        AudioSource distantHorn, crowd;
        int nextHorn;
        float master = 1f, crowdTarget, crowdLevel, repickTimer, distantHornTimer;

        void Awake()
        {
            if (life == null) life = FindAnyObjectByType<CityLife>();
            for (int i = 0; i < EngineVoices; i++)
                engines[i] = new EngineVoice { source = MakeLoop("Engine" + i, StreetSounds.Engine, 1f) };
            for (int i = 0; i < horns.Length; i++) horns[i] = MakeSource("Horn" + i, StreetSounds.Horn, 1f);
            distantHorn = MakeSource("DistantHorn", StreetSounds.Horn, 0f);
            crowd = MakeLoop("Crowd", StreetSounds.Crowd, 0f);
            distantHornTimer = Random.Range(distantHornInterval.x, distantHornInterval.y);
        }

        void OnEnable()
        {
            if (life != null) life.AfterTick += OnAfterTick;
        }

        void OnDisable()
        {
            if (life != null) life.AfterTick -= OnAfterTick;
        }

        AudioSource MakeSource(string name, AudioClip clip, float spatialBlend)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.playOnAwake = false;
            source.volume = 0f;
            source.spatialBlend = spatialBlend;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = 4f;
            source.maxDistance = MaxDistance;
            source.dopplerLevel = 0f;
            return source;
        }

        AudioSource MakeLoop(string name, AudioClip clip, float spatialBlend)
        {
            var source = MakeSource(name, clip, spatialBlend);
            source.loop = true;
            source.timeSamples = Random.Range(0, clip.samples);
            source.Play();
            return source;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            Area area = areaTracker != null ? areaTracker.Current : Area.Street;
            master = Mathf.MoveTowards(master, AreaVolume(area), dt / areaFadeTime);

            if (listener == null && Camera.main != null) listener = Camera.main.transform;
            Vector2 here = ListenerXZ();
            var traffic = life != null ? life.Traffic : null;
            var people = life != null ? life.People : null;

            if ((repickTimer -= dt) <= 0f)
            {
                repickTimer = RepickInterval;
                Repick(traffic, here);
                crowdTarget = people != null ? Mathf.Clamp01((float)people.CountWithin(here, crowdRadius) / crowdFullCount) : 0f;
            }

            UpdateEngines(dt);

            for (int i = 0; i < horns.Length; i++)
            {
                if (!horns[i].isPlaying) { hornCars[i] = null; continue; }
                if (hornCars[i] != null) horns[i].transform.position = CarPosition(hornCars[i]);
                horns[i].volume = hornVolume * master;
            }

            crowdLevel = Mathf.Lerp(crowdLevel, crowdTarget, 1f - Mathf.Exp(-dt * 2f));
            crowd.volume = crowdLevel * crowdVolume * master;

            if ((distantHornTimer -= dt) <= 0f)
            {
                distantHornTimer = Random.Range(distantHornInterval.x, distantHornInterval.y);
                distantHorn.pitch = Random.Range(0.9f, 1.1f);
                distantHorn.volume = distantHornVolume * master;
                distantHorn.Play();
            }
        }

        void Repick(TrafficSim traffic, Vector2 here)
        {
            int found = 0;
            if (traffic != null)
            {
                foreach (var car in traffic.Cars)
                {
                    float d = (car.position - here).sqrMagnitude;
                    if (d > MaxDistance * MaxDistance || (found == EngineVoices && d >= nearestDist[found - 1])) continue;
                    int i = found < EngineVoices ? found++ : EngineVoices - 1;
                    while (i > 0 && nearestDist[i - 1] > d)
                    {
                        nearest[i] = nearest[i - 1];
                        nearestDist[i] = nearestDist[i - 1];
                        i--;
                    }
                    nearest[i] = car;
                    nearestDist[i] = d;
                }
            }
            for (int i = found; i < EngineVoices; i++) nearest[i] = null;

            foreach (var voice in engines)
                if (voice.car != null && System.Array.IndexOf(nearest, voice.car) < 0) voice.car = null;

            // New cars only take voices that have faded out, so a loop never jumps position while audible.
            for (int i = 0; i < found; i++)
            {
                if (IsVoiced(nearest[i])) continue;
                foreach (var voice in engines)
                {
                    if (voice.car != null || voice.gain > 0f) continue;
                    voice.car = nearest[i];
                    break;
                }
            }
        }

        bool IsVoiced(Car car)
        {
            foreach (var voice in engines)
                if (voice.car == car) return true;
            return false;
        }

        void UpdateEngines(float dt)
        {
            foreach (var voice in engines)
            {
                var car = voice.car;
                voice.gain = Mathf.MoveTowards(voice.gain, car != null ? 1f : 0f, VoiceFadeSpeed * dt);
                if (car != null)
                {
                    float speed01 = Mathf.Clamp(car.speed / SpeedLimit, 0f, 1.3f);
                    voice.source.transform.position = CarPosition(car);
                    voice.source.pitch = 0.8f + 0.6f * speed01;
                    voice.level = Mathf.Lerp(idleEngineLevel, 1f, Mathf.Clamp01(speed01));
                }
                voice.source.volume = voice.level * voice.gain * engineVolume * master;
            }
        }

        void OnAfterTick()
        {
            var traffic = life.Traffic;
            if (traffic == null || traffic.Honks.Count == 0) return;
            Vector2 here = ListenerXZ();
            foreach (var car in traffic.Honks)
            {
                if ((car.position - here).sqrMagnitude > hornRange * hornRange) continue;
                int slot = -1;
                for (int k = 0; k < horns.Length && slot < 0; k++)
                {
                    int i = (nextHorn + k) % horns.Length;
                    if (!horns[i].isPlaying) slot = i;
                }
                if (slot < 0) return;
                nextHorn = (slot + 1) % horns.Length;
                hornCars[slot] = car;
                var source = horns[slot];
                source.transform.position = CarPosition(car);
                source.pitch = Random.Range(0.95f, 1.05f);
                source.volume = hornVolume * master;
                source.Play();
            }
        }

        Vector2 ListenerXZ()
        {
            if (listener == null) return Vector2.zero;
            Vector3 p = listener.position;
            return new Vector2(p.x, p.z);
        }

        static Vector3 CarPosition(Car car) => new Vector3(car.position.x, CarHeight, car.position.y);

        public static float AreaVolume(Area area)
        {
            switch (area)
            {
                case Area.Lobby: return 0.3f;
                case Area.Elevator:
                case Area.EmpireElevator: return 0.1f;
                case Area.EmpireFloor: return 0.05f;
                case Area.EmpireDeck: return 0.3f;
                case Area.Terrace: return 0.25f;
                case Area.Penthouse: return 0.1f;
                case Area.EmpireLobby: return 0.15f;
                default: return 1f;
            }
        }
    }
}
