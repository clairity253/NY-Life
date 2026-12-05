using NycGame.City;
using NycGame.Life;
using NycGame.Limo;
using NycGame.Player;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>Puts the limo at the Meridian's curb and wires its driver, door, ride camera and stops.</summary>
    public static class LimoBuilder
    {
        public static LimoDriver Place(Transform world, CityGrid grid, CityLife life, PlayerController player, GameObject prefab)
        {
            var meridian = LimoLayout.Meridian(grid);
            var limo = (GameObject)PrefabUtility.InstantiatePrefab(prefab, world);
            limo.transform.SetPositionAndRotation(meridian.position, Quaternion.Euler(0f, meridian.yaw, 0f));

            var camGo = new GameObject("LimoCamera");
            var vcam = camGo.AddComponent<CinemachineCamera>();
            vcam.Lens.FieldOfView = 60f;
            vcam.Lens.NearClipPlane = 0.2f;
            vcam.Lens.FarClipPlane = 3000f;
            var rideCamera = camGo.AddComponent<LimoCamera>();
            SerializedTools.Set(rideCamera, "backSeat", limo.transform.Find("BackSeatView"));

            var driver = limo.AddComponent<LimoDriver>();
            SerializedTools.Set(driver, "life", life);
            SerializedTools.Set(driver, "player", player);
            SerializedTools.Set(driver, "rideCamera", rideCamera);
            SerializedTools.Set(driver, "seat", limo.transform.Find("Seat"));
            SerializedTools.Set(driver, "chauffeur", limo.transform.Find("Chauffeur").gameObject);
            SerializedTools.Set(driver, "length", LimoLayout.Length);

            var so = new SerializedObject(driver);
            var stops = so.FindProperty("stops");
            stops.arraySize = 2;
            var all = new[] { meridian, LimoLayout.Empire(grid) };
            for (int i = 0; i < 2; i++)
            {
                var e = stops.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("position").vector3Value = all[i].position;
                e.FindPropertyRelative("yaw").floatValue = all[i].yaw;
                e.FindPropertyRelative("sidewalk").vector3Value = all[i].sidewalk;
                e.FindPropertyRelative("sidewalkYaw").floatValue = all[i].sidewalkYaw;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            SerializedTools.Set(limo.transform.Find("RearDoor").gameObject.AddComponent<LimoDoor>(), "driver", driver);
            return driver;
        }
    }
}
