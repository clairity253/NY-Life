using System.Collections;
using System.Collections.Generic;
using NycGame.Interaction;
using NycGame.Life;
using NycGame.Player;
using NycGame.UI;
using UnityEngine;

namespace NycGame.Limo
{
    /// <summary>
    /// The player's chauffeured limousine. It waits at one of two curbs (the Meridian or the Empire State Building). On
    /// boarding the rider and the corgi sit hidden inside. It pulls out into the lane, joins the traffic sim on a planned
    /// route (stopping at red lights and keeping its distance), pulls in at the other curb and lets them out on the sidewalk.
    /// </summary>
    public class LimoDriver : MonoBehaviour
    {
        public enum Phase { Parked, Boarding, PullingOut, Driving, PullingIn, Alighting }

        [SerializeField] CityLife life;
        [SerializeField] PlayerController player;
        [SerializeField] LimoCamera rideCamera;
        [SerializeField] Transform seat;
        [SerializeField] GameObject chauffeur;
        /// <summary>0 = the Meridian, 1 = the Empire State Building.</summary>
        [SerializeField] LimoStop[] stops = new LimoStop[2];
        [SerializeField] float length = 7.6f;

        const float PullSpeedMin = 1.5f, PullSpeedMax = 5f, ArriveSpeed = 0.8f, FadeSeconds = 0.35f;
        /// <summary>Clear lane needed behind the pull-out point, so nothing behind is too close to stop.</summary>
        const float MergeClearance = 25f;
        /// <summary>Clear lane needed ahead of it; traffic there is driving away.</summary>
        const float MergeAhead = 4f;
        static readonly string[] Prompts = { "Ride to the Empire State Building", "Ride back to the Meridian" };

        public Phase State { get; private set; }
        /// <summary>The stop it waits at, or the one it left.</summary>
        public int At { get; private set; }
        public int Destination => 1 - At;
        public string DoorPrompt => Prompts[At];
        public bool CanBoard => State == Phase.Parked && life != null && life.Traffic != null && player != null && !player.IsRiding;
        public bool Riding => State == Phase.PullingOut || State == Phase.Driving || State == Phase.PullingIn;

        LimoRoute route;
        Car car;
        CurbPath path;
        float pathT;
        bool ownTeleport;
        Interactor interactor;
        readonly List<Renderer> hidden = new List<Renderer>();

        void Start()
        {
            Park(0);
            if (player == null) return;
            player.Teleported += OnPlayerTeleported;
            interactor = player.GetComponentInChildren<Interactor>();
        }

        void OnDestroy()
        {
            if (player != null) player.Teleported -= OnPlayerTeleported;
            GameInput.RideControls = false;
        }

        public void Board()
        {
            if (CanBoard) StartCoroutine(BoardRoutine());
        }

        IEnumerator BoardRoutine()
        {
            State = Phase.Boarding;
            route = LimoRoute.Plan(life.Network, stops[At], stops[Destination]);
            if (route == null)
            {
                State = Phase.Parked;
                GameUI.Instance?.ShowMessage("The limo can't find a way there right now.");
                yield break;
            }
            while (!life.Traffic.IsFree(route.segments[0], route.startDistance, length + MergeClearance, MergeAhead)) yield return null;
            car = life.Traffic.SpawnRouted(route.segments, route.startDistance, length, route.stopDistance);
            car.hold = true;   // claims the gap: traffic behind waits while the limo pulls out

            yield return Fade(1f);
            chauffeur.SetActive(false);
            player.BeginRide(seat);
            player.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            Hide(true);
            if (interactor != null) interactor.Enabled = false;
            GameInput.RideControls = true;
            rideCamera.Begin(transform);
            var lane = LanePoint(route.segments[0], route.startDistance - length * 0.5f, out var laneForward);
            path = new CurbPath(transform.position, transform.forward, lane, laneForward);
            pathT = 0f;
            State = Phase.PullingOut;
            yield return Fade(0f);
            GameUI.Instance?.ShowMessage(GameInput.TouchActive
                ? "VIEW changes the camera     SKIP ends the ride"
                : "C  change the view     ENTER  skip the ride", 7f);
        }

        void Update()
        {
            switch (State)
            {
                case Phase.PullingOut:
                    if (Drive(Mathf.Lerp(PullSpeedMin, PullSpeedMax, pathT)))
                    {
                        car.hold = false;
                        car.speed = PullSpeedMax;
                        car.tag = gameObject;   // CityLife now moves the limo with the sim
                        State = Phase.Driving;
                    }
                    break;
                case Phase.Driving:
                    if (life.Traffic.HasArrived(car))
                    {
                        car.hold = true;   // keeps the lane blocked until the limo has mostly left it
                        car.tag = null;
                        var to = stops[Destination];
                        path = new CurbPath(transform.position, transform.forward, to.position, to.Forward);
                        pathT = 0f;
                        State = Phase.PullingIn;
                    }
                    break;
                case Phase.PullingIn:
                    if (car != null && pathT > 0.6f) ReleaseCar();
                    if (Drive(Mathf.Lerp(PullSpeedMax, ArriveSpeed, pathT))) StartCoroutine(AlightRoutine());
                    break;
            }
            if (!Riding) return;
            if (GameInput.ChangeViewPressed()) rideCamera.Toggle();
            if (GameInput.SkipPressed()) StartCoroutine(AlightRoutine());
        }

        /// <summary>Moves along the curb path at <paramref name="speed"/>; true when it reaches the end.</summary>
        bool Drive(float speed)
        {
            pathT = Mathf.Min(1f, pathT + speed * Time.deltaTime / Mathf.Max(path.Length, 0.1f));
            transform.SetPositionAndRotation(path.At(pathT), Quaternion.LookRotation(path.TangentAt(pathT)));
            return pathT >= 1f;
        }

        IEnumerator AlightRoutine()
        {
            State = Phase.Alighting;
            yield return Fade(1f);
            ReleaseCar();
            var to = stops[Destination];
            LetOut(to);
            Park(Destination);
            yield return Fade(0f);
        }

        void LetOut(LimoStop stop)
        {
            GameInput.RideControls = false;
            rideCamera.End();
            if (interactor != null) interactor.Enabled = true;
            Hide(false);
            player.EndRide();
            ownTeleport = true;
            player.Teleport(stop.sidewalk, stop.sidewalkYaw);
            ownTeleport = false;
        }

        void Park(int stop)
        {
            At = stop;
            var s = stops[stop];
            transform.SetPositionAndRotation(s.position, Quaternion.Euler(0f, s.yaw, 0f));
            if (chauffeur != null) chauffeur.SetActive(true);
            State = Phase.Parked;
        }

        void ReleaseCar()
        {
            if (car != null && life != null && life.Traffic != null) life.Traffic.Despawn(car);
            car = null;
        }

        /// <summary>The story moved the rider (the finale): end the ride where he is and send the limo to the curb.</summary>
        void OnPlayerTeleported()
        {
            if (ownTeleport || State == Phase.Parked) return;
            StopAllCoroutines();
            bool left = State != Phase.Boarding;
            ReleaseCar();
            GameInput.RideControls = false;
            rideCamera.End();
            if (interactor != null) interactor.Enabled = true;
            Hide(false);
            if (player.IsRiding) player.EndRide();
            Park(left ? Destination : At);
            StartCoroutine(Fade(0f));
        }

        void Hide(bool hide)
        {
            if (!hide)
            {
                foreach (var r in hidden) if (r != null) r.enabled = true;
                hidden.Clear();
                return;
            }
            hidden.Clear();
            var corgi = player.GetComponent<CorgiCompanion>();
            var roots = new Component[] { player, corgi != null ? corgi.Pet : null };
            foreach (var root in roots)
            {
                if (root == null) continue;
                foreach (var r in root.GetComponentsInChildren<Renderer>())
                    if (r.enabled) { r.enabled = false; hidden.Add(r); }
            }
        }

        Vector3 LanePoint(int segment, float distance, out Vector3 forward)
        {
            var p = life.Network.segments[segment].PointAt(distance, out var t);
            forward = new Vector3(t.x, 0f, t.y).normalized;
            return new Vector3(p.x, 0f, p.y);
        }

        IEnumerator Fade(float to)
        {
            if (GameUI.Instance != null) yield return GameUI.Instance.Fade(to, FadeSeconds);
        }
    }
}
