using JollySoundFX.Models;

namespace JollySoundFX.Presets
{
    public static class PresetFactory
    {
        public static readonly string[] Names =
        [
            "Laser", "Explosion", "Jump", "Pickup", "Hit", "Power Up", "Engine", "Coin",
            "Retro Coin", "Retro Laser", "Retro Alarm", "Retro Impact"
        ];

        public static SoundDefinition Create(string name)
        {
            return name switch
            {
                "Laser" => new()
                {
                    Name = name,
                    Waveform = "Saw",
                    Frequency = 1250,
                    EndFrequency = 95,
                    Duration = .32,
                    Decay = .12,
                    Release = .12,
                    Sustain = .3
                },
                "Explosion" => new()
                {
                    Name = name,
                    Waveform = "Noise",
                    Frequency = 160,
                    EndFrequency = 35,
                    Duration = .85,
                    Decay = .45,
                    Release = .3,
                    Sustain = .45,
                    Distortion = .3
                },
                "Jump" => new()
                {
                    Name = name,
                    Waveform = "Square",
                    Frequency = 240,
                    EndFrequency = 790,
                    Duration = .23,
                    Decay = .08,
                    Release = .08
                },
                "Pickup" => new()
                {
                    Name = name,
                    Waveform = "Sine",
                    Frequency = 520,
                    EndFrequency = 1100,
                    Duration = .25,
                    Decay = .1,
                    Release = .1
                },
                "Hit" => new()
                {
                    Name = name,
                    Waveform = "Noise",
                    Frequency = 360,
                    EndFrequency = 70,
                    Duration = .18,
                    Decay = .07,
                    Release = .08,
                    Distortion = .4
                },
                "Power Up" => new()
                {
                    Name = name,
                    Waveform = "Triangle",
                    Frequency = 160,
                    EndFrequency = 1300,
                    Duration = .75,
                    Attack = .08,
                    Decay = .3,
                    Release = .2,
                    VibratoHz = 9,
                    VibratoDepth = .02
                },
                "Engine" => new()
                {
                    Name = name,
                    Waveform = "Saw",
                    Frequency = 90,
                    EndFrequency = 170,
                    Duration = 1.2,
                    Attack = .08,
                    Decay = .1,
                    Release = .15,
                    VibratoHz = 18,
                    VibratoDepth = .1
                },
                "Coin" => new()
                {
                    Name = name,
                    Waveform = "Square",
                    Frequency = 880,
                    EndFrequency = 1320,
                    Duration = .17,
                    Decay = .05,
                    Release = .07
                },
                "Retro Coin" => new()
                {
                    Name = name,
                    Waveform = "Square",
                    Frequency = 620,
                    EndFrequency = 620,
                    Duration = .28,
                    Decay = .08,
                    Release = .14,
                    Sustain = .6,
                    PitchStepSemitones = 7,
                    PitchStepPosition = .18,
                    PulseWidth = .3,
                    SustainPunch = .3,
                    BitDepth = 8
                },
                "Retro Laser" => new()
                {
                    Name = name,
                    Waveform = "Square",
                    Frequency = 1600,
                    EndFrequency = 80,
                    Duration = .45,
                    Decay = .18,
                    Release = .18,
                    PitchCurve = .7,
                    PulseWidth = .35,
                    PulseWidthSweep = -.3,
                    PhaserOffsetMs = .7,
                    PhaserSweepMs = 3,
                    BitDepth = 8
                },
                "Retro Alarm" => new()
                {
                    Name = name,
                    Waveform = "Square",
                    Frequency = 420,
                    EndFrequency = 900,
                    Duration = 1.1,
                    Decay = .05,
                    Sustain = .65,
                    Release = .12,
                    RepeatHz = 6,
                    PulseWidth = .25,
                    PulseWidthSweep = .35,
                    LowPassHz = 3000,
                    LowPassSweep = 1
                },
                "Retro Impact" => new()
                {
                    Name = name,
                    Waveform = "Noise",
                    Duration = .5,
                    Attack = .002,
                    Decay = .2,
                    Sustain = .2,
                    Release = .22,
                    Volume = .4,
                    SustainPunch = .8,
                    LowPassHz = 5000,
                    LowPassSweep = -4,
                    LowPassResonance = .25,
                    HighPassHz = 90,
                    BitDepth = 8
                },
                _ => new()
                {
                    Name = name
                }
            };
        }
    }
}
