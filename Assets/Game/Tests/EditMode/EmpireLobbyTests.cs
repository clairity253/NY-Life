using System.Linq;
using NUnit.Framework;
using NycGame.City;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class EmpireLobbyTests
    {
        static CityGrid Grid() => UnityEditor.AssetDatabase.LoadAssetAtPath<CityLayout>("Assets/Game/Settings/CityLayout.asset").CreateGrid();

        [Test]
        public void AtMostEightLights_AllInsideTheHall()
        {
            var g = Grid();
            var hall = EmpireLobbyPlan.Hall(g);
            var lights = EmpireLobbyPlan.Lights(g);
            Assert.LessOrEqual(lights.Length, 8);
            foreach (var l in lights)
            {
                Assert.IsTrue(hall.Contains(new Vector2(l.position.x, l.position.z)), l.position.ToString());
                Assert.Less(l.position.y, EmpireLayout.LobbyTop);
            }
        }

        [Test]
        public void SixElevatorDoors_OnTheLongWalls_PastTheTurnstiles()
        {
            var g = Grid();
            var hall = EmpireLobbyPlan.Hall(g);
            var doors = EmpireLobbyPlan.ElevatorDoors(g);
            Assert.AreEqual(6, doors.Length);
            foreach (var (p, yaw) in doors)
            {
                Assert.IsTrue(Mathf.Approximately(p.z, hall.yMin) || Mathf.Approximately(p.z, hall.yMax));
                Assert.Less(p.x, EmpireLobbyPlan.TurnstileX(g) - 2f);
                var facing = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                Assert.Greater(Vector3.Dot(facing, new Vector3(0f, 0f, hall.center.y - p.z)), 0f, "faces into the hall");
            }
        }

        [Test]
        public void TheExpressDoor_IsOneOfTheSix_OnTheSouthWall()
        {
            var g = Grid();
            Assert.AreEqual(1, EmpireLobbyPlan.ElevatorDoors(g).Count(d => EmpireLobbyPlan.IsExpress(g, d.position)));
            Assert.AreEqual(EmpireLobbyPlan.Hall(g).yMin, EmpireLobbyPlan.ExpressDoor(g).z, 1e-4f);
        }

        [Test]
        public void TheAisleFromTheDoorsToTheRelief_IsClear()
        {
            var g = Grid();
            var hall = EmpireLobbyPlan.Hall(g);
            var solids = EmpireLobbyPlan.Solids(g);
            for (float x = hall.xMax; x > hall.xMin + 1f; x -= 0.2f)
            for (float dz = -0.6f; dz <= 0.6f; dz += 0.2f)
                Assert.IsFalse(solids.Any(s => s.Contains(new Vector2(x, hall.center.y + dz))), $"blocked at {x}");
        }

        [Test]
        public void TheTurnstilesCloseTheHall_ExceptTheGate()
        {
            var g = Grid();
            var hall = EmpireLobbyPlan.Hall(g);
            var solids = EmpireLobbyPlan.Solids(g);
            float x = EmpireLobbyPlan.TurnstileX(g);
            for (float z = hall.yMin + 0.05f; z < hall.yMax; z += 0.1f)
            {
                bool gate = Mathf.Abs(z - hall.center.y) < EmpireLobbyPlan.GateWidth * 0.5f;
                Assert.AreEqual(!gate, solids.Any(s => s.Contains(new Vector2(x, z))), $"z {z}");
            }
        }

        [Test]
        public void SceneName_MatchesTheBuiltScene()
        {
            Assert.AreEqual(EmpireLobbyPlan.SceneName, System.IO.Path.GetFileNameWithoutExtension(WorldBuilder.EmpireLobbyScene));
        }

        [Test]
        public void Pieces_BuildSmallValidMeshes()
        {
            var pieces = new System.Action<MatMesh>[]
            {
                mm => EmpireLobbyPieces.ElevatorDoor(mm, Vector3.zero, 0f),
                mm => EmpireLobbyPieces.Turnstile(mm, Vector3.zero, 0f),
                mm => EmpireLobbyPieces.RopeLine(mm, Vector3.zero, new Vector3(6f, 0f, 0f)),
                mm => EmpireLobbyPieces.Desk(mm, Vector3.zero, 0f, 3.6f),
                mm => EmpireLobbyPieces.Relief(mm, Vector3.zero),
            };
            foreach (var build in pieces)
            {
                var mm = new MatMesh();
                build(mm);
                var (mesh, _) = mm.Build("piece");
                Assert.Greater(mesh.vertexCount, 0);
                Assert.Less(mesh.triangles.Length / 3, 6000);
                foreach (var n in mesh.normals) Assert.AreEqual(1f, n.magnitude, 1e-3f);
                Object.DestroyImmediate(mesh);
            }
        }
    }
}
