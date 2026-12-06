using UnityEngine;

namespace NycGame.World
{
    public enum Area { Street, Lobby, Elevator, Penthouse, Terrace, Shop, EmpireLobby, EmpireFloor, EmpireDeck, EmpireElevator }

    /// <summary>Background loop a shop plays while the player is inside.</summary>
    public enum ShopAmbience { Hum, Fridge, Cafe, Music }

    /// <summary>Trigger volume naming the area the player is in. Higher priority wins on overlap.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public class AreaZone : MonoBehaviour
    {
        public Area area = Area.Lobby;
        public int priority = 1;
        public ShopAmbience ambience = ShopAmbience.Hum;

        BoxCollider box;

        void Reset() => GetComponent<BoxCollider>().isTrigger = true;

        /// <summary>True when <paramref name="point"/> is inside the zone, with 1 m of slack for the player's capsule.</summary>
        public bool Contains(Vector3 point)
        {
            if (box == null) box = GetComponent<BoxCollider>();
            var b = box.bounds;
            b.Expand(2f);
            return b.Contains(point);
        }
    }
}
