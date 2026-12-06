using System.Linq;
using NUnit.Framework;
using NycGame.EditorTools;
using NycGame.Life;
using NycGame.World;
using UnityEngine;

namespace NycGame.Tests
{
    public class ShopCustomersTests
    {
        GameObject root;

        [TearDown]
        public void TearDown() { if (root != null) Object.DestroyImmediate(root); }

        [Test]
        public void TheWayToTheGiftCounter_StaysClear()
        {
            float hw = 4f, depth = 8f;
            var cs = ShopBuilder.CustomerSpot(hw, depth);
            Assert.IsFalse(ShopCrowd.IsFree(cs, hw, depth, new Rect[0]), "the pickup spot");
            Assert.IsFalse(ShopCrowd.IsFree(new Vector2(0f, 1.8f), hw, depth, new Rect[0]), "just inside the door");
            Assert.IsFalse(ShopCrowd.IsFree(new Vector2(ShopBuilder.CounterU(hw), 4f), hw, depth, new Rect[0]), "behind the counter");
            Assert.IsTrue(ShopCrowd.IsFree(new Vector2(2.5f, 5.5f), hw, depth, new Rect[0]));
            Assert.IsFalse(ShopCrowd.IsFree(new Vector2(2.5f, 5.5f), hw, depth, new[] { Rect.MinMaxRect(2.6f, 5f, 3.2f, 6f) }), "next to furniture");
        }

        [TestCase(ShopType.Coffee, 2), TestCase(ShopType.Bar, 2), TestCase(ShopType.Pizza, 2), TestCase(ShopType.Bakery, 2),
         TestCase(ShopType.Boutique, 2), TestCase(ShopType.Bodega, 1), TestCase(ShopType.Pharmacy, 1), TestCase(ShopType.Flowers, 1)]
        public void EveryShop_HasCustomers_ClearOfItsFurniture(ShopType type, int expected)
        {
            foreach (var (width, depth) in new[] { (8f, 7f), (10f, 9.5f) })
            {
                root = new GameObject("Shops");
                var site = new ShopSite { s0 = -width * 0.5f, s1 = width * 0.5f, depth = depth, door = Vector2.zero, outward = Vector2.down, type = type, buildingId = 7 };
                var shop = ShopBuilder.Build(site, 0f, 4.5f, null, root.transform, saveMesh: false);
                Physics.SyncTransforms(); // edit-mode collider bounds lag behind moved transforms until synced
                var people = shop.GetComponentsInChildren<IndoorPerson>();
                Assert.AreEqual(expected, people.Length, $"{type} {width}x{depth}");
                var boxes = shop.GetComponentsInChildren<BoxCollider>().Where(b => !b.isTrigger).ToArray();
                foreach (var p in people)
                {
                    var capsule = p.GetComponent<CapsuleCollider>().bounds;
                    foreach (var b in boxes) Assert.IsFalse(capsule.Intersects(b.bounds) && b.bounds.size.y > 0.2f && b.bounds.min.y < 1.5f, $"{type}: customer at {p.transform.position} is in {b.bounds}");
                }
                Object.DestroyImmediate(root);
            }
        }
    }
}
