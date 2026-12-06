using System.Collections;
using NycGame.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NycGame.World
{
    /// <summary>
    /// Loads the Empire State lobby scene additively when the player comes within <see cref="LoadDistance"/> of its doors
    /// and unloads it beyond <see cref="UnloadDistance"/>. The doorway stays shut (closed doors with a collider) while the
    /// lobby isn't loaded. It doesn't load or unload while the player rides, and follows a load made by the express
    /// elevator coming down.
    /// </summary>
    public class EmpireLobbyStreamer : MonoBehaviour
    {
        public const float LoadDistance = 60f, UnloadDistance = 80f;
        const float CheckInterval = 0.25f;

        public Transform player;
        public string sceneName = "EmpireLobby";
        public Vector3 entrance;
        public GameObject closedDoors;

        bool loaded, busy;
        float timer;
        PlayerController rider;

        /// <summary>Whether the lobby should be loaded, with hysteresis so walking along the edge doesn't thrash.</summary>
        public static bool WantLoaded(bool loaded, float distance) => loaded ? distance <= UnloadDistance : distance < LoadDistance;

        /// <summary>Mid-ride nothing changes: the express loads the lobby itself before coming down.</summary>
        public static bool WantLoaded(bool loaded, float distance, bool riding) => riding ? loaded : WantLoaded(loaded, distance);

        void Start()
        {
            loaded = SceneManager.GetSceneByName(sceneName).isLoaded;
            if (closedDoors != null) closedDoors.SetActive(!loaded);
            rider = player != null ? player.GetComponent<PlayerController>() : null;
        }

        void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f || busy || player == null) return;
            timer = CheckInterval;
            bool actual = SceneManager.GetSceneByName(sceneName).isLoaded;
            if (actual != loaded)
            {
                loaded = actual;
                if (closedDoors != null) closedDoors.SetActive(!loaded);
            }
            bool want = WantLoaded(loaded, Vector3.Distance(player.position, entrance), rider != null && rider.IsRiding);
            if (want != loaded) StartCoroutine(want ? Load() : Unload());
        }

        IEnumerator Load()
        {
            busy = true;
            var op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            if (op == null)
            {
                Debug.LogWarning($"[NYC] Couldn't load {sceneName}; the doors stay closed.");
                enabled = false;
                yield break;
            }
            yield return op;
            loaded = true;
            if (closedDoors != null) closedDoors.SetActive(false);
            busy = false;
        }

        IEnumerator Unload()
        {
            busy = true;
            if (closedDoors != null) closedDoors.SetActive(true);
            var op = SceneManager.UnloadSceneAsync(sceneName);
            if (op != null) yield return op;
            loaded = false;
            busy = false;
        }
    }
}
