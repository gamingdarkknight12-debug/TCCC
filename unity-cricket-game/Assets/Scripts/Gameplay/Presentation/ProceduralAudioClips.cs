using UnityEngine;

namespace Cricket.Gameplay.Presentation
{
    /// <summary>
    /// Generates short placeholder tones at runtime with AudioClip.Create - no sound asset files
    /// exist in this repo, so these are deliberately synthetic "beep" stand-ins (a sine blip, a
    /// falling tone, a short noise burst), not an attempt to fake real bat/crowd/stadium audio.
    /// Swap AudioManager's clip fields for real recordings whenever the user supplies them.
    /// </summary>
    public static class ProceduralAudioClips
    {
        private const int SampleRate = 44100;

        public static AudioClip CreateTone(string name, float frequencyHz, float durationSeconds, float amplitude = 0.5f)
        {
            int sampleCount = Mathf.Max(1, Mathf.RoundToInt(SampleRate * durationSeconds));
            var samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / SampleRate;
                float envelope = 1f - (float)i / sampleCount;
                samples[i] = Mathf.Sin(2f * Mathf.PI * frequencyHz * t) * amplitude * envelope;
            }

            var clip = AudioClip.Create(name, sampleCount, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public static AudioClip CreateFallingTone(string name, float startFrequencyHz, float endFrequencyHz, float durationSeconds, float amplitude = 0.5f)
        {
            int sampleCount = Mathf.Max(1, Mathf.RoundToInt(SampleRate * durationSeconds));
            var samples = new float[sampleCount];
            float phase = 0f;

            for (int i = 0; i < sampleCount; i++)
            {
                float progress = (float)i / sampleCount;
                float frequency = Mathf.Lerp(startFrequencyHz, endFrequencyHz, progress);
                phase += 2f * Mathf.PI * frequency / SampleRate;
                float envelope = 1f - progress;
                samples[i] = Mathf.Sin(phase) * amplitude * envelope;
            }

            var clip = AudioClip.Create(name, sampleCount, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public static AudioClip CreateNoiseBurst(string name, float durationSeconds, float amplitude = 0.3f, int seed = 12345)
        {
            int sampleCount = Mathf.Max(1, Mathf.RoundToInt(SampleRate * durationSeconds));
            var samples = new float[sampleCount];
            var random = new System.Random(seed);

            for (int i = 0; i < sampleCount; i++)
            {
                float progress = (float)i / sampleCount;
                float envelope = Mathf.Sin(Mathf.PI * progress);
                samples[i] = ((float)random.NextDouble() * 2f - 1f) * amplitude * envelope;
            }

            var clip = AudioClip.Create(name, sampleCount, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
