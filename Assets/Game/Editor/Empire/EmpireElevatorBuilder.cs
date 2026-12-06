using System.Collections.Generic;
using NycGame.City;
using NycGame.Elevators;
using NycGame.World;
using UnityEngine;
using static NycGame.EditorTools.HeroTowerBuilder;
using L = NycGame.EditorTools.EmpireTopLayout;

namespace NycGame.EditorTools
{
    /// <summary>
    /// The Empire State's three working elevators, in the City scene so they outlive the floor scenes they carry the player
    /// between: the express from the lobby to the 80th floor, the shuttle from the 80th to the 86th and the sky car from
    /// the 86th to the 102nd. Art Deco cabs of
    /// walnut and brass on a checkered marble floor, brass doors with bronze inlay, a call button by each landing and a
    /// panel inside.
    /// </summary>
    public static class EmpireElevatorBuilder
    {
        public static (Elevator express, Elevator shuttle, Elevator sky) Build(CityGrid grid, Transform parent)
        {
            var express = Rig("ExpressElevator", parent, L.Express(grid), new[] { 1, L.GalleryFloor },
                new[] { EmpireLobbyPlan.SceneName, EmpireGalleryPlan.SceneName }, new[] { "Ride up to the 80th floor", "Ride down to the lobby" }, 16f);
            var shuttle = Rig("ShuttleElevator", parent, L.Shuttle(grid), new[] { L.GalleryFloor, L.DeckFloor },
                new[] { "", EmpireDeckPlan.SceneName }, new[] { "Ride up to the 86th floor", "Ride down to the 80th floor" }, 6f);
            var sky = Rig("SkyElevator", parent, L.Sky(grid), new[] { L.DeckFloor, L.TopFloor },
                new[] { "", EmpireTopFloorPlan.SceneName }, new[] { "Ride up to the 102nd floor", "Ride down to the 86th floor" }, 8f);
            return (express, shuttle, sky);
        }

        static Elevator Rig(string name, Transform parent, L.Stop[] stops, int[] floors, string[] scenes, string[] prompts, float travelSeconds)
        {
            var rig = new GameObject(name).transform;
            rig.SetParent(parent, false);
            var elevator = rig.gameObject.AddComponent<Elevator>();

            var car = new GameObject("Car").transform;
            car.SetParent(rig, false);
            car.SetPositionAndRotation(stops[0].car, stops[0].CarRotation);
            var body = car.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            Cab(car, name);

            float half = L.DoorWidth * 0.5f, doorZ = -(L.CarHalf + L.CarOuter) * 0.5f;
            var leaf = Leaf(name);
            var carDoorL = Panel("CarDoorL", car, new Vector3(-half * 0.5f, L.DoorHeight * 0.5f, doorZ), leaf);
            var carDoorR = Panel("CarDoorR", car, new Vector3(half * 0.5f, L.DoorHeight * 0.5f, doorZ), leaf);

            var interior = new GameObject("CarInterior");
            interior.transform.SetParent(car, false);
            var interiorBox = interior.AddComponent<BoxCollider>();
            interiorBox.isTrigger = true;
            interiorBox.center = new Vector3(0f, L.CarHeight * 0.5f, 0f);
            interiorBox.size = new Vector3(2f * L.CarHalf, L.CarHeight, 2f * L.CarHalf);
            var zone = interior.AddComponent<AreaZone>();
            zone.area = Area.EmpireElevator;
            zone.priority = 10;

            var light = PointLight(car, Vector3.zero, 5f, 3.5f);
            light.transform.localPosition = new Vector3(0f, L.CarHeight - 0.3f, 0f);
            Button(car, "CarPanel", ElevatorButton.Kind.Panel, 0, elevator, new Vector3(L.CarHalf - 0.25f, 1.2f, -0.75f), new Vector3(L.CarHalf - 0.045f, 1.2f, -0.75f), local: true);
            // Its own layer lets the ride draw only the cabin (see Elevator.ShowOnlyCar).
            int carLayer = LayerMask.NameToLayer("Elevator");
            foreach (var part in car.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = carLayer;

            var left = new Transform[2];
            var right = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                var s = stops[i];
                var landing = new GameObject($"Landing_{i}").transform;
                landing.SetParent(rig, false);
                landing.SetPositionAndRotation(s.Doorway, s.CarRotation);
                left[i] = Panel($"LandingDoorL_{i}", landing, new Vector3(-half * 0.5f, L.DoorHeight * 0.5f, L.CarGap * 0.5f), leaf);
                right[i] = Panel($"LandingDoorR_{i}", landing, new Vector3(half * 0.5f, L.DoorHeight * 0.5f, L.CarGap * 0.5f), leaf);

                var n = s.DoorNormal;
                var across = Vector3.Cross(n, Vector3.up);
                var plateAt = s.Doorway + across * (half + 0.5f) + Vector3.up * 1.2f;
                Button(landing, $"CallButton_{i}", ElevatorButton.Kind.Call, i, elevator, plateAt + n * 0.35f, plateAt + n * 0.03f, local: false);
                var plate = new MatMesh();
                plate[Mat.Brass].AddOrientedBox(plateAt + n * 0.01f, across, Vector3.up, n, new Vector3(0.14f, 0.26f, 0.02f), 0, 1f);
                plate.CreateObject($"CallPlate_{i}", landing, $"{EmpireStateBuilder.MeshFolder}/{name}_Plate_{i}.asset");
            }

            SerializedTools.Set(elevator, "car", car);
            SerializedTools.Set(elevator, "carInterior", interiorBox);
            SerializedTools.Set(elevator, "carDoorLeft", carDoorL);
            SerializedTools.Set(elevator, "carDoorRight", carDoorR);
            SerializedTools.Set(elevator, "landingDoorLeft", left);
            SerializedTools.Set(elevator, "landingDoorRight", right);
            SerializedTools.Set(elevator, "stopPositions", new List<Vector3> { stops[0].car, stops[1].car });
            SerializedTools.Set(elevator, "floorNumbers", new List<int>(floors));
            SerializedTools.Set(elevator, "stopScenes", new List<string>(scenes));
            SerializedTools.Set(elevator, "panelPrompts", new List<string>(prompts));
            SerializedTools.Set(elevator, "rideArea", Area.EmpireElevator);
            SerializedTools.Set(elevator, "doorTravel", half + 0.01f);
            SerializedTools.Set(elevator, "doorSeconds", 1.3f);
            SerializedTools.Set(elevator, "travelSeconds", travelSeconds);
            return elevator;
        }

        /// <summary>The cab in car space: floor at y 0, door on -Z.</summary>
        static void Cab(Transform car, string name)
        {
            const float w = L.CarHalf, outer = L.CarOuter, h = L.CarHeight, frontIn = -L.CarHalf;
            const float half = L.DoorWidth * 0.5f, door = L.DoorHeight;
            var mm = new MatMesh();
            Horizontal(mm, Mat.MarbleChecker, -w, -w, w, w, 0f, true, 1f);
            Horizontal(mm, Mat.WalnutPanel, -w, -w, w, w, h, false, 1f);
            Horizontal(mm, Mat.WarmLight, -0.7f, -0.7f, 0.7f, 0.7f, h - 0.01f, false, 1f);
            WallZ(mm, Mat.WalnutPanel, -w, w, 0f, h, w, true, 1f);
            WallX(mm, Mat.WalnutPanel, -w, w, 0f, h, -w, true, 1f);
            WallX(mm, Mat.WalnutPanel, -w, w, 0f, h, w, false, 1f);
            WallZ(mm, Mat.Brass, -w, -half, 0f, h, frontIn, false, 1f);
            WallZ(mm, Mat.Brass, half, w, 0f, h, frontIn, false, 1f);
            WallZ(mm, Mat.Brass, -half, half, door, h, frontIn, false, 1f);
            WallZ(mm, Mat.Brass, -outer, -half, 0f, h, -outer, true, 1f);
            WallZ(mm, Mat.Brass, half, outer, 0f, h, -outer, true, 1f);
            WallZ(mm, Mat.Brass, -half, half, door, h, -outer, true, 1f);
            WallX(mm, Mat.Brass, -outer, frontIn, 0f, door, -half, true, 1f);
            WallX(mm, Mat.Brass, -outer, frontIn, 0f, door, half, false, 1f);
            Horizontal(mm, Mat.Brass, -half, -outer, half, frontIn, door, false, 1f);
            mm.BoxMinMax(Mat.Brass, new Vector3(-w + 0.02f, 0.92f, w - 0.1f), new Vector3(w - 0.02f, 0.97f, w - 0.05f), 1f);
            mm.BoxMinMax(Mat.Brass, new Vector3(-w + 0.05f, 0.92f, -w + 0.3f), new Vector3(-w + 0.1f, 0.97f, w - 0.05f), 1f);
            mm.BoxMinMax(Mat.Brass, new Vector3(w - 0.1f, 0.92f, -w + 0.3f), new Vector3(w - 0.05f, 0.97f, w - 0.05f), 1f);
            mm.BoxMinMax(Mat.Bronze, new Vector3(-w + 0.01f, 2.2f, w - 0.02f), new Vector3(w - 0.01f, 2.24f, w - 0.01f), 1f);
            mm.BoxMinMax(Mat.Brass, new Vector3(w - 0.04f, 0.9f, -1.0f), new Vector3(w, 1.5f, -0.5f), 1f);
            var go = mm.CreateObject("Cab", car, $"{EmpireStateBuilder.MeshFolder}/{name}_Cab.asset");
            go.isStatic = false;

            Solid(car, new Vector3(-outer, -0.12f, -outer), new Vector3(outer, 0f, outer));
            Solid(car, new Vector3(-outer, 0f, w), new Vector3(outer, h, outer));
            Solid(car, new Vector3(-outer, 0f, -outer), new Vector3(-w, h, outer));
            Solid(car, new Vector3(w, 0f, -outer), new Vector3(outer, h, outer));
            Solid(car, new Vector3(-outer, 0f, -outer), new Vector3(-half, h, frontIn));
            Solid(car, new Vector3(half, 0f, -outer), new Vector3(outer, h, frontIn));
            Solid(car, new Vector3(-half, door, -outer), new Vector3(half, h, frontIn));
            Solid(car, new Vector3(-outer, h, -outer), new Vector3(outer, h + 0.1f, outer));
        }

        static void Solid(Transform car, Vector3 min, Vector3 max)
        {
            var go = new GameObject("Collider");
            go.transform.SetParent(car, false);
            var box = go.AddComponent<BoxCollider>();
            box.center = (min + max) * 0.5f;
            box.size = max - min;
        }

        /// <summary>One brass door leaf (half the doorway) with bronze inlay on both faces.</summary>
        static (Mesh mesh, Material[] materials) Leaf(string name)
        {
            var mm = new MatMesh();
            float hw = L.DoorWidth * 0.25f, hh = L.DoorHeight * 0.5f;
            mm.BoxMinMax(Mat.Brass, new Vector3(-hw, -hh, -0.02f), new Vector3(hw, hh, 0.02f), 1f);
            foreach (float z in new[] { -0.024f, 0.024f })
            {
                mm.BoxMinMax(Mat.Bronze, new Vector3(-0.02f, -hh * 0.7f, z - 0.003f), new Vector3(0.02f, hh * 0.7f, z + 0.003f), 1f);
                foreach (float y in new[] { -hh + 0.45f, hh - 0.4f })
                    mm.BoxMinMax(Mat.Bronze, new Vector3(-hw + 0.1f, y - 0.02f, z - 0.003f), new Vector3(hw - 0.1f, y + 0.02f, z + 0.003f), 1f);
            }
            var (mesh, materials) = mm.Build($"{name}_Leaf");
            return (PropLibrary.SaveMesh(mesh, $"{EmpireStateBuilder.MeshFolder}/{name}_Leaf.asset"), materials);
        }

        static Transform Panel(string name, Transform parent, Vector3 local, (Mesh mesh, Material[] materials) leaf)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.AddComponent<MeshFilter>().sharedMesh = leaf.mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = leaf.materials;
            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(L.DoorWidth * 0.5f, L.DoorHeight, 0.05f);
            return go.transform;
        }
    }
}
