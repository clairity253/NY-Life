using NUnit.Framework;
using NycGame.City;
using NycGame.Elevators;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class EmpireElevatorTests
    {
        static CityGrid Grid() => UnityEditor.AssetDatabase.LoadAssetAtPath<CityLayout>("Assets/Game/Settings/CityLayout.asset").CreateGrid();

        [Test]
        public void EveryCar_IsWired_ToItsStopsScenesAndFloors()
        {
            var g = Grid();
            var root = new GameObject("test");
            try
            {
                var (express, shuttle, sky) = EmpireElevatorBuilder.Build(g, root.transform);
                Check(express, EmpireTopLayout.Express(g), new[] { 1, 80 }, new[] { "EmpireLobby", "Empire80" });
                Check(shuttle, EmpireTopLayout.Shuttle(g), new[] { 80, 86 }, new[] { "", "Empire86" });
                Check(sky, EmpireTopLayout.Sky(g), new[] { 86, 102 }, new[] { "", "Empire102" });
                Assert.AreEqual(3, express.GetComponentsInChildren<ElevatorButton>().Length, "a call button at each landing, plus the panel");
                Assert.AreEqual(LayerMask.NameToLayer("Elevator"), express.transform.Find("Car").gameObject.layer);
                Assert.AreEqual(LayerMask.NameToLayer("Elevator"), sky.transform.Find("Car").gameObject.layer);
            }
            finally { Object.DestroyImmediate(root); }
        }

        static void Check(Elevator e, EmpireTopLayout.Stop[] stops, int[] floors, string[] scenes)
        {
            var so = new UnityEditor.SerializedObject(e);
            var positions = so.FindProperty("stopPositions");
            for (int i = 0; i < 2; i++)
            {
                Assert.AreEqual(stops[i].car, positions.GetArrayElementAtIndex(i).vector3Value);
                Assert.AreEqual(floors[i], so.FindProperty("floorNumbers").GetArrayElementAtIndex(i).intValue);
                Assert.AreEqual(scenes[i], so.FindProperty("stopScenes").GetArrayElementAtIndex(i).stringValue);
            }
            Assert.AreEqual((int)NycGame.World.Area.EmpireElevator, so.FindProperty("rideArea").intValue);
            var car = e.transform.Find("Car");
            Assert.AreEqual(stops[0].car, car.position);
            Assert.Less(Quaternion.Angle(stops[0].CarRotation, car.rotation), 0.1f);
            Assert.AreEqual(1f, Vector3.Dot(-car.forward, stops[0].DoorNormal), 1e-4f, "the car's door faces the landing");
        }
    }
}
