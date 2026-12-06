using System.Collections.Generic;
using NycGame.City;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Where things stand in the Empire State lobby (world coordinates in <see cref="EmpireLayout.Lobby"/>): the queue
    /// from the doors to the turnstiles, the security desk, the elevator banks, the chandeliers and the lights.
    /// </summary>
    public static class EmpireLobbyPlan
    {
        public const string SceneName = "EmpireLobby";
        public const float TurnstileOffset = 11f, GateWidth = 4f, RopeHalf = 2.4f;

        public struct LightSpot
        {
            public Vector3 position;
            public float range, intensity;
        }

        public static Rect Hall(CityGrid g) => EmpireLayout.Lobby(g);

        public static float TurnstileX(CityGrid g) => Hall(g).xMax - TurnstileOffset;

        /// <summary>The working door (the express to the 80th floor): the middle one on the south wall.</summary>
        public static float ExpressX(CityGrid g) => ElevatorX(g)[1];
        public static Vector3 ExpressDoor(CityGrid g) => new Vector3(ExpressX(g), HeroLayout.SidewalkTop, Hall(g).yMin);
        public static bool IsExpress(CityGrid g, Vector3 door) => Vector3.Distance(door, ExpressDoor(g)) < 0.01f;

        public static float[] Chandeliers(CityGrid g)
        {
            var r = Hall(g);
            return new[] { r.xMax - 5f, r.xMax - 16f, r.xMax - 26f };
        }

        public static float[] ElevatorX(CityGrid g)
        {
            var r = Hall(g);
            return new[] { r.xMin + 7f, r.xMin + 12f, r.xMin + 17f };
        }

        public static LightSpot[] Lights(CityGrid g)
        {
            var r = Hall(g);
            float y0 = HeroLayout.SidewalkTop, cz = r.center.y, bank = ElevatorX(g)[1];
            var list = new List<LightSpot>();
            foreach (float x in Chandeliers(g)) list.Add(new LightSpot { position = new Vector3(x, y0 + 9.6f, cz), range = 14f, intensity = 9f });
            list.Add(new LightSpot { position = new Vector3(r.xMin + 3.5f, y0 + 6f, cz), range = 9f, intensity = 7f });
            list.Add(new LightSpot { position = new Vector3(bank, y0 + 3.5f, r.yMin + 2f), range = 7f, intensity = 4f });
            list.Add(new LightSpot { position = new Vector3(bank, y0 + 3.5f, r.yMax - 2f), range = 7f, intensity = 4f });
            list.Add(new LightSpot { position = new Vector3(r.xMax - 2f, y0 + 3f, cz), range = 7f, intensity = 4f });
            return list.ToArray();
        }

        /// <summary>Elevator doors on both long walls: the floor-level centre on the wall and the yaw facing into the hall.</summary>
        public static (Vector3 position, float yaw)[] ElevatorDoors(CityGrid g)
        {
            var r = Hall(g);
            float y0 = HeroLayout.SidewalkTop;
            var list = new List<(Vector3, float)>();
            foreach (float x in ElevatorX(g))
            {
                list.Add((new Vector3(x, y0, r.yMin), 0f));
                list.Add((new Vector3(x, y0, r.yMax), 180f));
            }
            return list.ToArray();
        }

        public static Rect Desk(CityGrid g)
        {
            var r = Hall(g);
            float x = r.xMax - 5.5f;
            return Rect.MinMaxRect(x - 1.8f, r.yMin + 0.9f, x + 1.8f, r.yMin + 1.9f);
        }

        /// <summary>Floor areas that are solid: the turnstile banks either side of the gate, the queue ropes, the security desk.</summary>
        public static Rect[] Solids(CityGrid g)
        {
            var r = Hall(g);
            float cz = r.center.y, tx = TurnstileX(g), half = GateWidth * 0.5f;
            return new[]
            {
                Rect.MinMaxRect(tx - 0.6f, r.yMin, tx + 0.6f, cz - half),
                Rect.MinMaxRect(tx - 0.6f, cz + half, tx + 0.6f, r.yMax),
                Rect.MinMaxRect(tx + 1.4f, cz - RopeHalf - 0.05f, r.xMax - 1.6f, cz - RopeHalf + 0.05f),
                Rect.MinMaxRect(tx + 1.4f, cz + RopeHalf - 0.05f, r.xMax - 1.6f, cz + RopeHalf + 0.05f),
                Desk(g),
            };
        }

        /// <summary>The guard at the desk, visitors in the queue, a group at the relief, a couple by the elevators and someone pacing.</summary>
        public static CrowdPlan People(CityGrid g)
        {
            var r = Hall(g);
            float y = HeroLayout.SidewalkTop, cz = r.center.y, tx = TurnstileX(g);
            return new CrowdPlan()
                .Single(Desk(g).center.x, y, r.yMin + 0.45f, 0f)
                .Group(tx + 4.5f, y, cz + 1.75f, 2, 0.45f, 90f)
                .Single(tx + 7f, y, cz - 1.75f, 270f)
                .Group(r.xMin + 3.2f, y, cz - 2.6f, 3, 0.65f)
                .Group(r.xMin + 9.5f, y, r.yMax - 1.1f, 2, 0.45f, 90f)
                .Walker(y, new Vector2(r.xMin + 5f, cz + 2.6f), new Vector2(r.xMin + 16f, cz + 2.6f));
        }

        /// <summary>The way from the doors through the gates to the express, the doors' own floor, and the floor before every elevator.</summary>
        public static Rect[] KeepClear(CityGrid g)
        {
            var r = Hall(g);
            float cz = r.center.y, ex = ExpressX(g);
            var list = new List<Rect>
            {
                Rect.MinMaxRect(ex - 1.2f, cz - 1.2f, r.xMax, cz + 1.2f),
                Rect.MinMaxRect(ex - 1.2f, r.yMin, ex + 1.2f, cz),
                Rect.MinMaxRect(r.xMax - 2f, r.yMin, r.xMax, r.yMax),
            };
            foreach (var (p, yaw) in ElevatorDoors(g))
                list.Add(yaw == 0f ? Rect.MinMaxRect(p.x - 1.1f, r.yMin, p.x + 1.1f, r.yMin + 1.8f) : Rect.MinMaxRect(p.x - 1.1f, r.yMax - 1.8f, p.x + 1.1f, r.yMax));
            return list.ToArray();
        }
    }
}
