using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ManagerOnDuty
{
    /// <summary>What happens when she opens the walk-in on Thursday: the glow, the scene in between, the fight, and the way home.</summary>
    public class Adventure : MonoBehaviour
    {
        enum Phase { Off, Glowing, Scene, Fighting, Talking, Paused, Over }

        GameConfig config; RestaurantView diner; ForestView forest; Hud hud; Sfx sfx; Camera cam;
        Shift shift; Quest quest; Phase phase, before; int week; List<string> perks; readonly List<Review> reviews = new List<Review>();
        CameraClearFlags clear; Color backdrop; Vector3 camAt; Quaternion camTurn; float camView, hintTime, ambientSun; Color ambient; bool skip, mouseAims = true, clickedUi, tapBlink, tapGuard, tapLook;

        /// <summary>She stepped through: the shift so far is banked. Then a checkpoint for each group of goblins, then the way back.</summary>
        public Action<Shift> onLeft; public Action<int> onCheckpoint; public Action<Quest, Perk> onHome; public Action onQuit;

        public bool Running => phase != Phase.Off;

        public void Build(GameConfig config, RestaurantView diner, Hud hud, Sfx sfx, Camera cam)
        {
            this.config = config; this.diner = diner; this.hud = hud; this.sfx = sfx; this.cam = cam;
        }

        // ---- getting in ----

        /// <summary>The first rush of the day stops dead, because the walk-in is glowing.</summary>
        public void OpenDoor(Shift shift, int week, List<string> perks)
        {
            this.shift = shift; this.week = week; this.perks = perks; phase = Phase.Glowing; Time.timeScale = 1;
            shift.frozen = true; shift.target = null; shift.manager.path.Clear(); shift.events.Clear();
            foreach (var e in shift.crew) e.line = null; foreach (var g in shift.guests) g.line = null;
            shift.crew.OrderBy(e => Pt.Dist(e.pos, Floor.WalkIn)).First().Say(Forest.CrewNotice, 6, true);
            diner.Haunt(true); hud.Hush = true; hud.Marker = RestaurantView.WalkInDoor + Vector3.up * 1.25f; hud.Banner("", 0); hud.Prompt("Go and see what's wrong with the walk-in"); sfx.Play("complaint", .5f); sfx.Music("hum");
            camAt = cam.transform.position; camTurn = cam.transform.rotation; camView = cam.fieldOfView;
        }

        /// <summary>Straight back into the fight, after closing the game in the middle of it.</summary>
        public void Resume(Shift shift, int week, List<string> perks, int wave)
        {
            this.shift = shift; this.week = week; this.perks = perks; EnterForest(); Fight(wave, null); Cut(FightCamera()); hud.Flash(Color.white, 1); phase = Phase.Fighting;
        }

        void EnterForest()
        {
            ambient = RenderSettings.ambientLight; ambientSun = RenderSettings.sun ? RenderSettings.sun.intensity : 0;
            if (!forest) { forest = new GameObject("Forest").AddComponent<ForestView>(); forest.Build(config); }
            diner.gameObject.SetActive(false); forest.gameObject.SetActive(true); hud.Marker = null; hud.Prompt(null); reviews.Clear(); sfx.Music("forest");
            clear = cam.clearFlags; backdrop = cam.backgroundColor; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Ui.Hex("#27504a");      // deep woods behind the last trees
            RenderSettings.ambientLight = Ui.Hex("#8fa8a6"); if (RenderSettings.sun) RenderSettings.sun.intensity = 1.05f;
        }

        void Fight(int wave, Quest last)
        {
            quest = new Quest(perks, week, wave, Environment.TickCount);
            if (last != null) { quest.gold = last.gold; quest.beaten = last.beaten; quest.hurtTaken = last.hurtTaken; quest.retries = last.retries + 1; }
            forest.Open(quest); hud.OpenQuest(quest, forest.HeadOf, Press, Pause); hintTime = 0; tapBlink = tapGuard = tapLook = false; clickedUi = true;
        }

        /// <summary>Puts the diner back exactly as it was.</summary>
        public void Stop()
        {
            StopAllCoroutines(); if (phase == Phase.Off) return;
            phase = Phase.Off; quest = null; Time.timeScale = 1; hud.CloseCard(); hud.CloseQuest(diner.HeadOf); hud.Cinema(false); hud.Prompt(null); hud.Marker = null; hud.Hush = false;
            if (forest && forest.gameObject.activeSelf) { forest.gameObject.SetActive(false); cam.clearFlags = clear; cam.backgroundColor = backdrop; RenderSettings.ambientLight = ambient; if (RenderSettings.sun) RenderSettings.sun.intensity = ambientSun; }
            diner.gameObject.SetActive(true); diner.Haunt(false); diner.ManagerTaken = false; if (shift != null) shift.frozen = false; sfx.Music("music");
        }

        // ---- the scene in between ----

        IEnumerator Wait(float seconds) { for (float t = 0; t < seconds && !skip; t += Time.deltaTime) yield return null; }
        IEnumerator Over(float seconds, Action<float> each) { for (float t = 0; t < seconds && !skip; t += Time.deltaTime) { each(t / seconds); yield return null; } each(1); }
        static float Ease(float t) => t * t * (3 - 2 * t);

        IEnumerator FallThrough()
        {
            phase = Phase.Scene; skip = false; hud.Cinema(true); hud.Marker = null;
            var her = diner.Manager.transform; var door = RestaurantView.WalkInDoor; var at = her.position; diner.ManagerTaken = true;
            diner.Manager.Play("Angry"); diner.Manager.Feel(Mood.Angry); her.rotation = Quaternion.Euler(0, 20, 0);
            Shot(new Vector3(door.x - 2.1f, 2.1f, door.z - 4.2f), new Vector3(door.x - .15f, 1, door.z - .4f), 34);
            hud.Caption(Her, Forest.ManagerNotice); sfx.Play("complaint", .6f);
            yield return Wait(1.7f);
            hud.Caption(null, ""); sfx.Play("portal"); diner.Manager.Play("Cheer"); diner.Manager.Feel(Mood.Flat);
            yield return Over(.85f, t =>
            {
                float k = t * t; her.position = Vector3.Lerp(at, door, k) + Vector3.up * Mathf.Sin(t * Mathf.PI) * .25f; her.rotation = Quaternion.Euler(k * 70, 20 + k * 540, 0); her.localScale = Vector3.one * Mathf.Max(.02f, 1 - k);
                hud.Flash(new Color(.88f, .78f, 1, Mathf.Clamp01(t * 2.4f - 1.4f)), 0);
            });
            hud.Flash(new Color(.88f, .78f, 1, 1), 0); yield return null;
            onLeft?.Invoke(shift); EnterForest(); Fight(0, null);

            // She lands...
            var spot = Models.At(quest.elf.pos); forest.Pose = "Rise"; forest.Hidden = true; forest.Before.Stand(spot, 180, true); forest.Before.Play("Topple", false, .01f, 30); forest.Before.Feel(Mood.Flat);
            Cut((spot + new Vector3(.5f, 1.5f, -4.6f), spot + new Vector3(0, .95f, 0), 32)); hud.Flash(new Color(.88f, .78f, 1, 1), .8f);
            yield return Wait(1.1f);
            forest.Before.Play("Confused", true, .3f); yield return Wait(.5f);
            hud.Caption(Her, Forest.Landed); yield return Wait(2.1f);

            // ...and the forest has opinions about the blazer.
            hud.Caption(null, ""); sfx.Play("rise"); forest.Before.Play("Cheer", true, .4f, .3f); forest.Before.Feel(Mood.Asleep);
            Shot(spot + new Vector3(0, 1.1f, -3.9f), spot + new Vector3(0, 1.25f, 0), 32);
            yield return Over(1.9f, t =>
            {
                forest.Whirl = Mathf.Clamp01(t * 1.6f); forest.Height = Ease(t) * .7f; forest.Before.Stand(spot + Vector3.up * forest.Height, 180 + t * t * 720, true);
                hud.Flash(new Color(.93f, 1, .86f, Mathf.Clamp01(t * 6 - 5)), 0);
            });
            hud.Flash(new Color(.93f, 1, .86f, 1), 0); yield return null;
            forest.Before.Stand(ForestView.Away, 180, true); forest.Hidden = false; forest.Yaw = 180; forest.VioletBurst(quest.elf.pos, 1.6f, 26); forest.LeafBurst(quest.elf.pos, 1.6f, 26);
            Cut((spot + new Vector3(-1.5f, .75f, -3.5f), spot + new Vector3(0, 1.75f, 0), 36)); hud.Flash(new Color(.93f, 1, .86f, 1), .7f);
            Shot(spot + new Vector3(1.1f, 1.1f, -4.4f), spot + new Vector3(0, 1.72f, 0), 34, 1.1f);
            yield return Wait(.9f); Shot(spot + new Vector3(1.1f, .95f, -3.9f), spot + new Vector3(0, 1.08f, 0), 34, 1.6f);
            yield return Over(1.3f, t => { forest.Height = .7f * (1 - Ease(t)); forest.Whirl = 1 - t; });
            forest.LeafBurst(quest.elf.pos, .1f, 18); forest.Pose = "Idle"; yield return Wait(.7f);
            hud.Caption(Her, Forest.Changed); yield return Wait(1.9f);
            hud.Caption(null, ""); forest.Pose = "Win"; sfx.Play("win"); hud.SceneTitle("Wood Elf"); yield return Wait(2);

            forest.Before.Stand(ForestView.Away, 180, true); forest.Hidden = false; forest.Pose = null; forest.Height = forest.Whirl = 0; hud.Caption(null, ""); hud.Flash(Color.clear, 0);
            hud.Cinema(false); phase = Phase.Fighting; skip = false; onCheckpoint?.Invoke(0);
        }

        string Her => config.managerName;

        // ---- every frame ----

        /// <summary>Called by Game instead of its own update while this is running.</summary>
        public void Tick()
        {
            float dt = Mathf.Min(Time.deltaTime, .05f); var k = Keyboard.current; var pad = Gamepad.current; var mouse = Mouse.current;
            bool pause = k != null && (k.escapeKey.wasPressedThisFrame || k.pKey.wasPressedThisFrame) || pad != null && pad.startButton.wasPressedThisFrame;
            switch (phase)
            {
                case Phase.Glowing:
                    if (pause) { Pause(); return; }
                    if (mouse != null && mouse.leftButton.wasPressedThisFrame && !hud.PointerOverUi)
                    {
                        var p = Ground(mouse.position.ReadValue(), 0); var door = cam.WorldToScreenPoint(RestaurantView.WalkInDoor);
                        shift.WalkTo(Vector2.Distance(door, mouse.position.ReadValue()) < Screen.height * .13f || p.x > 930 && p.y < 200 ? Floor.WalkIn : p);
                    }
                    var steer = Game.ReadMove(); shift.Step(dt, steer.x, -steer.y); shift.events.Clear();
                    if (Pt.Dist(shift.manager.pos, Floor.WalkIn) < 62) { hud.Prompt(null); StartCoroutine(FallThrough()); }
                    break;
                case Phase.Scene:
                    if (pause || k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame) || pad != null && pad.buttonSouth.wasPressedThisFrame) skip = true;
                    break;
                case Phase.Fighting:
                    if (pause) { Pause(); return; }
                    quest.Step(dt, ReadFight()); HandleEvents(); Hint();
                    break;
                case Phase.Talking:
                    int pick = k != null && (k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame) || pad != null && pad.buttonWest.wasPressedThisFrame ? 0
                             : k != null && (k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame) || pad != null && pad.buttonNorth.wasPressedThisFrame ? 1
                             : k != null && (k.digit3Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame) || pad != null && pad.buttonEast.wasPressedThisFrame ? 2 : -1;
                    if (pick >= 0) Answer(pick);
                    break;
                case Phase.Paused: if (pause) Unpause(); break;
                case Phase.Over: quest?.elf.TickSpeech(dt); break;
            }
        }

        Pt Ground(Vector2 screen, float height)
        {
            var ray = cam.ScreenPointToRay(screen); if (ray.direction.y >= -.01f) return quest != null ? quest.elf.pos : shift.manager.pos;
            return Models.FromWorld(ray.GetPoint((height - ray.origin.y) / ray.direction.y));
        }

        void Press(int skill) { if (phase != Phase.Fighting) return; if (skill == 2) tapBlink = true; else if (skill == 1) tapGuard = true; else if (skill == 0) tapLook = true; }

        QuestInput ReadFight()
        {
            var k = Keyboard.current; var pad = Gamepad.current; var mouse = Mouse.current; var move = Game.ReadMove(); var i = new QuestInput { moveX = move.x, moveY = -move.y };
            if (mouse != null)
            {
                if (mouse.delta.ReadValue().sqrMagnitude > 1 || mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame) mouseAims = true;
                if (mouse.leftButton.wasPressedThisFrame) clickedUi = hud.PointerOverUi; if (!mouse.leftButton.isPressed) clickedUi = false;
                i.draw |= mouse.leftButton.isPressed && !clickedUi; i.guard |= mouse.rightButton.isPressed;
            }
            if (k != null)
            {
                if (k.fKey.isPressed) { i.draw = true; mouseAims = false; }                         // no mouse: she picks the target
                i.blink |= k.spaceKey.isPressed || k.leftShiftKey.isPressed; i.guard |= k.eKey.isPressed; i.look |= k.qKey.isPressed;
            }
            if (pad != null)
            {
                var stick = pad.rightStick.ReadValue(); if (pad.leftStick.ReadValue().sqrMagnitude > .06f || stick.sqrMagnitude > .06f || pad.rightTrigger.isPressed) mouseAims = false;
                if (stick.magnitude > .35f) { i.aimed = true; i.aim = new Pt(stick.normalized.x, -stick.normalized.y); }
                i.draw |= pad.rightTrigger.isPressed; i.blink |= pad.buttonSouth.isPressed; i.guard |= pad.leftTrigger.isPressed || pad.buttonWest.isPressed; i.look |= pad.rightShoulder.isPressed;
            }
            if (mouseAims && mouse != null)
            {
                var p = Ground(mouse.position.ReadValue(), .8f); float dx = p.x - quest.elf.pos.x, dy = p.y - quest.elf.pos.y, d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d > 8) { i.aimed = true; i.aim = new Pt(dx / d, dy / d); }
            }
            i.blink |= tapBlink; i.guard |= tapGuard; i.look |= tapLook; tapBlink = tapGuard = tapLook = false;
            return i;
        }

        void Hint()
        {
            hintTime -= Time.deltaTime; bool on = hintTime > 0 && quest.result == QuestResult.Running;
            hud.Prompt(on ? quest.Wave.hint : null);
        }

        void HandleEvents()
        {
            var news = quest.events.ToArray(); quest.events.Clear();
            foreach (var e in news)
            {
                forest.React(e);
                switch (e.kind)
                {
                    case QuestEvent.Kind.Loosed: sfx.Play("loose", .5f + .5f * e.amount); break;
                    case QuestEvent.Kind.Hit: sfx.Play("hit", .8f); break;
                    case QuestEvent.Kind.Beaten: sfx.Play("poof"); sfx.Play("cash", .4f); break;
                    case QuestEvent.Kind.Hurt: sfx.Play("hurt"); hud.Flash(new Color(.85f, .15f, .1f, .28f), .35f); break;
                    case QuestEvent.Kind.Blocked: sfx.Play("block"); break;
                    case QuestEvent.Kind.SentBack: sfx.Play("return"); hud.Banner("Return to sender", 1); break;
                    case QuestEvent.Kind.Blink: sfx.Play("blink"); break;
                    case QuestEvent.Kind.Guard: sfx.Play("guard"); break;
                    case QuestEvent.Kind.Look: sfx.Play("look"); hud.Banner("The Look", 1.1f); break;
                    case QuestEvent.Kind.Warning: sfx.Play("warn"); break;
                    case QuestEvent.Kind.Threw: sfx.Play("toss"); break;
                    case QuestEvent.Kind.Charged: sfx.Play("charge", .7f); break;
                    case QuestEvent.Kind.Slam: sfx.Play("slam"); break;
                    case QuestEvent.Kind.Bonk: sfx.Play("bonk"); break;
                    case QuestEvent.Kind.Healed: sfx.Play("good", .6f); break;
                    case QuestEvent.Kind.Fixed: sfx.Play("good"); break;
                    case QuestEvent.Kind.Missed: sfx.Play("bad"); break;
                    case QuestEvent.Kind.Review: hud.AddReview(e.review); reviews.Add(e.review); break;
                    case QuestEvent.Kind.Wave: sfx.Play("horn"); hud.Banner(quest.Wave.name, 2.2f); hintTime = 8; break;
                    case QuestEvent.Kind.Cleared: hintTime = 0; if (quest.wave < Forest.Waves.Length) { sfx.Play("bell", .7f); onCheckpoint?.Invoke(quest.wave); } else sfx.Play("win"); break;
                    case QuestEvent.Kind.Complaint: Complain((Foe)e.who); break;
                    case QuestEvent.Kind.Over: StartCoroutine(Finish()); break;
                }
            }
        }

        // ---- the chief wants the manager ----

        void Complain(Foe chief)
        {
            chief.line = null; sfx.Play("complaint"); hud.Banner("\u201cManager!\u201d", 1.4f); hud.Prompt(null); phase = Phase.Talking;
            hud.Talk("complaint", Forest.ChiefName, Forest.ChiefRole, chief.complaint.says, Content.GuestFixNames, Answer);
        }
        void Answer(int option)
        {
            var chief = quest.Complaining; if (phase != Phase.Talking || chief == null) return;
            hud.CloseCard(); quest.Solve(chief, (GuestFix)option); phase = Phase.Fighting; clickedUi = true; HandleEvents();
        }

        // ---- stopping ----

        public void Pause()
        {
            if (phase != Phase.Fighting && phase != Phase.Glowing) return;
            before = phase; phase = Phase.Paused; Time.timeScale = 0; hud.Prompt(null);
            Screens.Paused(hud, sfx.Muted, Unpause, () => { sfx.Muted = !sfx.Muted; Unpause(); Pause(); }, () => { if (before == Phase.Fighting) Again(); else { Stop(); onQuitToDay?.Invoke(); } }, () => { Stop(); onQuit?.Invoke(); },
                before == Phase.Fighting ? "Back to it" : "Back to work", before == Phase.Fighting ? "Restart this fight" : "Restart the day");
        }
        void Unpause() { hud.CloseCard(); Time.timeScale = 1; phase = before; clickedUi = true; if (phase == Phase.Glowing) hud.Prompt("Go and see what's wrong with the walk-in"); }
        /// <summary>Restarting the day from the pause menu, before she has gone through.</summary>
        public Action onQuitToDay;

        void Again() { hud.CloseCard(); Time.timeScale = 1; sfx.Play("tap"); Fight(Mathf.Min(quest.wave, Forest.Waves.Length - 1), quest); hud.Flash(Color.white, .5f); phase = Phase.Fighting; }

        IEnumerator Finish()
        {
            phase = Phase.Over; hud.Prompt(null); bool won = quest.result == QuestResult.Won; sfx.Play(won ? "win" : "lose");
            yield return new WaitForSeconds(won ? 2.2f : 1.7f);
            if (!won) { Screens.Fainted(hud, Forest.Fainted[UnityEngine.Random.Range(0, Forest.Fainted.Length)], quest.Wave.name, Again, () => { Stop(); onQuit?.Invoke(); }); yield break; }
            var gear = Forest.Gear.Where(p => perks.Count(q => q == p.id) < 2).OrderBy(_ => UnityEngine.Random.value).Take(3).ToList();
            var best = reviews.OrderByDescending(r => r == Forest.ChiefReview).ThenByDescending(r => r.stars).Take(1).Concat(reviews.OrderBy(r => r.stars).Take(1)).Distinct().ToList();
            Screens.QuestWon(hud, quest, best, gear, p => { hud.CloseCard(); StartCoroutine(GoHome(p)); });
        }

        IEnumerator GoHome(Perk gift)
        {
            sfx.Play("portal"); hud.Cinema(true); forest.Pose = "Rise"; skip = false; var from = quest.elf.pos;
            yield return Over(1.3f, t => { forest.Whirl = t; forest.Height = Ease(t) * 1.1f; forest.Yaw = 180 + t * t * 500; hud.Flash(new Color(.88f, .78f, 1, Mathf.Clamp01(t * 3 - 2)), 0); });
            var done = quest; Stop(); hud.Flash(new Color(.88f, .78f, 1, 1), .8f); onHome?.Invoke(done, gift);
        }

        // ---- the camera ----

        (Vector3 from, Vector3 look, float view) shot; float shotSpeed = 2.4f;
        void Shot(Vector3 from, Vector3 look, float view, float speed = 2.4f) { shot = (from, look, view); shotSpeed = speed; }
        void Cut((Vector3 from, Vector3 look, float view) s) { shot = s; camAt = s.from; camTurn = Quaternion.LookRotation(s.look - s.from); camView = s.view; }

        (Vector3, Vector3, float) FightCamera()
        {
            var e = Models.At(quest.elf.pos); var look = new Vector3(e.x * .24f, .25f, e.z * .42f + .45f); float view = 24.3f;
            if (cam.aspect < 1.77f) view = 2 * Mathf.Atan(Mathf.Tan(view * .5f * Mathf.Deg2Rad) * 1.77f / cam.aspect) * Mathf.Rad2Deg;
            return (look + new Vector3(0, 14.35f, -14.5f), look, view);
        }

        /// <summary>Called by Game instead of aiming its own camera. False if the diner's usual view is right.</summary>
        public bool AimCamera()
        {
            if (phase == Phase.Off || phase == Phase.Glowing || phase == Phase.Paused && before == Phase.Glowing) return false;
            if (phase != Phase.Scene && quest != null) { shot = FightCamera(); shotSpeed = 3; }
            float blend = 1 - Mathf.Exp(-shotSpeed * Time.unscaledDeltaTime);
            camAt = Vector3.Lerp(camAt, shot.from, blend); camTurn = Quaternion.Slerp(camTurn, Quaternion.LookRotation(shot.look - shot.from), blend); camView = Mathf.Lerp(camView, shot.view, blend);
            float shake = forest ? forest.Shake : 0; var jolt = shake > 0 && Time.timeScale > 0 ? UnityEngine.Random.insideUnitSphere * shake : Vector3.zero;
            cam.transform.SetPositionAndRotation(camAt + jolt, camTurn); cam.fieldOfView = camView; return true;
        }
    }
}
