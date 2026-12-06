using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NycGame.World
{
    /// <summary>
    /// Loads the Empire State lobby scene additively when the player comes within <see cref="LoadDistance"/> of its doors
    /// and unloads it beyond <see cref="UnloadDistance"/>. The doorway stays shut (closed doors with a collider) while the
    /// lobby isn't loaded.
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

        /// <summary>Whether the lobby should be loaded, with hysteresis so walking along the edge doesn't thrash.</summary>
        public static bool WantLoaded(bool loaded, float distance) => loaded ? distance <= UnloadDistance : distance < LoadDistance;

        void Start()
        {
            loaded = SceneManager.GetSceneByName(sceneName).isLoaded;
            if (closedDoors != null) closedDoors.SetActive(!loaded);
        }

        void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f || busy || player == null) return;
            timer = CheckInterval;
            bool want = WantLoaded(loaded, Vector3.Distance(player.position, entrance));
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
