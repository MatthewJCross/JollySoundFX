using System;
using System.Collections.Generic;
using System.Linq;

namespace JollySoundFX.Audio
{
    public sealed class EffectSetting
    {
        public string Type { get; set; } = "Low-pass";
        public bool Enabled { get; set; } = true;
        public double Amount { get; set; } = .5;
        public double Mix { get; set; } = .5;
        public List<AutomationPoint> Automation { get; set; } = [];

        public override string ToString() => $"{(Enabled ? "●" : "○")} {Type}  {Amount:0.00} / {Mix:0.00}";
    }

    public sealed class AutomationPoint
    {
        public double Time { get; set; }
        public double Value { get; set; }
    }

    public static class EffectsRack
    {
        public static readonly string[] Types = ["Low-pass", "High-pass", "EQ", "Reverb", "Chorus", "Flanger", "Compressor", "Delay", "Bitcrusher"];

        public static float[] Process(float[] input, IEnumerable<EffectSetting> effects, int sampleRate = 44100)
        {
            var audio = (float[])input.Clone();
            foreach (var effect in effects)
            {
                if (!effect.Enabled || audio.Length == 0)
                    continue;

                var processed = new float[audio.Length];
                double amount = Math.Clamp(effect.Amount, 0, 1);
                double mix = Math.Clamp(effect.Mix, 0, 1);
                double lp = 0, hpPrev = 0, low = 0, high = 0, envelope = 0;
                int delay = Math.Max(1, (int)(sampleRate * (.04 + .5 * amount)));
                double[] buffer = new double[Math.Max(sampleRate * 2, delay + 100)];
                for (int i = 0; i < audio.Length; i++)
                {
                    double x = audio[i], y = x;
                    double t = i / (double)sampleRate;
                    double a = AutomationAt(effect.Automation, t, amount);
                    double cutoff = 80 * Math.Pow(200, a);
                    double alpha = 1 - Math.Exp(-2 * Math.PI * cutoff / sampleRate);
                    switch (effect.Type)
                    {
                        case "Low-pass": lp += alpha * (x - lp); y = lp; break;
                        case "High-pass": lp += alpha * (x - lp); y = x - lp; break;
                        case "EQ":
                            low += (1 - Math.Exp(-2 * Math.PI * 220 / sampleRate)) * (x - low);
                            high += (1 - Math.Exp(-2 * Math.PI * 3000 / sampleRate)) * (x - high);
                            y = low * (1 + a) + (high - low) + (x - high) * (2 - a); break;
                        case "Delay":
                            delay = Math.Max(1, (int)(sampleRate * (.04 + .5 * a)));
                            y = i >= delay ? buffer[(i - delay) % buffer.Length] : 0;
                            buffer[i % buffer.Length] = x + y * .55; break;
                        case "Reverb":
                            y = 0;
                            foreach (var ms in new[]
                            {
                                31,
                                43,
                                59,
                                73
                            })
                            {
                                int d = (int)(sampleRate * ms / 1000.0 * (.5 + a));
                                if (i >= d)
                                    y += buffer[(i - d) % buffer.Length] * .25;
                            }
                            buffer[i % buffer.Length] = x + y * .55; break;
                        case "Chorus":
                        case "Flanger":
                            double baseDelay = effect.Type == "Chorus" ? .012 : .002;
                            double depth = effect.Type == "Chorus" ? .007 : .003;
                            int dMod = Math.Max(1, (int)(sampleRate * (baseDelay + depth * a * (1 + Math.Sin(2 * Math.PI * (effect.Type == "Chorus" ? .8 : .35) * t)))));
                            y = i >= dMod ? buffer[(i - dMod) % buffer.Length] : x;
                            buffer[i % buffer.Length] = x + (effect.Type == "Flanger" ? y * .4 : 0); break;
                        case "Compressor":
                            envelope += (Math.Abs(x) - envelope) * (Math.Abs(x) > envelope ? .02 : .001);
                            double threshold = .1 + (1 - a) * .65;
                            double gain = envelope > threshold ? Math.Pow(threshold / Math.Max(envelope, 1e-9), .75) : 1;
                            y = x * gain; break;
                        case "Bitcrusher":
                            int bits = Math.Clamp((int)Math.Round(16 - a * 13), 3, 16);
                            int hold = Math.Max(1, (int)(1 + a * 40));
                            y = Math.Round(audio[i - i % hold] * (1 << (bits - 1))) / (double)(1 << (bits - 1)); break;
                    }

                    processed[i] = (float)Math.Clamp(x * (1 - mix) + y * mix, -1, 1);
                }

                audio = processed;
            }

            return audio;
        }

        public static double AutomationAt(List<AutomationPoint> points, double time, double fallback)
        {
            if (points.Count == 0)
                return fallback;

            var sorted = points.OrderBy(p => p.Time).ToList();
            if (time <= sorted[0].Time)
                return Math.Clamp(sorted[0].Value, 0, 1);

            for (int i = 1; i < sorted.Count; i++)
                if (time <= sorted[i].Time)
                {
                    double fraction = (time - sorted[i - 1].Time) / Math.Max(1e-9, sorted[i].Time - sorted[i - 1].Time);
                    return Math.Clamp(sorted[i - 1].Value + fraction * (sorted[i].Value - sorted[i - 1].Value), 0, 1);
                }

            return Math.Clamp(sorted[^1].Value, 0, 1);
        }
    }
}