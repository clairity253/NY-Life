using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

namespace NycGame.Limo
{
    /// <summary>
    /// The ride's camera: a chase view trailing the limo, or the back seat looking out of the curb-side window. It
    /// outranks the player camera while enabled, so the Cinemachine brain hands the view over and back.
    /// </summary>
    [RequireComponent(typeof(CinemachineCamera))]
    public class LimoCamera : MonoBehaviour
    {
        [SerializeField] Transform backSeat;

        CinemachineCamera cam;
        Transform car;
        Vector3 eye;
        int mask;
        CinemachineBrain brain;
        Coroutine cut;
        CinemachineBlendDefinition savedBlend;

        public bool BackSeat { get; private set; }

        void Awake()
        {
            cam = GetComponent<CinemachineCamera>();
            cam.Priority = 30;
            cam.enabled = false;
            mask = ~LayerMask.GetMask("Player", "Glass", "Ignore Raycast");
        }

        public void Begin(Transform limo)
        {
            car = limo;
            BackSeat = false;
            SetNear();
            eye = RideCamera.ChaseEye(car.position, car.forward);
            Place(0f);
            Cut();
            cam.enabled = true;
        }

        public void End()
        {
            Cut();
            cam.enabled = false;
            car = null;
        }

        /// <summary>Hand over without a blend: the ride starts and ends behind a fade, often far from where the view was.</summary>
        void Cut()
        {
            if (brain == null && Camera.main != null) brain = Camera.main.GetComponent<CinemachineBrain>();
            if (brain == null) return;
            if (cut != null) StopCoroutine(cut);
            else savedBlend = brain.DefaultBlend;
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);
            cut = StartCoroutine(RestoreBlend());
        }

        IEnumerator RestoreBlend()
        {
            yield return null;
            yield return null;
            brain.DefaultBlend = savedBlend;
            cut = null;
        }

        public void Toggle()
        {
            BackSeat = !BackSeat;
            SetNear();
            if (!BackSeat && car != null) eye = RideCamera.ChaseEye(car.position, car.forward);
        }

        void SetNear()
        {
            var lens = cam.Lens;
            lens.NearClipPlane = BackSeat ? 0.05f : 0.2f;
            cam.Lens = lens;
        }

        void LateUpdate()
        {
            if (car != null) Place(Time.deltaTime);
        }

        void Place(float dt)
        {
            if (BackSeat && backSeat != null)
            {
                transform.SetPositionAndRotation(backSeat.position, backSeat.rotation);
                return;
            }
            var look = RideCamera.ChaseLook(car.position, car.forward);
            eye = dt > 0f ? RideCamera.Follow(eye, RideCamera.ChaseEye(car.position, car.forward), RideCamera.FollowRate, dt) : eye;
            // Cast from above the roof so the limo's own body never pulls the camera in.
            var from = car.position + Vector3.up * 3f;
            var toEye = eye - from;
            var shown = eye;
            if (Physics.SphereCast(from, 0.3f, toEye.normalized, out var hit, toEye.magnitude, mask, QueryTriggerInteraction.Ignore))
                shown = from + toEye.normalized * Mathf.Max(hit.distance - 0.2f, 1.5f);
            transform.SetPositionAndRotation(shown, Quaternion.LookRotation(look - shown));
        }
    }
}
