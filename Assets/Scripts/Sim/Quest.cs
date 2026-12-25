using System;
using System.Collections.Generic;
using System.Linq;

namespace ManagerOnDuty
{
    public enum FoeDoing { Arriving, Closing, Winding, Striking, Resting, Dizzy, Complaining, Beaten }
    public enum QuestResult { Running, Won, Lost }

    /// <summary>What the player is holding down this frame. aim is a direction; without one she picks a target herself.</summary>
    public struct QuestInput { public float moveX, moveY; public Pt aim; public bool aimed, draw, blink, guard, look; }

    public class Elf : Walker
    {
        public float hp, maxHp;
        public float draw, nock;                        // 0..1 how far the bow is drawn; seconds until the next arrow is on the string
        public Pt aim = new Pt(0, 1);                   // the way she faces, length 1
        public float blinkTime, blinkWait, guardTime, guardAge, guardWait, lookWait;
        public float safe, sinceShot = 9, sinceHurt = 9;
        internal Pt dash, shove;
        public bool Blinking => blinkTime > 0;
        public bool Guarding => guardTime > 0;
    }

    public class Foe : Walker
    {
        public int id, lookSeed;
        public FoeKind kind;
        public FoeDoing doing = FoeDoing.Arriving;
        public Blow blow;
        public float hp, maxHp, clock, length = 1;      // clock runs up to length within whatever it is doing
        public Pt aim = new Pt(0, 1), vel;
        public float sinceHit = 9;
        public Complaint complaint;
        internal Pt shove; internal bool landed, spoke; internal int turn, grudges, rage; internal float swerve;
        public float Progress => Math.Min(1, clock / length);
        public float Radius => 24 * Forest.Of(kind).size;
        public bool Up => doing != FoeDoing.Beaten;
    }

    /// <summary>An arrow or a tomato.</summary>
    public class Missile { public Pt pos, vel; public bool arrow, mine; public float power, age; public Foe from; internal List<Foe> hit = new List<Foe>(); }
    public class Treat { public Pt pos; public Dish dish; public float age; }

    public class QuestEvent
    {
        public enum Kind { Loosed, Hit, Beaten, Hurt, Blocked, SentBack, Blink, Guard, Look, Warning, Threw, Charged, Slam, Bonk, Healed, Complaint, Fixed, Missed, Review, Wave, Cleared, Over }
        public Kind kind; public Walker who; public Pt at; public float amount; public Review review;
    }

    /// <summary>The fight in the forest: a bow, a clipboard, and goblins with opinions. Like Shift, it has no Unity code in it.</summary>
    public class Quest
    {
        public readonly Elf elf = new Elf { pos = Glade.Start };
        public readonly List<Foe> foes = new List<Foe>();
        public readonly List<Missile> missiles = new List<Missile>();
        public readonly List<Treat> treats = new List<Treat>();
        public readonly List<QuestEvent> events = new List<QuestEvent>();
        public readonly int week;
        public int wave, gold, beaten, retries;
        public float time, hurtTaken;
        public QuestResult result = QuestResult.Running;

        readonly List<string> perks; readonly Random rng;
        readonly Queue<FoeKind> coming = new Queue<FoeKind>();
        readonly List<Review> reviews; readonly List<Complaint> complaints;
        float breather = 1.2f, nextFoe, ending; bool waveOn; int nextId = 1, lastPath;
        QuestInput was;

        public Quest(IEnumerable<string> perks, int week, int wave, int seed)
        {
            this.perks = perks.ToList(); this.week = week; this.wave = wave; rng = new Random(seed);
            elf.hp = elf.maxHp = (float)Math.Round(Forest.Health * Pow(1.18f, "mints"));
            reviews = Forest.Reviews.OrderBy(_ => rng.Next()).ToList();
            complaints = Forest.Complaints.OrderBy(_ => rng.Next()).ToList();
        }

        public Wave Wave => Forest.Waves[Math.Min(wave, Forest.Waves.Length - 1)];
        public Foe Chief => foes.FirstOrDefault(f => f.kind == FoeKind.Chief && f.Up);
        public Foe Complaining => foes.FirstOrDefault(f => f.doing == FoeDoing.Complaining);
        public float BlinkRecharge => Forest.BlinkWait * Pow(.85f, "cams");
        public float GuardRecharge => Forest.GuardWait;
        public float LookRecharge => Forest.LookWait * Pow(.7f, "glare");
        public float WaveProgress => waveOn ? 1 - (coming.Count + foes.Count(f => f.Up)) / (float)Wave.foes.Length : 0;
        public float Stars => Math.Max(2, Math.Min(5, 5 - hurtTaken / 60f - retries * .5f));

        // ---- small helpers ----

        float Rand() => (float)rng.NextDouble();
        T Pick<T>(IReadOnlyList<T> list) => list[rng.Next(list.Count)];
        float Pow(float each, string perk) => (float)Math.Pow(each, perks.Count(p => p == perk));
        void Tell(QuestEvent.Kind kind, Walker who, Pt at, float amount = 0, Review review = null) => events.Add(new QuestEvent { kind = kind, who = who, at = at, amount = amount, review = review });

        static Pt Way(Pt a, Pt b) { float d = Math.Max(.001f, Pt.Dist(a, b)); return new Pt((b.x - a.x) / d, (b.y - a.y) / d); }
        static Pt Add(Pt a, Pt way, float far) => new Pt(a.x + way.x * far, a.y + way.y * far);
        static float Between(Pt a, Pt b) => (float)(Math.Acos(Math.Max(-1, Math.Min(1, a.x * b.x + a.y * b.y))) * 180 / Math.PI);
        static Pt Turn(Pt a, float degrees) { double r = degrees * Math.PI / 180, c = Math.Cos(r), s = Math.Sin(r); return new Pt((float)(a.x * c - a.y * s), (float)(a.x * s + a.y * c)); }
        /// <summary>How close the line a-b passes to p.</summary>
        static float Pass(Pt a, Pt b, Pt p)
        {
            float dx = b.x - a.x, dy = b.y - a.y, l = dx * dx + dy * dy, t = l < .001f ? 0 : Math.Max(0, Math.Min(1, ((p.x - a.x) * dx + (p.y - a.y) * dy) / l));
            return Pt.Dist(p, new Pt(a.x + dx * t, a.y + dy * t));
        }

        // ---- one step ----

        public void Step(float dt, QuestInput input = default)
        {
            if (result != QuestResult.Running) return;
            elf.TickSpeech(dt); foreach (var f in foes) f.TickSpeech(dt);
            if (Complaining != null) return;                                   // everyone stops to listen
            time += dt;
            StepElf(input, dt); was = input;
            foreach (var f in foes.ToArray()) StepFoe(f, dt);
            StepMissiles(dt); StepTreats(dt);
            if (result == QuestResult.Running) StepWave(dt);
        }

        void Finish(QuestResult how) { if (result == QuestResult.Running) { result = how; Tell(QuestEvent.Kind.Over, elf, elf.pos); } }

        // ---- the elf ----

        void StepElf(QuestInput i, float dt)
        {
            var e = elf;
            float Down(float v) => Math.Max(0, v - dt);
            e.blinkWait = Down(e.blinkWait); e.guardWait = Down(e.guardWait); e.lookWait = Down(e.lookWait); e.safe = Down(e.safe); e.nock = Down(e.nock); e.guardTime = Down(e.guardTime);
            e.guardAge += dt; e.sinceShot += dt; e.sinceHurt += dt;

            float n = (float)Math.Sqrt(i.moveX * i.moveX + i.moveY * i.moveY); bool steering = n > .1f;
            var go = steering ? new Pt(i.moveX / n, i.moveY / n) : e.path.Count > 0 ? Way(e.pos, e.path[0]) : new Pt(0, 0);
            if (steering) e.path.Clear();
            bool walking = steering || e.path.Count > 0;

            if (i.look && !was.look) Look();
            if (i.blink && !was.blink && e.blinkWait <= 0)
            {
                e.dash = walking ? go : new Pt(-e.aim.x, -e.aim.y);            // standing still, she hops back
                e.blinkTime = Forest.BlinkTime; e.blinkWait = BlinkRecharge; e.path.Clear(); Tell(QuestEvent.Kind.Blink, e, e.pos);
            }
            if (i.guard && !was.guard && e.guardWait <= 0)
            {
                e.guardTime = Forest.GuardTime * Pow(1.25f, "signs"); e.guardAge = 0; e.guardWait = GuardRecharge; e.draw = 0; Tell(QuestEvent.Kind.Guard, e, e.pos);
            }

            var target = i.aimed ? null : Target(walking ? go : e.aim);
            if (i.aimed) e.aim = i.aim;
            else if (target != null && (i.draw || e.draw > 0 || e.Guarding)) e.aim = Way(e.pos, target.pos);
            else if (walking) e.aim = go;

            if (e.Blinking)
            {
                e.blinkTime -= dt; e.pos = Add(e.pos, e.dash, Forest.BlinkFar / Forest.BlinkTime * dt); Glade.Hold(ref e.pos, 16); e.moving = true;
                return;
            }

            if (i.draw && !e.Guarding && e.nock <= 0) e.draw = Math.Min(1, e.draw + dt / Forest.DrawTime * Pow(1.12f, "brew"));
            else if (e.draw > 0) { if (e.draw >= Forest.WeakestDraw && !e.Guarding) Loose(i.aimed ? 6 : 14); e.draw = 0; }

            float speed = Forest.Speed * Pow(1.18f, "shoes") * (e.Guarding ? Forest.GuardSpeed : e.draw > 0 ? Forest.DrawnSpeed : 1);
            var before = e.pos;
            if (walking)
            {
                float far = speed * dt * (steering ? Math.Min(1, n) : 1);
                if (!steering && Pt.Dist(e.pos, e.path[0]) <= far) { e.pos = e.path[0]; e.path.Clear(); } else e.pos = Add(e.pos, go, far);
            }
            e.pos = Add(e.pos, e.shove, dt); float fade = (float)Math.Exp(-9 * dt); e.shove = new Pt(e.shove.x * fade, e.shove.y * fade);
            Glade.Hold(ref e.pos, 16);
            float moved = Pt.Dist(before, e.pos); e.moving = walking && moved > speed * dt * .2f;
            if (!steering && e.path.Count > 0 && moved < speed * dt * .15f) e.path.Clear();        // walked into a tree
        }

        public void WalkTo(Pt p) { Glade.Hold(ref p, 18); elf.path = new List<Pt> { p }; }

        /// <summary>Who she shoots when the player hasn't pointed at anyone: near, and roughly where she's looking.</summary>
        Foe Target(Pt way) => foes.Where(f => f.Up && f.landed).OrderBy(f => Pt.Dist(f.pos, elf.pos) * (1.5f - .5f * (Way(elf.pos, f.pos).x * way.x + Way(elf.pos, f.pos).y * way.y))).FirstOrDefault();

        void Loose(float help)
        {
            float power = elf.draw, speed = Forest.ArrowSpeed * (.55f + .45f * power); var way = elf.aim; float best = help;
            foreach (var f in foes)                                             // bend a shot that would just miss, and lead a runner
            {
                if (!f.Up) continue;
                float t = Pt.Dist(f.pos, elf.pos) / speed; var ideal = Way(elf.pos, new Pt(f.pos.x + f.vel.x * t, f.pos.y + f.vel.y * t)); float off = Between(elf.aim, ideal);
                if (off < best) { best = off; way = ideal; }
            }
            missiles.Add(new Missile { arrow = true, mine = true, power = power, pos = Add(elf.pos, way, 26), vel = new Pt(way.x * speed, way.y * speed) });
            elf.nock = Forest.NockTime; elf.sinceShot = 0; Tell(QuestEvent.Kind.Loosed, elf, elf.pos, power);
        }

        void Look()
        {
            if (elf.lookWait > 0) return;
            elf.lookWait = LookRecharge; Tell(QuestEvent.Kind.Look, elf, elf.pos);
            missiles.RemoveAll(m => !m.mine);
            foreach (var f in foes) if (f.Up && f.doing != FoeDoing.Complaining) Daze(f, Forest.LookTime);
        }

        /// <summary>True if the clipboard is up and facing that way.</summary>
        bool Blocks(Pt from) => elf.Guarding && Between(elf.aim, Way(elf.pos, from)) < Forest.GuardBend;
        bool Perfect => elf.guardAge < Forest.GuardPerfect;

        void HurtElf(float amount, Foe by)
        {
            if (elf.Blinking || elf.safe > 0 || result != QuestResult.Running) return;
            if (Blocks(by.pos)) { Tell(QuestEvent.Kind.Blocked, elf, elf.pos); Daze(by, by.blow == Blow.Charge ? 3.2f : Perfect ? 2.6f : 1.2f); return; }
            Take(amount, by.pos);
        }

        void Take(float amount, Pt from)
        {
            amount *= Pow(.85f, "basket");
            elf.hp = Math.Max(0, elf.hp - amount); hurtTaken += amount; elf.safe = .55f; elf.sinceHurt = 0; elf.draw = 0;
            var way = Way(from, elf.pos); elf.shove = new Pt(way.x * 420, way.y * 420);
            Tell(QuestEvent.Kind.Hurt, elf, elf.pos, amount);
            if (elf.hp <= 0) Finish(QuestResult.Lost);
        }

        // ---- the goblins ----

        static void Do(Foe f, FoeDoing what, float length) { f.doing = what; f.clock = 0; f.length = Math.Max(.01f, length); }

        void Daze(Foe f, float seconds)
        {
            if (!f.Up || f.doing == FoeDoing.Complaining) return;
            seconds *= Pow(1.5f, "book") * (f.kind == FoeKind.Chief ? .6f : 1);
            if (f.doing == FoeDoing.Dizzy && f.length - f.clock > seconds) return;
            Do(f, FoeDoing.Dizzy, seconds);
        }

        void StepFoe(Foe f, float dt)
        {
            f.clock += dt; f.sinceHit += dt; f.moving = false; var before = f.pos; var plan = Forest.Of(f.kind); var blow = Forest.Of(f.blow);
            float quick = (float)Math.Pow(.94, week) * (float)Math.Pow(.85, f.rage), far = Pt.Dist(f.pos, elf.pos); var to = Way(f.pos, elf.pos);
            switch (f.doing)
            {
                case FoeDoing.Arriving:
                    f.aim = Way(f.pos, Glade.Middle); f.pos = Add(f.pos, f.aim, plan.speed * 1.5f * dt); f.moving = true;
                    if (!f.spoke && f.clock > .5f) { f.spoke = true; if (f.kind != FoeKind.Regular || Rand() < .6f) f.Say(Pick(plan.says), 2.4f, f.kind == FoeKind.Regular); }
                    if (Glade.Inside(f.pos, 40)) { f.landed = true; Do(f, FoeDoing.Closing, 1); }
                    break;
                case FoeDoing.Closing: f.aim = to; Close(f, plan, far, quick, dt); break;
                case FoeDoing.Winding:
                    if (f.Progress < .55f) f.aim = to;                          // after that it has committed
                    if (f.clock >= f.length) Strike(f, blow);
                    break;
                case FoeDoing.Striking:
                    if (f.blow == Blow.Charge && Charge(f, blow, dt)) break;
                    if (f.clock >= f.length) Do(f, FoeDoing.Resting, blow.rest * quick);
                    break;
                case FoeDoing.Resting:
                    if (f.kind == FoeKind.Critic && far < 240) { f.aim = to; Move(f, new Pt(-to.x, -to.y), plan.speed * .8f, dt); }
                    if (f.clock >= f.length) Do(f, FoeDoing.Closing, 1);
                    break;
                case FoeDoing.Dizzy: if (f.clock >= f.length) Do(f, FoeDoing.Closing, 1); break;
                case FoeDoing.Beaten: if (f.clock >= f.length) foes.Remove(f); break;
            }
            if (f.Up)
            {
                f.pos = Add(f.pos, f.shove, dt); float fade = (float)Math.Exp(-8 * dt); f.shove = new Pt(f.shove.x * fade, f.shove.y * fade);
                foreach (var o in foes)                                         // no standing inside each other
                {
                    if (o == f || !o.Up || o.doing == FoeDoing.Striking && o.blow == Blow.Charge) continue;
                    float d = Pt.Dist(f.pos, o.pos), least = f.Radius + o.Radius + 6;
                    if (d < least) f.pos = Add(f.pos, Way(o.pos, f.pos), (least - d) * Math.Min(1, 6 * dt) * (f.kind == FoeKind.Chief ? .2f : 1));
                }
                Glade.Hold(ref f.pos, f.Radius, f.landed);
            }
            f.vel = new Pt((f.pos.x - before.x) / dt, (f.pos.y - before.y) / dt);
        }

        void Move(Foe f, Pt way, float speed, float dt)
        {
            foreach (var s in Glade.Solid)                                      // walk around the scenery instead of into it
            {
                var mid = new Pt(s[0], s[1]); float d = Pt.Dist(f.pos, mid); var at = Way(f.pos, mid);
                if (d > s[2] + f.Radius + 34 || at.x * way.x + at.y * way.y < .3f) continue;
                float side = at.x * way.y - at.y * way.x >= 0 ? 1 : -1; way = new Pt(-at.y * side, at.x * side);
            }
            f.pos = Add(f.pos, way, speed * dt); f.moving = true;
        }

        void Close(Foe f, FoePlan plan, float far, float quick, float dt)
        {
            // Only so many swing at once, so there is always a way out.
            int busy = foes.Count(o => o != f && o.Up && o.kind != FoeKind.Critic && (o.doing == FoeDoing.Winding || o.doing == FoeDoing.Striking));
            f.blow = f.kind == FoeKind.Regular ? Blow.Club : f.kind == FoeKind.Critic ? Blow.Throw
                   : f.kind == FoeKind.Complainer ? (far < 95 ? Blow.Club : Blow.Charge)
                   : f.turn % 3 == 1 ? Blow.Volley : f.turn % 3 == 2 && far > 170 ? Blow.Charge : Blow.Slam;
            var blow = Forest.Of(f.blow); float start = f.blow == Blow.Club ? blow.reach * .8f : f.blow == Blow.Slam ? blow.reach * .7f : blow.reach;
            bool clear = Glade.Clear(f.pos, elf.pos);
            if (far < start && f.clock > .25f && busy < 2 && clear)
            {
                f.turn++; Do(f, FoeDoing.Winding, blow.wind * quick); Tell(QuestEvent.Kind.Warning, f, f.pos);
                if (f.kind == FoeKind.Chief && f.turn % 3 == 0 || f.kind == FoeKind.Complainer && Rand() < .5f) f.Say(Pick(plan.says), 2, false);
                return;
            }
            var to = Way(f.pos, elf.pos); f.swerve += dt * (.8f + f.id % 3 * .3f);
            bool wait = busy >= 2 && far < 170;                                 // circles until it's its turn
            var way = wait ? Turn(to, f.id % 2 == 0 ? 95 : -95) : Turn(to, (float)Math.Sin(f.swerve * 2 + f.id) * Math.Min(28, far * .08f));
            if (!clear) way = Turn(to, f.id % 2 == 0 ? 60 : -60);                // steps out from behind the boulder
            else if (f.kind == FoeKind.Critic && far < blow.reach * .7f) way = new Pt(-to.x, -to.y);
            Move(f, way, plan.speed * (wait ? .7f : 1) * (1 + .15f * f.rage), dt);
        }

        void Strike(Foe f, BlowPlan blow)
        {
            Do(f, FoeDoing.Striking, blow.strike);
            float far = Pt.Dist(f.pos, elf.pos);
            switch (f.blow)
            {
                case Blow.Club: if (far < blow.reach && Between(f.aim, Way(f.pos, elf.pos)) < 70) HurtElf(blow.hurt, f); break;
                case Blow.Slam: Tell(QuestEvent.Kind.Slam, f, f.pos, blow.reach); if (far < blow.reach) HurtElf(blow.hurt, f); break;
                case Blow.Throw: Throw(f, 0); break;
                case Blow.Volley: foreach (float a in new[] { -17f, 0, 17f }) Throw(f, a); break;
                case Blow.Charge: Tell(QuestEvent.Kind.Charged, f, f.pos); break;
            }
        }

        void Throw(Foe f, float off)
        {
            var way = Turn(f.aim, off); missiles.Add(new Missile { from = f, pos = Add(f.pos, way, f.Radius + 8), vel = new Pt(way.x * Forest.ThrowSpeed, way.y * Forest.ThrowSpeed), power = Forest.Of(f.blow).hurt });
            if (off == 0) Tell(QuestEvent.Kind.Threw, f, f.pos);
        }

        /// <summary>Runs in a straight line. True once it has hit something.</summary>
        bool Charge(Foe f, BlowPlan blow, float dt)
        {
            var was = f.pos; f.pos = Add(f.pos, f.aim, 620 * dt); f.moving = true;
            if (Pass(was, f.pos, elf.pos) < f.Radius + 20 && !elf.Blinking)
            {
                Do(f, FoeDoing.Resting, blow.rest); f.pos = Add(elf.pos, f.aim, -(f.Radius + 22)); HurtElf(blow.hurt, f); return true;
            }
            var held = f.pos;
            if (!Glade.Hold(ref held, f.Radius)) return false;
            f.pos = held; Tell(QuestEvent.Kind.Bonk, f, f.pos); Daze(f, 2); return true;    // ran into a tree
        }

        void HitFoe(Foe f, float amount, Pt way, float push)
        {
            if (!f.Up || f.doing == FoeDoing.Complaining) return;
            if (f.doing == FoeDoing.Dizzy) amount *= Forest.DizzyBonus;
            f.hp -= amount; f.sinceHit = 0; if (f.kind == FoeKind.Chief) push *= .2f;
            f.shove = new Pt(way.x * push, way.y * push); Tell(QuestEvent.Kind.Hit, f, f.pos, amount);
            if (f.kind == FoeKind.Chief && f.grudges < 3 && f.hp <= f.maxHp * (.75f - .25f * f.grudges)) { Complain(f); return; }
            if (f.hp <= 0) { Beat(f); return; }
            if (f.kind != FoeKind.Chief && f.doing == FoeDoing.Winding && f.blow != Blow.Charge) Do(f, FoeDoing.Resting, .35f);   // a hit spoils the swing
        }

        void Beat(Foe f)
        {
            f.hp = 0; f.line = null; Do(f, FoeDoing.Beaten, 1.3f); beaten++; gold += Forest.Of(f.kind).gold;
            Tell(QuestEvent.Kind.Beaten, f, f.pos, Forest.Of(f.kind).gold);
            var r = f.kind == FoeKind.Chief ? Forest.ChiefReview : reviews[beaten % reviews.Count]; Tell(QuestEvent.Kind.Review, f, f.pos, 0, r);
            if (f.kind == FoeKind.Chief) { coming.Clear(); missiles.RemoveAll(m => !m.mine); foreach (var o in foes.Where(o => o.Up).ToList()) Beat(o); }
            else if (Rand() < .16f) Drop(f.pos);
        }

        // ---- the chief's complaints, answered just like a customer's ----

        void Complain(Foe f)
        {
            f.hp = Math.Max(1, f.maxHp * (.75f - .25f * f.grudges)); f.complaint = complaints[f.grudges % complaints.Count]; f.grudges++; f.shove = new Pt(0, 0); f.aim = Way(f.pos, elf.pos);
            Do(f, FoeDoing.Complaining, 1); missiles.Clear(); elf.draw = 0; Tell(QuestEvent.Kind.Complaint, f, f.pos);
        }

        public bool Solve(Foe f, GuestFix tried)
        {
            if (f.doing != FoeDoing.Complaining) return false;
            bool ok = f.complaint.fix == tried; f.complaint = null; Do(f, FoeDoing.Closing, 1);
            if (tried == GuestFix.Comp) gold -= Content.CompCost;
            f.Say(Pick(ok ? Forest.ChiefHappy : Forest.ChiefAngry), 2.6f, ok);
            if (ok) Daze(f, 7); else { f.rage++; coming.Enqueue(FoeKind.Regular); coming.Enqueue(FoeKind.Regular); nextFoe = .3f; }
            Tell(ok ? QuestEvent.Kind.Fixed : QuestEvent.Kind.Missed, f, f.pos);
            return ok;
        }

        // ---- things in the air and on the grass ----

        void StepMissiles(float dt)
        {
            foreach (var m in missiles.ToArray())
            {
                if (result != QuestResult.Running || Complaining != null) return;
                var from = m.pos; m.pos = new Pt(m.pos.x + m.vel.x * dt, m.pos.y + m.vel.y * dt); m.age += dt;
                if (m.age > 2.6f || Glade.StopsArrow(m.pos)) { missiles.Remove(m); continue; }
                if (m.mine) Fly(m, from); else Splat(m, from);
            }
        }

        void Fly(Missile m, Pt from)
        {
            var way = Way(from, m.pos);
            foreach (var f in foes.Where(f => f.Up && !m.hit.Contains(f)).OrderBy(f => Pt.Dist(f.pos, from)).ToList())
            {
                if (Pass(from, m.pos, f.pos) > f.Radius + 10) continue;
                m.hit.Add(f);
                float hurt = m.arrow ? Forest.ArrowLeast + (Forest.ArrowMost - Forest.ArrowLeast) * (float)Math.Pow(m.power, 1.4) : 34;
                HitFoe(f, hurt * (m.hit.Count > 1 ? .7f : 1), way, 90 + 170 * m.power);
                if (!m.arrow || m.power < 1 || f.kind == FoeKind.Chief) { missiles.Remove(m); return; }   // a full draw goes straight through
            }
        }

        void Splat(Missile m, Pt from)
        {
            if (elf.Blinking || Pass(from, m.pos, elf.pos) > 26) return;
            if (Blocks(from))
            {
                if (!Perfect) { missiles.Remove(m); Tell(QuestEvent.Kind.Blocked, elf, elf.pos); return; }
                var back = Way(elf.pos, m.from != null && m.from.Up ? m.from.pos : from); m.mine = true; m.age = 0; m.pos = Add(elf.pos, back, 30); m.vel = new Pt(back.x * Forest.ThrowSpeed * 1.9f, back.y * Forest.ThrowSpeed * 1.9f);
                Tell(QuestEvent.Kind.SentBack, elf, elf.pos); return;
            }
            missiles.Remove(m); if (elf.safe <= 0) Take(m.power, from);
        }

        void Drop(Pt at) { Glade.Hold(ref at, 24); treats.Add(new Treat { pos = at, dish = Pick(Content.Dishes) }); }

        void StepTreats(float dt)
        {
            foreach (var t in treats.ToArray())
            {
                t.age += dt;
                if (t.age < .4f || elf.hp >= elf.maxHp || Pt.Dist(t.pos, elf.pos) > 40) continue;
                treats.Remove(t); elf.hp = Math.Min(elf.maxHp, elf.hp + Forest.TreatHeals); Tell(QuestEvent.Kind.Healed, elf, elf.pos, Forest.TreatHeals);
            }
        }

        // ---- waves ----

        void StepWave(float dt)
        {
            if (wave >= Forest.Waves.Length) { if ((ending += dt) > 2.2f) Finish(QuestResult.Won); return; }
            if (!waveOn)
            {
                if ((breather -= dt) > 0) return;
                waveOn = true; nextFoe = .4f; coming.Clear(); foreach (var k in Wave.foes) coming.Enqueue(k);
                Tell(QuestEvent.Kind.Wave, null, Glade.Middle, wave);
            }
            nextFoe -= dt; int up = foes.Count(f => f.Up);
            if (coming.Count > 0) { if (nextFoe <= 0 && (up < Wave.crowd || Chief != null && up < Wave.crowd + 1)) { Arrive(coming.Dequeue()); nextFoe = Wave.gap; } return; }
            if (up > 0) return;
            waveOn = false; breather = 3.2f; wave++;
            if (wave < Forest.Waves.Length) { Drop(new Pt(500 + Rand() * 120, 430)); if (elf.hp < elf.maxHp * .5f) Drop(new Pt(500 + Rand() * 120, 500)); }
            Tell(QuestEvent.Kind.Cleared, null, Glade.Middle, wave);
        }

        void Arrive(FoeKind kind)
        {
            lastPath = (lastPath + 1 + rng.Next(Glade.Paths.Length - 1)) % Glade.Paths.Length; if (kind == FoeKind.Chief) lastPath = 2;
            var p = Glade.Paths[lastPath]; float hp = Forest.Of(kind).hp * (1 + .15f * week);
            foes.Add(new Foe { id = nextId++, kind = kind, pos = new Pt(p.x + (Rand() - .5f) * 60, p.y + (Rand() - .5f) * 60), hp = hp, maxHp = hp, lookSeed = rng.Next(), swerve = Rand() * 6 });
        }
    }
}
