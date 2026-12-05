using System.Collections.Generic;
using UnityEngine;

namespace NycGame.Life
{
    public interface IPedestrianQuery
    {
        bool AnyOnCrosswalk(int crosswalk);
    }

    public enum BlockReason { None, Leader, Signal, Player, Pedestrian, Oncoming }

    public class Car
    {
        public int id;
        public int model;
        public float length;
        public int segment, prevSegment = -1, next = -1, next2 = -1;
        /// <summary>Distance of the front bumper along <see cref="segment"/>.</summary>
        public float distance;
        public float speed;
        public float speedFactor = 1f;
        public bool committed;
        public float playerWait, honkTimer, stuckTime;
        public BlockReason blocked, rootCause;
        /// <summary>Centre of the car on the ground plane (x, z) and its heading.</summary>
        public Vector2 position, forward = Vector2.up;
        public object tag;
        /// <summary>A planned drive (segment ids in order, none repeated); null for ordinary traffic, which turns at random.</summary>
        public int[] route;
        /// <summary>Front-bumper distance along a routed car's last lane where it stops.</summary>
        public float stopAt = -1f;
        /// <summary>Never recycled or cleared as stuck: the player's limo.</summary>
        public bool pinned;
        /// <summary>Holds the car where it is while the limo pulls out of or into the curb; traffic still sees it.</summary>
        public bool hold;

        internal Car leader;
        internal bool holding;
        internal float pendingTravel, pendingSpeed;
        internal BlockReason pendingBlock;
    }

    /// <summary>
    /// Lane-following traffic on a <see cref="RoadNetwork"/>: IDM car following, signals, yielding to
    /// pedestrians and oncoming traffic, polite braking for the player, and a deadlock guard.
    /// </summary>
    public class TrafficSim
    {
        public const float MinGap = 2.5f;
        public const float TimeGap = 1.2f;
        public const float MaxAccel = 2f;
        public const float ComfortDecel = 3f;
        public const float MaxDecel = 8f;
        public const float Corridor = 12f;
        public const float CorridorHalfWidth = 2.1f;
        public const float PlayerStopGap = 2f;
        public const float HonkAfter = 2f;
        public const float HonkEvery = 4f;
        public const float DeadlockSeconds = 30f;
        public const float OncomingWindow = 30f;

        const float LookAhead = 80f;
        const float StoppedSpeed = 0.3f;

        readonly RoadNetwork net;
        readonly SignalController signals;
        readonly System.Random rng;
        readonly List<Car>[] occupancy;
        readonly List<int>[] feeders;
        int nextId;

        public readonly List<Car> Cars = new List<Car>();
        /// <summary>Cars that honk this tick.</summary>
        public readonly List<Car> Honks = new List<Car>();
        /// <summary>Cars stopped longer than <see cref="DeadlockSeconds"/> for a reason that won't clear itself.</summary>
        public readonly List<Car> Stuck = new List<Car>();

        public IPedestrianQuery Pedestrians;
        public Vector2 PlayerPosition;
        public bool PlayerOnRoad;

        public RoadNetwork Network => net;

        public TrafficSim(RoadNetwork network, SignalController signals, int seed)
        {
            net = network;
            this.signals = signals;
            rng = new System.Random(seed);
            occupancy = new List<Car>[network.segments.Count];
            feeders = new List<int>[network.segments.Count];
            for (int i = 0; i < occupancy.Length; i++)
            {
                occupancy[i] = new List<Car>();
                feeders[i] = new List<int>();
            }
            foreach (var s in network.segments)
                if (s.kind == SegmentKind.Connector)
                    foreach (int lane in s.next) feeders[lane].Add(s.id);
        }

        public Car Spawn(int segment, float distance, int model, float length)
        {
            var car = new Car
            {
                id = nextId++,
                model = model,
                length = length,
                segment = segment,
                distance = distance,
                speedFactor = 0.9f + (float)rng.NextDouble() * 0.15f,
            };
            car.next = Following(segment);
            car.next2 = car.next >= 0 ? Following(car.next) : -1;
            Cars.Add(car);
            Insert(car);
            UpdatePose(car);
            return car;
        }

        /// <summary>Spawns a pinned car that drives <paramref name="route"/> and stops <paramref name="stopAt"/> along its last lane.</summary>
        public Car SpawnRouted(int[] route, float distance, float length, float stopAt)
        {
            var car = new Car
            {
                id = nextId++,
                model = -1,
                length = length,
                segment = route[0],
                distance = distance,
                route = route,
                stopAt = stopAt,
                pinned = true,
            };
            car.next = Following(car, car.segment);
            car.next2 = car.next >= 0 ? Following(car, car.next) : -1;
            Cars.Add(car);
            Insert(car);
            UpdatePose(car);
            return car;
        }

        /// <summary>True once a routed car stands at its stop.</summary>
        public bool HasArrived(Car car) =>
            car.route != null && car.next < 0 && car.segment == car.route[car.route.Length - 1]
            && car.distance >= car.stopAt - 0.6f && car.speed < StoppedSpeed;

        public void Despawn(Car car)
        {
            if (!Cars.Remove(car)) return;
            occupancy[car.segment].Remove(car);
            foreach (var other in Cars)
                if (other.leader == car) other.leader = null;
        }

        /// <summary>Forces the connector a car takes at the end of its current lane.</summary>
        public void SetNext(Car car, int connector)
        {
            car.next = connector;
            car.next2 = Following(car, connector);
        }

        /// <summary>True when no car body lies within <paramref name="clearance"/> of a car placed at this distance.</summary>
        public bool IsFree(int segment, float distance, float clearance) => IsFree(segment, distance, clearance, clearance);

        /// <summary>True when no car body lies within <paramref name="behind"/> before or <paramref name="ahead"/> after this distance.</summary>
        public bool IsFree(int segment, float distance, float behind, float ahead)
        {
            foreach (var c in occupancy[segment])
                if (c.distance > distance - behind && c.distance - c.length < distance + ahead)
                    return false;
            return true;
        }

        public void Tick(float dt)
        {
            Honks.Clear();
            Stuck.Clear();
            if (dt <= 0f) return;

            foreach (var list in occupancy)
                if (list.Count > 1) list.Sort((a, b) => b.distance.CompareTo(a.distance));

            foreach (var car in Cars) Plan(car, dt);

            foreach (var car in Cars)
            {
                car.speed = car.pendingSpeed;
                car.blocked = car.pendingBlock;
                Advance(car, car.pendingTravel);
            }

            foreach (var car in Cars)
            {
                car.rootCause = car.blocked == BlockReason.Leader && car.leader != null && car.leader.rootCause != BlockReason.Leader
                    ? car.leader.rootCause
                    : car.blocked;

                if (car.blocked == BlockReason.Player)
                {
                    car.playerWait += dt;
                    car.honkTimer -= dt;
                    if (car.playerWait >= HonkAfter && car.honkTimer <= 0f)
                    {
                        Honks.Add(car);
                        car.honkTimer = HonkEvery;
                    }
                }
                else
                {
                    car.playerWait = 0f;
                    car.honkTimer = 0f;
                }

                bool legit = car.rootCause == BlockReason.Signal || car.rootCause == BlockReason.Player;
                if (car.speed < StoppedSpeed && car.blocked != BlockReason.None && !legit) car.stuckTime += dt;
                else car.stuckTime = 0f;
                if (car.stuckTime > DeadlockSeconds) Stuck.Add(car);

                UpdatePose(car);
            }
        }

        struct Obstacle
        {
            public float gap;      // distance from the front bumper to where the car must stop
            public float speed;
            public float s0, timeGap;
            /// <summary>Extra gap seen by the IDM so the car settles onto the hard stop instead of creeping.</summary>
            public float margin;
            public BlockReason reason;
        }

        void Plan(Car car, float dt)
        {
            if (car.hold)
            {
                car.pendingTravel = 0f;
                car.pendingSpeed = 0f;
                car.pendingBlock = BlockReason.None;
                return;
            }
            var seg = net.segments[car.segment];
            float remaining = seg.length - car.distance;
            float v = car.speed;

            float v0 = seg.speedLimit * car.speedFactor;
            if (car.next >= 0)
            {
                float nextLimit = net.segments[car.next].speedLimit * car.speedFactor;
                if (nextLimit < v0) v0 = Mathf.Min(v0, Mathf.Sqrt(nextLimit * nextLimit + 2f * ComfortDecel * remaining));
            }
            v0 = Mathf.Max(v0, 0.5f);

            var obstacles = new List<Obstacle>(4);

            car.leader = FindLeader(car, out float leaderGap);
            if (car.leader != null)
                obstacles.Add(new Obstacle { gap = leaderGap - MinGap, speed = car.leader.speed, s0 = 0.5f, timeGap = TimeGap, reason = BlockReason.Leader });

            if (seg.kind == SegmentKind.Lane && car.next >= 0 && remaining < LookAhead)
            {
                var stop = StopReason(car, seg, remaining);
                if (stop != BlockReason.None)
                    obstacles.Add(new Obstacle { gap = remaining, speed = 0f, s0 = 0.4f, timeGap = 1f, margin = 0.8f, reason = stop });
            }
            else if (seg.kind == SegmentKind.Lane && car.next < 0)
            {
                float end = car.stopAt >= 0f ? Mathf.Min(car.stopAt, seg.length) : seg.length;
                obstacles.Add(new Obstacle { gap = end - car.distance, speed = 0f, s0 = 0.4f, timeGap = 1f, margin = 0.8f, reason = BlockReason.Leader });
            }

            if (PlayerOnRoad && PlayerAhead(car, out float along))
                obstacles.Add(new Obstacle { gap = along - PlayerStopGap, speed = 0f, s0 = 0.5f, timeGap = 0.6f, margin = 0.8f, reason = BlockReason.Player });

            float free = MaxAccel * (1f - Mathf.Pow(v / v0, 4f));
            float accel = free;
            float maxTravel = float.MaxValue;
            BlockReason binding = BlockReason.None;
            float bindingGap = float.MaxValue;
            foreach (var o in obstacles)
            {
                float sStar = o.s0 + Mathf.Max(0f, v * o.timeGap + v * (v - o.speed) / (2f * Mathf.Sqrt(MaxAccel * ComfortDecel)));
                float s = Mathf.Max(o.gap + o.margin, 0.01f);
                float a = free - MaxAccel * (sStar / s) * (sStar / s);
                if (a < accel) accel = a;
                maxTravel = Mathf.Min(maxTravel, Mathf.Max(0f, o.gap));
                if (o.gap < bindingGap) { bindingGap = o.gap; binding = o.reason; }
            }
            accel = Mathf.Clamp(accel, -MaxDecel, MaxAccel);

            float newV = Mathf.Max(0f, v + accel * dt);
            float travel = (v + newV) * 0.5f * dt;
            if (travel > maxTravel)
            {
                travel = maxTravel;
                newV = Mathf.Min(newV, travel / dt);
            }

            car.pendingTravel = travel;
            car.pendingSpeed = newV;
            car.pendingBlock = newV < StoppedSpeed && bindingGap < 12f ? binding : BlockReason.None;
        }

        BlockReason StopReason(Car car, Segment seg, float remaining)
        {
            var reason = StopReasonUnlatched(car, seg, remaining);
            car.holding = reason != BlockReason.None;
            return reason;
        }

        BlockReason StopReasonUnlatched(Car car, Segment seg, float remaining)
        {
            float v = car.speed;
            // Once braking for the line, keep braking: the escape hatches only apply to fresh decisions.
            bool canStop = car.holding || remaining >= v * v / (2f * MaxDecel);

            var light = signals.CarLight(seg.intersection, seg.approach);
            if (light == Light.Green)
            {
                car.committed = false;
            }
            else if (!car.committed)
            {
                bool stop = car.holding || (light == Light.Yellow
                    ? remaining >= v * v / (2f * ComfortDecel)
                    : remaining >= v * v / (2f * MaxDecel) - 0.5f);
                if (stop) return BlockReason.Signal;
                car.committed = true;
            }

            var connector = net.segments[car.next];

            if (Pedestrians != null && remaining < 25f && canStop)
                foreach (int cw in connector.crosswalks)
                    if (Pedestrians.AnyOnCrosswalk(cw)) return BlockReason.Pedestrian;

            if (connector.turn == Turn.Left && canStop && OncomingTraffic(connector)) return BlockReason.Oncoming;

            return BlockReason.None;
        }

        bool OncomingTraffic(Segment leftTurn)
        {
            foreach (int lane in leftTurn.opposing)
            {
                var opp = net.segments[lane];
                foreach (var c in occupancy[lane])
                {
                    float rem = opp.length - c.distance;
                    if (rem < 4f || (rem < OncomingWindow && c.speed > 0.5f)) return true;
                }
                foreach (int conn in opp.next)
                    if (net.segments[conn].turn != Turn.Left && occupancy[conn].Count > 0) return true;
            }
            return false;
        }

        Car FindLeader(Car car, out float gap)
        {
            var list = occupancy[car.segment];
            int index = list.IndexOf(car);
            if (index > 0)
            {
                var ahead = list[index - 1];
                gap = ahead.distance - ahead.length - car.distance;
                return ahead;
            }

            float offset = net.segments[car.segment].length - car.distance;

            Car merging = null;
            float mergeGap = float.MaxValue;
            if (net.segments[car.segment].kind == SegmentKind.Connector && car.next >= 0)
            {
                foreach (int sibling in feeders[car.next])
                {
                    if (sibling == car.segment || occupancy[sibling].Count == 0) continue;
                    var front = occupancy[sibling][0];
                    float theirs = net.segments[sibling].length - front.distance;
                    float g = offset - theirs - front.length;
                    if (theirs < offset && g < mergeGap) { mergeGap = g; merging = front; }
                }
            }

            int seg = car.next;
            for (int hop = 0; hop < 2 && seg >= 0 && offset < LookAhead; hop++)
            {
                var next = occupancy[seg];
                if (next.Count > 0)
                {
                    var last = next[next.Count - 1];
                    gap = offset + last.distance - last.length;
                    if (merging != null && mergeGap < gap) { gap = mergeGap; return merging; }
                    return last;
                }
                offset += net.segments[seg].length;
                seg = hop == 0 ? car.next2 : -1;
            }
            gap = mergeGap;
            return merging;
        }

        bool PlayerAhead(Car car, out float best)
        {
            best = float.MaxValue;
            float offset = -car.distance;
            int[] route = { car.segment, car.next };
            foreach (int id in route)
            {
                if (id < 0 || offset > Corridor) break;
                var seg = net.segments[id];
                for (int i = 1; i < seg.points.Length; i++)
                {
                    Vector2 a = seg.points[i - 1];
                    Vector2 d = seg.points[i] - a;
                    float len = d.magnitude;
                    if (len < 1e-4f) continue;
                    d /= len;
                    float t = Mathf.Clamp(Vector2.Dot(PlayerPosition - a, d), 0f, len);
                    float lateral = (PlayerPosition - (a + d * t)).magnitude;
                    float along = offset + seg.cumulative[i - 1] + t;
                    if (lateral < CorridorHalfWidth && along > -1f && along <= Corridor && along < best)
                        best = Mathf.Max(along, 0f);
                }
                offset += seg.length;
            }
            return best < float.MaxValue;
        }

        void Advance(Car car, float travel)
        {
            occupancy[car.segment].Remove(car);
            car.distance += travel;
            while (car.distance > net.segments[car.segment].length && car.next >= 0)
            {
                car.distance -= net.segments[car.segment].length;
                car.prevSegment = car.segment;
                car.segment = car.next;
                car.committed = false;
                car.holding = false;
                car.next = car.next2;
                car.next2 = car.next >= 0 ? Following(car, car.next) : -1;
            }
            car.distance = Mathf.Min(car.distance, net.segments[car.segment].length);
            Insert(car);
        }

        void Insert(Car car)
        {
            var list = occupancy[car.segment];
            int i = 0;
            while (i < list.Count && list[i].distance > car.distance) i++;
            list.Insert(i, car);
        }

        /// <summary>The segment a car takes after this one: a lane's chosen connector, or a connector's lane.</summary>
        int Following(int segment)
        {
            var seg = net.segments[segment];
            if (seg.next.Count == 0) return -1;
            if (seg.kind == SegmentKind.Connector) return seg.next[0];

            int straight = 0, rights = 0, lefts = 0;
            foreach (int c in seg.next)
            {
                switch (net.segments[c].turn)
                {
                    case Turn.Straight: straight++; break;
                    case Turn.Right: rights++; break;
                    default: lefts++; break;
                }
            }
            float total = 0f;
            foreach (int c in seg.next) total += Weight(net.segments[c].turn, straight, rights, lefts);
            float pick = (float)rng.NextDouble() * total;
            foreach (int c in seg.next)
            {
                pick -= Weight(net.segments[c].turn, straight, rights, lefts);
                if (pick <= 0f) return c;
            }
            return seg.next[seg.next.Count - 1];
        }

        int Following(Car car, int segment)
        {
            if (car.route == null) return Following(segment);
            int i = System.Array.IndexOf(car.route, segment);
            return i >= 0 && i + 1 < car.route.Length ? car.route[i + 1] : -1;
        }

        static float Weight(Turn turn, int straight, int rights, int lefts)
        {
            switch (turn)
            {
                case Turn.Straight: return 0.75f / straight;
                case Turn.Right: return (straight > 0 ? 0.25f : 0.5f) / rights;
                default: return (straight > 0 ? 0.25f : 0.5f) / lefts;
            }
        }

        void UpdatePose(Car car)
        {
            var seg = net.segments[car.segment];
            float d = car.distance - car.length * 0.5f;
            Vector2 p, t;
            if (d < 0f && car.prevSegment >= 0)
            {
                var prev = net.segments[car.prevSegment];
                p = prev.PointAt(prev.length + d, out t);
            }
            else
            {
                p = seg.PointAt(d, out t);
            }
            car.position = p;
            if (t.sqrMagnitude > 1e-6f) car.forward = t.normalized;
        }
    }
}
