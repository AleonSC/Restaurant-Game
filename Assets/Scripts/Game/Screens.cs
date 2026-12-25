using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace ManagerOnDuty
{
    /// <summary>The full-screen moments: title, customise, day start, day end, and the end of the week.</summary>
    public static class Screens
    {
        static Text Heading(RectTransform c, string text, float y, int size = 54, Color? colour = null) =>
            Ui.Place(Ui.Label(c, text, size, colour ?? Ui.Red, TextAnchor.MiddleCenter, Ui.Title), Ui.Top, 0, y, c.sizeDelta.x - 40, size * 1.3f);
        static Text Words(RectTransform c, string text, float y, float height, int size = 28, Color? colour = null) =>
            Ui.Place(Ui.Label(c, text, size, colour ?? Ui.Ink, TextAnchor.UpperCenter), Ui.Top, 0, y, c.sizeDelta.x - 90, height);

        /// <summary>The placard every restaurant has on the wall. Her name goes in the slot.</summary>
        public static void Title(Hud hud, string name, string continueDay, bool muted, Action<string> onName, Action onStart, Action onNewWeek, Action onCustomise, Action onMute, Action onQuit)
        {
            var c = hud.OpenCard(Ui.Left, 70, -10, 500, continueDay == null ? 560 : 646, .0f, Ui.Red);
            foreach (var p in new[] { Ui.TopLeft, Ui.TopRight, Ui.BottomLeft, Ui.BottomRight })
                Ui.Place(Ui.Dot(c, Ui.Cream), p, p.x < .5f ? 18 : -18, p.y < .5f ? 18 : -18, 18, 18);
            Ui.Place(Ui.Label(c, "Manager\non Duty", 82, Ui.Paper, TextAnchor.MiddleCenter, Ui.Title), Ui.Top, 0, -34, 460, 190);
            var plate = Ui.Place(Ui.Panel(c, Ui.Paper, 10, "Name plate"), Ui.Top, 0, -240, 390, 84); plate.raycastTarget = true;
            var text = Ui.Label(plate.transform, "", 46, Ui.Ink, TextAnchor.MiddleCenter); Ui.Fill(text.rectTransform, 8);
            var hint = Ui.Label(plate.transform, "Your name", 46, Ui.Hex("#c9b9a6"), TextAnchor.MiddleCenter); Ui.Fill(hint.rectTransform, 8);
            var field = plate.gameObject.AddComponent<InputField>(); field.textComponent = text; field.placeholder = hint; field.characterLimit = 14; field.text = name ?? "";
            field.targetGraphic = plate; field.caretColor = Ui.Red; field.customCaretColor = true; field.selectionColor = new Color(1, .76f, .18f, .6f); field.onValueChanged.AddListener(v => onName(v));
            float y = -352;
            Ui.Place(Ui.Yellow(c, continueDay == null ? "Clock in" : "Continue " + continueDay, onStart, 38), Ui.Top, 0, y, 390, 88); y -= 100;
            if (continueDay != null) { Ui.Place(Ui.Plain(c, "Start a new week", onNewWeek, 28), Ui.Top, 0, y, 390, 70); y -= 82; }
            Ui.Place(Ui.Plain(c, "Customize", onCustomise), Ui.Top, -100, y, 190, 64);
            Ui.Place(Ui.Plain(c, muted ? "Sound off" : "Sound on", onMute), Ui.Top, 100, y, 190, 64);
            if (!Application.isEditor && Application.platform != RuntimePlatform.WebGLPlayer) Ui.Place(Ui.Plain(hud.OpenCorner(), "Quit", onQuit, 22), Ui.BottomRight, -24, 24, 110, 54);
        }

        static readonly string[] HairColours = { "#221a24", "#4a2a1e", "#8a5a2b", "#c9822f", "#e3c27a", "#b03a48", "#9a9aa6", "#d96c8a", "#3a6ea5" };
        static readonly string[] Skins = { "#f3cba8", "#e8b48c", "#d6a077", "#c98f66", "#a56c46", "#8f5a3c", "#6d4330" };
        static readonly string[] Shirts = { "#ffc22e", "#fffaf0", "#ff9fb6", "#d8322a", "#8fd3c8", "#3a6ea5", "#7a4fa0", "#26222b" };

        public static void Customise(Hud hud, Look look, Action onChange, Action onDone)
        {
            var c = hud.OpenCard(Ui.Right, -90, 0, 480, 560, 0); Heading(c, "Your look", -26);
            var hairs = (Hair[])Enum.GetValues(typeof(Hair));
            void Row(int i, string label, Func<int> get, int count, Action<int> set, Func<string> show, Func<Color> swatch)
            {
                float y = -120 - i * 82; Ui.Place(Ui.Label(c, label, 27, Ui.Ink), Ui.TopLeft, 36, y, 130, 64);
                var box = Ui.Place(Ui.Panel(c, Ui.Cream, 12), Ui.TopLeft, 238, y - 4, 140, 56); var word = Ui.Label(box.transform, "", 25, Ui.Ink, TextAnchor.MiddleCenter); Ui.Fill(word.rectTransform);
                void Refresh() { word.text = show == null ? "" : show(); if (swatch != null) box.color = swatch(); }
                void Step(int d) { set(((get() + d) % count + count) % count); Refresh(); onChange(); }
                Ui.Place(Ui.Yellow(c, "<", () => Step(-1), 30), Ui.TopLeft, 170, y, 60, 64); Ui.Place(Ui.Yellow(c, ">", () => Step(1), 30), Ui.TopLeft, 386, y, 60, 64);
                Refresh();
            }
            int Near(string[] set, Color c1) { int best = 0; float bd = 9; for (int i = 0; i < set.Length; i++) { var d = Ui.Hex(set[i]) - c1; float v = d.r * d.r + d.g * d.g + d.b * d.b; if (v < bd) { bd = v; best = i; } } return best; }
            Row(0, "Hair", () => Array.IndexOf(hairs, look.hair), hairs.Length - 1, i => look.hair = hairs[i], () => look.hair.ToString(), null);
            Row(1, "Hair color", () => Near(HairColours, look.hairColor), HairColours.Length, i => look.hairColor = Ui.Hex(HairColours[i]), null, () => look.hairColor);
            Row(2, "Skin", () => Near(Skins, look.skin), Skins.Length, i => look.skin = Ui.Hex(Skins[i]), null, () => look.skin);
            Row(3, "Shirt", () => Near(Shirts, look.shirt), Shirts.Length, i => look.shirt = Ui.Hex(Shirts[i]), null, () => look.shirt);
            Ui.Place(Ui.Plain(c, look.glasses ? "Glasses on" : "Glasses off", () => { look.glasses = !look.glasses; onChange(); Customise(hud, look, onChange, onDone); }), Ui.BottomLeft, 34, 28, 200, 70);
            Ui.Place(Ui.Yellow(c, "Done", onDone), Ui.BottomRight, -34, 28, 200, 70);
        }

        public static void DayIntro(Hud hud, DayPlan day, int week, bool first, Action onStart, string aside = null)
        {
            var c = hud.OpenCard(Ui.Middle, 0, 0, 640, first ? 500 : aside != null ? 390 : 330, .45f); Heading(c, week > 0 ? $"{day.name}, week {week + 1}" : day.name, -30, 60);
            Words(c, day.note, -122, 80); if (aside != null) Words(c, aside, -210, 50, 26, Ui.Teal);
            if (first)
            {
                var tips = new[] { ("phone", "Slacking? Call it out."), ("confused", "Confused? Show them how."), ("sad", "Upset? Hear them out.") };
                for (int i = 0; i < tips.Length; i++) { Ui.Place(Ui.Picture(c, tips[i].Item1), Ui.TopLeft, 120, -206 - i * 58, 52, 52); Ui.Place(Ui.Label(c, tips[i].Item2, 28, Ui.Ink), Ui.TopLeft, 192, -206 - i * 58, 400, 52); }
            }
            Ui.Place(Ui.Yellow(c, "Open the doors", onStart), Ui.Bottom, 0, 30, 320, 82);
        }

        public static void Results(Hud hud, Shift s, List<Perk> perks, Action<Perk> onPick)
        {
            var c = hud.OpenCard(Ui.Middle, 0, 0, 900, 700, .5f); Heading(c, s.day.name + " is done", -26, 56);
            var stars = Ui.Place(Ui.Rect(c, "Stars"), Ui.Top, -52, -108, 312, 60); Ui.SetStars(Ui.Stars(stars, 60), 60, s.rating);
            Ui.Place(Ui.Label(c, s.rating.ToString("0.0"), 58, Ui.Ink), Ui.Top, 178, -106, 120, 64);
            var facts = new[] { ("$" + s.cash, "earned"), (s.served.ToString(), "served"), (s.lost.ToString(), "walked out"), ($"{s.goodTalks}/{s.talks}", "good talks") };
            for (int i = 0; i < 4; i++)
            {
                Ui.Place(Ui.Label(c, facts[i].Item1, 44, Ui.Teal, TextAnchor.MiddleCenter), Ui.Top, (i - 1.5f) * 200, -186, 190, 54); Ui.Place(Ui.Label(c, facts[i].Item2, 22, Ui.Soft, TextAnchor.MiddleCenter), Ui.Top, (i - 1.5f) * 200, -232, 190, 30);
            }
            float y = -282;
            foreach (var r in new[] { s.best, s.worst }.Where(r => r != null).Distinct())
            {
                var row = Ui.Place(Ui.Panel(c, r.stars >= 4 ? Ui.Cream : Ui.Hex("#ffd9cf"), 14), Ui.Top, 0, y, 800, 56); y -= 64;
                var st = Ui.Place(Ui.Rect(row.transform, "Stars"), Ui.Left, 18, 0, 124, 24); Ui.SetStars(Ui.Stars(st, 24), 24, r.stars);
                Ui.Place(Ui.Label(row.transform, r.text, 24, Ui.Ink), Ui.Left, 160, 0, 630, 50);
            }
            if (perks.Count == 0) { Ui.Place(Ui.Yellow(c, "Lock up", () => onPick(null), 38), Ui.Bottom, 0, 70, 340, 96); return; }
            Ui.Place(Ui.Label(c, "Pick something for tomorrow", 28, Ui.Ink, TextAnchor.MiddleCenter), Ui.Bottom, 0, 214, 800, 40);
            for (int i = 0; i < perks.Count; i++)
            {
                var p = perks[i]; var b = Ui.Place(Ui.Yellow(c, "", () => onPick(p)), Ui.Bottom, (i - (perks.Count - 1) / 2f) * 280, 30, 268, 176);
                Ui.Place(Ui.Label(b.transform, p.name, 29, Ui.Ink, TextAnchor.MiddleCenter), Ui.Top, 0, -20, 248, 44); Ui.Place(Ui.Label(b.transform, p.text, 23, Ui.Ink, TextAnchor.UpperCenter), Ui.Top, 0, -70, 232, 80);
            }
        }

        public static void ShutDown(Hud hud, Shift s, Action onRetry, Action onTitle)
        {
            var c = hud.OpenCard(Ui.Middle, 0, 0, 680, 420, .55f); Heading(c, "Corporate called", -30, 56);
            Words(c, $"{s.lost} customers walked out and the rating hit {s.rating:0.0}. They closed the doors early.", -122, 80);
            if (s.worst != null) Words(c, "\u201c" + s.worst.text + "\u201d", -212, 70, 26, Ui.Red);
            Ui.Place(Ui.Yellow(c, $"Try {s.day.name} again", onRetry, 30), Ui.Bottom, -96, 30, 360, 82); Ui.Place(Ui.Plain(c, "Go home", onTitle), Ui.Bottom, 196, 30, 190, 82);
        }

        public static void WeekDone(Hud hud, string name, string note, int totalCash, float rating, Action onAgain, Action onTitle)
        {
            var c = hud.OpenCard(Ui.Middle, 0, 0, 820, 560, .45f); Heading(c, string.IsNullOrWhiteSpace(name) ? "Sunday. Day off." : $"Day off, {name}!", -34, 62);
            Words(c, note, -142, 190, 30);
            Words(c, $"${totalCash} earned this week. Final rating {rating:0.0}.", -346, 40, 26, Ui.Teal);
            Ui.Place(Ui.Yellow(c, "Work another week", onAgain, 30), Ui.Bottom, -110, 34, 360, 86); Ui.Place(Ui.Plain(c, "Go home", onTitle), Ui.Bottom, 190, 34, 210, 86);
        }

        static readonly Color DeepGreen = Ui.Hex("#173f30");

        /// <summary>After the fight: like a day's results, but the customers were goblins.</summary>
        public static void QuestWon(Hud hud, Quest q, List<Review> reviews, List<Perk> gear, Action<Perk> onPick)
        {
            var c = hud.OpenCard(Ui.Middle, 0, 0, 900, 700, .5f); Heading(c, "Quest complete", -26, 56, DeepGreen);
            var stars = Ui.Place(Ui.Rect(c, "Stars"), Ui.Top, -52, -108, 312, 60); Ui.SetStars(Ui.Stars(stars, 60), 60, q.Stars); Ui.Place(Ui.Label(c, q.Stars.ToString("0.0"), 58, Ui.Ink), Ui.Top, 178, -106, 120, 64);
            var facts = new[] { ("$" + q.gold, "goblin gold"), (q.beaten.ToString(), "customers served"), (Mathf.RoundToInt(q.hurtTaken).ToString(), "damage taken"), (q.retries.ToString(), "times fainted") };
            for (int i = 0; i < 4; i++) { Ui.Place(Ui.Label(c, facts[i].Item1, 44, Ui.Teal, TextAnchor.MiddleCenter), Ui.Top, (i - 1.5f) * 200, -186, 190, 54); Ui.Place(Ui.Label(c, facts[i].Item2, 22, Ui.Soft, TextAnchor.MiddleCenter), Ui.Top, (i - 1.5f) * 200, -232, 190, 30); }
            float y = -282;
            foreach (var r in reviews.Take(2))
            {
                var row = Ui.Place(Ui.Panel(c, r.stars >= 4 ? Ui.Cream : Ui.Hex("#ffd9cf"), 14), Ui.Top, 0, y, 800, 56); y -= 64;
                var st = Ui.Place(Ui.Rect(row.transform, "Stars"), Ui.Left, 18, 0, 124, 24); Ui.SetStars(Ui.Stars(st, 24), 24, r.stars); Ui.Place(Ui.Label(row.transform, r.text, 24, Ui.Ink), Ui.Left, 160, 0, 630, 50);
            }
            Ui.Place(Ui.Label(c, "Take something home", 28, Ui.Ink, TextAnchor.MiddleCenter), Ui.Bottom, 0, 214, 800, 40);
            for (int i = 0; i < gear.Count; i++)
            {
                var p = gear[i]; var b = Ui.Place(Ui.Yellow(c, "", () => onPick(p)), Ui.Bottom, (i - (gear.Count - 1) / 2f) * 280, 30, 268, 176);
                Ui.Place(Ui.Label(b.transform, p.name, 27, Ui.Ink, TextAnchor.MiddleCenter), Ui.Top, 0, -20, 252, 44); Ui.Place(Ui.Label(b.transform, p.text, 22, Ui.Ink, TextAnchor.UpperCenter), Ui.Top, 0, -70, 236, 80);
            }
        }

        public static void Fainted(Hud hud, string words, string waveName, Action onRetry, Action onTitle)
        {
            var c = hud.OpenCard(Ui.Middle, 0, 0, 680, 360, .45f); Heading(c, "She fainted", -30, 56, DeepGreen); Words(c, words, -128, 60);
            Ui.Place(Ui.Label(c, "Back to: " + waveName, 24, Ui.Soft, TextAnchor.MiddleCenter), Ui.Bottom, 0, 122, 600, 34);
            Ui.Place(Ui.Yellow(c, "Get back up", onRetry, 32), Ui.Bottom, -106, 30, 340, 82); Ui.Place(Ui.Plain(c, "Go home", onTitle), Ui.Bottom, 186, 30, 190, 82);
        }

        public static void Paused(Hud hud, bool muted, Action onResume, Action onMute, Action onRestart, Action onTitle, string resume = "Back to work", string restart = "Restart the day")
        {
            var c = hud.OpenCard(Ui.Middle, 0, 0, 460, 500, .5f); Heading(c, "On break", -28);
            Ui.Place(Ui.Yellow(c, resume, onResume), Ui.Top, 0, -122, 350, 82); Ui.Place(Ui.Plain(c, muted ? "Sound off" : "Sound on", onMute), Ui.Top, 0, -216, 350, 70);
            Ui.Place(Ui.Plain(c, restart, onRestart), Ui.Top, 0, -298, 350, 70); Ui.Place(Ui.Plain(c, "Go home", onTitle), Ui.Top, 0, -380, 350, 70);
        }
    }
}
