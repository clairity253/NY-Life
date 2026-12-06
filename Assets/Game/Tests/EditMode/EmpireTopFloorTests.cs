using System.Linq;
using NUnit.Framework;
using NycGame.City;
using NycGame.EditorTools;
using UnityEngine;
using static NycGame.EditorTools.EmpireTopFloorPlan;

namespace NycGame.Tests
{
    public class EmpireTopFloorTests
    {
        static CityGrid Grid() => UnityEditor.AssetDatabase.LoadAssetAtPath<CityLayout>("Assets/Game/Settings/CityLayout.asset").CreateGrid();
        static bool Solid(Bounds[] c, Vector3 p) => c.Any(b => b.Contains(p));

        [Test]
        public void TheGlass_ClosesTheRoom_AllRound()
        {
            var g = Grid();
            var c = EmpireTopFloorPlan.Colliders(g);
            var mid = EmpireTopLayout.Shrink(EmpireTopLayout.TopTier(g), EmpireTopLayout.WallInset * 0.5f);
            foreach (float h in new[] { 0.3f, 1.2f, 2.5f, 4f })
            foreach (var side in EmpireWalls.Outward(mid))
                for (float s = 0f; s <= side.length; s += 0.5f)
                    Assert.IsTrue(Solid(c, side.P(s, EmpireTopLayout.TopFloorY + h)), $"gap at {side.P(s, 0f)} height {h}");
        }

        [Test]
        public void TheSkyCar_OpensIntoTheRoom()
        {
            var g = Grid();
            var c = EmpireTopFloorPlan.Colliders(g);
            var s = EmpireTopLayout.Sky(g)[1];
            var front = s.Doorway + s.DoorNormal * 1.2f + Vector3.up;
            Assert.IsFalse(Solid(c, front));
            Assert.IsFalse(Solid(c, s.car + Vector3.up), "the car's pocket is open");
            Assert.IsTrue(EmpireTopLayout.TopRoom(g).Contains(new Vector2(front.x, front.z)));
            Assert.IsTrue(Solid(c, s.car + Vector3.down * 0.2f), "there's a floor");
            Assert.IsTrue(Solid(c, s.Doorway + Vector3.up + Vector3.left * 1.5f), "core wall beside the door");
        }

        [Test]
        public void YouCanWalkRoundTheCore()
        {
            var g = Grid();
            var c = EmpireTopFloorPlan.Colliders(g);
            var room = EmpireTopLayout.TopRoom(g);
            var core = EmpireTopLayout.TopCore(g);
            float y = EmpireTopLayout.TopFloorY + 1f;
            foreach (var p in new[]
            {
                new Vector3(core.center.x, y, (core.yMin + room.yMin) * 0.5f), new Vector3(core.center.x, y, (core.yMax + room.yMax) * 0.5f),
                new Vector3((core.xMin + room.xMin) * 0.5f, y, core.center.y), new Vector3((core.xMax + room.xMax) * 0.5f, y, core.center.y),
            })
                Assert.IsFalse(Solid(c, p), p.ToString());
        }

        [Test]
        public void InnerWindows_LineUpWithTheShell_InsideTheRoomsWalls()
        {
            var g = Grid();
            var outer = EmpireWalls.Outward(EmpireTopLayout.TopTier(g));
            var inner = EmpireWalls.Outward(EmpireTopLayout.TopRoom(g));
            for (int i = 0; i < 4; i++)
            {
                var holes = EmpireTopFloorPlan.InnerWindows(outer[i].length);
                var shell = EmpireTopLayout.TopWindows(outer[i].length);
                Assert.AreEqual(shell.Count, holes.Count);
                Assert.GreaterOrEqual(holes[0].a, 0f);
                Assert.LessOrEqual(holes[holes.Count - 1].b, inner[i].length);
                Assert.AreEqual(shell[1].a - EmpireTopLayout.WallInset, holes[1].a, 1e-4f, "the frames line up");
            }
        }

        [Test]
        public void AtMostFourLights_InTheRoom()
        {
            var g = Grid();
            var room = EmpireTopLayout.TopRoom(g);
            var core = EmpireTopLayout.TopCore(g);
            var lights = EmpireTopFloorPlan.Lights(g);
            Assert.LessOrEqual(lights.Length, 4);
            foreach (var l in lights)
            {
                var p = new Vector2(l.x, l.z);
                Assert.IsTrue(room.Contains(p) && !core.Contains(p) && l.y < EmpireTopLayout.TopCeiling && l.y > EmpireTopLayout.TopFloorY);
            }
        }

        [Test]
        public void SceneName_MatchesTheBuiltScene()
        {
            Assert.AreEqual(EmpireTopFloorPlan.SceneName, System.IO.Path.GetFileNameWithoutExtension(WorldBuilder.EmpireTopScene));
        }

        [Test]
        public void TheShell_ReplacesTheCrownsTopTier_UpClose()
        {
            var g = Grid();
            var c2 = EmpireLayout.Center(g);
            var c = new Vector3(c2.x, 0f, c2.y);
            var whole = new MatMesh();
            LandmarkBuilder.EmpireCrown(whole, c, false, true);
            var open = new MatMesh();
            LandmarkBuilder.EmpireCrown(open, c, false, false);
            var plain = new MatMesh();
            LandmarkBuilder.EmpireTopTierPlain(plain, c);
            Assert.AreEqual(whole.VertexCount, open.VertexCount + plain.VertexCount, "the crown without its top tier, plus the plain tier, is the whole crown");
            var shell = new MatMesh();
            EmpireTopFloorExterior.Build(shell, g);
            Assert.Greater(shell.VertexCount, plain.VertexCount, "the close-up shell has its windows and mullions");
        }

        static Rect[] Footprints(CityGrid g, bool withTelescopes)
        {
            var list = EmpireTopFloorPlan.Items(g).Where(i => i.Solid).Select(i => i.Footprint).ToList();
            list.AddRange(EmpireTopFloorPlan.Exhibits(g).Where(e => withTelescopes || e.kind != ExhibitKind.Telescope).Select(e => e.Footprint));
            return list.ToArray();
        }

        [Test]
        public void Furniture_KeepsTheWalkwayAlongTheGlass_TelescopesExcepted()
        {
            var g = Grid();
            var inside = EmpireTopLayout.Shrink(EmpireTopLayout.TopRoom(g), 1.5f);
            foreach (var f in Footprints(g, false))
                Assert.IsTrue(inside.Contains(f.min) && inside.Contains(f.max), $"{f} stands in the walkway");
            var room = EmpireTopLayout.TopRoom(g);
            foreach (var t in EmpireTopFloorPlan.Exhibits(g).Where(e => e.kind == ExhibitKind.Telescope))
            {
                var p = new Vector2(t.foot.x, t.foot.z);
                float toGlass = Mathf.Min(p.x - room.xMin, room.xMax - p.x, p.y - room.yMin, room.yMax - p.y);
                Assert.That(toGlass, Is.InRange(0.5f, 1f), "telescopes stand at the glass");
            }
        }

        [Test]
        public void Furniture_LeavesTheCore_TheSkyDoor_AndEachOther_Clear()
        {
            var g = Grid();
            var feet = Footprints(g, true);
            var core = EmpireTopLayout.TopCore(g);
            var door = EmpireTopLayout.Landing(EmpireTopLayout.Sky(g)[1]);
            Assert.GreaterOrEqual(door.width, 2f);
            Assert.GreaterOrEqual(door.height, 2f);
            for (int i = 0; i < feet.Length; i++)
            {
                Assert.IsFalse(feet[i].Overlaps(core), $"{feet[i]} is in the core");
                Assert.IsFalse(feet[i].Overlaps(door), $"{feet[i]} blocks the sky car door");
                for (int j = i + 1; j < feet.Length; j++) Assert.IsFalse(feet[i].Overlaps(feet[j]), $"{feet[i]} overlaps {feet[j]}");
            }
        }

        [Test]
        public void YouCanStillWalkRoundTheCore_PastTheFurniture()
        {
            var g = Grid();
            var feet = Footprints(g, true);
            var room = EmpireTopLayout.TopRoom(g);
            var core = EmpireTopLayout.TopCore(g);
            foreach (var p in new[]
            {
                new Vector2(core.center.x, (core.yMin + room.yMin) * 0.5f), new Vector2(core.center.x, (core.yMax + room.yMax) * 0.5f),
                new Vector2((core.xMin + room.xMin) * 0.5f, core.center.y), new Vector2((core.xMax + room.xMax) * 0.5f, core.center.y),
            })
                Assert.IsFalse(feet.Any(f => f.Contains(p)), p.ToString());
        }

        [Test]
        public void TheMuseum_HasThreePlaques_ATelescopePerView_AndAMapOfTheCity()
        {
            var g = Grid();
            var ex = EmpireTopFloorPlan.Exhibits(g);
            Assert.AreEqual(3, ex.Count(e => e.kind == ExhibitKind.Plaque));
            Assert.AreEqual(3, ex.Count(e => e.kind == ExhibitKind.Telescope));
            Assert.AreEqual(1, ex.Count(e => e.kind == ExhibitKind.MastCase));
            Assert.AreEqual(1, ex.Count(e => e.kind == ExhibitKind.MapTable));
            foreach (var e in ex.Where(e => e.kind == ExhibitKind.Plaque))
                Assert.IsFalse(string.IsNullOrEmpty(EmpireTopFloorPlan.Plaques[e.text].body));
            var map = EmpireTopFloorPlan.MapArea(g);
            Assert.AreEqual(EmpireTopFloorPlan.MapAspect, map.width / map.height, 1e-3f);
            var city = HorizonPlan.CityRect(g);
            Assert.IsTrue(map.Contains(city.min) && map.Contains(city.max), "the whole city is on the map");
            var pin = EmpireTopFloorPlan.MapPin(g);
            Assert.That(pin.x, Is.InRange(0f, 1f));
            Assert.That(pin.y, Is.InRange(0f, 1f));
        }

        [Test]
        public void ATelescope_SaysTelescope()
        {
            var go = new GameObject("T");
            try
            {
                var b = go.AddComponent<NycGame.World.Binoculars>();
                SerializedTools.Set(b, "noun", "telescope");
                Assert.AreEqual("Look through the telescope", b.Prompt);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void ATelescope_SeesPastItsOwnTubeAndLens()
        {
            var mm = new MatMesh();
            var foot = new Vector3(0f, 381f, 0f);
            EmpireTopPieces.Telescope(mm, foot, 0f);
            var parent = new GameObject("Telescopes");
            try
            {
                EmpireDeckBuilder.Viewer(parent.transform, "T", foot, 0f, "telescope", EmpireTopPieces.TelescopeReach);
                var view = parent.transform.Find("T/View");
                var lens = new UnityEditor.SerializedObject(view.GetComponents<Component>().First(c => c.GetType().Name == "CinemachineCamera"));
                float near = lens.FindProperty("Lens.NearClipPlane").floatValue;
                float tanV = Mathf.Tan(NycGame.World.BinocularMath.WideFov * 0.5f * Mathf.Deg2Rad), tanH = tanV * 16f / 9f;
                foreach (var mat in new[] { Mat.Brass, Mat.Black, Mat.WalnutPanel })
                {
                    var mesh = mm[mat].Build("t");
                    foreach (var v in mesh.vertices)
                    {
                        var p = view.InverseTransformPoint(v);
                        bool inView = p.z > 0f && Mathf.Abs(p.x) < p.z * tanH && Mathf.Abs(p.y) < p.z * tanV;
                        Assert.IsFalse(inView && p.z > near, $"{mat} vertex {p} shows in the telescope's view");
                    }
                    Object.DestroyImmediate(mesh);
                }
            }
            finally { Object.DestroyImmediate(parent); }
        }

        [Test]
        public void TheMuseumPieces_AreBuilt()
        {
            var mm = new MatMesh();
            var foot = new Vector3(0f, 381f, 0f);
            EmpireTopPieces.Telescope(mm, foot, 0f);
            EmpireTopPieces.MastModel(mm, foot);
            EmpireTopPieces.MapTable(mm, foot, new Vector2(0.5f, 0.5f));
            EmpireTopPieces.Lectern(mm, foot, 180f);
            EmpireTopPieces.BarCounter(mm, foot, -90f, 3.2f, 1.1f);
            EmpireTopPieces.BarBack(mm, foot, -90f, 3.2f, 0.95f);
            Assert.Greater(mm[Mat.Brass].VertexCount, 0);
            Assert.AreEqual(4, mm[Mat.CityMap].VertexCount, "one map quad");
        }

        [Test]
        public void TheCityMap_ShowsWaterLandAndPark()
        {
            var tex = ProceduralTextures.CityMap(Grid());
            try
            {
                Assert.AreEqual(512, tex.width);
                Assert.AreEqual(768, tex.height);
                var colours = new System.Collections.Generic.HashSet<Color32>();
                for (int y = 0; y < tex.height; y += 16) for (int x = 0; x < tex.width; x += 16) colours.Add(tex.GetPixel(x, y));
                Assert.GreaterOrEqual(colours.Count, 4, "water, land, park, city blocks and streets");
            }
            finally { Object.DestroyImmediate(tex); }
        }
    }
}
