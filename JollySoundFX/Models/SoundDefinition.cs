namespace JollySoundFX.Models
{
    public sealed class SoundDefinition
    {
        public string Name { get; set; } = "New Sound";
        public string Waveform { get; set; } = "Square";
        public double Frequency { get; set; } = 440;
        public double EndFrequency { get; set; } = 220;
        public double Duration { get; set; } = 0.5;
        public double Attack { get; set; } = 0.005;
        public double Decay { get; set; } = 0.12;
        public double Sustain { get; set; } = 0.55;
        public double Release { get; set; } = 0.12;
        public double Volume { get; set; } = 0.65;
        public double VibratoHz { get; set; } = 0;
        public double VibratoDepth { get; set; } = 0;
        public double Distortion { get; set; } = 0;
        public double Echo { get; set; } = 0;
        public double BitDepth { get; set; } = 16;
        public string? SamplePath { get; set; }

        public double PitchCurve { get; set; } = 0;
        public double MinimumFrequency { get; set; } = 0;
        public double PitchStepSemitones { get; set; } = 0;
        public double PitchStepPosition { get; set; } = 0.5;
        public double RepeatHz { get; set; } = 0;
        public double SustainPunch { get; set; } = 0;
        public double PulseWidth { get; set; } = 0.5;
        public double PulseWidthSweep { get; set; } = 0;
        public double PhaserOffsetMs { get; set; } = 0;
        public double PhaserSweepMs { get; set; } = 0;
        public double LowPassHz { get; set; } = 0;
        public double LowPassSweep { get; set; } = 0;
        public double LowPassResonance { get; set; } = 0;
        public double HighPassHz { get; set; } = 0;
        public double HighPassSweep { get; set; } = 0;
    }
}
