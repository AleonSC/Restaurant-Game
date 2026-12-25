using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ManagerOnDuty
{
    /// <summary>Everything drawn over the 3D view during a shift: the awning, crew list, bubbles, conversations and reviews.</summary>
    public partial class Hud : MonoBehaviour
    {
        class Chip { public Employee who; public Image back, focus; public RawImage alert; public Text status; }
        class Bubble { public RectTransform root; public Image ring; public RawImage icon; }
        class Speech { public RectTransform root; public Image back; public Text text; }
        class Toast { public RectTransform root; public float age; }

        public RectTransform Root { get; private set; }
        RectTransform play, over, world, crewList, card;
        Text dayName, ratingText, cashText, prompt, banner, lookLabel;
        RectTransform ratingStars; Image dayBar, promptBack, lookCover; Button lookButton;
        readonly List<Chip> chips = new List<Chip>(); readonly List<Bubble> bubbles = new List<Bubble>(); readonly List<Speech> speeches = new List<Speech>(); readonly List<Toast> toasts = new List<Toast>();
        int bubbleCount, speechCount; float bannerTime, shownCash;
        Shift shift; Camera cam; Func<Walker, Vector3> headOf;

        public void Build(Camera cam, Func<Walker, Vector3> headOf, Action onLook, Action onPause, Action<Employee> onPick)
        {
            this.cam = cam; this.headOf = headOf; pick = onPick;
            var canvas = gameObject.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = gameObject.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1600, 900); scaler.matchWidthOrHeight = .5f;
            gameObject.AddComponent<GraphicRaycaster>(); Root = (RectTransform)transform;
            if (!EventSystem.current)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem)); es.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            world = Ui.Fill(Ui.Rect(Root, "Over heads")); play = Ui.Fill(Ui.Rect(Root, "Play")); over = Ui.Fill(Ui.Rect(Root, "Messages"));
            BuildAwning(onPause); BuildLook(onLook);
            crewList = Ui.Place(Ui.Rect(play, "Crew"), Ui.TopLeft, 14, -104, 196, 500);
            promptBack = Ui.Place(Ui.Panel(over, Ui.Ink, 24, "Prompt"), Ui.Bottom, 0, 26, 420, 52);
            prompt = Ui.Label(promptBack.transform, "", 26, Ui.Paper, TextAnchor.MiddleCenter); Ui.Fill(prompt.rectTransform);
            banner = Ui.Place(Ui.Label(over, "", 76, Ui.Paper, TextAnchor.MiddleCenter, Ui.Title), Ui.Middle, 0, 190, 1100, 120);
            var edge = banner.gameObject.AddComponent<Outline>(); edge.effectColor = Ui.DarkRed; edge.effectDistance = new Vector2(4, -4);
            BuildScenes();
        }
        Action<Employee> pick;

        void BuildAwning(Action onPause)
        {
            var scallops = Ui.Rect(play, "Awning"); scallops.anchorMin = new Vector2(0, 1); scallops.anchorMax = new Vector2(1, 1); scallops.pivot = new Vector2(.5f, 1); scallops.sizeDelta = new Vector2(0, 88);
            const int n = 28;
            for (int i = 0; i < n; i++)
            {
                var d = Ui.Panel(scallops, i % 2 == 0 ? Ui.Red : Ui.Paper, 20, "Scallop").rectTransform;
                d.anchorMin = new Vector2(i / (float)n, 0); d.anchorMax = new Vector2((i + 1) / (float)n, 1); d.offsetMin = d.offsetMax = Vector2.zero;
            }
            var bar = Ui.Panel(play, Ui.Red, 0, "Bar").rectTransform; bar.anchorMin = new Vector2(0, 1); bar.anchorMax = new Vector2(1, 1); bar.pivot = new Vector2(.5f, 1); bar.sizeDelta = new Vector2(0, 66);
            dayName = Ui.Place(Ui.Label(bar, "", 34, Ui.Paper, TextAnchor.MiddleLeft, Ui.Title), Ui.Left, 24, 0, 230, 50);
            var track = Ui.Place(Ui.Panel(bar, Ui.DarkRed, 7), Ui.Left, 250, 0, 230, 14);
            dayBar = Ui.Place(Ui.Panel(track.transform, Ui.Mustard, 7), Ui.Left, 0, 0, 0, 14);
            ratingText = Ui.Place(Ui.Label(bar, "", 42, Ui.Paper, TextAnchor.MiddleRight), Ui.Middle, -122, -2, 90, 56);
            var starBox = Ui.Place(Ui.Rect(bar, "Stars"), Ui.Middle, 28, 0, 188, 36); ratingStars = Ui.Stars(starBox, 36);
            cashText = Ui.Place(Ui.Label(bar, "", 38, Ui.Paper, TextAnchor.MiddleRight), Ui.Right, -96, -2, 240, 50);
            var pause = Ui.Place(Ui.Plain(bar, "", onPause), Ui.Right, -20, 0, 54, 48);
            foreach (int s in new[] { -1, 1 }) Ui.Place(Ui.Panel(pause.transform, Ui.Ink, 3), Ui.Middle, s * 7, 3, 7, 22);
        }

        void BuildLook(Action onLook)
        {
            lookButton = Ui.Button(play, "", Ui.Mustard, Ui.DarkMustard, Ui.Ink, 24, onLook); Ui.Place(lookButton, Ui.BottomRight, -24, 24, 190, 132);
            Ui.Place(Ui.Picture(lookButton.transform, "look"), Ui.Top, 0, -2, 86, 86);
            lookLabel = Ui.Place(Ui.Label(lookButton.transform, "The Look (Q)", 25, Ui.Ink, TextAnchor.MiddleCenter), Ui.Bottom, 0, 14, 180, 34);
            lookCover = Ui.Panel(lookButton.transform, new Color(.16f, .09f, .13f, .72f), 16, "Recharging"); Ui.Fill(lookCover.rectTransform);
        }

        /// <summary>Points the HUD at a new day. show = false for the title screen, where only the restaurant is visible.</summary>
        public void Open(Shift shift, bool show)
        {
            this.shift = shift; play.gameObject.SetActive(show); shownCash = 0; Marker = null; Hush = false;
            foreach (Transform t in crewList) Destroy(t.gameObject); chips.Clear();
            ClearNews();
            dayName.text = shift.day.name; lookButton.gameObject.SetActive(shift.CanLook);
            foreach (var e in shift.crew) chips.Add(MakeChip(e, chips.Count));
        }

        Chip MakeChip(Employee e, int i)
        {
            var b = Ui.Plain(crewList, "", () => pick(e)); Ui.Place(b, Ui.TopLeft, 0, -i * 74, 196, 66);
            var c = new Chip { who = e, back = (Image)b.targetGraphic };
            Ui.Place(Ui.Picture(b.transform, e.role.ToString().ToLowerInvariant()), Ui.Left, 8, 3, 46, 46);
            c.status = Ui.Place(Ui.Label(b.transform, e.name, 25, Ui.Ink), Ui.TopLeft, 60, -4, 100, 32);
            var track = Ui.Place(Ui.Panel(b.transform, Ui.Hex("#e4d6c2"), 5), Ui.BottomLeft, 60, 17, 92, 10);
            c.focus = Ui.Place(Ui.Panel(track.transform, Ui.Teal, 5), Ui.Left, 0, 0, 92, 10);
            c.alert = Ui.Place(Ui.Picture(b.transform, "phone"), Ui.Right, 16, 4, 54, 54);
            return c;
        }

        public void Banner(string text, float seconds = 2) { banner.text = text; bannerTime = seconds; }

        public void AddReview(Review r)
        {
            var box = Ui.Panel(over, r.stars >= 4 ? Ui.Paper : r.stars == 3 ? Ui.Cream : Ui.Hex("#ffd9cf"), 14, "Review");
            Ui.Place(box, Ui.TopRight, 280, -104, 256, 92);
            var stars = Ui.Place(Ui.Rect(box.transform, "Stars"), Ui.TopLeft, 12, -9, 110, 20); Ui.SetStars(Ui.Stars(stars, 20), 20, r.stars);
            Ui.Place(Ui.Label(box.transform, r.text, 19, Ui.Ink, TextAnchor.UpperLeft), Ui.TopLeft, 13, -33, 232, 56);
            toasts.Insert(0, new Toast { root = box.rectTransform });
            while (toasts.Count > 3) { Destroy(toasts[3].root.gameObject); toasts.RemoveAt(3); }
        }

        // ---- every frame ----

        void LateUpdate()
        {
            if (shift == null) return;
            float dt = Time.unscaledDeltaTime; UpdateScene(dt); UpdateNews(dt);
            if (quest != null) { UpdateFight(dt); return; }
            if (play.gameObject.activeSelf) UpdateBars(dt);
            UpdateBubbles();
        }

        void UpdateBars(float dt)
        {
            dayBar.rectTransform.sizeDelta = new Vector2(230 * shift.DayProgress, 14);
            ratingText.text = shift.rating.ToString("0.0"); Ui.SetStars(ratingStars, 36, shift.rating);
            shownCash = Mathf.MoveTowards(shownCash, shift.cash, dt * 60); cashText.text = "$" + Mathf.RoundToInt(shownCash);
            lookCover.enabled = shift.lookWait > 0; lookCover.rectTransform.anchorMax = new Vector2(1, Mathf.Clamp01(shift.lookWait / shift.LookRecharge)); lookButton.interactable = shift.lookWait <= 0;
            foreach (var c in chips) UpdateChip(c);
        }

        void UpdateNews(float dt)
        {
            if (bannerTime > 0) { bannerTime -= dt; banner.color = new Color(1, .98f, .94f, Mathf.Clamp01(bannerTime * 3)); if (bannerTime <= 0) banner.text = ""; }
            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                var t = toasts[i]; t.age += dt; var to = new Vector2(t.age > 5 ? 280 : -16, -104 - i * 100);
                t.root.anchoredPosition = Vector2.Lerp(t.root.anchoredPosition, to, 1 - Mathf.Exp(-12 * dt));
                if (t.age > 5.6f) { Destroy(t.root.gameObject); toasts.RemoveAt(i); }
            }
        }

        void UpdateBubbles()
        {
            bubbleCount = speechCount = 0;
            if (!Hush) foreach (var g in shift.guests) ShowGuest(g);
            if (Marker != null) ShowBubble(Marker.Value, "complaint", 88, Ui.Purple, 1, 6 + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5)) * 14);
            if (shift.manager.line != null) ShowSpeech(shift.manager);
            foreach (var e in shift.crew)
            {
                if (e.problem != null && !Hush) ShowBubble(headOf(e), e.problem.icon, 78, Ui.Red, 1, 6 + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5)) * 12);
                if (e.line != null) ShowSpeech(e);
            }
            HideSpareBubbles();
        }

        void HideSpareBubbles()
        {
            for (int i = bubbleCount; i < bubbles.Count; i++) bubbles[i].root.gameObject.SetActive(false);
            for (int i = speechCount; i < speeches.Count; i++) speeches[i].root.gameObject.SetActive(false);
        }

        void UpdateChip(Chip c)
        {
            bool bad = c.who.problem != null; float f = c.who.focus / 100;
            c.focus.rectTransform.sizeDelta = new Vector2(Mathf.Max(bad ? 0 : 6, 92 * f), 10); c.focus.color = f > .5f ? Ui.Teal : f > .28f ? Ui.DarkMustard : Ui.Red;
            c.back.color = bad ? Color.Lerp(Ui.Hex("#ffd9cf"), Ui.Hex("#ff9d8a"), .5f + .5f * Mathf.Sin(Time.unscaledTime * 7)) : Ui.Paper;
            c.alert.enabled = bad; if (bad) c.alert.texture = Ui.Icon(c.who.problem.icon);
        }

        void ShowGuest(Guest g)
        {
            if (g.line != null) ShowSpeech(g);
            if (g.state == GuestState.Complaining) { ShowBubble(headOf(g), "complaint", 78, Ui.Red, g.patience, 6 + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5)) * 12); return; }
            bool seated = g.state == GuestState.Waiting || g.state == GuestState.ToSeat;
            if (!seated && !(g.state == GuestState.Queue && g.patience < .6f)) return;
            var colour = g.patience > .55f ? Ui.Teal : g.patience > .3f ? Ui.Mustard : Ui.Red;
            float shake = g.patience < .22f ? Mathf.Sin(Time.unscaledTime * 30) * 3 : 0;
            ShowBubble(headOf(g), g.dish.id, seated ? 58 : 46, colour, g.patience, 0, shake);
        }

        bool ToCanvas(Vector3 where, out Vector2 at)
        {
            var s = cam.WorldToScreenPoint(where); at = default;
            return s.z > 0 && RectTransformUtility.ScreenPointToLocalPointInRectangle(world, s, null, out at);
        }

        void ShowBubble(Vector3 where, string icon, float size, Color colour, float amount, float lift, float shake = 0)
        {
            if (!ToCanvas(where, out var at)) return;
            if (bubbleCount == bubbles.Count)
            {
                var root = Ui.Place(Ui.Rect(world, "Bubble"), Ui.Middle, 0, 0, 60, 60); root.pivot = new Vector2(.5f, 0);
                Ui.Fill(Ui.Dot(root, new Color(.16f, .09f, .13f, .35f)).rectTransform, -2);
                var ring = Ui.Dot(root, Ui.Teal); Ui.Fill(ring.rectTransform); ring.type = Image.Type.Filled; ring.fillMethod = Image.FillMethod.Radial360; ring.fillOrigin = (int)Image.Origin360.Top; ring.fillClockwise = false;
                Ui.Fill(Ui.Dot(root, Ui.Paper).rectTransform, 5); var pic = Ui.Picture(root, icon); Ui.Fill(pic.rectTransform, 9);
                bubbles.Add(new Bubble { root = root, ring = ring, icon = pic });
            }
            var b = bubbles[bubbleCount++]; b.root.gameObject.SetActive(true); b.root.anchoredPosition = at + new Vector2(shake, lift); b.root.sizeDelta = Vector2.one * size;
            b.icon.texture = Ui.Icon(icon); b.ring.color = colour; b.ring.fillAmount = amount;
        }

        void ShowSpeech(Walker w)
        {
            if (!ToCanvas(headOf(w), out var at)) return;
            if (speechCount == speeches.Count)
            {
                var back = Ui.Panel(world, Ui.Paper, 16, "Speech"); Ui.Place(back, Ui.Middle, 0, 0, 200, 44); back.rectTransform.pivot = new Vector2(.5f, 0);
                var text = Ui.Label(back.transform, "", 23, Ui.Ink, TextAnchor.MiddleCenter); Ui.Fill(text.rectTransform); text.horizontalOverflow = HorizontalWrapMode.Overflow;
                speeches.Add(new Speech { root = back.rectTransform, back = back, text = text });
            }
            var s = speeches[speechCount++]; s.root.gameObject.SetActive(true); s.text.text = w.line; s.back.color = w.lineGood ? Ui.Paper : Ui.Hex("#ffd9cf");
            float wide = s.text.preferredWidth + 32, room = Mathf.Max(0, (world.rect.width - wide) / 2 - 10);      // nobody talks off the edge of the screen
            s.root.sizeDelta = new Vector2(wide, 44); s.root.anchoredPosition = new Vector2(Mathf.Clamp(at.x, -room, room), at.y + 8);
        }

        public void Prompt(string text)
        {
            bool on = !string.IsNullOrEmpty(text); promptBack.gameObject.SetActive(on); if (!on) return;
            prompt.text = text; promptBack.rectTransform.sizeDelta = new Vector2(prompt.preferredWidth + 52, 52);
        }

        // ---- cards: conversations and menus share one slot ----

        public void CloseCard() { if (card) Destroy(card.gameObject); card = null; }

        /// <summary>An empty paper card. dim darkens the restaurant behind it.</summary>
        public RectTransform OpenCard(Vector2 corner, float x, float y, float w, float h, float dim, Color? colour = null)
        {
            CloseCard();
            card = Ui.Fill(Ui.Rect(Root, "Card"));
            var shade = Ui.Panel(card, new Color(.16f, .09f, .13f, dim), 0, "Shade"); Ui.Fill(shade.rectTransform); shade.raycastTarget = dim > 0;
            var lip = Ui.Panel(card, new Color(.16f, .09f, .13f, .45f), 28, "Shadow"); Ui.Place(lip, corner, x, y - 8, w, h);
            var paper = Ui.Panel(card, colour ?? Ui.Paper, 28, "Paper"); Ui.Place(paper, corner, x, y, w, h); paper.raycastTarget = true;
            return paper.rectTransform;
        }

        /// <summary>The open card's full-screen layer, for things that sit outside the paper.</summary>
        public RectTransform OpenCorner() => card;

        /// <summary>The conversation: what they said, and three ways to handle it.</summary>
        public void Talk(string icon, string who, string role, string line, string[] options, Action<int> choose)
        {
            var c = OpenCard(Ui.Bottom, 0, 30, 860, 264, 0);
            Ui.Place(Ui.Dot(c, Ui.Aqua), Ui.TopLeft, 26, -22, 124, 124); Ui.Place(Ui.Picture(c, icon), Ui.TopLeft, 40, -36, 96, 96);
            var name = Ui.Place(Ui.Label(c, who, 34, Ui.Red, TextAnchor.MiddleLeft, Ui.Title), Ui.TopLeft, 174, -20, 640, 44);
            Ui.Place(Ui.Label(c, role, 22, Ui.Soft), Ui.TopLeft, 174 + name.preferredWidth + 14, -23, 300, 44);
            Ui.Place(Ui.Label(c, "\u201c" + line + "\u201d", 31, Ui.Ink, TextAnchor.UpperLeft), Ui.TopLeft, 174, -66, 650, 86);
            for (int i = 0; i < options.Length; i++)
            {
                int k = i; var b = Ui.Place(Ui.Yellow(c, options[i], () => choose(k), 28), Ui.BottomLeft, 26 + i * 272, 22, 264, 74);
                Ui.Place(Ui.Label(b.transform, (i + 1).ToString(), 20, Ui.Hex("#9a6a10")), Ui.TopLeft, 13, -5, 24, 26);
            }
        }

        public bool PointerOverUi => EventSystem.current && EventSystem.current.IsPointerOverGameObject();
    }
}
