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
                default: return new float[Rate / 10];
            }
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
