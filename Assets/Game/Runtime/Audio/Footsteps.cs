using System.Collections;
using NycGame.Player;
using NycGame.World;
using UnityEngine;

namespace NycGame.Audio
{
    /// <summary>Plays a footstep for every stride of planar distance the player covers on the ground.</summary>
    public class Footsteps : MonoBehaviour
    {
        /// <summary>Speed where the walk clip plays at full speed in <see cref="NycGame.Player.PlayerAnimator"/>; above it the run blend starts.</summary>
        const float RunBlendStart = 1.6f;
        const float MinAirTime = 0.2f;

        [SerializeField] PlayerController player;
        [SerializeField] float walkStride = 0.83f;
        [SerializeField] float runStride = 1.97f;
        [SerializeField] float walkVolume = 0.35f;
        [SerializeField] float runVolume = 0.5f;

        static readonly (float delay, float gain)[] HallEchoes = { (0.09f, 0.32f), (0.21f, 0.16f), (0.37f, 0.07f) };
        static readonly (float delay, float gain)[] NoEchoes = new (float, float)[0];

        /// <summary>Echoes of each step: none outdoors, three fading repeats off the Empire State lobby's marble (WebGL has no reverb).</summary>
        public static (float delay, float gain)[] Echoes(Area area) => area == Area.EmpireLobby ? HallEchoes : NoEchoes;

        AudioSource source, echo;
        AreaTracker tracker;
        AudioClip[] clips;
        float travelled, airTime;
        int lastClip = -1;

        void Awake()
        {
            if (player == null) player = GetComponent<PlayerController>();
            clips = StreetSounds.Footsteps;

            var go = new GameObject("Footsteps");
            go.transform.SetParent(transform, false);
            source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0.5f;
            source.minDistance = 1f;
            source.maxDistance = 20f;
            source.dopplerLevel = 0f;

            tracker = GetComponent<AreaTracker>();
            var echoGo = new GameObject("FootstepEchoes");
            echoGo.transform.SetParent(transform, false);
            echo = echoGo.AddComponent<AudioSource>();
            echo.playOnAwake = false;
            echo.spatialBlend = 0f;
            echo.dopplerLevel = 0f;
        }

        void Update()
        {
            if (player == null) return;
            if (player.IsRiding)
            {
                travelled = 0f;
                airTime = 0f;
                return;
            }
            if (!player.IsGrounded)
            {
                airTime += Time.deltaTime;
                return;
            }

            float speed = player.PlanarSpeed;
            bool running = speed > Mathf.Lerp(RunBlendStart, player.RunSpeed, 0.5f);
            if (airTime > MinAirTime)
            {
                Step(running ? runVolume : walkVolume);
                travelled = 0f;
            }
            airTime = 0f;

            float stride = running ? runStride : walkStride;
            travelled += speed * Time.deltaTime;
            if (travelled < stride) return;
            travelled = Mathf.Repeat(travelled, stride);
            Step(running ? runVolume : walkVolume);
        }

        void Step(float volume)
        {
            int index = Random.Range(0, clips.Length);
            if (index == lastClip) index = (index + 1) % clips.Length;
            lastClip = index;
            source.pitch = Random.Range(0.9f, 1.1f);
            source.PlayOneShot(clips[index], volume);

            var area = tracker != null ? tracker.Current : Area.Street;
            foreach (var (delay, gain) in Echoes(area)) StartCoroutine(Echo(clips[index], volume * gain, delay));
        }

        IEnumerator Echo(AudioClip clip, float volume, float delay)
        {
            yield return new WaitForSeconds(delay);
            echo.pitch = source.pitch * 0.96f;
            echo.PlayOneShot(clip, volume);
        }
    }
}
