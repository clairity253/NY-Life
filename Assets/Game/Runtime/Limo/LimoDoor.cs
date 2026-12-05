using NycGame.Interaction;
using UnityEngine;

namespace NycGame.Limo
{
    /// <summary>The limo's rear door on the curb side: boards the ride while the limo waits at a stop.</summary>
    public class LimoDoor : MonoBehaviour, IInteractable
    {
        [SerializeField] LimoDriver driver;

        public string Prompt => driver.DoorPrompt;
        public bool CanInteract => driver != null && driver.CanBoard;
        public void Interact() => driver.Board();
    }
}
