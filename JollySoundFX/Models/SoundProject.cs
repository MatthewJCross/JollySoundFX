using System.IO.Compression;
using System.Text.Json;
using System.IO;

namespace JollySoundFX.Models
{
    public sealed class SoundProject
    {
        public int Version { get; set; } = 5;
        public SoundDefinition Definition { get; set; } = new();
        public List<StoredLayer> Layers { get; set; } = [];
        public int ActiveLayer { get; set; }
        public List<JollySoundFX.Audio.EffectSetting> MasterEffects { get; set; } = [];

        public sealed class StoredLayer
        {
            public string Name { get; set; } = "Layer";
            public double Gain { get; set; } = 1;
            public double OffsetSeconds { get; set; }
            public bool Muted { get; set; }
            public bool Solo { get; set; }
            public List<JollySoundFX.Audio.EffectSetting> Effects { get; set; } = [];
            public string Audio { get; set; } = "";
        }

        public static SoundProject Capture(SoundDefinition definition, IEnumerable<SoundLayer> layers, int active)
        {
            var project = new SoundProject
            {
                Definition = definition,
                ActiveLayer = active
            };

            foreach (var layer in layers)
            {
                byte[] bytes = new byte[layer.Samples.Length * sizeof(float)];
                Buffer.BlockCopy(layer.Samples, 0, bytes, 0, bytes.Length);
                using var output = new MemoryStream();
                using (var gzip = new GZipStream(output, CompressionLevel.Optimal, leaveOpen: true)) gzip.Write(bytes);
                project.Layers.Add(new StoredLayer
                {
                    Name = layer.Name,
                    Gain = layer.Gain,
                    OffsetSeconds = layer.OffsetSeconds,
                    Muted = layer.Muted,
                    Solo = layer.Solo,
                    Effects = layer.Effects,
                    Audio = Convert.ToBase64String(output.ToArray())
                });
            }

            return project;
        }

        public List<SoundLayer> RestoreLayers()
        {
            var result = new List<SoundLayer>();
            foreach (var stored in Layers)
            {
                using var compressed = new MemoryStream(Convert.FromBase64String(stored.Audio));
                using var gzip = new GZipStream(compressed, CompressionMode.Decompress);
                using var raw = new MemoryStream();
                gzip.CopyTo(raw);
                if (raw.Length % sizeof(float) != 0 || raw.Length > 44100L * 60 * 4 * 32)
                    throw new InvalidDataException("Invalid or oversized layer audio.");

                byte[] bytes = raw.ToArray();
                float[] samples = new float[bytes.Length / sizeof(float)];
                Buffer.BlockCopy(bytes, 0, samples, 0, bytes.Length);
                result.Add(new SoundLayer
                {
                    Name = stored.Name,
                    Samples = samples,
                    Gain = stored.Gain,
                    OffsetSeconds = stored.OffsetSeconds,
                    Muted = stored.Muted,
                    Solo = stored.Solo,
                    Effects = stored.Effects ?? []
                });
            }

            return result;
        }
    }
}