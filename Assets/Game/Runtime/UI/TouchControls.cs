using NycGame.Player;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NycGame.UI
{
    /// <summary>
    /// On-screen controls for phones and tablets: a floating stick under the left thumb, drag-to-look on the right,
    /// JUMP and RUN buttons (VIEW and SKIP during a limo ride) and a pause button. They feed <see cref="GameInput"/> and show only while playing.
    /// A sideways-phone hint covers everything in portrait. Sits under <see cref="GameUI"/>'s canvas, so its menus,
    /// cards and the tappable prompt win.
    /// </summary>
    public class TouchControls : MonoBehaviour
    {
        static readonly Color Ring = new Color(1f, 1f, 1f, 0.16f);
        static readonly Color Knob = new Color(1f, 1f, 1f, 0.45f);
        static readonly Color ButtonColor = new Color(0.04f, 0.04f, 0.05f, 0.55f);
        static readonly Color Accent = new Color(0.86f, 0.69f, 0.38f);

        /// <summary>Stick travel in canvas units (1920 x 1080 reference).</summary>
        public const float StickRadius = 120f;
        /// <summary>Mouse-pixel equivalents per canvas unit dragged: a third of the screen turns about 180 degrees.</summary>
        public const float LookScale = 2.8f;

        GameObject controls, portraitHint;
        RectTransform root;
        Image runImage;
        GameObject[] walkButtons, rideButtons;
        bool showingRide;

        public static TouchControls Create(Transform parent)
        {
            var go = new GameObject("TouchControls");
            go.transform.SetParent(parent, false);
            return go.AddComponent<TouchControls>();
        }

        void Awake() => Build();

        void Update()
        {
            bool playing = GameUI.Instance != null && GameUI.Instance.IsPlaying;
            if (controls.activeSelf != playing)
            {
                controls.SetActive(playing);
                if (!playing) GameInput.TouchMove = Vector2.zero;
            }
            if (GameInput.RideControls != showingRide)
            {
                showingRide = GameInput.RideControls;
                foreach (var b in walkButtons) b.SetActive(!showingRide);
                foreach (var b in rideButtons) b.SetActive(showingRide);
            }
            portraitHint.SetActive(Screen.height > Screen.width);
            runImage.color = GameInput.TouchSprint ? new Color(Accent.r, Accent.g, Accent.b, 0.7f) : ButtonColor;
        }

        void OnDisable()
        {
            GameInput.TouchMove = Vector2.zero;
            GameInput.TouchSprint = false;
        }

        /// <summary>Stick output for a thumb <paramref name="offset"/> from where it landed, in canvas units.</summary>
        public static Vector2 StickValue(Vector2 offset, float radius)
        {
            var v = Vector2.ClampMagnitude(offset / radius, 1f);
            float m = v.magnitude;
            const float dead = 0.12f;
            return m < dead ? Vector2.zero : v * (Mathf.InverseLerp(dead, 1f, m) / m);
        }

        // ---------- construction ----------

        void Build()
        {
            var canvasGo = new GameObject("TouchCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            root = canvasGo.GetComponent<RectTransform>();

            controls = new GameObject("Controls", typeof(RectTransform));
            controls.transform.SetParent(root, false);
            Stretch((RectTransform)controls.transform);

            // Look first, so the stick and buttons sit on top of it.
            var look = Zone("LookZone", new Vector2(0.4f, 0f), new Vector2(1f, 0.82f));
            look.AddComponent<LookPad>();

            var stickZone = Zone("StickZone", new Vector2(0f, 0f), new Vector2(0.4f, 0.75f));
            var ring = Circle("StickRing", stickZone.transform, StickRadius * 2.2f, Ring);
            var knob = Circle("StickKnob", ring.transform, StickRadius * 0.9f, Knob);
            var pad = stickZone.AddComponent<StickPad>();
            pad.ring = (RectTransform)ring.transform;
            pad.knob = (RectTransform)knob.transform;
            pad.home = new Vector2(260f, 260f);
            pad.Rest();

            var jump = RoundButton("JUMP", new Vector2(1f, 0f), new Vector2(-190f, 190f), 190f);
            jump.AddComponent<TapButton>().onTap = GameInput.TapJump;
            var run = RoundButton("RUN", new Vector2(1f, 0f), new Vector2(-400f, 130f), 150f);
            runImage = run.GetComponent<Image>();
            run.AddComponent<TapButton>().onTap = () => GameInput.TouchSprint = !GameInput.TouchSprint;
            var pause = RoundButton("II", new Vector2(1f, 1f), new Vector2(-110f, -190f), 110f);
            pause.AddComponent<TapButton>().onTap = GameInput.TapPause;
            var view = RoundButton("VIEW", new Vector2(1f, 0f), new Vector2(-190f, 190f), 190f);
            view.AddComponent<TapButton>().onTap = GameInput.TapChangeView;
            var skip = RoundButton("SKIP", new Vector2(1f, 0f), new Vector2(-400f, 130f), 150f);
            skip.AddComponent<TapButton>().onTap = GameInput.TapSkip;
            walkButtons = new[] { jump, run };
            rideButtons = new[] { view, skip };
            foreach (var b in rideButtons) b.SetActive(false);
            controls.SetActive(false);

            var hintCanvas = new GameObject("PortraitHint", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            hintCanvas.transform.SetParent(transform, false);
            var hc = hintCanvas.GetComponent<Canvas>();
            hc.renderMode = RenderMode.ScreenSpaceOverlay;
            hc.sortingOrder = 200;
            var hs = hintCanvas.GetComponent<CanvasScaler>();
            hs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            hs.referenceResolution = new Vector2(1080f, 1920f);
            hs.matchWidthOrHeight = 0.5f;
            portraitHint = new GameObject("Shade", typeof(RectTransform), typeof(Image));
            portraitHint.transform.SetParent(hintCanvas.transform, false);
            portraitHint.GetComponent<Image>().color = new Color(0.02f, 0.02f, 0.03f, 0.96f);
            Stretch((RectTransform)portraitHint.transform);
            var text = Label(portraitHint.transform, "Turn your phone sideways\n<size=60%><color=#FFFFFFAA>New York plays in landscape</color></size>", 64);
            text.color = Accent;
            portraitHint.SetActive(false);
        }

        GameObject Zone(string name, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(controls.transform, false);
            go.GetComponent<Image>().color = Color.clear;   // invisible, but catches touches
            var rt = (RectTransform)go.transform;
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return go;
        }

        GameObject RoundButton(string label, Vector2 anchor, Vector2 pos, float size)
        {
            var go = Circle(label, controls.transform, size, ButtonColor);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            go.GetComponent<Image>().raycastTarget = true;
            var text = Label(go.transform, label, Mathf.RoundToInt(Mathf.Max(34f, size * 0.2f)));
            text.fontStyle = FontStyles.Bold;
            return go;
        }

        static GameObject Circle(string name, Transform parent, float size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.sprite = CircleSprite();
            image.color = color;
            image.raycastTarget = false;
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            return go;
        }

        static TextMeshProUGUI Label(Transform parent, string text, int size)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.95f, 0.93f, 0.89f);
            tmp.raycastTarget = false;
            Stretch(tmp.rectTransform);
            return tmp;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static Sprite circle;

        /// <summary>A white disc with a soft edge.</summary>
        static Sprite CircleSprite()
        {
            if (circle != null) return circle;
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.92f, 1f, Mathf.Sqrt(dx * dx + dy * dy)));
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            tex.SetPixels32(px);
            tex.Apply();
            circle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
            return circle;
        }

        // ---------- pads ----------

        /// <summary>Canvas units from a screen-space pointer position, relative to the zone's bottom-left.</summary>
        static Vector2 Local(RectTransform zone, PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(zone, e.position, null, out var p);
            return p - zone.rect.min;
        }

        /// <summary>Floating stick: it lands under the thumb and follows it out past its rim.</summary>
        class StickPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
        {
            public RectTransform ring, knob;
            public Vector2 home;
            int pointer = int.MinValue;
            Vector2 center;

            public void Rest()
            {
                ring.anchoredPosition = home;
                knob.anchoredPosition = new Vector2(ring.sizeDelta.x * 0.5f, ring.sizeDelta.y * 0.5f);
                GameInput.TouchMove = Vector2.zero;
            }

            public void OnPointerDown(PointerEventData e)
            {
                if (pointer != int.MinValue) return;
                pointer = e.pointerId;
                center = Local((RectTransform)transform, e);
                ring.anchoredPosition = center;
                Follow(e);
            }

            public void OnDrag(PointerEventData e)
            {
                if (e.pointerId == pointer) Follow(e);
            }

            public void OnPointerUp(PointerEventData e)
            {
                if (e.pointerId != pointer) return;
                pointer = int.MinValue;
                Rest();
            }

            void OnDisable()
            {
                pointer = int.MinValue;
                if (ring != null) Rest();
            }

            void Follow(PointerEventData e)
            {
                var offset = Local((RectTransform)transform, e) - center;
                if (offset.magnitude > StickRadius * 1.6f)
                {
                    center += offset - offset.normalized * StickRadius * 1.6f;
                    ring.anchoredPosition = center;
                    offset = Local((RectTransform)transform, e) - center;
                }
                var clamped = Vector2.ClampMagnitude(offset, StickRadius);
                knob.anchoredPosition = new Vector2(ring.sizeDelta.x * 0.5f, ring.sizeDelta.y * 0.5f) + clamped;
                GameInput.TouchMove = StickValue(offset, StickRadius);
            }
        }

        /// <summary>Drag anywhere on the right to look around; several fingers are fine, each drag adds.</summary>
        class LookPad : MonoBehaviour, IPointerDownHandler, IDragHandler
        {
            public void OnPointerDown(PointerEventData e) { }

            public void OnDrag(PointerEventData e)
            {
                var canvas = GetComponentInParent<Canvas>();
                float toCanvas = canvas != null && canvas.scaleFactor > 0f ? 1f / canvas.scaleFactor : 1f;
                GameInput.AddTouchLook(e.delta * (toCanvas * LookScale));
            }
        }

        /// <summary>Fires on touch down, not release, so a jump or a run toggle feels instant.</summary>
        class TapButton : MonoBehaviour, IPointerDownHandler
        {
            public System.Action onTap;
            public void OnPointerDown(PointerEventData e) => onTap?.Invoke();
        }
    }
}
