using NycGame.Interaction;
using NycGame.Player;
using Unity.Cinemachine;
using UnityEngine;

namespace NycGame.World
{
    /// <summary>
    /// A coin-operated tower viewer on the 86th-floor deck, or a telescope on the 102nd floor. Looking through it hands the view to its own camera, which
    /// zooms in and can be panned a little with the mouse, until the player steps away or presses the interact key again.
    /// </summary>
    public class Binoculars : MonoBehaviour, IInteractable
    {
        const float LookSensitivity = 0.08f;

        [SerializeField] CinemachineCamera view;
        [SerializeField] string noun = "binoculars";

        PlayerController player;
        Quaternion straight;
        Vector2 aim;
        float looking = -1f;

        public bool InUse => looking >= 0f;
        public string Prompt => InUse ? $"Step back from the {noun}" : $"Look through the {noun}";
        public bool CanInteract => view != null && (InUse || InReach());

        void Awake()
        {
            if (view == null) return;
            straight = view.transform.localRotation;
            view.Priority = 40;
            view.enabled = false;
        }

        public void Interact()
        {
            if (InUse) Stop();
            else Begin();
        }

        void Begin()
        {
            player = FindAnyObjectByType<PlayerController>();
            looking = 0f;
            aim = Vector2.zero;
            Apply();
            view.enabled = true;
        }

        void Stop()
        {
            looking = -1f;
            if (view != null) view.enabled = false;
        }

        void OnDisable() => Stop();

        void Update()
        {
            if (!InUse) return;
            if (player == null || player.IsRiding || BinocularMath.ShouldLeave(Planar(player.transform.position - transform.position)))
            {
                Stop();
                return;
            }
            looking += Time.deltaTime;
            var delta = (GameInput.Look != null ? GameInput.Look.ReadValue<Vector2>() : Vector2.zero) * LookSensitivity;
            aim = BinocularMath.Pan(aim, delta, view.Lens.FieldOfView);
            Apply();
        }

        void Apply()
        {
            var lens = view.Lens;
            lens.FieldOfView = BinocularMath.Fov(Mathf.Max(0f, looking));
            view.Lens = lens;
            view.transform.localRotation = straight * Quaternion.Euler(aim.y, aim.x, 0f);
        }

        bool InReach()
        {
            if (player == null) player = FindAnyObjectByType<PlayerController>();
            return player != null && !BinocularMath.ShouldLeave(Planar(player.transform.position - transform.position));
        }

        static float Planar(Vector3 v)
        {
            v.y = 0f;
            return v.magnitude;
        }
    }
}
