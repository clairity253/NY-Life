using NycGame.World;
using UnityEngine;

namespace NycGame.Audio
{
    /// <summary>Crossfades street, interior, wind, elevator, shop and Empire State ambience (the lobby's hall, the wind on the 86th-floor deck) based on the player's area.</summary>
    public class AmbientAudio : MonoBehaviour
    {
        [SerializeField] AreaTracker areaTracker;
        [SerializeField] float fadeSpeed = 1.2f;
        [SerializeField] float streetVolume = 0.5f;
        [SerializeField] float interiorVolume = 0.35f;
        [SerializeField] float windVolume = 0.55f;
        [SerializeField] float elevatorVolume = 0.4f;
        [SerializeField] float shopVolume = 0.3f;
        [SerializeField] float hallVolume = 0.32f;

        AudioSource street, interior, wind, elevator, shop, hall, oneShot;
        AudioClip ding;
        AudioClip[] shopClips;

        public static AmbientAudio Instance { get; private set; }

        void Awake()
        {
            Instance = this;
            var hum = ProceduralAudio.InteriorHum();
            street = MakeLoop(ProceduralAudio.CityStreet());
            interior = MakeLoop(hum);
            wind = MakeLoop(ProceduralAudio.Wind());
            elevator = MakeLoop(ProceduralAudio.ElevatorMotor());
            shopClips = new[] { hum, ProceduralAudio.FridgeHum(), ProceduralAudio.CafeChatter(), ProceduralAudio.BarMusic() };
            shop = MakeLoop(hum);
            hall = MakeLoop(ProceduralAudio.LobbyMurmur());
            ding = ProceduralAudio.Ding();

            var go = new GameObject("OneShot");
            go.transform.SetParent(transform, false);
            oneShot = go.AddComponent<AudioSource>();
            oneShot.spatialBlend = 0.6f;
            oneShot.playOnAwake = false;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        AudioSource MakeLoop(AudioClip clip)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.volume = 0f;
            source.spatialBlend = 0f;
            source.playOnAwake = false;
            source.Play();
            return source;
        }

        void Update()
        {
            Area area = areaTracker != null ? areaTracker.Current : Area.Street;
            float k = fadeSpeed * Time.unscaledDeltaTime;
            Fade(street, streetVolume * StreetShare(area), k);
            Fade(interior, interiorVolume * InteriorShare(area), k);
            Fade(wind, windVolume * WindShare(area), k);
            Fade(elevator, InCar(area) ? elevatorVolume : 0f, k);
            Fade(hall, area == Area.EmpireLobby ? hallVolume : 0f, k);

            if (area == Area.Shop && areaTracker.CurrentZone != null)
            {
                var clip = shopClips[(int)areaTracker.CurrentZone.ambience];
                if (shop.clip != clip) { shop.clip = clip; shop.Play(); }
            }
            Fade(shop, area == Area.Shop ? shopVolume : 0f, k);
        }

        public static float StreetShare(Area area)
        {
            switch (area)
            {
                case Area.Street: return 1f;
                case Area.Lobby:
                case Area.Shop: return 0.25f;
                case Area.Terrace: return 0.2f;
                case Area.EmpireDeck: return 0.35f;
                case Area.EmpireLobby: return 0.12f;
                default: return 0f;
            }
        }

        public static float InteriorShare(Area area)
        {
            switch (area)
            {
                case Area.Lobby:
                case Area.Penthouse: return 1f;
                case Area.EmpireFloor: return 0.6f;
                case Area.EmpireLobby: return 0.5f;
                case Area.Elevator:
                case Area.EmpireElevator: return 0.4f;
                default: return 0f;
            }
        }

        public static float WindShare(Area area)
        {
            switch (area)
            {
                case Area.Terrace:
                case Area.EmpireDeck: return 1f;
                case Area.Penthouse: return 0.15f;
                case Area.EmpireFloor: return 0.12f;
                default: return 0f;
            }
        }

        public static bool InCar(Area area) => area == Area.Elevator || area == Area.EmpireElevator;

        static void Fade(AudioSource source, float target, float step) =>
            source.volume = Mathf.MoveTowards(source.volume, target, step);

        public void PlayDing(Vector3 position)
        {
            oneShot.transform.position = position;
            oneShot.PlayOneShot(ding, 0.7f);
        }
    }
}
