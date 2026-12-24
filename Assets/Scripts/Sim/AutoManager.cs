using System;
using System.Linq;

namespace ManagerOnDuty
{
    /// <summary>Plays the game by itself. Runs the restaurant behind the title screen and tests the difficulty.</summary>
    public class AutoManager
    {
        readonly Shift shift; readonly float smarts, thinking; readonly Random rng;
        Walker talkingTo; float wait;

        public AutoManager(Shift shift, float smarts = .85f, float thinking = .6f, int seed = 1)
        { this.shift = shift; this.smarts = smarts; this.thinking = thinking; rng = new Random(seed); }

        /// <summary>Call after Shift.Step, before clearing its events.</summary>
        public void Step(float dt)
        {
            foreach (var ev in shift.events) if (ev.kind == ShiftEvent.Kind.Arrived) { talkingTo = ev.who; wait = thinking; }
            if ((wait -= dt) > 0) return;
            if (talkingTo != null)
            {
                bool right = rng.NextDouble() < smarts; int guess = rng.Next(3);
                if (talkingTo is Guest g) shift.Solve(g, right && g.complaint != null ? g.complaint.fix : (GuestFix)guess);
                else if (talkingTo is Employee e) { if (e.problem != null) shift.Solve(e, right ? e.problem.fix : (Fix)guess); else shift.CheckIn(e); }
                talkingTo = null; wait = .15f;
                return;
            }
            if (shift.target != null) return;
            if (shift.lookWait <= 0 && shift.crew.Count(e => e.room == shift.ManagerRoom && e.problem?.fix == Fix.CallOut) > 0) shift.Look();
            float Far(Walker w) => Pt.Dist(w.pos, shift.manager.pos) + (Floor.RoomAt(w.pos.y) != shift.ManagerRoom ? 350 : 0);
            var next = shift.crew.Where(e => e.problem != null && e.problemTime > .3f).Cast<Walker>()
                .Concat(shift.guests.Where(g => g.state == GuestState.Complaining)).OrderBy(Far).FirstOrDefault()
                ?? shift.crew.Where(e => e.focus < 40 && e.checkInWait <= 0).OrderBy(e => Far(e) + e.focus * 4).FirstOrDefault();
            if (next != null) shift.WalkToTalk(next);
        }
    }
}
