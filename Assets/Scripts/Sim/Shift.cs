using System;
using System.Collections.Generic;
using System.Linq;

namespace ManagerOnDuty
{
    public enum Facing { Down, Up, Left, Right }
    public enum GuestState { Queue, Complaining, ToSeat, Waiting, Eating, Leaving }
    public enum TicketStage { Cook, Prep, Ready, Carried }
    public enum ShiftResult { Running, Survived, Closed }

    /// <summary>Anyone who walks around.</summary>
    public class Walker
    {
        public Pt pos;
        public Facing facing = Facing.Down;
        public bool moving;
        public List<Pt> path = new List<Pt>();
        public string line; public float lineTime; public bool lineGood;   // speech over their head

        public void Say(string text, float seconds, bool good) { line = text; lineTime = seconds; lineGood = good; }
        public void TickSpeech(float dt) { if (line != null && (lineTime -= dt) <= 0) line = null; }

        public void Face(Pt p)
        {
            float dx = p.x - pos.x, dy = p.y - pos.y;
            facing = Math.Abs(dx) > Math.Abs(dy) ? (dx < 0 ? Facing.Left : Facing.Right) : dy < 0 ? Facing.Up : Facing.Down;
        }

        /// <summary>Follows the path. True once there is nowhere left to go.</summary>
        public bool Walk(float speed, float dt)
        {
            float left = speed * dt; moving = false;
            while (path.Count > 0 && left > 0)
            {
                var p = path[0]; float d = Pt.Dist(pos, p);
                if (d > .5f) { Face(p); moving = true; }
                if (d <= left) { pos = p; path.RemoveAt(0); left -= d; }
                else { pos.x += (p.x - pos.x) / d * left; pos.y += (p.y - pos.y) / d * left; left = 0; }
            }
            return path.Count == 0;
        }
    }

    public class Employee : Walker
    {
        public string id, name;
        public Role role;
        public Room room;
        public Pt home, talkSpot;
        public float focus = 100;       // 0..100, hits 0 = stops working properly
        public float lockedIn;          // seconds of guaranteed focus after a good talk
        public float checkInWait;
        public Problem problem; public string problemLine, lastProblem; public float problemTime; public Employee partner;
        public Ticket ticket;
        public bool working;
        public Dish carrying;
        internal float wobble = 1;
        internal enum Errand { Idle, ToPass, ToTable, Home }
        internal Errand errand;
    }

    public class Guest : Walker
    {
        public int id;
        public GuestState state = GuestState.Queue;
        public float patience = 1;      // 1..0, hits 0 = storms out
        public float ordering;          // 0..1 at the register
        public Dish dish;
        public bool wantsManager, stormedOut;
        public Complaint complaint;
        public Seat seat;
        public int stars;
        public int lookSeed;
        internal Line queue; internal int slot; internal float eatTime; internal string blame;
    }

    public class Seat { public Pt pos; public int side; public Guest guest; }
    public class Line { public Employee cashier; public List<Guest> guests = new List<Guest>(); }
    public class Ticket { public Guest guest; public TicketStage stage; public float progress; public Employee by; }
    public class Review { public int stars; public string text; }

    /// <summary>Something that just happened, for sound, pop-ups and reviews.</summary>
    public class ShiftEvent
    {
        public enum Kind { Slacking, Fixed, Missed, CheckIn, Look, Ordered, FoodReady, Served, Cash, Complaint, StormOut, Review, Rush, Closing, Over, Arrived }
        public Kind kind; public Walker who; public int amount; public Review review;
    }

    /// <summary>One day at the restaurant: order, cook, prep, serve, and everyone who gets distracted along the way. Has no Unity code in it.</summary>
    public class Shift
    {
        public const int LineMax = 4;
        public readonly int dayIndex, week;
        public readonly DayPlan day;
        public readonly List<string> perks;
        public readonly Walker manager = new Walker { pos = new Pt(850, 315) };
        public readonly List<Employee> crew = new List<Employee>();
        public readonly List<Guest> guests = new List<Guest>();
        public readonly List<Ticket> tickets = new List<Ticket>();
        public readonly List<Seat> seats = new List<Seat>();
        public readonly List<ShiftEvent> events = new List<ShiftEvent>();
        public Walker target;           // who the manager is walking over to
        public float time, rating, lookWait, rushTime;
        public int cash, served, lost, talks, goodTalks;
        public bool closing;
        public ShiftResult result = ShiftResult.Running;
        public Review best, worst;

        readonly List<Line> lines = new List<Line>();
        readonly Queue<float> rushes;
        readonly Random rng;
        float nextGuest = 1.5f, grace, repath;
        int nextId = 1;

        static readonly Dictionary<string, (Role role, Pt home, Pt talk)> Stations = new Dictionary<string, (Role, Pt, Pt)>
        {
            ["cashier1"] = (Role.Cashier, new Pt(430, 490), new Pt(484, 462)),
            ["cashier2"] = (Role.Cashier, new Pt(600, 490), new Pt(654, 462)),
            ["cook1"] = (Role.Cook, new Pt(310, 172), new Pt(310, 312)),
            ["cook2"] = (Role.Cook, new Pt(500, 172), new Pt(500, 312)),
            ["prep1"] = (Role.Prep, new Pt(745, 172), new Pt(745, 312)),
            ["server1"] = (Role.Server, new Pt(860, 470), new Pt(860, 470)),
        };

        public Shift(int dayIndex, int week, IEnumerable<string> perks, float rating, Func<string, string> nameOf, int seed)
        {
            this.dayIndex = dayIndex; this.week = week; this.rating = rating;
            this.perks = perks.ToList(); day = Content.Days[dayIndex]; rng = new Random(seed);
            rushes = new Queue<float>(day.rushes);
            foreach (var id in day.crew)
            {
                var s = Stations[id];
                var e = new Employee { id = id, name = nameOf(id), role = s.role, room = s.role == Role.Cook || s.role == Role.Prep ? Room.Kitchen : Room.Front,
                    home = s.home, talkSpot = s.talk, pos = s.home, focus = 55 + crew.Count * 37 % 42, wobble = .85f + Rand() * .3f };
                crew.Add(e);
                if (e.role == Role.Cashier) lines.Add(new Line { cashier = e });
            }
            foreach (var t in Floor.Tables) foreach (int side in new[] { -1, 1 })
                seats.Add(new Seat { pos = new Pt(t.x + side * Floor.SeatOffset, t.y), side = side });
            if (FirstEver) { crew[0].focus = 22; crew[1].focus = 78; crew[2].focus = 96; crew[3].focus = 88; }   // ease in, cashier first
        }

        public bool FirstEver => dayIndex == 0 && week == 0;
        public bool CanLook => !FirstEver;
        public float LookRecharge => 34 * Pow(.7f, "glare");
        public Room ManagerRoom => Floor.RoomAt(manager.pos.y);
        public float DayProgress => Math.Min(1, time / day.length);
        float Hold => day.hold * (float)Math.Pow(.9, week);
        float GuestGap => day.guestGap * (float)Math.Pow(.93, week);

        float Rand() => (float)rng.NextDouble();
        T Pick<T>(IReadOnlyList<T> list) => list[rng.Next(list.Count)];
        float Pow(float each, string perk) => (float)Math.Pow(each, perks.Count(p => p == perk));
        void Tell(ShiftEvent.Kind kind, Walker who = null, int amount = 0, Review review = null) =>
            events.Add(new ShiftEvent { kind = kind, who = who, amount = amount, review = review });

        /// <summary>Advances the restaurant. moveX/moveY steer the manager directly (y is down).</summary>
        /// <summary>Everyone has stopped to stare at something. Only the manager can move.</summary>
        public bool frozen;

        public void Step(float dt, float moveX = 0, float moveY = 0)
        {
            if (result != ShiftResult.Running) return;
            if (frozen) { StepManager(dt, moveX, moveY); foreach (var e in crew) e.TickSpeech(dt); foreach (var g in guests) g.TickSpeech(dt); return; }
            time += dt;
            StepManager(dt, moveX, moveY);
            lookWait = Math.Max(0, lookWait - dt);
            foreach (var e in crew) StepFocus(e, dt);
            foreach (var l in lines) StepRegister(l, dt);
            foreach (var e in crew) if (e.room == Room.Kitchen) StepKitchen(e, dt); else if (e.role == Role.Server) StepServer(e, dt);
            foreach (var g in guests.ToArray()) StepGuest(g, dt);
            StepDoor(dt);
            if (rating < 2f && served + lost >= 4) Finish(ShiftResult.Closed);
        }

        void Finish(ShiftResult how) { if (result == ShiftResult.Running) { result = how; Tell(ShiftEvent.Kind.Over); } }

        // ---- the manager ----

        void StepManager(float dt, float mx, float my)
        {
            manager.TickSpeech(dt);
            float speed = 215 * Pow(1.18f, "shoes");
            if (mx != 0 || my != 0)
            {
                manager.path.Clear(); target = null;
                float n = (float)Math.Sqrt(mx * mx + my * my), k = speed * dt / Math.Max(1, n);
                var was = manager.pos;
                if (!Floor.Blocked(was.x + mx * k, was.y, 12)) manager.pos.x += mx * k;
                if (!Floor.Blocked(manager.pos.x, was.y + my * k, 12)) manager.pos.y += my * k;
                manager.moving = Pt.Dist(was, manager.pos) > .01f;
                manager.Face(new Pt(manager.pos.x + mx * 10, manager.pos.y + my * 10));
                return;
            }
            if (target != null && !CanTalkTo(target)) { target = null; manager.path.Clear(); }
            if (target != null)
            {
                var spot = TalkSpot(target);
                if (InReach(target) && (target is Employee { role: Role.Server } || manager.path.Count == 0 && repath <= 0 || Pt.Dist(manager.pos, spot) < 36))
                {
                    var who = target; target = null; manager.path.Clear(); manager.moving = false; manager.Face(who.pos);
                    Tell(ShiftEvent.Kind.Arrived, who);
                    return;
                }
                repath -= dt;
                if (manager.path.Count == 0 || target.moving && repath <= 0) { manager.path = Floor.Path(manager.pos, spot); repath = .35f; }
            }
            manager.Walk(speed, dt);
        }

        public void WalkTo(Pt p) { target = null; manager.path = Floor.Path(manager.pos, p); }
        public void WalkToTalk(Walker who) { if (CanTalkTo(who)) { target = who; manager.path.Clear(); repath = 0; } }

        public bool CanTalkTo(Walker who) => who is Employee || who is Guest { state: GuestState.Complaining };

        Pt TalkSpot(Walker who)
        {
            if (who is Employee e)
                return e.role != Role.Server ? e.talkSpot : new Pt(e.pos.x + (manager.pos.x < e.pos.x ? -50 : 50), e.pos.y + 4);
            return manager.pos.y < 560 ? new Pt(who.pos.x + 54, 478) : new Pt(who.pos.x + 54, who.pos.y + 6);
        }

        public bool InReach(Walker who) =>
            Floor.RoomAt(who.pos.y) == ManagerRoom && Pt.Dist(manager.pos, who.pos) < (who is Guest ? 172 : 146);

        /// <summary>The most useful person to talk to from where the manager stands, or null.</summary>
        public Walker Nearest()
        {
            Walker found = null; float bestScore = 9;
            foreach (var who in crew.Cast<Walker>().Concat(guests))
            {
                if (!CanTalkTo(who) || !InReach(who)) continue;
                var e = who as Employee;
                float score = Pt.Dist(manager.pos, who.pos) / 200 + (e == null ? 1 : e.problem != null ? 0 : e.checkInWait > 0 || e.focus > 85 ? 9 : 2);
                if (score < bestScore) { bestScore = score; found = who; }
            }
            return found;
        }

        /// <summary>A quick word before anything goes wrong.</summary>
        public bool CheckIn(Employee e)
        {
            if (e.problem != null || e.checkInWait > 0) return false;
            e.focus = Math.Min(100, e.focus + 25); e.checkInWait = 12;
            e.Say(Pick(Content.CheckIns), 1.6f, true);
            Tell(ShiftEvent.Kind.CheckIn, e);
            return true;
        }

        public bool Solve(Employee e, Fix tried)
        {
            if (e.problem == null) return false;
            bool ok = e.problem.fix == tried;
            talks++; if (ok) goodTalks++;
            e.Say(Pick(Content.Reply(e.problem.fix, tried)), 2.4f, ok);
            foreach (var p in new[] { e, e.partner })
            {
                if (p == null) continue;
                p.problem = null; p.focus = ok ? 100 : 30; p.checkInWait = ok ? 9 : 4;
                p.lockedIn = ok ? 8 * Pow(1.5f, "book") : 0;
            }
            if (e.partner != null) e.partner.partner = null;
            e.partner = null;
            Tell(ok ? ShiftEvent.Kind.Fixed : ShiftEvent.Kind.Missed, e);
            return ok;
        }

        public bool Solve(Guest g, GuestFix tried)
        {
            if (g.state != GuestState.Complaining) return false;
            bool ok = g.complaint.fix == tried;
            talks++; if (ok) goodTalks++;
            if (tried == GuestFix.Comp) { cash -= Content.CompCost; Tell(ShiftEvent.Kind.Cash, g, -Content.CompCost); }
            if (ok || tried == GuestFix.Comp) { g.state = GuestState.Queue; g.complaint = null; g.patience = ok ? 1 : .6f; g.Say(Pick(Content.GuestHappy), 2.2f, true); }
            else { g.patience -= .3f; g.Say(Pick(Content.GuestAngry), 2.2f, false); }
            Tell(ok ? ShiftEvent.Kind.Fixed : ShiftEvent.Kind.Missed, g);
            return ok;
        }

        /// <summary>Everyone in the room suddenly remembers they have a job.</summary>
        public bool Look()
        {
            if (!CanLook || lookWait > 0) return false;
            lookWait = LookRecharge;
            foreach (var e in crew)
            {
                if (e.room != ManagerRoom) continue;
                if (e.problem != null && e.problem.fix == Fix.CallOut) { e.problem = null; e.partner = null; e.focus = 70; e.Say("Working!", 1.6f, true); }
                else if (e.problem == null) e.focus = Math.Min(100, e.focus + 30);
                e.lockedIn = Math.Max(e.lockedIn, 4);
            }
            Tell(ShiftEvent.Kind.Look, manager);
            return true;
        }

        // ---- the crew ----

        void StepFocus(Employee e, float dt)
        {
            e.TickSpeech(dt);
            e.checkInWait = Math.Max(0, e.checkInWait - dt);
            if (e.problem != null) { e.problemTime += dt; return; }
            if (e.lockedIn > 0) { e.lockedIn -= dt; return; }
            float rate = 100 / Hold * e.wobble * (e.room == ManagerRoom ? .4f : Pow(.85f, "cams"));
            rate /= e.room == Room.Kitchen ? Pow(1.25f, "basket") : Pow(1.25f, "signs");
            e.focus -= rate * dt;
            if (e.focus <= 0) LoseFocus(e);
        }

        void LoseFocus(Employee e)
        {
            var pals = crew.Where(o => o != e && o.room == e.room && o.role != Role.Server && o.problem == null && o.lockedIn <= 0)
                           .OrderBy(o => Pt.Dist(o.pos, e.pos)).ToList();
            var fits = Content.Problems.Where(p => p.roles.Contains(e.role) && p.id != e.lastProblem && (!p.pair || pals.Count > 0)).ToList();
            var kind = Pick(new[] { Fix.CallOut, Fix.CallOut, Fix.ShowHow, Fix.HearOut });
            var some = fits.Where(p => p.fix == kind).ToList();
            var problem = FirstEver && talks == 0 && e.role == Role.Cashier ? Content.Problems.First(p => p.id == "story") : Pick(some.Count > 0 ? some : fits);
            Distract(e, problem);
            if (problem.pair) { Distract(pals[0], problem); e.partner = pals[0]; pals[0].partner = e; }
            Tell(ShiftEvent.Kind.Slacking, e);
        }

        void Distract(Employee e, Problem p)
        {
            e.problem = p; e.lastProblem = p.id; e.problemLine = Pick(p.says); e.problemTime = 0;
            e.focus = 0; e.wobble = .85f + Rand() * .3f; e.partner = null;
        }

        /// <summary>1 = working normally. A distracted employee still technically does something.</summary>
        float Pace(Employee e) => (e.problem != null ? .1f : e.focus < 30 ? .7f : 1) * Pow(1.12f, "brew");

        // ---- order, cook, prep, serve ----

        static Pt QueueSpot(Line l, int slot) => new Pt(l.cashier.home.x, 618 + slot * 50);

        void StepRegister(Line l, float dt)
        {
            var e = l.cashier; e.working = false;
            if (l.guests.Count == 0) return;
            var g = l.guests[0];
            if (g.state != GuestState.Queue || g.moving || g.path.Count > 0) return;
            if (g.wantsManager)
            {
                g.wantsManager = false; g.state = GuestState.Complaining; g.complaint = Pick(Content.Complaints); g.patience = 1;
                Tell(ShiftEvent.Kind.Complaint, g);
                return;
            }
            e.working = e.problem == null;
            g.ordering = Math.Min(1, g.ordering + Pace(e) * dt / Content.OrderTime);
            if (g.ordering < 1) return;
            var seat = seats.Where(s => s.guest == null).OrderBy(s => Pt.Dist(s.pos, g.pos)).FirstOrDefault();
            if (seat == null) return;
            l.guests.RemoveAt(0);
            seat.guest = g; g.seat = seat; g.state = GuestState.ToSeat; g.path = Floor.Path(g.pos, seat.pos); g.patience = Math.Min(1, g.patience + .22f);
            cash += g.dish.price; Tell(ShiftEvent.Kind.Ordered, g, g.dish.price);
            tickets.Add(new Ticket { guest = g });
        }

        void StepKitchen(Employee e, float dt)
        {
            var mine = e.role == Role.Cook ? TicketStage.Cook : TicketStage.Prep;
            if (e.ticket != null && (e.ticket.by != e || !tickets.Contains(e.ticket))) e.ticket = null;
            if (e.ticket == null && e.problem == null)
            {
                e.ticket = tickets.FirstOrDefault(t => t.stage == mine && t.by == null);
                if (e.ticket != null) e.ticket.by = e;
            }
            e.working = e.ticket != null && e.problem == null;
            if (e.ticket == null) return;
            e.ticket.progress += Pace(e) * dt / (e.role == Role.Cook ? Content.CookTime : Content.PrepTime);
            if (e.ticket.progress < 1) return;
            e.ticket.progress = 0; e.ticket.by = null;
            e.ticket.stage = e.role == Role.Cook ? TicketStage.Prep : TicketStage.Ready;
            if (e.ticket.stage == TicketStage.Ready) Tell(ShiftEvent.Kind.FoodReady);
            e.ticket = null;
        }

        void StepServer(Employee e, float dt)
        {
            e.working = e.ticket != null;
            if (e.problem != null) { e.moving = false; return; }
            if (e.ticket != null && !tickets.Contains(e.ticket)) { e.ticket = null; e.carrying = null; GoHome(e); }
            if (e.errand == Employee.Errand.Idle || e.errand == Employee.Errand.Home)
            {
                var t = tickets.FirstOrDefault(k => k.stage == TicketStage.Ready && k.by == null);
                if (t != null) { t.by = e; e.ticket = t; e.errand = Employee.Errand.ToPass; e.path = Floor.Path(e.pos, Floor.Pass); }
            }
            if (!e.Walk(330 * Pace(e), dt)) return;
            if (e.errand == Employee.Errand.ToPass)
            {
                e.ticket.stage = TicketStage.Carried; e.carrying = e.ticket.guest.dish; e.errand = Employee.Errand.ToTable;
                var s = e.ticket.guest.seat; e.path = Floor.Path(e.pos, new Pt(s.pos.x, s.pos.y + 46));
            }
            else if (e.errand == Employee.Errand.ToTable)
            {
                tickets.Remove(e.ticket); Serve(e.ticket.guest);
                e.ticket = null; e.carrying = null; GoHome(e);
            }
            else if (e.errand == Employee.Errand.Home) { e.errand = Employee.Errand.Idle; e.facing = Facing.Down; }
        }

        static void GoHome(Employee e) { e.errand = Employee.Errand.Home; e.path = Floor.Path(e.pos, e.home); }

        // ---- the customers ----

        void StepDoor(float dt)
        {
            if (rushes.Count > 0 && DayProgress >= rushes.Peek()) { rushes.Dequeue(); rushTime = 13; nextGuest = 0; Tell(ShiftEvent.Kind.Rush); }
            rushTime = Math.Max(0, rushTime - dt);
            if (time >= day.length)
            {
                if (!closing) { closing = true; Tell(ShiftEvent.Kind.Closing); }
                grace += dt;
                if (grace > 45 || guests.All(g => g.state == GuestState.Leaving || g.state == GuestState.Eating)) Finish(ShiftResult.Survived);
                return;
            }
            if ((nextGuest -= dt) > 0) return;
            var l = lines.Where(q => q.guests.Count < LineMax).OrderBy(q => q.guests.Count).FirstOrDefault();
            if (l == null) return;
            nextGuest = GuestGap * (.7f + Rand() * .6f) * (rushTime > 0 ? .45f : 1);
            var g = new Guest { id = nextId++, pos = Floor.Street, dish = Pick(Content.Dishes), queue = l, slot = l.guests.Count, lookSeed = rng.Next(),
                wantsManager = served > 1 && Rand() < day.complaints && !guests.Any(o => o.wantsManager || o.state == GuestState.Complaining) };
            var spot = QueueSpot(l, g.slot);
            g.path = new List<Pt> { Floor.Door, new Pt(spot.x, Math.Min(Floor.Door.y, spot.y + 10)), spot };
            l.guests.Add(g); guests.Add(g);
        }

        void StepGuest(Guest g, float dt)
        {
            g.TickSpeech(dt);
            switch (g.state)
            {
                case GuestState.Queue:
                case GuestState.Complaining:
                    int i = g.queue.guests.IndexOf(g);
                    if (i != g.slot) { g.slot = i; g.path = new List<Pt> { QueueSpot(g.queue, i) }; }
                    if (g.Walk(170, dt)) g.facing = Facing.Up;
                    var till = g.queue.cashier; bool stuck = i > 0 && g.queue.guests[0].state == GuestState.Complaining;
                    float rate = i == 0 && g.ordering > 0 && till.problem == null ? .35f : stuck ? 1.3f : 1;
                    Tire(g, dt * rate / (g.state == GuestState.Complaining ? 30 : 42), till);
                    break;
                case GuestState.ToSeat:
                    if (g.Walk(150, dt)) { g.state = GuestState.Waiting; g.facing = g.seat.side < 0 ? Facing.Right : Facing.Left; }
                    Tire(g, dt / 58, null);
                    break;
                case GuestState.Waiting:
                    var t = tickets.FirstOrDefault(k => k.guest == g);
                    var role = t == null ? Role.Server : t.stage == TicketStage.Cook ? Role.Cook : t.stage == TicketStage.Prep ? Role.Prep : Role.Server;
                    Tire(g, dt / 58, t?.by ?? crew.FirstOrDefault(e => e.role == role && e.problem != null));
                    break;
                case GuestState.Eating:
                    if ((g.eatTime -= dt) <= 0) Leave(g);
                    break;
                case GuestState.Leaving:
                    if (g.Walk(g.stormedOut ? 210 : 150, dt)) guests.Remove(g);
                    break;
            }
        }

        void Tire(Guest g, float amount, Employee responsible)
        {
            if (responsible?.problem != null) g.blame = string.Format(responsible.problem.review, responsible.name);
            g.patience -= amount / Pow(1.18f, "mints");
            if (g.patience > 0) return;
            g.patience = 0; g.stormedOut = true; lost++;
            g.queue.guests.Remove(g); tickets.RemoveAll(t => t.guest == g);
            Rate(g, 1, .15f); Leave(g); Tell(ShiftEvent.Kind.StormOut, g);
        }

        void Serve(Guest g)
        {
            g.state = GuestState.Eating; g.eatTime = 5; served++;
            float p = g.patience;
            int stars = p > .62f ? 5 : p > .44f ? 4 : p > .27f ? 3 : p > .12f ? 2 : 1, tip = stars == 5 ? 4 : stars == 4 ? 2 : 0;
            if (tip > 0) { cash += tip; Tell(ShiftEvent.Kind.Cash, g, tip); }
            Rate(g, stars, .1f); Tell(ShiftEvent.Kind.Served, g, stars);
        }

        void Rate(Guest g, int stars, float weight)
        {
            g.stars = stars;
            rating = Math.Max(1, Math.Min(5, rating + (stars - rating) * weight));
            var r = new Review { stars = stars, text = stars <= 3 && g.blame != null ? g.blame : Pick(Content.Reviews(stars)) };
            if (best == null || stars > best.stars) best = r;
            if (worst == null || stars <= worst.stars) worst = r;
            Tell(ShiftEvent.Kind.Review, g, stars, r);
        }

        void Leave(Guest g)
        {
            if (g.seat != null) g.seat.guest = null;
            g.state = GuestState.Leaving; g.path = Floor.Path(g.pos, Floor.Door); g.path.Add(Floor.Street);
        }
    }
}
