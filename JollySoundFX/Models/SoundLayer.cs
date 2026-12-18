namespace JollySoundFX.Models
{
    public sealed class SoundLayer
    {
        public List<JollySoundFX.Audio.EffectSetting> Effects { get; set; } = [];
        public string Name { get; set; } = "Layer";
        public float[] Samples { get; set; } = [];
        public double Gain { get; set; } = 1;
        public double OffsetSeconds { get; set; }
        public bool Muted { get; set; }
        public bool Solo { get; set; }

        public override string ToString() => $"{(Muted ? "[M] " : Solo ? "[S] " : "")}{Name} ({Samples.Length / 44100.0:0.00}s)";
    }
}