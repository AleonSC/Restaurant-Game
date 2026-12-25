using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ManagerOnDuty
{
    /// <summary>What's drawn over the forest: health, the wave, four skills, and the black bars during scenes.</summary>
    public partial class Hud
    {
        class Skill { public GameObject root; public Image cover; public Func<float> wait; }
        class Bar { public RectTransform root, fill; }

        static readonly Color Pine = Ui.Hex("#173f30"), Moss = Ui.Hex("#2a6a4a"), Lime = Ui.Hex("#a9e86a"), Cloak = new Color(.06f, .1f, .09f, .72f);

        Quest quest; RectTransform fight, cinema, health, wave, boss, bossFill; Text skipHint, healthText, waveText, goldText, caption, speaker; Image flash, healthColour;
        readonly List<Skill> skills = new List<Skill>(); readonly List<Bar> bars = new List<Bar>();
        float flashFade, bars01, shownGold; bool scene;
        /// <summary>A place in the world that needs looking at.</summary>
        public Vector3? Marker;
        /// <summary>Hides everyone's usual bubbles.</summary>
        public bool Hush;

        void BuildScenes()
        {
            cinema = Ui.Fill(Ui.Rect(Root, "Scene"));
            foreach (float y in new[] { 0f, 1f })
            {
                var b = Ui.Panel(cinema, Color.black, 0, "Bar").rectTransform; b.anchorMin = new Vector2(0, y); b.anchorMax = new Vector2(1, y); b.pivot = new Vector2(.5f, y); b.sizeDelta = Vector2.zero;
            }
            speaker = Ui.Place(Ui.Label(cinema, "", 30, Ui.Mustard, TextAnchor.LowerCenter, Ui.Title), Ui.Bottom, 0, 66, 1100, 40);
            caption = Ui.Place(Ui.Label(cinema, "", 34, Ui.Paper, TextAnchor.MiddleCenter), Ui.Bottom, 0, 14, 1300, 50);
            skipHint = Ui.Place(Ui.Label(cinema, "Esc to skip", 22, new Color(1, 1, 1, .45f), TextAnchor.MiddleRight), Ui.TopRight, -28, -38, 240, 36); skipHint.enabled = false;
            flash = Ui.Panel(Root, Color.clear, 0, "Flash"); Ui.Fill(flash.rectTransform);
        }

        /// <summary>Black bars for a scene. Everything else on the HUD hides.</summary>
        public void Cinema(bool on) { scene = on; promptBack.rectTransform.anchoredPosition = new Vector2(promptBack.rectTransform.anchoredPosition.x, on ? 136 : 26); Caption(null, ""); skipHint.enabled = on; if (on) { play.gameObject.SetActive(false); if (fight) fight.gameObject.SetActive(false); Prompt(null); } else { play.gameObject.SetActive(quest == null); if (fight) fight.gameObject.SetActive(quest != null); } }
        public void Caption(string who, string text) { SceneTitle(""); speaker.text = string.IsNullOrWhiteSpace(who) ? "" : who; caption.text = text; }

        /// <summary>Fills the screen with a colour. fade = how many seconds it takes to clear, or 0 to leave it there.</summary>
        public void Flash(Color colour, float fade) { flash.color = colour; flashFade = fade > 0 ? colour.a / fade : 0; }

        public void OpenQuest(Quest quest, Func<Walker, Vector3> headOf, Action<int> press, Action onPause)
        {
            this.quest = quest; this.headOf = headOf; Marker = null; Hush = false; ClearNews(); PromptAt(-280); shownGold = quest.gold;
            if (!fight) BuildFight(press, onPause);
            play.gameObject.SetActive(false); fight.gameObject.SetActive(!scene);
        }
        public void CloseQuest(Func<Walker, Vector3> headOf) { quest = null; this.headOf = headOf; ClearNews(); PromptAt(0); if (fight) fight.gameObject.SetActive(false); foreach (var b in bars) b.root.gameObject.SetActive(false); }

        void BuildFight(Action<int> press, Action onPause)
        {
            fight = Ui.Fill(Ui.Rect(Root, "Fight")); fight.SetSiblingIndex(play.GetSiblingIndex() + 1);
            var plate = Ui.Place(Ui.Panel(fight, Pine, 26, "Health"), Ui.TopLeft, 20, -18, 430, 84);
            Ui.Place(Ui.Picture(plate.transform, "heart"), Ui.Left, 12, 0, 62, 62);
            var track = Ui.Place(Ui.Panel(plate.transform, new Color(0, 0, 0, .4f), 15), Ui.Left, 86, 0, 322, 34); healthColour = Ui.Panel(track.transform, Lime, 15); health = Ui.Place(healthColour, Ui.Left, 0, 0, 322, 34).rectTransform;
            healthText = Ui.Label(track.transform, "", 26, Ui.Paper, TextAnchor.MiddleCenter); Ui.Fill(healthText.rectTransform); healthText.gameObject.AddComponent<Outline>().effectColor = Pine;

            var top = Ui.Place(Ui.Panel(fight, Pine, 26, "Wave"), Ui.Top, 0, -18, 470, 84);
            Ui.Place(Ui.Picture(top.transform, "goblin"), Ui.Left, 12, 0, 66, 66);
            waveText = Ui.Place(Ui.Label(top.transform, "", 28, Ui.Paper, TextAnchor.MiddleLeft, Ui.Title), Ui.TopLeft, 92, -8, 366, 40);
            var steps = Ui.Place(Ui.Panel(top.transform, new Color(0, 0, 0, .4f), 7), Ui.BottomLeft, 92, 16, 356, 14); wave = Ui.Place(Ui.Panel(steps.transform, Ui.Mustard, 7), Ui.Left, 0, 0, 0, 14).rectTransform;

            goldText = Ui.Place(Ui.Label(fight, "", 44, Ui.Mustard, TextAnchor.MiddleRight, Ui.Title), Ui.TopRight, -96, -28, 240, 56); goldText.gameObject.AddComponent<Outline>().effectColor = Pine;
            var pause = Ui.Place(Ui.Plain(fight, "", onPause), Ui.TopRight, -22, -30, 54, 48); foreach (int s in new[] { -1, 1 }) Ui.Place(Ui.Panel(pause.transform, Ui.Ink, 3), Ui.Middle, s * 7, 3, 7, 22);

            boss = Ui.Place(Ui.Rect(fight, "Boss"), Ui.Top, 0, -112, 640, 60);
            Ui.Place(Ui.Label(boss, Forest.ChiefName + ", Regional Goblin", 27, Ui.Paper, TextAnchor.MiddleCenter, Ui.Title), Ui.Top, 0, 0, 640, 34).gameObject.AddComponent<Outline>().effectColor = Pine;
            var hp = Ui.Place(Ui.Panel(boss, new Color(0, 0, 0, .5f), 9), Ui.Bottom, 0, 0, 600, 20); bossFill = Ui.Place(Ui.Panel(hp.transform, Ui.Red, 9), Ui.Left, 0, 0, 600, 20).rectTransform;

            MakeSkill(3, "bow", "Hold click", null, press); MakeSkill(2, "blink", "Space", () => quest.elf.blinkWait / quest.BlinkRecharge, press);
            MakeSkill(1, "clipboard", "E", () => quest.elf.guardWait / quest.GuardRecharge, press); MakeSkill(0, "look", "Q", () => quest.elf.lookWait / quest.LookRecharge, press);
        }

        void MakeSkill(int place, string icon, string key, Func<float> wait, Action<int> press)
        {
            var b = Ui.Place(Ui.Button(fight, "", Moss, Pine, Ui.Paper, 24, () => press(place)), Ui.BottomRight, -24 - place * 132, 24, 122, 128);
            Ui.Place(Ui.Picture(b.transform, icon), Ui.Top, 0, -6, 76, 76);
            Ui.Place(Ui.Label(b.transform, key, 23, Ui.Paper, TextAnchor.MiddleCenter), Ui.Bottom, 0, 12, 118, 30);
            var s = new Skill { root = b.gameObject, wait = wait, cover = Ui.Panel(b.transform, Cloak, 16, "Recharging") };
            Ui.Fill(s.cover.rectTransform); skills.Add(s);
        }

        /// <summary>The prompt moves left in the forest, to leave room for the skills.</summary>
        void PromptAt(float x) => promptBack.rectTransform.anchoredPosition = new Vector2(x, 26);
        /// <summary>A title over the lower black bar, where it covers nobody's face.</summary>
        public void SceneTitle(string text) { speaker.text = ""; caption.text = text; caption.font = text == "" ? Ui.Body : Ui.Title; caption.fontSize = text == "" ? 34 : 64; caption.color = text == "" ? Ui.Paper : Ui.Mustard; caption.rectTransform.anchoredPosition = new Vector2(0, text == "" ? 14 : 30); }

        void ClearNews() { foreach (var t in toasts) Destroy(t.root.gameObject); toasts.Clear(); bannerTime = 0; banner.text = ""; }

        void UpdateScene(float dt)
        {
            bars01 = Mathf.MoveTowards(bars01, scene ? 1 : 0, dt * 3);
            for (int i = 0; i < 2; i++) ((RectTransform)cinema.GetChild(i)).sizeDelta = new Vector2(0, 112 * bars01 * bars01 * (3 - 2 * bars01));
            if (flashFade > 0 && flash.color.a > 0) { var c = flash.color; c.a = Mathf.Max(0, c.a - flashFade * dt); flash.color = c; }
        }

        void UpdateFight(float dt)
        {
            var e = quest.elf; float hp = e.hp / e.maxHp;
            health.sizeDelta = new Vector2(Mathf.Lerp(health.sizeDelta.x, hp <= 0 ? 0 : Mathf.Max(24, 322 * hp), 1 - Mathf.Exp(-14 * dt)), 34); healthColour.color = hp > .5f ? Lime : hp > .25f ? Ui.Mustard : Color.Lerp(Ui.Red, Ui.Hex("#ff8a6a"), .5f + .5f * Mathf.Sin(Time.unscaledTime * 8));
            healthText.text = Mathf.CeilToInt(e.hp).ToString();
            int n = Mathf.Min(quest.wave, Forest.Waves.Length - 1); waveText.text = Forest.Waves[n].name; wave.sizeDelta = new Vector2(356 * Mathf.Clamp01((quest.wave + quest.WaveProgress) / Forest.Waves.Length), 14);
            shownGold = Mathf.MoveTowards(shownGold, quest.gold, dt * 60); goldText.text = "$" + Mathf.RoundToInt(shownGold);
            bool busy = quest.Complaining != null; foreach (var s in skills) { s.root.SetActive(!busy); float w = s.wait == null ? 0 : Mathf.Clamp01(s.wait()); s.cover.enabled = w > 0; s.cover.rectTransform.anchorMax = new Vector2(1, w); }
            var chief = quest.Chief; boss.gameObject.SetActive(chief != null); if (chief != null) bossFill.sizeDelta = new Vector2(Mathf.Max(18, 600 * chief.hp / chief.maxHp), 20);

            int used = 0; bubbleCount = speechCount = 0;
            foreach (var f in quest.foes)
            {
                if (f.line != null) ShowSpeech(f);
                else if (f.doing == FoeDoing.Complaining) ShowBubble(headOf(f), "complaint", 84, Ui.Red, 1, 6 + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5)) * 12);
                else if (f.Up && f.kind != FoeKind.Chief && f.hp < f.maxHp && ToCanvas(headOf(f), out var at)) ShowBar(used++, at, f.hp / f.maxHp);
            }
            if (e.line != null) ShowSpeech(e);
            for (int i = used; i < bars.Count; i++) bars[i].root.gameObject.SetActive(false);
            HideSpareBubbles();
        }

        void ShowBar(int i, Vector2 at, float amount)
        {
            if (i == bars.Count)
            {
                var root = Ui.Place(Ui.Panel(world, new Color(0, 0, 0, .55f), 6, "Goblin health"), Ui.Middle, 0, 0, 74, 13).rectTransform;
                bars.Add(new Bar { root = root, fill = Ui.Place(Ui.Panel(root, Ui.Red, 5), Ui.Left, 2, 0, 70, 9).rectTransform });
            }
            bars[i].root.gameObject.SetActive(true); bars[i].root.anchoredPosition = at; bars[i].fill.sizeDelta = new Vector2(Mathf.Max(6, 70 * amount), 9);
        }
    }
}
