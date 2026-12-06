using UnityEngine;
using UnityEngine.Rendering;

namespace NycGame.Look
{
    /// <summary>
    /// Lengthens the camera's far clip with its height (<see cref="AltitudeView"/>). Cinemachine pushes its lens every
    /// frame, so this runs just before the camera renders, never lowering a far clip that was already longer.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class AltitudeLook : MonoBehaviour
    {
        Camera cam;
        float baseFar, lastSet = -1f;

        void Awake()
        {
            cam = GetComponent<Camera>();
            baseFar = cam.farClipPlane;
        }

        void OnEnable() => RenderPipelineManager.beginCameraRendering += BeforeRender;
        void OnDisable() => RenderPipelineManager.beginCameraRendering -= BeforeRender;

        void BeforeRender(ScriptableRenderContext context, Camera c)
        {
            if (c != cam) return;
            if (!Mathf.Approximately(cam.farClipPlane, lastSet)) baseFar = cam.farClipPlane;
            lastSet = Mathf.Max(baseFar, AltitudeView.FarClip(cam.transform.position.y));
            cam.farClipPlane = lastSet;
        }
    }
}
