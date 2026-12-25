using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ManagerOnDuty
{
    /// <summary>Small helpers that build the interface from code: colours, rounded shapes, labels, buttons.</summary>
    public static class Ui
    {
        public static readonly Color Red = Hex("#d8322a"), DarkRed = Hex("#a3211f"), Mustard = Hex("#ffc22e"), DarkMustard = Hex("#d9981a"), Ink = Hex("#2a1620"),
            Paper = Hex("#fffaf0"), Cream = Hex("#fff1d6"), Teal = Hex("#0e6b70"), DarkTeal = Hex("#0a4a50"), Aqua = Hex("#8fd3c8"), Soft = Hex("#7a5f63"), Purple = Hex("#a86bff");

        static Font title, body; static Sprite round, circle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { title = body = null; round = circle = null; }

        public static Color Hex(string s)
        {
            int v = int.Parse(s.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return new Color((v >> 16 & 255) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f);
        }

        public static Font Title { get { if (!title) title = LoadFont("Shrikhand"); return title; } }
        public static Font Body { get { if (!body) body = LoadFont("Baloo2"); return body; } }
        static Font LoadFont(string n) { var f = Resources.Load<Font>("Fonts/" + n); return f ? f : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
        public static Texture2D Icon(string n) => Resources.Load<Texture2D>("Icons/" + n);

        public static Sprite Round { get { if (!round) round = Disc(64, 31); return round; } }
        public static Sprite Circle { get { if (!circle) circle = Disc(128, 0); return circle; } }

        static Sprite Disc(int size, float border)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave }; var px = new Color32[size * size]; float c = (size - 1) / 2f, r = size / 2f;
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
                px[y * size + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(r - Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)))));
            t.SetPixels32(px); t.Apply();
            var s = Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, Vector4.one * border);
            s.hideFlags = HideFlags.DontSave; return s;
        }

        // ---- layout: anchor and pivot are the same corner, x/y is the offset from it (y up) ----

        public static readonly Vector2 TopLeft = new Vector2(0, 1), Top = new Vector2(.5f, 1), TopRight = new Vector2(1, 1), Left = new Vector2(0, .5f), Middle = new Vector2(.5f, .5f),
            Right = new Vector2(1, .5f), Bottom = new Vector2(.5f, 0), BottomRight = new Vector2(1, 0), BottomLeft = new Vector2(0, 0);

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform)); var rt = (RectTransform)go.transform; rt.SetParent(parent, false); return rt;
        }
        public static T Place<T>(T c, Vector2 corner, float x, float y, float w, float h) where T : Component
        {
            var rt = (RectTransform)c.transform; rt.anchorMin = rt.anchorMax = rt.pivot = corner; rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h); return c;
        }
        public static RectTransform Fill(RectTransform rt, float inset = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.one * inset; rt.offsetMax = Vector2.one * -inset; return rt;
        }

        public static Image Panel(Transform parent, Color colour, float radius = 18, string name = "Panel")
        {
            var i = Rect(parent, name).gameObject.AddComponent<Image>(); i.color = colour; i.raycastTarget = false;
            if (radius > 0) { i.sprite = Round; i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 31f / radius; }
            return i;
        }
        public static Image Dot(Transform parent, Color colour) { var i = Panel(parent, colour, 0, "Dot"); i.sprite = Circle; return i; }

        public static RawImage Picture(Transform parent, string icon)
        {
            var r = Rect(parent, "Icon").gameObject.AddComponent<RawImage>(); r.texture = Icon(icon); r.raycastTarget = false; return r;
        }

        public static Text Label(Transform parent, string text, int size, Color colour, TextAnchor align = TextAnchor.MiddleLeft, Font font = null)
        {
            var t = Rect(parent, "Text").gameObject.AddComponent<Text>();
            t.font = font ? font : Body; t.fontSize = size; t.color = colour; t.alignment = align; t.text = text; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.supportRichText = false; t.lineSpacing = .86f;
            return t;
        }

        /// <summary>A chunky button with a darker lip underneath.</summary>
        public static Button Button(Transform parent, string text, Color face, Color lip, Color ink, int size, Action onClick)
        {
            var back = Panel(parent, lip, 16, "Button"); back.raycastTarget = true;
            var front = Panel(back.transform, face, 16, "Face"); Fill(front.rectTransform); front.rectTransform.offsetMin = new Vector2(0, 7);
            if (!string.IsNullOrEmpty(text)) Fill(Label(front.transform, text, size, ink, TextAnchor.MiddleCenter).rectTransform, 6);
            var b = back.gameObject.AddComponent<Button>(); b.targetGraphic = front; b.navigation = new Navigation { mode = Navigation.Mode.None };
            var c = b.colors; c.highlightedColor = new Color(.93f, .93f, .93f); c.pressedColor = new Color(.8f, .8f, .8f); c.selectedColor = Color.white; c.disabledColor = new Color(.7f, .7f, .7f); b.colors = c;
            b.onClick.AddListener(() => { if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null); onClick(); });
            return b;
        }
        public static Button Yellow(Transform p, string text, Action onClick, int size = 34) => Button(p, text, Mustard, DarkMustard, Ink, size, onClick);
        public static Button Plain(Transform p, string text, Action onClick, int size = 26) => Button(p, text, Paper, Hex("#d8c8b2"), Ink, size, onClick);

        /// <summary>Five stars, partly filled. Returns the filled layer so it can be updated.</summary>
        public static RectTransform Stars(Transform parent, float size)
        {
            RectTransform Row(Transform p, Color tint)
            {
                var row = Rect(p, "Stars");
                for (int i = 0; i < 5; i++) { var s = Place(Picture(row, "star"), Left, i * size * 1.04f, 0, size, size); s.color = tint; }
                return row;
            }
            var holder = Place(Rect(parent, "Rating"), Left, 0, 0, size * 5.2f, size);
            Fill(Row(holder, new Color(0, 0, 0, .28f)));
            var mask = Place(Rect(holder, "Mask"), Left, 0, 0, size * 5.2f, size * 1.2f); mask.gameObject.AddComponent<RectMask2D>();
            Place(Row(mask, Color.white), Left, 0, 0, size * 5.2f, size);
            return mask;
        }
        public static void SetStars(RectTransform mask, float size, float stars) => mask.sizeDelta = new Vector2(size * 1.04f * Mathf.Clamp(stars, 0, 5), mask.sizeDelta.y);
    }
}
