using System;

namespace ManagerOnDuty
{
    /// <summary>Makes every sound in the game from scratch, so there are no audio files to license. Plain maths, no Unity code.</summary>
    public static class Synth
    {
        public const int Rate = 44100;
        static float Hz(float midi) => 440 * (float)Math.Pow(2, (midi - 69) / 12);

        /// <summary>Adds one note. tone: 0 = bell, 1 = soft organ, 2 = bass, 3 = buzz. Wraps round the end so loops are seamless.</summary>
        static void Note(float[] buf, float at, float midi, float length, float volume, int tone, float bend = 0)
        {
            int start = (int)(at * Rate), n = (int)(length * Rate); double phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, u = i / (float)n;
                phase += 2 * Math.PI * Hz(midi + bend * u) / Rate;
                double s = tone == 0 ? Math.Sin(phase) + .4 * Math.Sin(phase * 2.76) * Math.Exp(-t * 14) + .2 * Math.Sin(phase * 2)
                         : tone == 1 ? Math.Sin(phase) + .3 * Math.Sin(phase * 2) + .1 * Math.Sin(phase * 3)
                         : tone == 2 ? Math.Sin(phase) + .35 * Math.Sin(phase * 2) * Math.Exp(-t * 9)
                         : Math.Tanh(2.2 * Math.Sin(phase) + Math.Sin(phase * 2));
                double env = Math.Min(1, t / .006) * (tone == 1 || tone == 3 ? Math.Min(1, (1 - u) * 5) * Math.Exp(-t * 1.6) : Math.Exp(-t * (tone == 0 ? 5 : 4)) * Math.Min(1, (1 - u) * 12));
                buf[(start + i) % buf.Length] += (float)(s * env * volume);
            }
        }

        static void Hiss(float[] buf, float at, float length, float volume, Random rng)
        {
            int start = (int)(at * Rate), n = (int)(length * Rate); float last = 0;
            for (int i = 0; i < n; i++)
            {
                float w = (float)rng.NextDouble() * 2 - 1, high = w - last; last = w;
                buf[(start + i) % buf.Length] += high * volume * (float)Math.Exp(-6.0 * i / n);
            }
        }

        static float[] Tune(float seconds, Action<float[]> play) { var b = new float[(int)(seconds * Rate)]; play(b); return b; }

        public static float[] Make(string name)
        {
            switch (name)
            {
                case "cash": return Tune(.5f, b => { Note(b, 0, 88, .3f, .22f, 0); Note(b, .07f, 93, .42f, .22f, 0); });
                case "bell": return Tune(.9f, b => { Note(b, 0, 96, .85f, .26f, 0); });
                case "slack": return Tune(.55f, b => { Note(b, 0, 62, .2f, .16f, 3, -1); Note(b, .2f, 58, .34f, .16f, 3, -4); });
                case "good": return Tune(.7f, b => { Note(b, 0, 72, .3f, .2f, 0); Note(b, .08f, 76, .3f, .2f, 0); Note(b, .16f, 79, .3f, .2f, 0); Note(b, .24f, 84, .45f, .22f, 0); });
                case "bad": return Tune(.5f, b => { Note(b, 0, 55, .2f, .2f, 3); Note(b, .17f, 49, .32f, .2f, 3); });
                case "storm": return Tune(.8f, b => { Note(b, 0, 60, .25f, .17f, 3); Note(b, .2f, 56, .25f, .17f, 3); Note(b, .4f, 50, .38f, .19f, 3, -5); });
                case "look": return Tune(1f, b => { Note(b, 0, 40, .9f, .4f, 2); Note(b, 0, 64, .8f, .13f, 3, 1); Note(b, 0, 70, .8f, .13f, 3, 1); });
                case "rush": return Tune(.8f, b => { for (int i = 0; i < 3; i++) Note(b, i * .13f, 67, .12f, .2f, 3); Note(b, .4f, 72, .38f, .22f, 3); });
                case "complaint": return Tune(.5f, b => { Note(b, 0, 69, .16f, .18f, 3, 2); Note(b, .18f, 74, .3f, .18f, 3, 3); });
                case "win": return Tune(1.6f, b => { int[] m = { 72, 76, 79, 84, 79, 84, 88 }; for (int i = 0; i < m.Length; i++) Note(b, i * .13f, m[i], .55f, .2f, 0); });
                case "lose": return Tune(1.4f, b => { int[] m = { 64, 63, 62, 61 }; for (int i = 0; i < 4; i++) Note(b, i * .26f, m[i], i == 3 ? .6f : .28f, .18f, 3, i == 3 ? -2 : 0); });
                case "tap": return Tune(.08f, b => Note(b, 0, 84, .07f, .16f, 0));
                case "music": return Music();
                // the forest
                case "loose": return Tune(.3f, b => { Note(b, 0, 58, .16f, .26f, 2, 16); Hiss(b, .01f, .14f, .1f, new Random(1)); });
                case "hit": return Tune(.2f, b => { Note(b, 0, 52, .16f, .34f, 2, -12); Hiss(b, 0, .05f, .16f, new Random(2)); });
                case "poof": return Tune(.5f, b => { Hiss(b, 0, .4f, .13f, new Random(3)); Note(b, 0, 62, .34f, .2f, 2, -20); Note(b, .1f, 88, .3f, .1f, 0); });
                case "hurt": return Tune(.35f, b => { Note(b, 0, 60, .28f, .2f, 3, -9); Hiss(b, 0, .1f, .12f, new Random(4)); });
                case "block": return Tune(.22f, b => { Note(b, 0, 83, .1f, .2f, 0); Note(b, 0, 48, .16f, .26f, 2); Hiss(b, 0, .05f, .16f, new Random(5)); });
                case "return": return Tune(.6f, b => { Note(b, 0, 91, .3f, .2f, 0); Note(b, .06f, 98, .5f, .2f, 0); Note(b, 0, 48, .16f, .26f, 2); });
                case "blink": return Tune(.4f, b => { Hiss(b, 0, .32f, .12f, new Random(6)); Note(b, 0, 70, .22f, .12f, 1, 14); });
                case "guard": return Tune(.16f, b => { Note(b, 0, 72, .12f, .12f, 1, 5); Hiss(b, 0, .05f, .07f, new Random(7)); });
                case "warn": return Tune(.16f, b => Note(b, 0, 76, .13f, .09f, 3, -3));
                case "toss": return Tune(.22f, b => Note(b, 0, 60, .2f, .18f, 2, 13));
                case "charge": return Tune(.6f, b => { for (int i = 0; i < 5; i++) Note(b, i * .1f, 38, .1f, .34f, 2); });
                case "slam": return Tune(.7f, b => { Note(b, 0, 36, .55f, .55f, 2, -8); Hiss(b, 0, .35f, .2f, new Random(8)); });
                case "bonk": return Tune(.45f, b => { Note(b, 0, 55, .14f, .3f, 2, -5); Note(b, .1f, 86, .3f, .1f, 0); Note(b, .16f, 82, .28f, .09f, 0); });
                case "horn": return Tune(1.2f, b => { foreach (int m in new[] { 43, 50, 55 }) { Note(b, 0, m, .34f, .13f, 3); Note(b, .36f, m + 5, .8f, .13f, 3); } });
                case "creak": return Tune(1.5f, b => { for (int i = 0; i < 26; i++) Note(b, i * .045f, 50 + i * .5f + (i % 3) * 2, .06f, .1f, 2); Hiss(b, .15f, 1.3f, .09f, new Random(12)); foreach (int m in new[] { 64, 71, 76 }) Note(b, .5f, m, .95f, .06f, 0, 5); });
                case "step": return Tune(.16f, b => { Note(b, 0, 38, .1f, .3f, 2, -6); Hiss(b, 0, .05f, .06f, new Random(13)); });
                case "portal": return Tune(1.8f, b => { Hiss(b, 0, 1.6f, .1f, new Random(9)); for (int i = 0; i < 14; i++) Note(b, i * .08f, 90 - i * 3, .4f, .09f, 0); Note(b, 0, 52, 1.5f, .3f, 2, -18); });
                case "rise": return Tune(3.4f, b => { int[] m = { 57, 60, 64, 69, 72, 76, 81, 84, 88, 93, 96, 100 }; for (int i = 0; i < m.Length; i++) { Note(b, i * .16f, m[i], 1.1f, .08f + i * .006f, 0); Note(b, i * .16f, m[i] - 12, .7f, .05f, 1); } foreach (int c in new[] { 57, 64, 69, 73, 76 }) Note(b, 2f, c, 1.35f, .1f, 1); });
                case "hum": return Hum();
                case "forest": return ForestMusic();
                default: return new float[Rate / 10];
            }
        }

        // The walk-in is not supposed to make this noise.
        static float[] Hum()
        {
            var buf = new float[(int)(6 * Rate)];
            for (int i = 0; i < 4; i++) foreach (int m in i % 2 == 0 ? new[] { 45, 52, 57, 63 } : new[] { 44, 51, 56, 63 }) Note(buf, i * 1.5f, m, 2.2f, .06f, 1);
            for (int i = 0; i < 12; i++) Note(buf, i * .5f, new[] { 81, 87, 84, 93 }[i % 4], .9f, .03f, 0);
            return buf;
        }

        // Eight bars of adventure, with the diner tune's notes borrowed for the lead.
        static float[] ForestMusic()
        {
            float beat = 60 / 126f; var buf = new float[(int)(32 * beat * Rate)]; var rng = new Random(5);
            int[] roots = { 45, 45, 41, 43, 45, 48, 41, 40 }; int[] thirds = { 3, 3, 4, 4, 3, 4, 4, 4 };
            int[] melody = { 69, 0, 72, 76, 0, 74, 72, 74, 76, 0, 0, 72, 69, 0, 0, 0, 65, 0, 69, 72, 0, 71, 69, 71, 74, 0, 71, 0, 67, 0, 0, 0,
                             69, 0, 72, 76, 0, 79, 76, 74, 79, 0, 76, 0, 72, 0, 74, 76, 77, 0, 76, 74, 0, 72, 74, 0, 71, 0, 68, 0, 71, 0, 76, 0 };
            for (int bar = 0; bar < 8; bar++)
            {
                float t = bar * 4 * beat; int r = roots[bar], h = r + thirds[bar], f = r + 7;
                for (int i = 0; i < 8; i++)
                {
                    float at = t + i * .5f * beat; int[] gallop = { r, r, f, r, r, r, f, h };
                    Note(buf, at, gallop[i], .42f * beat, i % 4 == 0 ? .15f : .09f, 2); Note(buf, at, new[] { r, h, f, r + 12 }[i % 4] + 24, .5f, .028f, 0);
                    if (melody[bar * 8 + i] > 0) { Note(buf, at, melody[bar * 8 + i], .8f * beat, .05f, 1); Note(buf, at, melody[bar * 8 + i] + 12, .4f, .025f, 0); }
                    if (i % 2 == 1) Hiss(buf, at, .05f, .03f, rng);
                }
                foreach (float d in new[] { 0, 1.5f, 2, 3.5f }) Note(buf, t + d * beat, 36, .22f, .24f, 2, -9);
                foreach (float d in new[] { 1f, 3f }) Hiss(buf, t + d * beat, .13f, .07f, rng);
                foreach (int m in new[] { r + 12, h + 12, f + 12 }) Note(buf, t, m, 3.8f * beat, .02f, 1);
            }
            return buf;
        }

        // Eight bars of easygoing diner lounge.
        static float[] Music()
        {
            float beat = 60 / 104f; var buf = new float[(int)(32 * beat * Rate)]; var rng = new Random(3);
            int[][] chords = { new[] { 53, 57, 60, 64 }, new[] { 52, 55, 59, 62 }, new[] { 50, 53, 57, 60 }, new[] { 55, 59, 62, 65 }, new[] { 53, 57, 60, 64 }, new[] { 54, 57, 60, 63 }, new[] { 52, 55, 59, 62 }, new[] { 55, 59, 62, 65 } };
            int[] melody = { 76, 0, 79, 77, 0, 76, 0, 72, 74, 0, 71, 0, 0, 74, 76, 0, 77, 0, 76, 74, 0, 72, 0, 69, 71, 74, 0, 79, 0, 0, 77, 0,
                             76, 0, 79, 81, 0, 79, 0, 76, 78, 0, 75, 0, 72, 0, 75, 0, 76, 0, 74, 71, 0, 67, 0, 71, 74, 0, 77, 0, 74, 0, 71, 0 };
            for (int bar = 0; bar < 8; bar++)
            {
                float t = bar * 4 * beat; var c = chords[bar];
                Note(buf, t, c[0] - 12, 1.4f * beat, .13f, 2); Note(buf, t + 1.5f * beat, c[2] - 24, .7f * beat, .1f, 2); Note(buf, t + 2 * beat, c[2] - 12, 1.3f * beat, .12f, 2); Note(buf, t + 3.5f * beat, c[0] - 12, .5f * beat, .09f, 2);
                foreach (float off in new[] { .5f, 2f, 3f }) foreach (int m in c) Note(buf, t + off * beat, m + 12, .55f * beat, .022f, 1);
                for (int i = 0; i < 8; i++) { Hiss(buf, t + i * .5f * beat, .05f, i % 2 == 1 ? .035f : .016f, rng); if (melody[bar * 8 + i] > 0) Note(buf, t + i * .5f * beat, melody[bar * 8 + i], .5f, .045f, 0); }
            }
            return buf;
        }
    }
}
