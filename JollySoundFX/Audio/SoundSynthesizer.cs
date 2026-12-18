using JollySoundFX.Models;

namespace JollySoundFX.Audio
{
    public static class SoundSynthesizer
    {
        public const int SampleRate = 44100;

        public static float[] Generate(SoundDefinition d)
        {
            int count = (int)(Math.Clamp(d.Duration, .02, 20) * SampleRate);
            float[] output = new float[count];
            Random rng = new(42);
            double phase = 0;
            int delay = (int)(.17 * SampleRate);
            int levels = (1 << (int)Math.Clamp(d.BitDepth, 2, 16)) - 1;
            double repeat = Math.Clamp(d.RepeatHz, 0, 30);
            double curvature = Math.Clamp(d.PitchCurve, -1, 1);
            double floor = Math.Clamp(d.MinimumFrequency, 0, 3000);
            double pitchStep = Math.Pow(2, Math.Clamp(d.PitchStepSemitones, -24, 24) / 12);
            double stepPosition = Math.Clamp(d.PitchStepPosition, 0, 1);
            double punch = Math.Clamp(d.SustainPunch, 0, 1);
            double pulseWidth = Math.Clamp(d.PulseWidth, .05, .95);
            double dutySweep = Math.Clamp(d.PulseWidthSweep, -.9, .9);
            double phaserOffset = Math.Clamp(d.PhaserOffsetMs, 0, 20);
            double phaserSweep = Math.Clamp(d.PhaserSweepMs, -20, 20);
            double[]? phaser = phaserOffset != 0 || phaserSweep != 0 ? new double[SampleRate / 50 + 2] : null;
            double lpCutoff = Math.Clamp(d.LowPassHz, 0, 18000);
            double hpCutoff = Math.Clamp(d.HighPassHz, 0, 18000);
            double lpSweep = Math.Clamp(d.LowPassSweep, -6, 6);
            double hpSweep = Math.Clamp(d.HighPassSweep, -6, 6);
            double resonance = .7071067811865476 + 4.3 * Math.Clamp(d.LowPassResonance, 0, 1);
            SweptFilter? lowPass = lpCutoff > 0 ? new SweptFilter() : null;
            SweptFilter? highPass = hpCutoff > 0 ? new SweptFilter() : null;
            for (int i = 0; i < count; i++)
            {
                double t = (double)i / SampleRate;
                double p = (double)i / Math.Max(1, count - 1);
                double cycle = repeat > 0 ? t * repeat % 1 : p;
                double slide = cycle + curvature * cycle * (1 - cycle);
                double freq = Math.Max(1, d.Frequency + (d.EndFrequency - d.Frequency) * slide);
                if (cycle >= stepPosition)
                {
                    freq *= pitchStep;
                }

                freq *= 1 + d.VibratoDepth * Math.Sin(2 * Math.PI * d.VibratoHz * t);
                phase = (phase + Math.Max(Math.Max(1, floor), freq) / SampleRate) % 1;
                double duty = Math.Clamp(pulseWidth + dutySweep * cycle, .05, .95);
                double sample = d.Waveform switch { "Sine" => Math.Sin(phase * 2 * Math.PI), "Triangle" => 1 - 4 * Math.Abs(phase - .5), "Saw" => 2 * phase - 1, "Noise" => rng.NextDouble() * 2 - 1, _ => phase < duty ? 1 : -1 };

                // Update swept filter coefficients at a bounded rate, retaining filter state.
                if (lowPass is not null)
                {
                    if (i == 0 || (lpSweep != 0 && i % 16 == 0))
                    {
                        lowPass.Configure(lpCutoff * Math.Pow(2, lpSweep * p), resonance, false);
                    }

                    sample = lowPass.Process(sample);
                }

                if (highPass is not null)
                {
                    if (i == 0 || (hpSweep != 0 && i % 16 == 0))
                    {
                        highPass.Configure(hpCutoff * Math.Pow(2, hpSweep * p), .7071067811865476, true);
                    }

                    sample = highPass.Process(sample);
                }

                if (phaser is not null)
                {
                    double offset = Math.Clamp(phaserOffset + phaserSweep * p, 0, 20);
                    int tap = (int)Math.Round(offset * SampleRate / 1000);
                    int write = i % phaser.Length;
                    phaser[write] = sample;
                    double delayed = phaser[(write - tap + phaser.Length) % phaser.Length];
                    sample = (sample + delayed) * .5;
                }

                double remaining = (count - 1 - i) / (double)SampleRate;
                double envelope = d.Attack > 0 && t < d.Attack ? t / d.Attack : d.Decay > 0 && t < d.Attack + d.Decay ? 1 - (1 - d.Sustain) * (t - d.Attack) / d.Decay : d.Sustain;
                if (d.Release > 0 && remaining < d.Release)
                {
                    envelope *= Math.Clamp(remaining / d.Release, 0, 1);
                }

                sample *= Math.Clamp(envelope, 0, 1) * d.Volume;
                if (punch > 0 && t >= d.Attack)
                {
                    double punchDuration = Math.Max(.02, d.Decay);
                    sample *= 1 + punch * 2 * Math.Clamp(1 - (t - d.Attack) / punchDuration, 0, 1);
                }

                if (d.Distortion > 0)
                {
                    sample = Math.Tanh(sample * (1 + d.Distortion * 12)) / Math.Tanh(1 + d.Distortion * 12);
                }

                sample = Math.Round(sample * levels) / levels;
                if (d.Echo > 0 && i >= delay)
                {
                    sample += output[i - delay] * d.Echo * .65;
                }

                output[i] = (float)Math.Clamp(sample, -1, 1);
            }

            return output;
        }

        private sealed class SweptFilter
        {
            private double _b0, _b1, _b2, _a1, _a2;
            private double _x1, _x2, _y1, _y2;

            public void Configure(double cutoff, double q, bool highPass)
            {
                double omega = 2 * Math.PI * Math.Clamp(cutoff, 20, 18000) / SampleRate;
                double cos = Math.Cos(omega);
                double alpha = Math.Sin(omega) / (2 * q);
                double a0 = 1 + alpha;
                double baseGain = highPass ? (1 + cos) / 2 : (1 - cos) / 2;
                _b0 = baseGain / a0;
                _b1 = (highPass ? -2 : 2) * _b0;
                _b2 = _b0;
                _a1 = -2 * cos / a0;
                _a2 = (1 - alpha) / a0;
            }

            public double Process(double sample)
            {
                double result = _b0 * sample + _b1 * _x1 + _b2 * _x2 - _a1 * _y1 - _a2 * _y2;
                _x2 = _x1;
                _x1 = sample;
                _y2 = _y1;
                _y1 = result;
                return result;
            }
        }
    }
}
