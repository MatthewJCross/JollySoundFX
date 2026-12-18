using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using System.IO;

namespace JollySoundFX.Audio
{
    public sealed class AudioService : IDisposable
    {
        private WaveOut? _output;
        private RawSourceWaveStream? _playbackStream;

        public void Play(float[] samples)
        {
            Stop();
            _output = new WaveOut();
            var pcmStream = new MemoryStream(ToPcm(samples), writable: false);
            _playbackStream = new RawSourceWaveStream(pcmStream, new WaveFormat(SoundSynthesizer.SampleRate, 16, 1));
            try
            {
                _output.Init(_playbackStream);
                _output.Play();
            }
            catch
            {
                Stop();
                throw;
            }
        }

        public void Stop()
        {
            var output = _output;
            _output = null;
            if (output != null)
            {
                output.Stop();
                output.Dispose();
            }

            _playbackStream?.Dispose();
            _playbackStream = null;
        }

        public static byte[] ToPcm(float[] samples)
        {
            byte[] bytes = new byte[samples.Length * 2];
            for (int i = 0; i < samples.Length; i++)
            {
                short value = (short)(Math.Clamp(samples[i], -1f, 1f) * 32767);
                bytes[i * 2] = (byte)value;
                bytes[i * 2 + 1] = (byte)(value >> 8);
            }

            return bytes;
        }

        public static void ExportWav(string path, float[] samples)
        {
            using var writer = new WaveFileWriter(path, new WaveFormat(SoundSynthesizer.SampleRate, 16, 1));
            byte[] pcm = ToPcm(samples);
            writer.Write(pcm, 0, pcm.Length);
        }

        public static void ExportWav8(string path, float[] samples, int sampleRate = 22050)
        {
            if (sampleRate <= 0 || sampleRate > SampleRateLimit)
                throw new ArgumentOutOfRangeException(nameof(sampleRate));

            int count = (int)Math.Ceiling(samples.Length * (double)sampleRate / SoundSynthesizer.SampleRate);
            using var writer = new WaveFileWriter(path, new WaveFormat(sampleRate, 8, 1));
            var pcm = new byte[count];
            for (int i = 0; i < count; i++)
            {
                double position = i * (double)SoundSynthesizer.SampleRate / sampleRate;
                int left = Math.Min((int)position, samples.Length - 1);
                int right = Math.Min(left + 1, samples.Length - 1);
                float value = samples.Length == 0 ? 0 : (float)(samples[left] + (samples[right] - samples[left]) * (position - (int)position));
                pcm[i] = (byte)Math.Clamp((int)Math.Round((Math.Clamp(value, -1f, 1f) + 1f) * 127.5f), 0, 255);
            }

            writer.Write(pcm, 0, pcm.Length);
        }

        private const int SampleRateLimit = 192000;

        public static float[] Import(string path)
        {
            using var reader = new AudioFileReader(path);
            ISampleProvider source = reader;
            if (source.WaveFormat.Channels > 1)
                source = new StereoToMonoSampleProvider(source);

            if (source.WaveFormat.SampleRate != SoundSynthesizer.SampleRate)
                source = new WdlResamplingSampleProvider(source, SoundSynthesizer.SampleRate);

            List<float> result = [];
            float[] buffer = new float[8192];
            int read;
            while ((read = source.Read(buffer)) > 0)
            {
                // Limit imported audio to 60 seconds for the initial effects editor.
                int allowed = Math.Min(read, SoundSynthesizer.SampleRate * 60 - result.Count);
                for (int i = 0; i < allowed; i++)
                    result.Add(buffer[i]);

                if (result.Count >= SoundSynthesizer.SampleRate * 60)
                    break;
            }

            return result.ToArray();
        }

        public void Dispose() => Stop();
    }
}