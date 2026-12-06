using NUnit.Framework;
using NycGame.Elevators;
using UnityEngine;

namespace NycGame.Tests
{
    public class ElevatorRouteTests
    {
        [Test]
        public void Car_StartsAndEndsAtItsStops_EvenWhenTheyDifferSideways()
        {
            var a = new Vector3(453.5f, 0.16f, -297.47f);
            var b = new Vector3(412f, 297.885f, -287.47f);
            Assert.AreEqual(a, ElevatorRoute.CarPosition(a, b, 0f));
            Assert.AreEqual(b, ElevatorRoute.CarPosition(a, b, 1f));
            Assert.AreEqual((a.y + b.y) * 0.5f, ElevatorRoute.CarPosition(a, b, 0.5f).y, 1e-3f);
            Assert.Less(ElevatorRoute.CarPosition(a, b, 0.1f).y - a.y, (b.y - a.y) * 0.1f, "eases out of the stop");
        }

        [Test]
        public void FloorCounter_CountsBetweenTheStopsFloors()
        {
            Assert.AreEqual(1, ElevatorRoute.FloorShown(1, 80, 0f));
            Assert.AreEqual(80, ElevatorRoute.FloorShown(1, 80, 1f));
            Assert.AreEqual(83, ElevatorRoute.FloorShown(80, 86, 0.5f));
            Assert.AreEqual(80, ElevatorRoute.FloorShown(86, 80, 1f));
        }

        [Test]
        public void Scenes_LoadBeforeLeaving_AndTheTopOneUnloadsAtTheBottom()
        {
            var express = new[] { "EmpireLobby", "Empire80" };
            Assert.AreEqual("Empire80", ElevatorRoute.SceneFor(express, 1));
            Assert.AreEqual("EmpireLobby", ElevatorRoute.SceneFor(express, 0));
            Assert.AreEqual("Empire80", ElevatorRoute.SceneToUnload(express, 0));
            Assert.IsNull(ElevatorRoute.SceneToUnload(express, 1));
            var penthouse = new[] { "", "Penthouse" };
            Assert.IsNull(ElevatorRoute.SceneFor(penthouse, 0));
            Assert.AreEqual("Penthouse", ElevatorRoute.SceneToUnload(penthouse, 0));
        }
    }
}
