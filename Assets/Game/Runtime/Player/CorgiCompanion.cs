using UnityEngine;
using UnityEngine.SceneManagement;

namespace NycGame.Player
{
    /// <summary>Spawns the player's <see cref="Corgi"/> beside him in his scene and tells it to follow.</summary>
    [RequireComponent(typeof(PlayerController))]
    public class CorgiCompanion : MonoBehaviour
    {
        [SerializeField] Corgi corgiPrefab;

        public Corgi Pet { get; private set; }

        void Start()
        {
            if (corgiPrefab == null) return;
            Pet = Instantiate(corgiPrefab);
            Pet.name = "Corgi";
            SceneManager.MoveGameObjectToScene(Pet.gameObject, gameObject.scene);
            Pet.Follow(GetComponent<PlayerController>());
        }

        void OnDestroy()
        {
            if (Pet != null) Destroy(Pet.gameObject);
        }
    }
}
