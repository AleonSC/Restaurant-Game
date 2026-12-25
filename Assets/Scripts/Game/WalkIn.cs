using UnityEngine;
using UnityEngine.UI;

namespace ManagerOnDuty
{
    /// <summary>The walk-in fridge: the light leaking round its door, the door itself, and what's behind it.</summary>
    public class WalkIn : MonoBehaviour
    {
        const float DoorWide = 1.643f, DoorHigh = 1.95f;
        static readonly Color Pale = new Color(.95f, .89f, 1), Violet = new Color(.73f, .5f, 1);

        /// <summary>The middle of the front of the door.</summary>
        public static Vector3 Door => Models.At(1028, 143, 1.05f);

        /// <summary>0 = an ordinary fridge, 1 = light pouring out round the edges.</summary>
        public float Leak;
        /// <summary>0 = shut, 1 = wide open.</summary>
        public float Open;

        Transform door, swirl; Quaternion shut; GameObject magic; Light glow; RawImage seams, spill; readonly RawImage[] rays = new RawImage[4];

        public void Build(Transform model)
        {
            foreach (var t in model.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("WalkInDoor")) { door = t; shut = t.rotation; break; }
            magic = new GameObject("Magic"); magic.transform.SetParent(transform, false);
            var frame = new GameObject("Portal").transform; frame.SetParent(magic.transform, false); frame.position = Door + new Vector3(0, 0, .3f); frame.localScale = new Vector3(.86f, 1.02f, 1);
            swirl = Models.Item("Swirl", frame, 1, "Forest").transform;
            glow = new GameObject("Walk-in light").AddComponent<Light>(); glow.transform.SetParent(magic.transform, false); glow.type = LightType.Point; glow.color = Ui.Hex("#b07cff"); glow.shadows = LightShadows.None;

            // Light you can see is flat pictures standing in the world: a glow round the door, four sheets of rays coming off its edges, and a patch on the floor.
            var sheet = new GameObject("Light", typeof(Canvas)); sheet.transform.SetParent(magic.transform, false); sheet.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace; sheet.transform.position = Door;
            seams = Sheet(sheet.transform, Seams(), 2.6f, 2.9f); seams.transform.position = Door + Vector3.back * .05f;
            var beam = Rays();
            for (int i = 0; i < 4; i++)
            {
                bool side = i < 2; float way = i % 2 == 0 ? -1 : 1; rays[i] = Sheet(sheet.transform, beam, side ? DoorHigh : DoorWide, 1);
                rays[i].rectTransform.pivot = new Vector2(.5f, 0);       // the bright edge of the picture sits on the edge of the door
                rays[i].transform.position = Door + new Vector3(side ? way * DoorWide / 2 : 0, side ? 0 : way * DoorHigh / 2, -.05f);
            }
            spill = Sheet(sheet.transform, Spill(), 3.4f, 2.6f); spill.rectTransform.pivot = new Vector2(.5f, 0); spill.transform.position = new Vector3(Door.x, .03f, Door.z - .02f); spill.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.back);
            magic.SetActive(false);
        }

        static RawImage Sheet(Transform parent, Texture2D picture, float w, float h)
        {
            var i = Ui.Rect(parent, picture.name).gameObject.AddComponent<RawImage>(); i.texture = picture; i.raycastTarget = false; i.rectTransform.sizeDelta = new Vector2(w, h); return i;
        }

        /// <summary>Where a hand goes to open it.</summary>
        public Vector3 Handle => Hinge + Turn * new Vector3(-.62f - DoorWide / 2, 1.1f, -.13f);
        static Vector3 Hinge => new Vector3(Door.x + DoorWide / 2, 0, Models.At(0, 144).z);
        Quaternion Turn => Quaternion.Euler(0, -100 * Open, 0);

        void LateUpdate()
        {
            if (door) door.rotation = Turn * shut;
            bool on = Leak > .001f; if (magic.activeSelf != on) magic.SetActive(on); if (!on) return;
            float t = Time.time, pulse = 1 + .16f * Mathf.Sin(t * 2.3f) + .06f * Mathf.Sin(t * 7.1f), closed = Leak * Mathf.Clamp01(1 - Open * 5);
            swirl.localRotation = Quaternion.Euler(0, 180, 0) * Quaternion.Euler(0, 0, t * 55); swirl.gameObject.SetActive(Open > .001f);
            // Behind the door until it opens, so the door is dark against its own edges.
            glow.transform.position = Door + new Vector3(-.3f * Open, -.55f + Open * .6f, .16f - Open * .75f); glow.intensity = Leak * pulse * Mathf.Lerp(3.4f, 2.6f, Open); glow.range = Mathf.Lerp(5, 9, Open);
            seams.color = Fade(Pale, closed * pulse);
            for (int i = 0; i < 4; i++)
            {
                bool side = i < 2; float way = i % 2 == 0 ? -1 : 1, lean = 34 + 5 * Mathf.Sin(t * 1.3f + i * 1.7f);       // spreading outwards, never quite still
                var outward = side ? new Vector3(way, 0, 0) : new Vector3(0, way, 0); var up = outward * Mathf.Sin(lean * Mathf.Deg2Rad) + Vector3.back * Mathf.Cos(lean * Mathf.Deg2Rad);
                var along = side ? Vector3.up : Vector3.right; rays[i].transform.rotation = Quaternion.LookRotation(Vector3.Cross(along, up), up);
                rays[i].color = Fade(Violet, closed * (.5f + .14f * Mathf.Sin(t * 1.9f + i * 2.1f))); rays[i].rectTransform.sizeDelta = new Vector2(side ? DoorHigh : DoorWide, .95f + .12f * Mathf.Sin(t * 1.1f + i));
            }
            spill.color = Fade(Color.Lerp(Violet, Pale, Open * .5f), Leak * pulse * Mathf.Lerp(.55f, .8f, Open)); spill.rectTransform.sizeDelta = new Vector2(3.4f, Mathf.Lerp(1.7f, 3, Open));
        }

        static Color Fade(Color c, float a) { c.a = Mathf.Clamp01(a); return c; }

        // ---- the pictures, drawn once ----

        static Texture2D Draw(string name, int w, int h, System.Func<float, float, float> alpha)
        {
            var px = new Color32[w * h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(alpha((x + .5f) / w, (y + .5f) / h))));
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave }; t.SetPixels32(px); t.Apply(); return t;
        }
        /// <summary>A hot line round the door that dies away quickly on the door and slowly on the wall, and a frosted window.</summary>
        static Texture2D Seams() => Draw("Seams", 208, 232, (u, v) =>
        {
            float x = (u - .5f) * 2.6f, y = (v - .5f) * 2.9f, dx = Mathf.Abs(x) - DoorWide / 2, dy = Mathf.Abs(y) - DoorHigh / 2;
            float d = dx > 0 && dy > 0 ? Mathf.Sqrt(dx * dx + dy * dy) : Mathf.Max(dx, dy); bool outside = d > 0; d = Mathf.Abs(d);
            float a = Mathf.Clamp01(1.5f - d / .016f) + (outside ? .75f * Mathf.Exp(-d / .11f) : .5f * Mathf.Exp(-d / .05f)) * Mathf.Clamp01((1.3f - Mathf.Abs(x)) * 6) * Mathf.Clamp01((1.45f - Mathf.Abs(y)) * 6);
            float wx = Mathf.Abs(x - .1f) - .23f, wy = Mathf.Abs(y - .55f) - .15f; return Mathf.Max(a, wx < 0 && wy < 0 ? .75f : .3f * Mathf.Exp(-Mathf.Max(wx, wy) / .05f));
        });
        static Texture2D Rays() => Draw("Rays", 128, 64, (u, v) =>
        {
            float streak = .55f + .3f * Mathf.Sin(u * 41) * Mathf.Sin(u * 17 + 1) + .15f * Mathf.Sin(u * 97), ends = Mathf.Clamp01(u * 9) * Mathf.Clamp01((1 - u) * 9); return streak * ends * (1 - v) * (1 - v);
        });
        static Texture2D Spill() => Draw("Spill", 96, 96, (u, v) =>
        {
            float half = .24f + v * .2f, edge = Mathf.Clamp01((half - Mathf.Abs(u - .5f)) / (.03f + v * .16f)); return edge * edge * (3 - 2 * edge) * (1 - v) * (1 - v);
        });
    }
}
