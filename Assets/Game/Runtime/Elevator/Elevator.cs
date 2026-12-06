using NycGame.Audio;
using NycGame.Player;
using NycGame.UI;
using NycGame.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NycGame.Elevators
{
    /// <summary>
    /// Drives a two-stop elevator car (stop 0 at the bottom). Loads the scene a stop needs before leaving for it, unloads
    /// the top stop's scene once back at the bottom, and never leaves the player stranded. The Meridian's car runs from
    /// the lobby to the penthouse; the Empire State's run from the lobby to the 80th floor, from the 80th to the
    /// 86th and from the 86th to the 102nd.
    /// </summary>
    public class Elevator : MonoBehaviour
    {
        [SerializeField] Transform car;
        [SerializeField] BoxCollider carInterior;
        [SerializeField] Transform carDoorLeft, carDoorRight;
        [SerializeField] Transform[] landingDoorLeft = new Transform[2];
        [SerializeField] Transform[] landingDoorRight = new Transform[2];
        [SerializeField] Vector3[] stopPositions = { Vector3.zero, new Vector3(0f, 224f, 0f) };
        [SerializeField] int[] floorNumbers = { 1, 57 };
        [SerializeField] string[] stopScenes = { "", "Penthouse" };
        [SerializeField] string[] panelPrompts = { "Go to the penthouse", "Go down to the lobby" };
        [SerializeField] Area rideArea = Area.Elevator;
        [SerializeField] float doorTravel = 0.55f;
        [SerializeField] float doorSeconds = 1.1f;
        [SerializeField] float travelSeconds = 8f;
        [SerializeField] AudioSource carAudio;

        ElevatorStateMachine machine;
        PlayerController rider;
        Camera view;
        int viewMask;
        Vector3 carDoorLeftClosed, carDoorRightClosed;
        readonly Vector3[] landingLeftClosed = new Vector3[2];
        readonly Vector3[] landingRightClosed = new Vector3[2];

        public ElevatorStateMachine Machine => machine;

        void Awake()
        {
            machine = new ElevatorStateMachine(doorSeconds, travelSeconds);
            machine.DestinationRequested += OnDestinationRequested;
            machine.Departed += OnDeparted;
            machine.Arrived += OnArrived;
            machine.DepartureFailed += () => GameUI.Instance?.ShowMessage("The elevator is unavailable right now. Please try again.");

            carDoorLeftClosed = carDoorLeft.localPosition;
            carDoorRightClosed = carDoorRight.localPosition;
            for (int i = 0; i < 2; i++)
            {
                landingLeftClosed[i] = landingDoorLeft[i].localPosition;
                landingRightClosed[i] = landingDoorRight[i].localPosition;
            }
            SetCarPosition(stopPositions[0]);
        }

        public void Call(int floor) => machine.Call(floor);
        public void SelectOther() => machine.SelectOther();

        public string PanelPrompt => panelPrompts[machine.CurrentFloor];
        public bool IsBusy => machine.State == ElevatorState.Moving || machine.State == ElevatorState.AwaitingDestination;
        public bool IsAt(int floor) => machine.CurrentFloor == floor && !IsBusy;

        void Update()
        {
            machine.Tick(Time.deltaTime);
            ApplyDoors();

            if (machine.State == ElevatorState.Moving)
            {
                int from = machine.CurrentFloor, to = machine.TargetFloor;
                SetCarPosition(ElevatorRoute.CarPosition(stopPositions[from], stopPositions[to], machine.Travel01));
                // The camera's wall check runs in LateUpdate; without this it tests the car where physics last left it.
                Physics.SyncTransforms();
                if (rider != null)
                    GameUI.Instance?.ShowFloor(ElevatorRoute.FloorShown(floorNumbers[from], floorNumbers[to], machine.Travel01), to > from);
            }
        }

        void ApplyDoors()
        {
            float open = machine.DoorOpen01;
            float eased = Mathf.SmoothStep(0f, 1f, open) * doorTravel;
            carDoorLeft.localPosition = carDoorLeftClosed + Vector3.left * eased;
            carDoorRight.localPosition = carDoorRightClosed + Vector3.right * eased;

            for (int i = 0; i < 2; i++)
            {
                bool here = machine.CurrentFloor == i && machine.State != ElevatorState.Moving;
                float landing = here ? eased : 0f;
                landingDoorLeft[i].localPosition = landingLeftClosed[i] + Vector3.left * landing;
                landingDoorRight[i].localPosition = landingRightClosed[i] + Vector3.right * landing;
            }
        }

        void OnDestinationRequested(int floor)
        {
            string scene = ElevatorRoute.SceneFor(stopScenes, floor);
            if (scene != null && !SceneManager.GetSceneByName(scene).isLoaded)
            {
                AsyncOperation op = null;
                try { op = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Additive); }
                catch (System.Exception e) { Debug.LogException(e); }

                if (op == null) { machine.NotifyDestinationReady(false); return; }
                op.completed += _ => machine.NotifyDestinationReady(SceneManager.GetSceneByName(scene).isLoaded);
                return;
            }
            machine.NotifyDestinationReady(true);
        }

        void OnDeparted(int target)
        {
            var player = FindAnyObjectByType<PlayerController>();
            if (player != null && carInterior.bounds.Contains(player.transform.position + Vector3.up * 0.5f))
            {
                rider = player;
                rider.BeginRide(car);
                rider.GetComponent<AreaTracker>()?.SetOverride(rideArea);
                ShowOnlyCar(true);
            }
            if (carAudio != null) carAudio.Play();
        }

        void OnArrived(int floor)
        {
            SetCarPosition(stopPositions[floor]);   // the last moving frame stops short of 1.0, a few centimetres below the landing
            if (carAudio != null) carAudio.Stop();
            AmbientAudio.Instance?.PlayDing(car.position + Vector3.up * 2.5f);
            if (rider != null)
            {
                ShowOnlyCar(false);
                rider.EndRide();
                rider.GetComponent<AreaTracker>()?.SetOverride(null);
                rider = null;
                GameUI.Instance?.HideFloor();
            }
            string unload = ElevatorRoute.SceneToUnload(stopScenes, floor);
            if (unload != null && SceneManager.GetSceneByName(unload).isLoaded)
                SceneManager.UnloadSceneAsync(unload);
        }

        /// <summary>
        /// With the doors shut nothing outside the car can be seen, but the tower's floor slabs cross the shaft. Drawing
        /// only the car and its rider for the ride keeps them from sweeping through the cabin.
        /// </summary>
        void ShowOnlyCar(bool only)
        {
            if (only)
            {
                view = Camera.main;
                if (view == null) return;
                viewMask = view.cullingMask;
                view.cullingMask = (1 << car.gameObject.layer) | (1 << rider.gameObject.layer);
            }
            else if (view != null)
            {
                view.cullingMask = viewMask;
                view = null;
            }
        }

        void SetCarPosition(Vector3 p) => car.position = p;
    }
}
