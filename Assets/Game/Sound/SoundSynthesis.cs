using System;

namespace Tide
{
    internal static class SoundSynthesis
    {
        public const int Rate = 24000;
        private const double Turn = Math.PI * 2;

        // One continuous rise and fall per second. An integral number of
        // cycles in each harmonic keeps the loop seamless.
        internal static float[] SiloSiren()
        {
            var samples = new float[Rate];
            for (int i = 0; i < Rate; i++)
            {
                double t = Turn * i / Rate;
                double phase = 590 * t - 155 * Math.Sin(t);
                double level = .39 - .14 * Math.Cos(t);
                samples[i] = (float)(level * (Math.Sin(phase) + .32 * Math.Sin(2 * phase)
                    + .16 * Math.Sin(3 * phase) + .23 * Math.Sin(.5 * phase)));
            }
            return samples;
        }

        internal sealed class CueBuilder
        {
            private readonly float[] samples;
            private uint seed;

            public CueBuilder(float length, uint seed)
            {
                samples = new float[(int)(Rate * length)];
                this.seed = seed;
            }

            public void Tone(double start, double length, double from, double to, double gain,
                double attack, double decay, double metal = 0)
            {
                int first = (int)(start * Rate);
                int count = Math.Min(samples.Length - first, (int)(length * Rate));
                double phase = 0;
                double speed = Turn / Rate;
                for (int i = 0; i < count; i++)
                {
                    double time = i / (double)Rate;
                    double bend = Math.Exp(-time * (4 / length));
                    phase += speed * (to + (from - to) * bend);
                    double modulation = metal * bend * Math.Sin(phase * 2.71);
                    double tone = Math.Sin(phase + modulation) + metal * .24 * Math.Sin(phase * 1.995);
                    samples[first + i] += (float)(tone * gain * Envelope(time, length, attack, decay));
                }
            }

            public void Noise(double start, double length, double low, double high, double gain,
                double attack, double decay)
            {
                int first = (int)(start * Rate);
                int count = Math.Min(samples.Length - first, (int)(length * Rate));
                double lowStep = 1 - Math.Exp(-Turn * low / Rate);
                double highStep = 1 - Math.Exp(-Turn * high / Rate);
                double bed = 0;
                double edge = 0;
                for (int i = 0; i < count; i++)
                {
                    double noise = WhiteNoise(ref seed);
                    bed += lowStep * (noise - bed);
                    edge += highStep * (noise - edge);
                    double time = i / (double)Rate;
                    samples[first + i] += (float)((edge - bed) * gain * Envelope(time, length, attack, decay));
                }
            }

            public void Strike(double start, double body, double gain, double decay)
            {
                Noise(start, .023, 1150, 8700, gain, .0002, 245);
                Noise(start, .072, body * .6, body * 4, gain * 1.5, .0005, 76);
                Tone(start, 5 / decay, body, body, gain * .39, .0007, decay);
                Tone(start, 4 / decay, body * 1.67, body * 1.67, gain * .24, .0005, decay * 1.4);
                Tone(start, 3 / decay, body * 3.82, body * 3.82, gain * .15, .0003, decay * 2);
            }

            public float[] Finish()
            {
                float[] dry = (float[])samples.Clone();
                for (int i = 0; i < samples.Length; i++)
                {
                    double value = dry[i];
                    if (i >= 630) value += dry[i - 630] * .125;
                    if (i >= 1370) value += dry[i - 1370] * .065;
                    if (i >= 2180) value += dry[i - 2180] * .038;
                    double tail = Math.Min(1, (samples.Length - 1 - i) / 180.0);
                    samples[i] = (float)(Limit(value) * tail);
                }
                return samples;
            }
        }

        public static float[] BeamLoop(bool meridian = false)
        {
            var pcm = new float[2 * Rate];
            double slow = 0, low = 0, mid = 0, high = 0, crackle = 0;
            for (int pass = 0; pass < 2; pass++)
            {
                uint seed = 0x56387AF1u;
                for (int i = 0; i < pcm.Length; i++)
                {
                    double sample = WhiteNoise(ref seed);
                    slow += .014 * (sample - slow);
                    low += .073 * (sample - low);
                    mid += .29 * (sample - mid);
                    high += .83 * (sample - high);
                    crackle = sample > .992 ? 1 : crackle * .986;
                    double current = .84 + .16 * Math.Sin(Turn * 97 * i / Rate);
                    double arc = (low - slow) * 2.1 + (mid - low) * .6 + (high - mid) * (.1 + .53 * crackle);
                    if (meridian && pass == 1)
                    {
                        double t = Turn * i / Rate;
                        arc = .74 * arc + .29 * Math.Sin(184 * t) + .14 * Math.Sin(186.5 * t)
                            + .09 * Math.Sin(736 * t + .42 * Math.Sin(7 * t));
                    }
                    pcm[i] = (float)Limit(current * arc);
                }
            }
            return pcm;
        }

        public static float[] Score()
        {
            const double bar = 4;
            int[,] voicings =
            {
                { 38, 50, 57, 64, 65 }, { 34, 53, 57, 60, 64 },
                { 41, 48, 55, 57, 64 }, { 36, 50, 55, 58, 62 },
                { 38, 53, 57, 60, 64 }, { 43, 50, 58, 62, 69 },
                { 34, 53, 55, 60, 62 }, { 36, 50, 55, 58, 67 }
            };
            int[,] bells =
            {
                { 69, 76, 74 }, { 65, 69, 72 }, { 67, 76, 72 }, { 67, 70, 74 },
                { 69, 77, 76 }, { 70, 74, 69 }, { 67, 72, 77 }, { 67, 74, 70 }
            };
            int bars = voicings.GetLength(0);
            int frames = bars * (int)(bar * Rate);
            var pcm = new float[frames * 2];
            for (int b = 0; b < bars; b++)
            {
                double start = b * bar;
                AddPad(pcm, start - .44, 5.15, Note(voicings[b, 0]), .128, 0);
                for (int voice = 1; voice < voicings.GetLength(1); voice++)
                {
                    double pan = (voice - 2.5) * .46;
                    double offset = .12 * voice;
                    AddPad(pcm, start - .72 + offset, 5.35 - offset, Note(voicings[b, voice]), .042, pan);
                }
                AddBell(pcm, start + .38, Note(bells[b, 0]), .066, -.33);
                AddBell(pcm, start + 1.70, Note(bells[b, 1]), .046, .53);
                AddBell(pcm, start + 3.04, Note(bells[b, 2]), .034, -.08);
                AddBell(pcm, start + .02, Note(voicings[b, 0] - 12), .047, 0);
            }

            AddCoast(pcm);
            for (int i = 0; i < pcm.Length; i++)
                pcm[i] = (float)Limit(pcm[i]);
            return pcm;
        }

        private static void AddPad(float[] pcm, double start, double length, double frequency, double gain, double pan)
        {
            int frames = pcm.Length / 2;
            int index = ((int)(start * Rate) + frames) % frames;
            int count = (int)(length * Rate);
            double left = Math.Sqrt(.5 * (1 - pan));
            double right = Math.Sqrt(.5 * (1 + pan));
            double anglePerSample = Turn * frequency / Rate;
            for (int i = 0; i < count; i++)
            {
                double time = i / (double)Rate;
                double angle = i * anglePerSample;
                double gainNow = gain * Smooth(time / 1.35) * Smooth((length - time) / 1.42);
                double tone = Math.Sin(angle) + .085 * Math.Sin(angle * 2 - .3) + .041 * Math.Sin(angle * 3);
                pcm[index * 2] += (float)((tone + .24 * Math.Sin(angle * .9973)) * gainNow * left);
                pcm[index * 2 + 1] += (float)((tone + .24 * Math.Sin(angle * 1.0029)) * gainNow * right);
                if (++index == frames) index = 0;
            }
        }

        private static void AddBell(float[] pcm, double start, double frequency, double gain, double pan)
        {
            int frames = pcm.Length / 2;
            int source = (int)(start * Rate);
            int count = (int)(1.84 * Rate);
            for (int echo = 0; echo < 3; echo++)
            {
                int index = (source + echo * 5520) % frames;
                double stagger = echo == 1 ? -pan : pan;
                double attenuated = gain * Math.Pow(.35, echo);
                double left = Math.Sqrt(.5 * (1 - stagger));
                double right = Math.Sqrt(.5 * (1 + stagger));
                for (int i = 0; i < count; i++)
                {
                    double time = i / (double)Rate;
                    double angle = Turn * frequency * time;
                    double envelope = Smooth(time / .016) * Smooth((1.84 - time) / .23);
                    double tone = Math.Sin(angle) * Math.Exp(-time * 2.6) +
                                  .29 * Math.Sin(angle * 2.008) * Math.Exp(-time * 5.5) +
                                  .12 * Math.Sin(angle * 3.019) * Math.Exp(-time * 10);
                    pcm[index * 2] += (float)(tone * envelope * attenuated * left);
                    pcm[index * 2 + 1] += (float)(tone * envelope * attenuated * right);
                    if (++index == frames) index = 0;
                }
            }
        }

        private static void AddCoast(float[] pcm)
        {
            int frames = pcm.Length / 2;
            uint seed = 0x58BA9B7Du;
            double low = 0;
            double middle = 0;
            double high = 0;
            for (int i = 0; i < frames; i++)
            {
                double angle = Turn * i / frames;
                double noise = WhiteNoise(ref seed);
                low += .014 * (noise - low);
                middle += .091 * (noise - middle);
                high += .49 * (noise - high);
                double tide = .35 + .65 * Math.Pow(.5 + .5 * Math.Sin(angle * 5 - .8), 2);
                double splice = Smooth(Math.Min(i, frames - 1 - i) / (Rate * .25));
                double surf = (middle - low) * tide * .16 * splice;
                double spray = (high - middle) * (.22 + .78 * tide) * .023 * splice;
                pcm[i * 2] += (float)(surf + spray);
                pcm[i * 2 + 1] += (float)(surf * .92 - spray * .55);
            }
        }

        private static double Note(int midi) => 440 * Math.Pow(2, (midi - 69) / 12.0);

        private static double WhiteNoise(ref uint seed)
        {
            seed ^= seed << 13;
            seed ^= seed >> 17;
            seed ^= seed << 5;
            return (seed >> 8) / 8388608.0 - 1;
        }

        private static double Envelope(double time, double length, double attack, double decay)
        {
            double onset = Smooth(time / attack);
            double release = Smooth((length - time) / Math.Min(.032, length * .25));
            return onset * release * Math.Exp(-time * decay);
        }

        private static double Smooth(double value)
        {
            double x = Math.Max(0, Math.Min(1, value));
            return x * x * (3 - 2 * x);
        }

        private static double Limit(double value)
        {
            double magnitude = Math.Abs(value);
            double softened = magnitude / (1 + .28 * magnitude);
            if (softened > .82)
                softened = .82 + .17 * (1 - Math.Exp(-((softened - .82) / .17)));
            return value < 0 ? -softened : softened;
        }
    }
}
