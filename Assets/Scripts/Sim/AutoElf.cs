using System;
using System.Linq;

namespace ManagerOnDuty
{
    /// <summary>Plays the forest by itself, to test the difficulty. smarts 0..1 is how well it aims, dodges and answers.</summary>
    public class AutoElf
    {
        readonly Quest q; readonly float smarts; readonly Random rng;
        float miss, wait, pause; Foe dodged; Missile judged; bool willDodge, willGuard;

        public AutoElf(Quest quest, float smarts, int seed = 1) { q = quest; this.smarts = smarts; rng = new Random(seed); NewMiss(); }
        void NewMiss() => miss = ((float)rng.NextDouble() - .5f) * 2 * (1 - smarts) * 34;

        /// <summary>What to press for the next step.</summary>
        public QuestInput Next(float dt)
        {
            var i = new QuestInput(); var e = q.elf;
            var upset = q.Complaining;
            if (upset != null) { if ((wait += dt) > .5f) { wait = 0; q.Solve(upset, rng.NextDouble() < smarts ? upset.complaint.fix : (GuestFix)rng.Next(3)); } return i; }

            var near = q.foes.Where(f => f.Up).OrderBy(f => Pt.Dist(f.pos, e.pos)).FirstOrDefault();
            if (near == null) { Seek(ref i, q.treats.Count > 0 && e.hp < e.maxHp ? q.treats[0].pos : Glade.Middle); return i; }
            float far = Pt.Dist(near.pos, e.pos);

            // Get out of the way of whatever is about to land.
            var danger = q.foes.FirstOrDefault(f => f.doing == FoeDoing.Winding && f.blow != Blow.Throw && f.blow != Blow.Volley && f.Progress > .62f && Pt.Dist(f.pos, e.pos) < Forest.Of(f.blow).reach + 20);
            if (danger != null)
            {
                if (dodged != danger) { dodged = danger; willDodge = rng.NextDouble() < smarts; willGuard = rng.NextDouble() < smarts * .6f; }
                if (willDodge)
                {
                    if (willGuard && e.guardWait <= 0 && danger.Progress > .8f) { i.guard = true; i.aimed = true; i.aim = Way(e.pos, danger.pos); return i; }
                    var away = Way(danger.pos, e.pos); if (danger.blow == Blow.Charge) away = new Pt(-away.y, away.x);
                    i.moveX = away.x; i.moveY = away.y; if (danger.Progress > .8f && e.blinkWait <= 0) i.blink = true;
                    return i;
                }
            }
            else dodged = null;
            var tomato = q.missiles.FirstOrDefault(m => !m.mine && Pt.Dist(m.pos, e.pos) < 95);
            if (tomato != null && tomato != judged) { judged = tomato; if (rng.NextDouble() < smarts * .8f && e.guardWait <= 0) { i.guard = true; i.aimed = true; i.aim = Way(e.pos, tomato.pos); return i; } }
            if (e.Guarding) { i.aimed = true; i.aim = e.aim; return i; }

            if (e.lookWait <= 0 && smarts > .3f && (q.foes.Count(f => f.Up && Pt.Dist(f.pos, e.pos) < 260) >= 3 || e.hp < 35 && far < 200)) i.look = true;
            if (e.hp < e.maxHp - 20 && q.treats.Count > 0 && far > 130) Seek(ref i, q.treats[0].pos);
            else if (far < 200 && near.doing != FoeDoing.Dizzy && smarts > .2f)
            {
                var a = Way(near.pos, e.pos); var m = Way(e.pos, Glade.Middle); float pull = Math.Min(1, Pt.Dist(e.pos, Glade.Middle) / 260);
                i.moveX = a.x + -a.y * .6f + m.x * pull; i.moveY = a.y + a.x * .6f + m.y * pull;
            }
            else if (!Glade.Clear(e.pos, near.pos)) Seek(ref i, near.pos);
            var way = Way(e.pos, near.pos); double r = miss * Math.PI / 180;
            i.aimed = true; i.aim = new Pt((float)(way.x * Math.Cos(r) - way.y * Math.Sin(r)), (float)(way.x * Math.Sin(r) + way.y * Math.Cos(r)));
            float want = far < 130 ? .55f : 1;
            pause -= dt; i.draw = pause <= 0 && e.draw < want; if (e.draw >= want) { NewMiss(); pause = (1 - smarts) * 1.1f; }
            return i;
        }

        void Seek(ref QuestInput i, Pt p) { if (Pt.Dist(q.elf.pos, p) < 14) return; var w = Way(q.elf.pos, p); i.moveX = w.x; i.moveY = w.y; }
        static Pt Way(Pt a, Pt b) { float d = Math.Max(.001f, Pt.Dist(a, b)); return new Pt((b.x - a.x) / d, (b.y - a.y) / d); }
    }
}
