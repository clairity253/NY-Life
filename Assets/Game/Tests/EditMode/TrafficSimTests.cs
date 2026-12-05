using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using NycGame.City;
using NycGame.EditorTools;
using NycGame.Life;
using NycGame.Limo;
using UnityEngine;

namespace NycGame.Tests
{
    public class TrafficSimTests
    {
        class FakePeds : IPedestrianQuery
        {
            public readonly HashSet<int> occupied = new HashSet<int>();
            public bool AnyOnCrosswalk(int crosswalk) => occupied.Contains(crosswalk);
        }

        RoadNetwork network;
        SignalController signals;
        TrafficSim sim;
        FakePeds peds;

        void Setup(SignalTiming timing = null)
        {
            network = RoadNetwork.Build(new CityGrid(5, 5, 130f, 100f, 30f, 20f), 4.5f);
            signals = new SignalController(timing ?? new SignalTiming(), new float[network.IntersectionCount]);
            peds = new FakePeds();
            sim = new TrafficSim(network, signals, 7) { Pedestrians = peds };
        }

        /// <summary>Outer northbound lane of avenue 2 arriving at intersection (2, 2).</summary>
        Segment NorthLane() => network.segments.First(s =>
            s.kind == SegmentKind.Lane && s.direction == Vector2.up && s.laneIndex == 1 && s.intersection == network.IntersectionIndex(2, 2));

        int Connector(Segment lane, Turn turn) => lane.next.First(c => network.segments[c].turn == turn);

        void Run(float seconds, System.Action each = null)
        {
            for (float t = 0f; t < seconds; t += 0.05f)
            {
                signals.Tick(0.05f);
                sim.Tick(0.05f);
                each?.Invoke();
            }
        }

        [Test]
        public void RoutedCar_FollowsItsRoute_AndStopsAtItsStop()
        {
            var grid = new CityGrid(5, 5, 130f, 100f, 30f, 20f, 3);
            var net = RoadNetwork.Build(grid, 4.5f);
            var lights = new SignalController(new SignalTiming(), new float[net.IntersectionCount]);
            var traffic = new TrafficSim(net, lights, 7);
            var route = LimoRoute.Plan(net, LimoLayout.Meridian(grid), LimoLayout.Empire(grid));
            var car = traffic.SpawnRouted(route.segments, route.startDistance, LimoLayout.Length, route.stopDistance);
            Assert.IsTrue(car.pinned);

            var visited = new List<int> { car.segment };
            for (int i = 0; i < 6000 && !traffic.HasArrived(car); i++)
            {
                lights.Tick(0.1f);
                traffic.Tick(0.1f);
                if (car.segment != visited[visited.Count - 1]) visited.Add(car.segment);
            }
            Assert.IsTrue(traffic.HasArrived(car), "reached its stop within ten minutes");
            CollectionAssert.AreEqual(route.segments, visited);
            Assert.AreEqual(route.stopDistance, car.distance, 1f);
        }

        [Test]
        public void HeldCar_StaysPut_AndTrafficQueuesBehindIt()
        {
            Setup(new SignalTiming { avenueGreen = 200f });
            var lane = NorthLane();
            var limo = sim.SpawnRouted(new[] { lane.id }, 60f, 7.6f, 90f);
            limo.hold = true;
            var follower = sim.Spawn(lane.id, 10f, 0, 4.6f);
            Assert.IsFalse(follower.pinned);
            follower.speed = 8f;
            Run(20f);
            Assert.AreEqual(60f, limo.distance, 1e-4f);
            Assert.Less(follower.distance, 60f - 7.6f - TrafficSim.MinGap + 0.5f);
            Assert.Less(follower.speed, 0.3f);
        }

        [Test]
        public void StopsBeforeRedStopLine()
        {
            Setup();
            signals.Tick(30f);                                   // street green, avenue red
            var lane = NorthLane();
            var car = sim.Spawn(lane.id, lane.length - 40f, 0, 4.6f);
            car.speed = 8f;
            Run(10f);
            Assert.AreEqual(lane.id, car.segment);
            Assert.LessOrEqual(car.distance, lane.length + 0.01f);
            Assert.Less(car.speed, 0.05f);
            Assert.AreEqual(BlockReason.Signal, car.blocked);
        }

        [Test]
        public void GoesOnGreen()
        {
            Setup();
            var lane = NorthLane();
            var car = sim.Spawn(lane.id, lane.length - 40f, 0, 4.6f);
            car.speed = 8f;
            Run(10f);
            Assert.AreNotEqual(lane.id, car.segment);
        }

        [Test]
        public void NeverCloserThanMinGap()
        {
            Setup();
            signals.Tick(30f);
            var lane = NorthLane();
            var leader = sim.Spawn(lane.id, lane.length - 30f, 0, 4.6f);
            var follower = sim.Spawn(lane.id, lane.length - 30f - 4.6f - 6f, 0, 4.6f);
            leader.speed = 6f;
            follower.speed = 11f;
            Run(20f, () =>
            {
                if (leader.segment == follower.segment)
                    Assert.GreaterOrEqual(leader.distance - leader.length - follower.distance, TrafficSim.MinGap - 1e-3f);
            });
            Assert.AreEqual(lane.id, follower.segment);
        }

        [Test]
        public void BrakesForPlayerInCorridor_HonksAfterTwoSeconds_ResumesWhenClear()
        {
            Setup(new SignalTiming { avenueGreen = 200f });
            var lane = NorthLane();
            var car = sim.Spawn(lane.id, 10f, 0, 4.6f);
            car.speed = 10f;
            Vector2 playerAt = lane.PointAt(45f, out _);
            sim.PlayerPosition = playerAt;
            sim.PlayerOnRoad = true;

            var honkTimes = new List<float>();
            float time = 0f;
            Run(9f, () =>
            {
                time += 0.05f;
                if (sim.Honks.Contains(car)) honkTimes.Add(time);
            });
            Assert.AreEqual(lane.id, car.segment);
            Assert.Less(car.speed, 0.05f);
            Assert.GreaterOrEqual(45f - car.distance, TrafficSim.PlayerStopGap - 0.05f);
            Assert.AreEqual(BlockReason.Player, car.blocked);
            Assert.GreaterOrEqual(honkTimes.Count, 1);
            if (honkTimes.Count > 1) Assert.GreaterOrEqual(honkTimes[1] - honkTimes[0], TrafficSim.HonkEvery - 0.06f);

            sim.PlayerPosition = playerAt + new Vector2(30f, 0f);
            Run(3f);
            Assert.Greater(car.speed, 1f);
        }

        [Test]
        public void IgnoresPlayerOnSidewalk()
        {
            Setup(new SignalTiming { avenueGreen = 200f });
            var lane = NorthLane();
            var car = sim.Spawn(lane.id, 10f, 0, 4.6f);
            car.speed = 10f;
            sim.PlayerPosition = lane.PointAt(45f, out _);
            sim.PlayerOnRoad = false;
            Run(8f);
            Assert.AreNotEqual(lane.id, car.segment);
        }

        [Test]
        public void RightTurnWaitsForPedestrianOnCrosswalk()
        {
            Setup(new SignalTiming { avenueGreen = 200f });
            var lane = NorthLane();
            var car = sim.Spawn(lane.id, lane.length - 20f, 0, 4.6f);
            int right = Connector(lane, Turn.Right);
            sim.SetNext(car, right);
            foreach (int cw in network.segments[right].crosswalks) peds.occupied.Add(cw);
            Assert.IsNotEmpty(network.segments[right].crosswalks);
            Run(12f);
            Assert.AreEqual(lane.id, car.segment);
            Assert.AreEqual(BlockReason.Pedestrian, car.blocked);
            peds.occupied.Clear();
            Run(6f);
            Assert.AreNotEqual(lane.id, car.segment);
        }

        [Test]
        public void LeftTurnYieldsToOncomingTraffic()
        {
            Setup(new SignalTiming { avenueGreen = 200f });
            var turning = network.segments.First(s => s.kind == SegmentKind.Lane && s.approach == Approach.Avenue && s.next.Any(c =>
                network.segments[c].turn == Turn.Left && network.segments[c].opposing.Length > 0));
            int left = turning.next.First(c => network.segments[c].turn == Turn.Left && network.segments[c].opposing.Length > 0);
            var oncomingLane = network.segments[network.segments[left].opposing[0]];
            var car = sim.Spawn(turning.id, turning.length - 2f, 0, 4.6f);
            sim.SetNext(car, left);
            var oncoming = sim.Spawn(oncomingLane.id, oncomingLane.length - 25f, 0, 4.6f);
            oncoming.speed = 8f;
            sim.Tick(0.05f);
            Assert.AreEqual(turning.id, car.segment);
            Assert.AreEqual(BlockReason.Oncoming, car.blocked);
            sim.Despawn(oncoming);
            Run(6f);
            Assert.AreNotEqual(turning.id, car.segment);
        }

        [Test]
        public void DeadlockGuardFlagsStuckCar()
        {
            Setup(new SignalTiming { avenueGreen = 200f });
            var lane = NorthLane();
            var car = sim.Spawn(lane.id, lane.length - 10f, 0, 4.6f);
            int straight = Connector(lane, Turn.Straight);
            sim.SetNext(car, straight);
            foreach (int cw in network.segments[straight].crosswalks) peds.occupied.Add(cw);
            bool flagged = false;
            float time = 0f;
            Run(40f, () =>
            {
                time += 0.05f;
                if (sim.Stuck.Contains(car))
                {
                    flagged = true;
                    Assert.GreaterOrEqual(time, TrafficSim.DeadlockSeconds - 1f);
                }
            });
            Assert.IsTrue(flagged);
        }

        [Test]
        public void SoakKeepsTrafficFlowingWithoutOverlap()
        {
            Setup();
            var rng = new System.Random(3);
            int lanes = network.LaneCount;
            for (int tries = 0; sim.Cars.Count < 50 && tries < 2000; tries++)
            {
                var lane = network.segments[rng.Next(lanes)];
                float d = 5f + (float)rng.NextDouble() * (lane.length - 10f);
                if (sim.IsFree(lane.id, d, 8f)) sim.Spawn(lane.id, d, 0, 4.6f);
            }
            int stuck = 0;
            var startSegments = sim.Cars.ToDictionary(c => c, c => c.segment);
            Run(300f, () =>
            {
                stuck += sim.Stuck.Count;
                foreach (var c in sim.Stuck.ToList()) sim.Despawn(c);
                foreach (var group in sim.Cars.GroupBy(c => c.segment))
                {
                    var ordered = group.OrderByDescending(c => c.distance).ToList();
                    for (int i = 1; i < ordered.Count; i++)
                        Assert.GreaterOrEqual(ordered[i - 1].distance - ordered[i - 1].length - ordered[i].distance, TrafficSim.MinGap - 0.01f);
                }
            });
            Assert.LessOrEqual(stuck, 2);
            Assert.Greater(sim.Cars.Count(c => c.segment != startSegments[c]), 40);
        }

        [Test]
        public void IsFreeRejectsOverlappingSpawn()
        {
            Setup();
            var lane = NorthLane();
            sim.Spawn(lane.id, 40f, 0, 4.6f);
            Assert.IsFalse(sim.IsFree(lane.id, 42f, 8f));
            Assert.IsTrue(sim.IsFree(lane.id, 60f, 8f));
        }

        [Test]
        public void IsFreeChecksBehindAndAheadSeparately()
        {
            Setup();
            var lane = NorthLane();
            sim.Spawn(lane.id, 40f, 0, 4.6f);
            Assert.IsTrue(sim.IsFree(lane.id, 20f, 30f, 4f), "a car well ahead is driving away");
            Assert.IsFalse(sim.IsFree(lane.id, 33f, 30f, 4f), "too close behind the car ahead");
            Assert.IsFalse(sim.IsFree(lane.id, 60f, 30f, 4f), "a car close behind could not stop");
        }
    }
}
