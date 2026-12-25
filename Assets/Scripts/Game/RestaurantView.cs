using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace ManagerOnDuty
{
    /// <summary>Draws a Shift: puts every person, plate and ticket where the simulation says they are.</summary>
    public class RestaurantView : MonoBehaviour
    {
        static readonly Hair[] GuestHair = { Hair.Short, Hair.Long, Hair.Bob, Hair.Curly, Hair.Ponytail, Hair.Bun, Hair.Spiky, Hair.Buzz, Hair.Bald };
        static readonly string[] GuestHairColours = { "#221a24", "#4a2a1e", "#8a5a2b", "#c9822f", "#e3c27a", "#9a9aa6", "#b03a48" };
        static readonly string[] GuestSkins = { "#f3cba8", "#e8b48c", "#c98f66", "#a56c46", "#8f5a3c", "#6d4330" };
        static readonly string[] GuestShirts = { "#3a6ea5", "#7a4fa0", "#d96c8a", "#2f8f83", "#e07b39", "#5b6472", "#f2f0ea", "#a8324a" };
        static readonly string[] GuestPants = { "#34405e", "#4a3a34", "#5b5f6b" };

        public Character Manager { get; private set; }
        Shift shift; GameConfig config;
        readonly Dictionary<Walker, Character> people = new Dictionary<Walker, Character>();
        readonly Dictionary<object, GameObject> plates = new Dictionary<object, GameObject>();
        readonly List<GameObject> tickets = new List<GameObject>();
        readonly Light[][] roomLights = new Light[2][];
        readonly float[] glow = { 1, 1 };
        Transform cast, ring; Text sign;
        float managerActing;

        /// <summary>She has pointed ears now. Nobody will say anything.</summary>
        public bool Ears;
        /// <summary>Something else is moving the manager, so leave her alone.</summary>
        public bool ManagerTaken;
        GameObject doorGlow; Light doorLight; float haunted;
        public static Vector3 WalkInDoor => Models.At(1028, 150, 1.05f);

        public void Build(GameConfig config)
        {
            this.config = config;
            Models.Spawn("Restaurant", transform).transform.rotation = Quaternion.Euler(0, 180, 0);
            cast = new GameObject("People").transform; cast.SetParent(transform, false);
            ring = Models.Item("Ring", transform).transform;
            foreach (Room room in new[] { Room.Front, Room.Kitchen })
                roomLights[(int)room] = new[] { -5.2f, 0, 5.2f }.Select(x => MakeLight(room, x)).ToArray();
            BuildSign();
            // Soft daylight, so the lamps in the room she's in do most of the work.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(.58f, .57f, .62f);
            if (RenderSettings.sun) RenderSettings.sun.intensity = .55f;
        }

        Light MakeLight(Room room, float x)
        {
            var l = new GameObject(room + " light").AddComponent<Light>(); l.transform.SetParent(transform, false);
            l.type = LightType.Point; l.range = 11; l.color = Ui.Hex("#ffe2b0"); l.shadows = LightShadows.None;
            l.transform.position = new Vector3(x, 4, room == Room.Kitchen ? 2.6f : -2.4f);
            return l;
        }

        void BuildSign()
        {
            var go = new GameObject("Sign", typeof(Canvas)); go.transform.SetParent(transform, false);
            go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)go.transform; rt.sizeDelta = new Vector2(500, 74); rt.localScale = Vector3.one * .01f; rt.position = new Vector3(0, 3.2f, 4.5f);
            sign = Ui.Label(rt, "", 60, Ui.Paper, TextAnchor.MiddleCenter, Ui.Title); Ui.Fill(sign.rectTransform);
            sign.resizeTextForBestFit = true; sign.resizeTextMinSize = 20; sign.resizeTextMaxSize = 62; sign.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        /// <summary>Clears the floor and sets up a new day.</summary>
        public void Open(Shift shift)
        {
            this.shift = shift; ManagerTaken = false; Haunt(false);
            foreach (Transform c in cast) Destroy(c.gameObject);
            people.Clear(); plates.Clear();
            Manager = Character.Create(cast, "Manager"); people[shift.manager] = Manager; DressManager();
            Manager.Follow(shift.manager, true);
            foreach (var e in shift.crew)
            {
                var c = people[e] = Character.Create(cast, e.name); bool kitchen = e.room == Room.Kitchen;
                c.Dress(config.Find(e.id).look, Ui.Hex(kitchen ? "#3a3d4a" : "#34405e"), kitchen ? "Apron_Dark" : "Apron_Red", kitchen ? "Hat_Chef" : "Hat_Visor");
                c.Follow(e, true);
            }
            glow[0] = glow[1] = 1; managerActing = 0;
        }

        public void DressManager()
        {
            sign.text = config.restaurantName;
            Manager.Dress(config.manager, Ui.Hex("#34405e"), "Manager_Outfit", "Headset"); Manager.Show("Ears_Elf", Ears);
        }

        /// <summary>Makes the walk-in glow and the lights misbehave.</summary>
        public void Haunt(bool on)
        {
            haunted = on ? 1 : 0;
            if (on && !doorGlow)
            {
                doorGlow = Models.Item("DoorGlow", transform, 1, "Forest"); doorGlow.transform.position = WalkInDoor;
                doorLight = new GameObject("Walk-in light").AddComponent<Light>(); doorLight.transform.SetParent(doorGlow.transform, false); doorLight.transform.position = WalkInDoor + new Vector3(0, .3f, -.9f);
                doorLight.type = LightType.Point; doorLight.range = 9; doorLight.color = Ui.Hex("#a86bff"); doorLight.shadows = LightShadows.None;
            }
            if (doorGlow) doorGlow.SetActive(on);
        }

        /// <summary>The manager points at someone for a moment.</summary>
        public void Gesture(float seconds) => managerActing = seconds;

        public Vector3 HeadOf(Walker w) => Models.At(w.pos, w is Guest g && (g.state == GuestState.Waiting || g.state == GuestState.Eating) ? 1.55f : 1.62f);

        void LateUpdate()
        {
            if (shift == null) return;
            ShowManager();
            foreach (var e in shift.crew) ShowEmployee(e, people[e]);
            ShowGuests();
            ShowFood();
            float power = 1;
            if (haunted > 0)
            {
                float t = Time.time; power = Mathf.PerlinNoise(t * 9, 0) > .55f ? .8f : .12f;
                doorLight.intensity = 9 + Mathf.Sin(t * 5) * 3; doorGlow.transform.localScale = Vector3.one * (1 + Mathf.Sin(t * 5) * .015f);
            }
            for (int r = 0; r < 2; r++)        // the room she isn't watching goes a little dark
            {
                glow[r] = Mathf.MoveTowards(glow[r], (int)shift.ManagerRoom == r ? 1 : 0, Time.unscaledDeltaTime * 2.5f);
                foreach (var l in roomLights[r]) l.intensity = Mathf.Lerp(.4f, 6, glow[r]) * power;
            }
        }

        static void Stare(Walker w, Character c, bool sitting)
        {
            w.Face(new Pt(1028, 144)); w.moving = false; c.Follow(w); c.Hold(null); c.Feel(Mood.Flat); c.Play(sitting ? "Sit" : "Idle");
        }

        void ShowManager()
        {
            if (ManagerTaken) return;
            var m = shift.manager; Manager.Follow(m); Manager.Hold("Clipboard");
            managerActing -= Time.deltaTime;
            Manager.Play(m.moving ? "ClipboardWalk" : managerActing > 0 ? "Point" : "Clipboard");
            ring.position = Models.At(m.pos, .01f); ring.localScale = Vector3.one * (1 + Mathf.Sin(Time.unscaledTime * 4) * .05f);
        }

        void ShowEmployee(Employee e, Character c)
        {
            if (shift.frozen) { Stare(e, c, false); return; }
            c.Follow(e); string p = e.problem?.id;
            c.Hold(p == "phone" ? "Phone" : p == "snack" ? "Snack" : e.carrying != null ? "Tray" : e.role == Role.Cook && e.working ? "Spatula" : null);
            if (e.problem != null)
            {
                c.Play(e.problem.anim);
                c.Feel(e.problem.anim == "Sleep" ? Mood.Asleep : e.problem.anim == "Sad" ? Mood.Sad : e.problem.anim == "Confused" ? Mood.Flat : Mood.Happy);
                if (e.partner != null) { e.Face(e.partner.pos); }
                return;
            }
            if (e.role != Role.Server) e.facing = Facing.Down;
            c.Feel(e.focus < 30 && e.lockedIn <= 0 ? Mood.Flat : Mood.Happy);
            c.Play(e.moving ? (e.carrying != null ? "CarryWalk" : "Walk") : e.carrying != null ? "Carry" : e.working && e.role != Role.Server ? "Work" : "Idle");
        }

        void ShowGuests()
        {
            foreach (var g in shift.guests)
            {
                if (!people.TryGetValue(g, out var c))
                {
                    people[g] = c = Character.Create(cast, "Customer " + g.id); DressGuest(g, c); c.Follow(g, true);
                }
                bool seated = g.state == GuestState.Waiting || g.state == GuestState.Eating;
                if (shift.frozen) { if (seated) { c.Feel(Mood.Flat); c.Play("Sit"); } else Stare(g, c, false); continue; }
                c.Follow(g);
                bool fed = g.state == GuestState.Eating, cross = !fed && (g.patience < .33f || g.state == GuestState.Complaining || g.stormedOut);
                c.Feel(cross ? Mood.Angry : fed || g.patience > .6f ? Mood.Happy : Mood.Flat);
                c.Play(g.moving ? "Walk" : fed ? "Eat" : g.state == GuestState.Waiting ? "Sit" : cross ? "Angry" : "Idle");
            }
            foreach (var gone in people.Keys.OfType<Guest>().Where(g => !shift.guests.Contains(g)).ToList()) { Destroy(people[gone].gameObject); people.Remove(gone); }
        }

        static void DressGuest(Guest g, Character c)
        {
            var r = new System.Random(g.lookSeed); T Pick<T>(T[] a) => a[r.Next(a.Length)];
            var look = new Look(Pick(GuestHair), Pick(GuestHairColours), Pick(GuestSkins), Pick(GuestShirts), r.Next(6) == 0);
            if (g.wantsManager) { look.hair = Hair.Karen; look.hairColor = Ui.Hex("#e3c27a"); look.shirt = Ui.Hex("#d96c8a"); }
            c.Dress(look, Ui.Hex(Pick(GuestPants)));
        }

        void ShowFood()
        {
            var seen = new HashSet<object>(); int onPass = 0, waiting = 0;
            foreach (var t in shift.tickets)
            {
                if (t.stage == TicketStage.Ready) Plate(t, t.guest.dish.id, Models.At(662 + onPass++ % 6 * 34, 382, .93f), 1.2f);
                else if (t.stage == TicketStage.Carried && t.by != null) { var s = people[t.by].transform; Plate(t, t.guest.dish.id, s.position + s.right * .25f + Vector3.up * .74f + s.forward * .42f, 1.05f); }
                else waiting++;
            }
            foreach (var g in shift.guests)
                if (g.state == GuestState.Eating) Plate(g, g.dish.id, Models.At(g.pos.x - g.seat.side * 46, g.pos.y, .765f), 1.3f);
            foreach (var old in plates.Keys.Where(k => !seen.Contains(k)).ToList()) { Destroy(plates[old]); plates.Remove(old); }

            while (tickets.Count < Mathf.Min(waiting, 14))      // order slips lined up on the half wall
            {
                var slip = Models.Item("Ticket", transform, 1.15f); slip.transform.position = Models.At(205 + tickets.Count * 31, 378, .905f); tickets.Add(slip);
            }
            for (int i = 0; i < tickets.Count; i++) tickets[i].SetActive(i < waiting);

            void Plate(object key, string dish, Vector3 at, float scale)
            {
                seen.Add(key);
                if (!plates.TryGetValue(key, out var p)) plates[key] = p = Models.Item(dish, cast, scale);
                p.transform.position = at;
            }
        }
    }
}
