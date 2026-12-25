using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ManagerOnDuty
{
    /// <summary>Draws a Quest: the clearing, the elf, the goblins, and everything flying between them.</summary>
    public class ForestView : MonoBehaviour
    {
        const float Size = 1 / Floor.UnitsPerMetre;
        static readonly string[] GoblinSkins = { "#7fb04f", "#6b9c46", "#8fb85a", "#9bbf5a", "#5f9a55" };
        static readonly Color Leaf = Ui.Hex("#c8ff8a"), Violet = Ui.Hex("#c79bff"), Tomato = Ui.Hex("#ff6a4a"), Gold = Ui.Hex("#ffd45a");

        public Character Elf { get; private set; }
        /// <summary>The manager as she was, for the moment she lands.</summary>
        public Character Before { get; private set; }

        // Set these to pose her by hand during a scene. pose = null hands her back to the fight.
        public string Pose; public float Height, Yaw = 180, Whirl; public bool Hidden;
        public static readonly Vector3 Away = Vector3.down * 60;

        /// <summary>How hard the camera is shaking.</summary>
        public float Shake { get; private set; }

        class Spark { public Transform body; public Vector3 at, go; public float age, life, size, fall; }
        class Pool { public readonly List<Transform> all = new List<Transform>(); public int used; }

        GameConfig config; Quest quest; Transform cast, swirl, fire; Light portalLight, fireLight;
        readonly Dictionary<Foe, Character> goblins = new Dictionary<Foe, Character>();
        readonly Dictionary<string, Pool> pools = new Dictionary<string, Pool>();
        readonly List<Spark> sparks = new List<Spark>(); readonly List<Vector4> fireflies = new List<Vector4>();
        Vector3 was; float heading, glaring;

        public void Build(GameConfig config)
        {
            this.config = config;
            var land = Models.Spawn("Forest", transform).transform; land.rotation = Quaternion.Euler(0, 180, 0);
            var keep = new HashSet<string> { "Ground", "Trees", "Bushes", "Scenery", "PortalFrame", "PortalRunes" };
            if (land.childCount > 0) foreach (Transform t in land.GetChild(0)) if (!keep.Contains(t.name)) t.gameObject.SetActive(false);
            swirl = Models.Item("Swirl", transform, 1, "Forest").transform; swirl.position = Models.At(Glade.Portal, 1.28f);
            fire = Models.Item("Fire", transform, 1.25f, "Forest").transform; fire.position = Models.At(846, 606, .15f);
            portalLight = Lamp("#a86bff", Models.At(Glade.Portal.x, Glade.Portal.y + 75, 1.6f), 8); fireLight = Lamp("#ff9a4a", Models.At(846, 606, 1.1f), 6);
            cast = new GameObject("People").transform; cast.SetParent(transform, false);
            for (int i = 0; i < 18; i++) fireflies.Add(new Vector4(Random.Range(-7.5f, 7.5f), Random.Range(.5f, 2.4f), Random.Range(-4.5f, 5.5f), Random.value * 9));
        }

        Light Lamp(string colour, Vector3 at, float range)
        {
            var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(transform, false); l.transform.position = at;
            l.type = LightType.Point; l.range = range; l.color = Ui.Hex(colour); l.shadows = LightShadows.None; return l;
        }

        /// <summary>Clears the clearing and starts drawing a new fight.</summary>
        public void Open(Quest quest)
        {
            this.quest = quest; foreach (Transform c in cast) Destroy(c.gameObject);
            goblins.Clear(); foreach (var s in sparks) Destroy(s.body.gameObject); sparks.Clear();
            Elf = Character.Create(cast, "Elf", "Elf"); Elf.DressAsElf(config.manager);
            Before = Character.Create(cast, "Manager"); Before.Dress(config.manager, Ui.Hex("#34405e"), "Manager_Outfit", "Headset"); Before.Hold("Clipboard"); Before.Stand(Away, 180, true);
            Pose = null; Hidden = false; Height = Whirl = Shake = glaring = 0; Yaw = heading = 180; was = Models.At(quest.elf.pos);
            Elf.Stand(was, 180, true);
        }

        static float YawOf(Pt way) => Mathf.Atan2(way.x, -way.y) * Mathf.Rad2Deg;
        public Vector3 HeadOf(Walker w) => w is Foe f ? Models.At(f.pos, 1.5f * Forest.Of(f.kind).size + (f.doing == FoeDoing.Dizzy ? .3f : .05f)) : Models.At(w.pos, 1.95f + Height);

        public void Jolt(float amount) => Shake = Mathf.Max(Shake, amount);
        public void Glare(float seconds) => glaring = seconds;

        // ---- little things ----

        /// <summary>A copy of a Forest.fbx part to use for this frame only.</summary>
        Transform Next(string part, Vector3 at, float scale = 1, string set = "Forest")
        {
            if (!pools.TryGetValue(part, out var p)) pools[part] = p = new Pool();
            if (p.used == p.all.Count) p.all.Add(Models.Item(part, transform, 1, set).transform);
            var t = p.all[p.used++]; if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
            t.position = at; t.localScale = Vector3.one * scale; return t;
        }
        /// <summary>The same, pointing along the ground.</summary>
        Transform Next(string part, Vector3 at, float yaw, Vector3 scale) { var t = Next(part, at); t.rotation = Quaternion.Euler(0, yaw, 0); t.localScale = scale; return t; }

        public void Burst(Pt at, float height, string part, int count, Color? colour = null, float speed = 3, float size = 1, float life = .5f, float fall = 6)
        {
            var from = Models.At(at, height);
            for (int i = 0; i < count; i++)
            {
                var body = Models.Item(part, transform, size, "Forest").transform; var way = Random.onUnitSphere; way.y = Mathf.Abs(way.y);
                if (colour != null) foreach (var r in body.GetComponentsInChildren<Renderer>()) Models.Light(r, colour.Value);
                sparks.Add(new Spark { body = body, at = from, go = way * speed * Random.Range(.5f, 1.2f), life = life * Random.Range(.7f, 1.2f), size = size * Random.Range(.6f, 1.2f), fall = fall });
            }
        }
        public void LeafBurst(Pt at, float height, int count = 10) => Burst(at, height, "Spark", count, Leaf, 3.4f, .7f);
        public void VioletBurst(Pt at, float height, int count = 14) => Burst(at, height, "Spark", count, Violet, 4, .8f, .7f, 2);

        /// <summary>Turns a hit, a blink or a stomp into something to look at.</summary>
        public void React(QuestEvent e)
        {
            switch (e.kind)
            {
                case QuestEvent.Kind.Hit: Burst(e.at, 1, "Spark", e.amount > 30 ? 9 : 5, Gold, 3.2f, .5f, .35f); break;
                case QuestEvent.Kind.Beaten: Burst(e.at, .6f, "Puff", 9, null, 2.4f, 1.1f, .6f, 0); Burst(e.at, .8f, "Star", 5, null, 3.4f, .9f, .8f); break;
                case QuestEvent.Kind.Hurt: Burst(e.at, 1.1f, "Spark", 8, Tomato, 3, .6f); Jolt(.16f); break;
                case QuestEvent.Kind.Blocked: Burst(e.at, 1.1f, "Spark", 7, Gold, 3, .5f, .3f); break;
                case QuestEvent.Kind.SentBack: LeafBurst(e.at, 1.1f, 14); Jolt(.05f); break;
                case QuestEvent.Kind.Blink: LeafBurst(e.at, .8f, 12); break;
                case QuestEvent.Kind.Slam: Burst(e.at, .1f, "Puff", 16, null, 4.4f, 1.2f, .5f, 2); Jolt(.22f); break;
                case QuestEvent.Kind.Bonk: Burst(e.at, 1.2f, "Star", 7, null, 3, 1, .8f); Jolt(.08f); break;
                case QuestEvent.Kind.Healed: Burst(e.at, 1, "Spark", 12, Leaf, 2, .7f, .8f, -2); break;
                case QuestEvent.Kind.Look: glaring = 1; Burst(e.at, 1.5f, "Spark", 26, Violet, 7, .6f, .5f, 0); break;
            }
        }

        // ---- every frame ----

        void LateUpdate()
        {
            if (quest == null) return;
            foreach (var p in pools.Values) p.used = 0;
            float dt = Time.deltaTime, t = Time.time; Shake = Mathf.MoveTowards(Shake, 0, dt * .6f); glaring -= dt;
            swirl.localRotation = Quaternion.Euler(0, 180, 0) * Quaternion.Euler(0, 0, t * 70); swirl.localScale = Vector3.one * (1 + Mathf.Sin(t * 2.4f) * .02f);
            portalLight.intensity = 7 + Mathf.Sin(t * 2.4f) * 1.5f; fireLight.intensity = 5 + Mathf.PerlinNoise(t * 7, 0) * 4;
            fire.localScale = new Vector3(1.25f, 1.1f + Mathf.PerlinNoise(t * 6, 3) * .45f, 1.25f);
            ShowElf();
            foreach (var f in quest.foes) ShowGoblin(f);
            foreach (var gone in goblins.Keys.Where(f => !quest.foes.Contains(f)).ToList()) { Destroy(goblins[gone].gameObject); goblins.Remove(gone); }
            ShowThings(t); MoveSparks(dt);
            foreach (var p in pools.Values) for (int i = p.used; i < p.all.Count; i++) if (p.all[i].gameObject.activeSelf) p.all[i].gameObject.SetActive(false);
        }

        void ShowElf()
        {
            var e = quest.elf; var at = Models.At(e.pos); var moved = at - was; was = at;
            if (Whirl > 0)                                              // magic spiralling around her
                for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8 * 3 + Time.time * 6, h = (i / 16f + Time.time * .5f) % 1; Next("Spark", at + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (1.1f - h * .5f) + Vector3.up * (h * 2.4f + Height), Whirl * .42f); }
            if (Pose != null) { Elf.Stand(Hidden ? Away : at + Vector3.up * Height, Yaw); Elf.Feel(Mood.Happy); Elf.Play(Pose, Pose != "Faint", .25f); Hands(false, false); return; }

            bool drawing = e.draw > 0, lost = quest.result == QuestResult.Lost;
            if (moved.sqrMagnitude > 1e-6f) heading = Mathf.Atan2(moved.x, moved.z) * Mathf.Rad2Deg;
            Elf.Stand(at, e.moving && !drawing && !e.Guarding ? heading : YawOf(e.aim)); Hands(e.Guarding, drawing);
            Elf.Feel(lost ? Mood.Asleep : e.sinceHurt < .3f ? Mood.Sad : glaring > 0 ? Mood.Angry : quest.result == QuestResult.Won || e.hp > e.maxHp * .4f ? Mood.Happy : Mood.Flat);
            if (lost) Elf.Play("Faint", false);
            else if (quest.result == QuestResult.Won) Elf.Play("Win");
            else if (e.Blinking) Elf.Play("Blink", true, .04f);
            else if (e.sinceHurt < .25f) Elf.Play("Hurt", false, .05f);
            else if (e.Guarding) Elf.Play("Guard", true, .06f);
            else if (drawing && e.moving) Elf.Play("DrawWalk", true, .1f);
            else if (drawing) Elf.Scrub("Draw", e.draw);
            else if (e.moving) Elf.Play("Run", true, .1f, 1.15f);
            else if (e.sinceShot < .3f) Elf.Play("Loose", false, .04f);
            else Elf.Play(glaring > 0 ? "Look" : "Idle");
            if (lost) return;

            Next("AimRing", Models.At(e.pos, .015f), .42f);
            if (drawing)                                                // dots along the shot
                for (int i = 0; i < 9; i++)
                {
                    var p = new Pt(e.pos.x + e.aim.x * (62 + i * 44), e.pos.y + e.aim.y * (62 + i * 44));
                    if (Glade.Inside(p) && !Glade.StopsArrow(p)) Next("Spark", Models.At(p, .12f), (e.draw >= 1 ? .85f : .2f + .4f * e.draw) * (1 - i * .07f));
                }
            if (e.Guarding) Next("Shield", at, YawOf(e.aim), Vector3.one * (e.guardAge < Forest.GuardPerfect ? 1.12f : 1));
        }

        void Hands(bool guarding, bool drawing) { Elf.Show("Clipboard_Hand", guarding); Elf.Show("Clipboard_Belt", !guarding); Elf.Show("Nocked", drawing); }

        void ShowGoblin(Foe f)
        {
            if (!goblins.TryGetValue(f, out var c)) { goblins[f] = c = Character.Create(cast, f.kind + " " + f.id); Dress(f, c); c.Stand(Models.At(f.pos), YawOf(f.aim), true); }
            float size = Forest.Of(f.kind).size, punch = Mathf.Clamp01(1 - f.sinceHit / .16f) * .16f, fade = f.Up ? 1 : Mathf.Clamp01((f.length - f.clock) / .3f);
            c.transform.localScale = new Vector3(1 + punch, 1 - punch * .6f, 1 + punch) * (size * Mathf.Max(.01f, fade));
            c.Stand(Models.At(f.pos), YawOf(f.aim));
            bool throws = f.blow == Blow.Throw || f.blow == Blow.Volley, slams = f.blow == Blow.Slam, charges = f.blow == Blow.Charge, busy = f.doing == FoeDoing.Winding;
            c.Hold(f.kind == FoeKind.Critic || throws && busy ? (f.doing == FoeDoing.Striking || f.doing == FoeDoing.Resting && f.Progress < .5f ? null : "Tomato") : f.kind == FoeKind.Regular ? "Club" : null);
            c.Feel(!f.Up ? Mood.Asleep : f.doing == FoeDoing.Dizzy ? f.line != null && f.lineGood ? Mood.Happy : Mood.Flat : Mood.Angry);
            switch (f.doing)
            {
                case FoeDoing.Winding: if (charges) c.Play("Angry", true, .1f, 2); else c.Play(slams ? "BothUp" : "ClubUp", true, .14f); break;
                case FoeDoing.Striking: if (charges) c.Play("Charge", true, .06f, 1.3f); else c.Play(slams ? "BothDown" : "ClubDown", false, .04f); break;
                case FoeDoing.Dizzy: c.Play("Dizzy"); break;
                case FoeDoing.Complaining: c.Play("Angry"); break;
                case FoeDoing.Beaten: c.Play("Topple", false, .05f); break;
                case FoeDoing.Resting: if (f.moving) c.Play("Walk"); else if (f.Progress > .4f) c.Play("Idle"); break;
                default: c.Play(f.moving ? "Walk" : "Idle"); break;
            }
            if (f.doing == FoeDoing.Dizzy)
                for (int i = 0; i < 3; i++) { float a = Time.time * 4 + i * 2.1f; Next("Star", Models.At(f.pos, 1.55f * size) + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * .32f * size, size); }
            if (busy) Warn(f, throws, charges, size);
        }

        /// <summary>Marks on the grass that say what is about to happen, and where.</summary>
        void Warn(Foe f, bool throws, bool charges, float size)
        {
            float yaw = YawOf(f.aim), p = f.Progress; var at = Models.At(f.pos, .03f);
            if (throws)
                foreach (float off in f.blow == Blow.Volley ? new[] { -17f, 0, 17f } : new[] { 0f })
                    Next("WarnArrow", at + Quaternion.Euler(0, yaw + off, 0) * Vector3.forward * (.6f * size + p * .5f), yaw + off, Vector3.one * (.5f + .4f * p));
            else if (charges)
            {
                const float reach = 6.2f; Next("WarnLane", at, yaw, new Vector3((f.Radius + 20) * 2 * Size, 1, reach));
                for (int i = 0; i < 6; i++) if (i / 6f < p) Next("WarnArrow", at + Quaternion.Euler(0, yaw, 0) * Vector3.forward * (.8f + i * .95f), yaw, Vector3.one * .9f);
            }
            else { float r = Forest.Of(f.blow).reach * Size; Next("WarnRing", at, r); Next("WarnRing", at, r * Mathf.Max(.15f, p)); }
        }

        void Dress(Foe f, Character c)
        {
            var r = new System.Random(f.lookSeed); string Pick(params string[] a) => a[r.Next(a.Length)];
            string skin = f.kind == FoeKind.Chief ? "#5f8f45" : Pick(GoblinSkins); var hair = r.Next(3) switch { 0 => Hair.Spiky, 1 => Hair.Buzz, _ => Hair.Bald };
            var look = new Look(hair, Pick("#2b2024", "#5a3322", "#7a3a2a"), skin, skin);
            if (f.kind == FoeKind.Critic) { look.glasses = true; look.hair = Hair.Bald; }
            if (f.kind == FoeKind.Complainer) { look.hair = Hair.Karen; look.hairColor = Ui.Hex("#e3c27a"); }
            if (f.kind == FoeKind.Chief) { look.hair = Hair.Bald; c.DressAsGoblin(look, "Crown", "Tie"); } else c.DressAsGoblin(look);
        }

        void ShowThings(float t)
        {
            foreach (var m in quest.missiles)
            {
                float yaw = Mathf.Atan2(m.vel.x, -m.vel.y) * Mathf.Rad2Deg;
                if (m.arrow) Next("Arrow", Models.At(m.pos, Mathf.Lerp(1.4f, .95f, m.age * 5)), yaw, Vector3.one * 1.1f);
                else { var body = Next("Tomato", Models.At(m.pos, .95f), 1.5f); body.rotation = Quaternion.Euler(t * 500, yaw, 0); }
            }
            foreach (var d in quest.treats)
            {
                float pop = Mathf.Clamp01(d.age * 4); var body = Next(d.dish.id, Models.At(d.pos, .12f + Mathf.Abs(Mathf.Sin(t * 2.5f)) * .12f), 1.7f * pop, "Food"); body.rotation = Quaternion.Euler(0, 180 + t * 60, 0);
                Next("AimRing", Models.At(d.pos, .015f), .34f * pop);
            }
            foreach (var f in fireflies) Next("Spark", new Vector3(f.x + Mathf.Sin(t * .5f + f.w) * .8f, f.y + Mathf.Sin(t * .9f + f.w * 2) * .4f, f.z + Mathf.Cos(t * .4f + f.w) * .8f), .22f + .16f * Mathf.Sin(t * 3 + f.w * 5));
        }

        void MoveSparks(float dt)
        {
            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                var s = sparks[i]; s.age += dt; if (s.age >= s.life) { Destroy(s.body.gameObject); sparks.RemoveAt(i); continue; }
                s.go += Vector3.down * s.fall * dt; s.at += s.go * dt; if (s.at.y < .04f) { s.at.y = .04f; s.go.y *= -.4f; }
                s.body.position = s.at; s.body.localScale = Vector3.one * (s.size * (1 - s.age / s.life));
            }
        }
    }
}
