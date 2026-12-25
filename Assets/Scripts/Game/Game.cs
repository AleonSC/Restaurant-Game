using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ManagerOnDuty
{
    /// <summary>Runs the whole game. This is the only script in the scene; it builds everything else.</summary>
    public class Game : MonoBehaviour
    {
        enum Mode { Title, Customising, Intro, Playing, Talking, Paused, DayOver, Elsewhere }

        [Tooltip("Leave empty to use Assets/Resources/GameConfig.")] public GameConfig configOverride;

        GameConfig config; Shift shift; RestaurantView view; Hud hud; Sfx sfx; Camera cam; AutoManager demo; Adventure adventure;
        Mode mode; Walker talkingTo; Vector3 camAt; Quaternion camTurn;

        // Saved between days
        int day, week, totalCash; float rating; List<string> perks = new List<string>();
        int forest; bool ears;       // spoilers: how far she got in the forest (0 = nowhere), and what she came back with

        void Start()
        {
            config = configOverride ? Instantiate(configOverride) : GameConfig.Load();
            LoadSave();
            cam = Camera.main; if (!cam) { cam = new GameObject("Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>(); cam.tag = "MainCamera"; }
            view = new GameObject("Restaurant").AddComponent<RestaurantView>(); view.Build(config); view.Ears = ears;
            sfx = new GameObject("Sound").AddComponent<Sfx>();
            hud = new GameObject("Interface").AddComponent<Hud>(); hud.Build(cam, view.HeadOf, UseLook, Pause, e => { if (mode == Mode.Playing) shift.WalkToTalk(e); });
            adventure = new GameObject("Walk-in").AddComponent<Adventure>(); adventure.Build(config, view, hud, sfx, cam);
            adventure.onLeft = s => { totalCash += s.cash; rating = s.rating; }; adventure.onCheckpoint = w => { forest = w + 1; Save(); }; adventure.onHome = ComeHome; adventure.onQuit = GoTitle; adventure.onQuitToDay = BeginDay;
            GoTitle();
            AimCamera(1);
        }

        void OnDestroy() => Time.timeScale = 1;

        // ---- moving between screens ----

        void SetMode(Mode m) { mode = m; Time.timeScale = m == Mode.Paused || m == Mode.Intro || m == Mode.DayOver ? 0 : m == Mode.Talking ? .16f : 1; if (m != Mode.Playing) hud.Prompt(null); }

        void GoTitle()
        {
            StartDemo(); SetMode(Mode.Title); ShowTitle();
        }
        /// <summary>The restaurant runs itself behind the title sign.</summary>
        void StartDemo() { StartShift(3, 0, false); demo = new AutoManager(shift, .85f, 1.1f); }
        void ShowTitle() => Screens.Title(hud, config.managerName, day > 0 || week > 0 ? Content.Days[day].name : null, sfx.Muted,
            n => { config.managerName = n; PlayerPrefs.SetString("name", n); }, BeginDay, () => { NewWeek(0); BeginDay(); },
            () => { SetMode(Mode.Customising); shift.manager.pos = new Pt(290, 700); Screens.Customise(hud, config.manager, () => { view.DressManager(); SaveLook(); sfx.Play("tap"); }, () => { SetMode(Mode.Title); ShowTitle(); }); },
            () => { sfx.Muted = !sfx.Muted; ShowTitle(); }, Application.Quit);

        void StartShift(int dayIndex, int weekIndex, bool real)
        {
            demo = null; talkingTo = null;
            shift = new Shift(dayIndex, weekIndex, real ? perks : new List<string>(), real ? Mathf.Max(3.5f, rating) : 4.2f, id => config.Find(id).name, System.Environment.TickCount);
            view.Open(shift); hud.Open(shift, real);
        }

        void BeginDay()
        {
            sfx.Play("tap"); hud.CloseCard(); StartShift(day, week, true);
            if (day == Forest.PortalDay && forest > 0) { SetMode(Mode.Elsewhere); adventure.Resume(shift, week, perks, Mathf.Min(forest, Forest.Waves.Length) - 1); return; }
            SetMode(Mode.Intro); string aside = justBack ? Forest.AfterNote : null; justBack = false;
            Screens.DayIntro(hud, shift.day, week, day == 0 && week == 0, () => { hud.CloseCard(); sfx.Play("bell"); SetMode(Mode.Playing); }, aside);
        }
        bool justBack;

        void ComeHome(Quest quest, Perk gift)
        {
            totalCash += quest.gold; rating = (rating + quest.Stars) / 2; if (gift != null) perks.Add(gift.id);
            forest = 0; ears = view.Ears = justBack = true; day++; Save(); BeginDay();
        }

        void Pause()
        {
            if (adventure.Running) { adventure.Pause(); return; }
            if (mode != Mode.Playing) return;
            SetMode(Mode.Paused);
            Screens.Paused(hud, sfx.Muted, Resume, () => { sfx.Muted = !sfx.Muted; SetMode(Mode.Playing); Pause(); }, BeginDay, GoTitle);
        }
        void Resume() { hud.CloseCard(); SetMode(Mode.Playing); }

        void EndDay()
        {
            SetMode(Mode.DayOver);
            if (shift.result == ShiftResult.Closed) { sfx.Play("lose"); Screens.ShutDown(hud, shift, BeginDay, GoTitle); return; }
            sfx.Play("win"); rating = shift.rating; totalCash += shift.cash;
            bool lastDay = day + 1 == Content.Days.Length;
            var offers = Content.Perks.Where(p => !lastDay && perks.Count(q => q == p.id) < 2).OrderBy(_ => Random.value).Take(3).ToList();
            Screens.Results(hud, shift, offers, p =>
            {
                sfx.Play("good");
                if (!lastDay) { perks.Add(p.id); day++; Save(); BeginDay(); return; }
                Screens.WeekDone(hud, config.managerName, config.endingNote, totalCash, rating, () => { day = 0; week++; totalCash = 0; Save(); BeginDay(); }, () => { NewWeek(0); GoTitle(); });
            });
        }

        // ---- talking to people ----

        void OpenTalk(Walker who)
        {
            if (who is Employee e)
            {
                if (e.problem == null) { if (shift.CheckIn(e)) view.Gesture(.5f); return; }
                hud.Talk(e.problem.icon, e.name, DescribeRole(e.role), e.problemLine, Content.FixNames, Choose);
            }
            else if (who is Guest { complaint: not null } g) hud.Talk("complaint", "Customer", "wants the manager", g.complaint.says, Content.GuestFixNames, Choose);
            else return;
            talkingTo = who; SetMode(Mode.Talking);
        }

        static string DescribeRole(Role r) => r == Role.Cashier ? "cashier" : r == Role.Cook ? "grill cook" : r == Role.Prep ? "prep" : "server";

        void Choose(int option)
        {
            if (mode != Mode.Talking) return;
            if (talkingTo is Employee e) shift.Solve(e, (Fix)option); else if (talkingTo is Guest g) shift.Solve(g, (GuestFix)option);
            view.Gesture(.9f); EndTalk();
        }
        void EndTalk() { talkingTo = null; hud.CloseCard(); SetMode(Mode.Playing); }

        void UseLook() { if (mode == Mode.Playing && shift.Look()) view.Gesture(1.1f); }

        // ---- every frame ----

        void Update()
        {
            if (adventure.Running) { adventure.Tick(); return; }
            var steer = Vector2.zero;
            if (mode == Mode.Playing) steer = ReadPlayInput(); else if (mode != Mode.Title) ReadMenuInput();
            if (mode == Mode.Title || mode == Mode.Customising || mode == Mode.Playing || mode == Mode.Talking)
            {
                shift.Step(Mathf.Min(Time.deltaTime, .05f), steer.x, -steer.y);
                if (demo != null)
                {
                    if (mode == Mode.Title) demo.Step(Time.deltaTime);
                    shift.events.Clear();
                    if (mode == Mode.Title && shift.result != ShiftResult.Running) StartDemo();
                }
                else HandleEvents();
            }
            // the person she was talking to may have walked out, or been fixed by a coworker
            if (mode == Mode.Talking && !(talkingTo is Employee { problem: not null } || talkingTo is Guest { state: GuestState.Complaining })) EndTalk();
            if (mode == Mode.Playing) hud.Prompt(PromptText());
        }

        void LateUpdate() { if (!adventure.AimCamera()) AimCamera(1 - Mathf.Exp(-5 * Time.unscaledDeltaTime)); }

        public static Vector2 ReadMove()
        {
            var move = Vector2.zero; var k = Keyboard.current; var pad = Gamepad.current;
            if (k != null)
            {
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) move.x--; if (k.dKey.isPressed || k.rightArrowKey.isPressed) move.x++;
                if (k.sKey.isPressed || k.downArrowKey.isPressed) move.y--; if (k.wKey.isPressed || k.upArrowKey.isPressed) move.y++;
            }
            if (pad != null && pad.leftStick.ReadValue().magnitude > .25f) move = pad.leftStick.ReadValue();
            return Vector2.ClampMagnitude(move, 1);
        }

        Vector2 ReadPlayInput()
        {
            var k = Keyboard.current; var pad = Gamepad.current; var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && !hud.PointerOverUi) Click(mouse.position.ReadValue());
            if (k != null && (k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) || pad != null && pad.buttonSouth.wasPressedThisFrame)
            {
                var who = shift.Nearest(); if (who != null) { shift.target = null; shift.manager.path.Clear(); shift.manager.Face(who.pos); OpenTalk(who); return Vector2.zero; }
            }
            if (k != null && k.qKey.wasPressedThisFrame || pad != null && pad.rightShoulder.wasPressedThisFrame) UseLook();
            if (k != null && (k.escapeKey.wasPressedThisFrame || k.pKey.wasPressedThisFrame) || pad != null && pad.startButton.wasPressedThisFrame) { Pause(); return Vector2.zero; }
            return ReadMove();
        }

        void ReadMenuInput()
        {
            var k = Keyboard.current; var pad = Gamepad.current;
            if (mode == Mode.Talking)
            {
                if (k != null)
                {
                    if (k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame) Choose(0); else if (k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame) Choose(1);
                    else if (k.digit3Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame) Choose(2); else if (k.escapeKey.wasPressedThisFrame) EndTalk();
                }
                if (pad != null && mode == Mode.Talking) { if (pad.buttonWest.wasPressedThisFrame) Choose(0); else if (pad.buttonNorth.wasPressedThisFrame) Choose(1); else if (pad.buttonEast.wasPressedThisFrame) Choose(2); }
            }
            else if (mode == Mode.Paused && (k != null && (k.escapeKey.wasPressedThisFrame || k.pKey.wasPressedThisFrame) || pad != null && pad.startButton.wasPressedThisFrame)) Resume();
        }

        /// <summary>Click a person to go and talk to them, or click the floor to walk there.</summary>
        void Click(Vector2 screen)
        {
            Walker best = null; float near = Screen.height * .055f;
            foreach (var w in shift.crew.Cast<Walker>().Concat(shift.guests).Where(shift.CanTalkTo))
                foreach (float h in new[] { .5f, 1.1f, 1.9f }) { float d = Vector2.Distance(screen, cam.WorldToScreenPoint(Models.At(w.pos, h))); if (d < near) { near = d; best = w; } }
            if (best != null) { shift.WalkToTalk(best); sfx.Play("tap"); return; }
            var ray = cam.ScreenPointToRay(screen); if (ray.direction.y >= 0) return;
            shift.WalkTo(Models.FromWorld(ray.GetPoint(-ray.origin.y / ray.direction.y)));
        }

        string PromptText()
        {
            var who = shift.Nearest();
            if (who is Guest) return "E   Talk to the customer";
            if (who is Employee e) return e.problem != null ? "E   Deal with " + e.name : "E   Check in on " + e.name;
            var trouble = shift.crew.FirstOrDefault(x => x.problem != null);
            return shift.FirstEver && shift.talks < 2 && trouble != null ? $"{trouble.name} is off track. Click them, or walk over." : null;
        }

        void HandleEvents()
        {
            var news = shift.events.ToArray(); shift.events.Clear();      // talking to someone can add more events
            bool over = false, glow = mode == Mode.Playing && day == Forest.PortalDay && shift.DayProgress >= Forest.PortalAt; Walker arrived = null;
            foreach (var ev in news)
                switch (ev.kind)
                {
                    case ShiftEvent.Kind.Slacking: sfx.Play("slack", .8f); break;
                    case ShiftEvent.Kind.Fixed: sfx.Play("good"); break;
                    case ShiftEvent.Kind.Missed: sfx.Play("bad"); break;
                    case ShiftEvent.Kind.CheckIn: sfx.Play("tap"); break;
                    case ShiftEvent.Kind.Look: sfx.Play("look"); hud.Banner("The Look", 1.1f); break;
                    case ShiftEvent.Kind.Ordered: sfx.Play("cash", .6f); break;
                    case ShiftEvent.Kind.FoodReady: sfx.Play("bell", .6f); break;
                    case ShiftEvent.Kind.Complaint: sfx.Play("complaint"); hud.Banner("\u201cManager!\u201d", 1.6f); break;
                    case ShiftEvent.Kind.StormOut: sfx.Play("storm"); break;
                    case ShiftEvent.Kind.Review: hud.AddReview(ev.review); break;
                    case ShiftEvent.Kind.Rush: sfx.Play("rush"); hud.Banner("Rush!"); break;
                    case ShiftEvent.Kind.Closing: hud.Banner("Doors closed. Finish up!", 2.6f); break;
                    case ShiftEvent.Kind.Arrived: arrived = ev.who; break;
                    case ShiftEvent.Kind.Over: over = true; break;
                }
            if (glow) { hud.CloseCard(); talkingTo = null; SetMode(Mode.Elsewhere); adventure.OpenDoor(shift, week, perks); return; }
            if (over) { hud.CloseCard(); EndDay(); }
            else if (arrived != null && mode == Mode.Playing) OpenTalk(arrived);
        }

        /// <summary>Frames the whole restaurant on any screen shape, or moves in close while customising.</summary>
        void AimCamera(float blend)
        {
            var look = new Vector3(0, 0, .75f); var from = new Vector3(0, 18.6f, -18f); float fov = 25.5f;
            if (mode == Mode.Title) { look.x = -2.6f; from.x = -2.6f; }
            if (mode == Mode.Customising) { look = view.Manager.transform.position + new Vector3(.55f, .85f, 0); from = look + new Vector3(0, 1.7f, -5.6f); view.Manager.transform.rotation = Quaternion.Euler(0, 180, 0); shift.manager.path.Clear(); shift.target = null; shift.manager.facing = Facing.Down; shift.manager.moving = false; }
            else if (cam.aspect < 1.77f) fov = 2 * Mathf.Atan(Mathf.Tan(fov * .5f * Mathf.Deg2Rad) * 1.77f / cam.aspect) * Mathf.Rad2Deg;
            if (blend >= 1) { camAt = from; camTurn = Quaternion.LookRotation(look - from); cam.fieldOfView = fov; }
            camAt = Vector3.Lerp(camAt, from, blend); camTurn = Quaternion.Slerp(camTurn, Quaternion.LookRotation(look - from), blend); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, blend);
            cam.transform.SetPositionAndRotation(camAt, camTurn);
        }

        // ---- saving ----

        void NewWeek(int w) { day = 0; week = w; totalCash = 0; rating = 4; perks.Clear(); forest = 0; ears = view.Ears = false; Save(); }

        void Save()
        {
            PlayerPrefs.SetInt("day", day); PlayerPrefs.SetInt("week", week); PlayerPrefs.SetInt("cash", totalCash); PlayerPrefs.SetFloat("rating", rating); PlayerPrefs.SetInt("forest", forest); PlayerPrefs.SetInt("ears", ears ? 1 : 0);
            PlayerPrefs.SetString("perks", string.Join(",", perks)); PlayerPrefs.Save();
        }
        void SaveLook() { PlayerPrefs.SetString("look", JsonUtility.ToJson(config.manager)); PlayerPrefs.Save(); }

        void LoadSave()
        {
            day = Mathf.Clamp(PlayerPrefs.GetInt("day", 0), 0, Content.Days.Length - 1); week = PlayerPrefs.GetInt("week", 0); totalCash = PlayerPrefs.GetInt("cash", 0); rating = PlayerPrefs.GetFloat("rating", 4); forest = PlayerPrefs.GetInt("forest", 0); ears = PlayerPrefs.GetInt("ears", 0) == 1; if (day != Forest.PortalDay) forest = 0;
            perks = PlayerPrefs.GetString("perks", "").Split(',').Where(p => p != "").ToList();
            if (PlayerPrefs.HasKey("name")) config.managerName = PlayerPrefs.GetString("name");
            if (PlayerPrefs.HasKey("look")) JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString("look"), config.manager);
        }
    }
}
