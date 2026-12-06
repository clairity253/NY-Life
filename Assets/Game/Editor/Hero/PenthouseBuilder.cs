using System.Collections.Generic;
using System.Linq;
using NycGame.Look;
using NycGame.Story;
using NycGame.World;
using UnityEditor;
using UnityEngine;
using L = NycGame.EditorTools.HeroLayout;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Contents of the additive Penthouse scene, built from <see cref="PenthousePlan"/>: the Art Deco
    /// zones, wall finishes, coffered ceiling, terrace dressing, lights, fire bowl, party, area zones and
    /// a reflection probe. The shell, core and terrace railing live in the City scene.
    /// </summary>
    public static class PenthouseBuilder
    {
        const string MeshFolder = MaterialLibrary.GeneratedRoot + "/Meshes/Penthouse";

        public static void Build(Transform root)
        {
            float y = L.PenthouseFloor, top = L.PenthouseCeiling - 0.1f;
            var r = L.PenthouseRect;
            var t = L.TierRect;

            var mm = new MatMesh();
            var colliders = Group(root, "Colliders");
            var props = Group(root, "Furniture");

            BuildArrival(mm, y, top);
            BuildBar(mm, colliders, y, top);
            BuildMirror(mm, y);
            BuildCeiling(mm, top);
            foreach (var item in PenthousePlan.Items) Place(item, mm, props, colliders, y, top);
            mm.CreateObject("PenthouseDecor", root, $"{MeshFolder}/PenthouseDecor.asset");

            var lights = Group(root, "Lights");
            foreach (var (p, range, intensity) in PenthousePlan.Lights)
                HeroTowerBuilder.PointLight(lights, new Vector3(p.x, y + p.y, p.z), range, intensity);
            BuildFire(root, y);
            BuildParty(root, y);

            HeroTowerBuilder.Probe(root, "PenthouseProbe", new Vector3(r.center.x, y + 2.7f, r.center.y), new Vector3(r.width, top - y, r.height));
            HeroTowerBuilder.Zone(root, "PenthouseZone", Area.Penthouse, 5, new Vector3(r.xMin, y, r.yMin), new Vector3(r.xMax, top, r.yMax));
            HeroTowerBuilder.Zone(root, "TerraceZone", Area.Terrace, 3, new Vector3(t.xMin, y, t.yMin), new Vector3(t.xMax, y + 6f, t.yMax));
        }

        static Transform Group(Transform root, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            return go.transform;
        }

        static void Col(Transform parent, Vector3 min, Vector3 max)
        {
            var go = new GameObject("Collider");
            go.transform.SetParent(parent, false);
            go.transform.position = (min + max) * 0.5f;
            go.AddComponent<BoxCollider>().size = max - min;
            go.isStatic = true;
        }

        /// <summary>Marble checker floor with brass edging, brass inlay on the black marble core and a Deco fan over the doors.</summary>
        static void BuildArrival(MatMesh mm, float y, float top)
        {
            var a = PenthousePlan.ArrivalFloor;
            float fy = y + 0.004f;
            mm.Quad(Mat.MarbleChecker, new Vector3(a.xMin, fy, a.yMin), new Vector3(a.xMin, fy, a.yMax), new Vector3(a.xMax, fy, a.yMax), new Vector3(a.xMax, fy, a.yMin), 1f);
            mm.BoxMinMax(Mat.Brass, new Vector3(a.xMin - 0.04f, y, a.yMin - 0.04f), new Vector3(a.xMax + 0.04f, y + 0.008f, a.yMin), 1f);
            mm.BoxMinMax(Mat.Brass, new Vector3(a.xMin - 0.04f, y, a.yMin), new Vector3(a.xMin, y + 0.008f, a.yMax), 1f);
            mm.BoxMinMax(Mat.Brass, new Vector3(a.xMax, y, a.yMin), new Vector3(a.xMax + 0.04f, y + 0.008f, a.yMax), 1f);

            var c = PenthousePlan.Core;
            float z = c.yMin - 0.012f;
            foreach (float x in new[] { c.xMin + 0.22f, c.xMax - 0.22f })
                mm.BoxMinMax(Mat.Brass, new Vector3(x - 0.02f, y, z - 0.004f), new Vector3(x + 0.02f, top, c.yMin), 1f);
            mm.BoxMinMax(Mat.Brass, new Vector3(c.xMin, y + 2.38f, z - 0.004f), new Vector3(c.xMax, y + 2.42f, c.yMin), 1f);

            const float x0 = 413.5f, x1 = 416.5f, y0 = 2.48f, y1 = 3.55f;
            mm.Quad(Mat.DecoFan, new Vector3(x1, y + y0, z), new Vector3(x0, y + y0, z), new Vector3(x0, y + y1, z), new Vector3(x1, y + y1, z), Vector2.zero, Vector2.one);
            mm.BoxMinMax(Mat.Brass, new Vector3(x0 - 0.03f, y + y1, z - 0.01f), new Vector3(x1 + 0.03f, y + y1 + 0.03f, c.yMin), 1f);
        }

        /// <summary>Black marble bar with a white marble top and brass foot rail, lacquer back-bar cabinet, brass pendants.</summary>
        static void BuildBar(MatMesh mm, Transform colliders, float y, float top)
        {
            mm.BoxMinMax(Mat.MarbleBlack, new Vector3(408.5f, y, 316.2f), new Vector3(421.5f, y + 1.05f, 317.1f), 1f);
            mm.BoxMinMax(Mat.MarbleWhite, new Vector3(408.4f, y + 1.05f, 316.1f), new Vector3(421.6f, y + 1.1f, 317.2f), 1f);
            mm.BoxMinMax(Mat.Brass, new Vector3(408.5f, y + 0.12f, 316.05f), new Vector3(421.5f, y + 0.16f, 316.12f), 1f);
            mm.BoxMinMax(Mat.Lacquer, new Vector3(409f, y, 319.1f), new Vector3(421f, y + 0.95f, 319.8f), 1f);
            mm.BoxMinMax(Mat.MarbleWhite, new Vector3(408.9f, y + 0.95f, 319.05f), new Vector3(421.1f, y + 1f, 319.85f), 1f);
            foreach (var bar in PenthousePlan.BarBlocks)
                Col(colliders, new Vector3(bar.xMin, y, bar.yMin), new Vector3(bar.xMax, y + 1.1f, bar.yMax));
            for (int i = 0; i < 4; i++)
            {
                float x = 410.5f + i * 3f;
                mm.BoxMinMax(Mat.Brass, new Vector3(x - 0.01f, y + 2.6f, 316.64f), new Vector3(x + 0.01f, top, 316.66f), 1f);
                mm[Mat.WarmLight].AddCylinder(new Vector3(x, y + 2.35f, 316.65f), 0.18f, 0.25f, 10, 0, 1f, 0.12f);
            }
        }

        /// <summary>Smoked mirror in a brass frame on the core's north face, facing the bar.</summary>
        static void BuildMirror(MatMesh mm, float y)
        {
            var c = PenthousePlan.Core;
            float z = c.yMax + 0.012f;
            const float x0 = 413.6f, x1 = 416.4f, y0 = 0.9f, y1 = 2.9f;
            mm.Quad(Mat.SmokedMirror, new Vector3(x0, y + y0, z), new Vector3(x1, y + y0, z), new Vector3(x1, y + y1, z), new Vector3(x0, y + y1, z), 1f);
            mm.BoxMinMax(Mat.Brass, new Vector3(x0 - 0.04f, y + y0 - 0.04f, c.yMax), new Vector3(x1 + 0.04f, y + y0, z + 0.01f), 1f);
            mm.BoxMinMax(Mat.Brass, new Vector3(x0 - 0.04f, y + y1, c.yMax), new Vector3(x1 + 0.04f, y + y1 + 0.04f, z + 0.01f), 1f);
            mm.BoxMinMax(Mat.Brass, new Vector3(x0 - 0.04f, y + y0, c.yMax), new Vector3(x0, y + y1, z + 0.01f), 1f);
            mm.BoxMinMax(Mat.Brass, new Vector3(x1, y + y0, c.yMax), new Vector3(x1 + 0.04f, y + y1, z + 0.01f), 1f);
        }

        /// <summary>Cove light around the edge and brass-lined coffer beams that stop short of the core.</summary>
        static void BuildCeiling(MatMesh mm, float top)
        {
            var r = L.PenthouseRect;
            const float cove = 0.45f;
            void Cove(float x0, float z0, float x1, float z1) =>
                mm.Quad(Mat.WarmLight, new Vector3(x0, top - 0.01f, z0), new Vector3(x1, top - 0.01f, z0), new Vector3(x1, top - 0.01f, z1), new Vector3(x0, top - 0.01f, z1), 1f);
            Cove(r.xMin + 0.3f, r.yMin + 0.3f, r.xMax - 0.3f, r.yMin + 0.3f + cove * 0.4f);
            Cove(r.xMin + 0.3f, r.yMax - 0.3f - cove * 0.4f, r.xMax - 0.3f, r.yMax - 0.3f);
            Cove(r.xMin + 0.3f, r.yMin + 0.3f, r.xMin + 0.3f + cove * 0.4f, r.yMax - 0.3f);
            Cove(r.xMax - 0.3f - cove * 0.4f, r.yMin + 0.3f, r.xMax - 0.3f, r.yMax - 0.3f);

            foreach (float z in new[] { 302.5f, 305f, 315f, 317.5f })
            {
                mm.BoxMinMax(Mat.Plaster, new Vector3(r.xMin + 0.8f, top - 0.2f, z - 0.11f), new Vector3(r.xMax - 0.8f, top, z + 0.11f), 1f);
                mm.BoxMinMax(Mat.Brass, new Vector3(r.xMin + 0.8f, top - 0.21f, z - 0.02f), new Vector3(r.xMax - 0.8f, top - 0.2f, z + 0.02f), 1f);
            }
            foreach (float x in new[] { 407.5f, 410f, 420f, 422.5f })
            {
                mm.BoxMinMax(Mat.Plaster, new Vector3(x - 0.11f, top - 0.2f, r.yMin + 0.8f), new Vector3(x + 0.11f, top, r.yMax - 0.8f), 1f);
                mm.BoxMinMax(Mat.Brass, new Vector3(x - 0.02f, top - 0.21f, r.yMin + 0.8f), new Vector3(x + 0.02f, top - 0.2f, r.yMax - 0.8f), 1f);
            }
        }

        internal static void Place(PlanItem item, MatMesh mm, Transform props, Transform colliders, float floor, float top)
        {
            var p = new Vector3(item.position.x, floor + item.position.y, item.position.z);
            switch (item.kind)
            {
                case PieceKind.Prop: HeroTowerBuilder.PlaceProp(item.prop, p, item.yaw, props); return;
                case PieceKind.Chandelier: DecoPieces.Chandelier(mm, new Vector3(p.x, top, p.z), item.size.x * 0.5f); return;
                case PieceKind.BackBar: DecoPieces.BackBar(mm, p, item.yaw, item.size.x, item.height, 5); return;
                case PieceKind.Lantern: DecoPieces.Lantern(mm, p); return;
                case PieceKind.Rug: DecoPieces.Rug(mm, item.Footprint, p.y + 0.008f); return;
                case PieceKind.Piano: DecoPieces.GrandPiano(mm, p, item.yaw); break;
                case PieceKind.FloorLamp: DecoPieces.FloorLamp(mm, p); break;
                case PieceKind.Bookcase: DecoPieces.Bookcase(mm, p, item.yaw, item.size.x, item.height, Mathf.RoundToInt(p.x * 7f + p.z)); break;
                case PieceKind.CoffeeTable: DecoPieces.CoffeeTable(mm, p, item.yaw, item.size.x, item.size.y, item.height); break;
                case PieceKind.Topiary: DecoPieces.Topiary(mm, p); break;
            }
            var f = item.Footprint;
            Col(colliders, new Vector3(f.xMin, p.y, f.yMin), new Vector3(f.xMax, p.y + item.height, f.yMax));
        }

        /// <summary>Flames and a flickering warm light over the stone fire pit in the south-east corner.</summary>
        static void BuildFire(Transform root, float floor)
        {
            var go = new GameObject("FireBowl");
            go.transform.SetParent(root, false);
            var at = PenthousePlan.FireBowl;
            go.transform.position = new Vector3(at.x, floor + at.y, at.z);
            var light = HeroTowerBuilder.PointLight(go.transform, go.transform.position + Vector3.up * 0.6f, PenthousePlan.FireLight.range, PenthousePlan.FireLight.intensity);
            light.color = new Color(1f, 0.6f, 0.3f);
            var fire = go.AddComponent<FireBowl>();
            SerializedTools.Set(fire, "flameMaterial", FireworksBuilder.GlowMaterial());
            SerializedTools.Set(fire, "fireLight", light);
            SerializedTools.Set(fire, "baseIntensity", PenthousePlan.FireLight.intensity);
        }

        /// <summary>
        /// Guests in small groups on the west terrace (facing the sunset) and two at the bar, plus a
        /// hidden spot for each gift that <see cref="PartyRoom"/> shows once the player brings it.
        /// </summary>
        static void BuildParty(Transform root, float y)
        {
            var partyGo = new GameObject("Party");
            partyGo.transform.SetParent(root, false);
            var party = partyGo.AddComponent<PartyRoom>();

            var prefabs = AssetDatabase.FindAssets("t:Prefab Guest_", new[] { GuestFolder })
                .Select(g => AssetDatabase.GUIDToAssetPath(g)).OrderBy(p => p)
                .Select(p => AssetDatabase.LoadAssetAtPath<GameObject>(p)).Where(p => p != null).ToArray();
            var guests = new List<GuestReaction>();
            if (prefabs.Length == 0) Debug.LogError($"[NYC] No party guest prefabs in {GuestFolder}");
            else
            {
                var spots = PenthousePlan.GuestSpots;
                for (int i = 0; i < spots.Length; i++)
                {
                    var (gx, gz, yaw) = spots[i];
                    var guest = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[i % prefabs.Length], partyGo.transform);
                    guest.transform.SetPositionAndRotation(new Vector3(gx, y, gz), Quaternion.Euler(0f, yaw, 0f));
                    var reaction = guest.GetComponent<GuestReaction>();
                    if (reaction != null) guests.Add(reaction);
                }
            }
            party.guests = guests.ToArray();
            party.giftSpots = PenthousePlan.GiftSpots
                .Select(s => GiftSpot(s.gift, partyGo.transform, new Vector3(s.position.x, y + s.position.y, s.position.z), s.yaw)).ToArray();
        }

        const string GuestFolder = PartyGuestBuilder.Folder;

        static GameObject GiftSpot(Gift gift, Transform parent, Vector3 position, float yaw)
        {
            var prefab = GiftPropBuilder.Load(gift);
            if (prefab == null) { Debug.LogError($"[NYC] Missing gift prefab {gift}"); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            return go;
        }
    }
}
