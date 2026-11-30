using UnityEngine;

namespace TerraRush
{
    /// <summary>
    /// Bộ tổng hợp âm thanh đa vùng sinh thái (Procedural Audio Synthesizer):
    /// 5 bản nhạc nền riêng biệt (Căn cứ Viễn Chinh + Tuyết Lạnh + Rừng Mưa + Núi Lửa + Sa Mạc)
    /// cùng hiệu ứng cờ-lê độ xe, phản lực Turbo, kỹ năng nhân vật, pha lê và đếm ngược.
    /// </summary>
    public static class TerraSoundSynth
    {
        const int SampleRate = 22050;
        static GameObject audioHost;
        static AudioSource bgmSource;
        static AudioSource sfxSource;
        static int currentTrackId = -99;

        static AudioClip clipClick, clipUpgrade, clipCrystal, clipTurbo, clipSkill, clipCountdown, clipStartGo, clipVictory, clipSplash;
        static readonly AudioClip[] bgmClips = new AudioClip[5]; // 0 = BaseCamp, 1..4 = Biomes

        public static void EnsureInitialized()
        {
            if (!Application.isPlaying) return;
            if (audioHost != null) return;
            audioHost = new GameObject("TerraSoundSynth_Host");
            Object.DontDestroyOnLoad(audioHost);

            bgmSource = audioHost.AddComponent<AudioSource>();
            bgmSource.loop = true;
            bgmSource.spatialBlend = 0f;
            bgmSource.volume = ExpeditionProfile.Data.musicVolume * 0.45f;

            sfxSource = audioHost.AddComponent<AudioSource>();
            sfxSource.spatialBlend = 0f;
            sfxSource.volume = ExpeditionProfile.Data.sfxVolume;

            clipClick = BuildTone(0.065f, 680f, 920f, 0.35f, false);
            clipUpgrade = BuildUpgradeWrench();
            clipCrystal = BuildArpeggio(new[] { 587.3f, 880f, 1174.7f }, 0.08f, 0.45f);
            clipTurbo = BuildTurboJet(0.55f);
            clipSkill = BuildArpeggio(new[] { 440f, 659.3f, 880f, 1318.5f }, 0.075f, 0.55f);
            clipCountdown = BuildTone(0.16f, 523.25f, 523.25f, 0.5f, false);
            clipStartGo = BuildArpeggio(new[] { 523.25f, 783.99f, 1046.5f }, 0.12f, 0.65f);
            clipVictory = BuildArpeggio(new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f }, 0.14f, 0.6f);
            clipSplash = BuildTurboJet(0.28f);
        }

        public static void RefreshVolumes()
        {
            EnsureInitialized();
            if (bgmSource == null || sfxSource == null) return;
            bgmSource.volume = ExpeditionProfile.Data.musicVolume * 0.42f;
            sfxSource.volume = ExpeditionProfile.Data.sfxVolume;
        }

        public static void PlayTheme(int themeSlot) // 0 = Căn cứ, 1..4 = 4 Bản đồ
        {
            EnsureInitialized();
            if (bgmSource == null) return;
            int idx = Mathf.Clamp(themeSlot, 0, 4);
            if (currentTrackId == idx && bgmSource.isPlaying) return;
            currentTrackId = idx;

            if (bgmClips[idx] == null)
                bgmClips[idx] = BuildBiomeLoop(idx);

            bgmSource.clip = bgmClips[idx];
            RefreshVolumes();
            bgmSource.Play();
        }

        public static void Click() { EnsureInitialized(); if (sfxSource != null) sfxSource.PlayOneShot(clipClick, 0.55f); }
        public static void UpgradeInstalled() { EnsureInitialized(); if (sfxSource != null) sfxSource.PlayOneShot(clipUpgrade, 0.9f); }
        public static void CrystalPickup() { EnsureInitialized(); if (sfxSource != null) sfxSource.PlayOneShot(clipCrystal, 0.8f); }
        public static void TurboEngage() { EnsureInitialized(); if (sfxSource != null) sfxSource.PlayOneShot(clipTurbo, 0.75f); }
        public static void SkillActivate() { EnsureInitialized(); if (sfxSource != null) sfxSource.PlayOneShot(clipSkill, 0.9f); }
        public static void BeepCount() { EnsureInitialized(); if (sfxSource != null) sfxSource.PlayOneShot(clipCountdown, 0.75f); }
        public static void BeepGo() { EnsureInitialized(); if (sfxSource != null) sfxSource.PlayOneShot(clipStartGo, 0.9f); }
        public static void VictoryFanfare() { EnsureInitialized(); if (sfxSource != null) sfxSource.PlayOneShot(clipVictory, 0.95f); }
        public static void Splash() { EnsureInitialized(); if (sfxSource != null) sfxSource.PlayOneShot(clipSplash, 0.45f); }

        public static AudioClip CreateEngineLoopClip()
        {
            int len = SampleRate * 2;
            float[] buf = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float f = 55f;
                float s = Mathf.Sin(t * f * Mathf.PI * 2f) * 0.45f
                        + Mathf.Sin(t * f * 2f * Mathf.PI * 2f) * 0.28f
                        + Mathf.Sin(t * f * 3f * Mathf.PI * 2f) * 0.15f
                        + (Mathf.PerlinNoise(t * 240f, 1.3f) - 0.5f) * 0.14f;
                buf[i] = Mathf.Clamp(s * 0.65f, -0.9f, 0.9f);
            }
            var c = AudioClip.Create("EngineLoop", len, 1, SampleRate, false);
            c.SetData(buf, 0);
            return c;
        }

        static AudioClip BuildTone(float dur, float fStart, float fEnd, float amp, bool noisy)
        {
            int n = Mathf.Max(64, Mathf.RoundToInt(dur * SampleRate));
            float[] buf = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n;
                float env = Mathf.Sin(Mathf.Min(1f, u * 12f) * Mathf.PI * 0.5f) * (1f - u);
                float freq = Mathf.Lerp(fStart, fEnd, u);
                phase += freq / SampleRate;
                float val = Mathf.Sin(phase * Mathf.PI * 2f) * 0.75f + Mathf.Sin(phase * Mathf.PI * 4f) * 0.25f;
                if (noisy) val += (Random.value * 2f - 1f) * 0.35f;
                buf[i] = val * env * amp;
            }
            var c = AudioClip.Create("Tone", n, 1, SampleRate, false);
            c.SetData(buf, 0);
            return c;
        }

        static AudioClip BuildUpgradeWrench()
        {
            float dur = 0.36f;
            int n = Mathf.RoundToInt(dur * SampleRate);
            float[] buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                // Hai tiếng siết cờ-lê thuỷ lực + tiếng chuông xác nhận công nghệ
                float clunk1 = t < 0.10f ? Mathf.Exp(-t * 45f) * Mathf.Sin(t * 1450f) : 0f;
                float clunk2 = t >= 0.10f && t < 0.20f ? Mathf.Exp(-(t - 0.10f) * 45f) * Mathf.Sin((t - 0.10f) * 1820f) : 0f;
                float chime = t >= 0.14f ? Mathf.Exp(-(t - 0.14f) * 14f) * (Mathf.Sin((t - 0.14f) * 880f * Mathf.PI * 2f) + 0.5f * Mathf.Sin((t - 0.14f) * 1320f * Mathf.PI * 2f)) : 0f;
                buf[i] = Mathf.Clamp((clunk1 + clunk2 + chime * 0.6f) * 0.55f, -0.95f, 0.95f);
            }
            var c = AudioClip.Create("UpgradeWrench", n, 1, SampleRate, false);
            c.SetData(buf, 0);
            return c;
        }

        static AudioClip BuildTurboJet(float dur)
        {
            int n = Mathf.RoundToInt(dur * SampleRate);
            float[] buf = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n;
                float env = Mathf.Sin(u * Mathf.PI);
                float freq = Mathf.Lerp(180f, 640f, u);
                phase += freq / SampleRate;
                float jet = (Mathf.PerlinNoise(i * 0.18f, 3.7f) - 0.5f) * 1.1f + Mathf.Sin(phase * Mathf.PI * 2f) * 0.35f;
                buf[i] = Mathf.Clamp(jet * env * 0.55f, -0.9f, 0.9f);
            }
            var c = AudioClip.Create("TurboJet", n, 1, SampleRate, false);
            c.SetData(buf, 0);
            return c;
        }

        static AudioClip BuildArpeggio(float[] notes, float stepDur, float amp)
        {
            int stepSamples = Mathf.RoundToInt(stepDur * SampleRate);
            int total = stepSamples * notes.Length + SampleRate / 5;
            float[] buf = new float[total];
            for (int s = 0; s < notes.Length; s++)
            {
                int start = s * stepSamples;
                int len = stepSamples + SampleRate / 6;
                float f = notes[s];
                for (int i = 0; i < len && (start + i) < total; i++)
                {
                    float t = i / (float)SampleRate;
                    float env = Mathf.Exp(-t * 9.5f);
                    float w = Mathf.Sin(t * f * Mathf.PI * 2f) * 0.7f + Mathf.Sin(t * f * 2f * Mathf.PI * 2f) * 0.3f;
                    buf[start + i] = Mathf.Clamp(buf[start + i] + w * env * amp, -0.95f, 0.95f);
                }
            }
            var c = AudioClip.Create("Arp", total, 1, SampleRate, false);
            c.SetData(buf, 0);
            return c;
        }

        static AudioClip BuildBiomeLoop(int slot)
        {
            // 8 giây vòng lặp âm nhạc riêng cho từng bản đồ
            float bpm = slot == 3 ? 136f : (slot == 4 ? 130f : (slot == 2 ? 124f : 118f));
            int beats = 16;
            float secPerBeat = 60f / bpm;
            float totalSec = beats * secPerBeat;
            int totalSamples = Mathf.RoundToInt(totalSec * SampleRate);
            float[] buf = new float[totalSamples];

            float[][] scales =
            {
                new[] { 220f, 261.63f, 293.66f, 329.63f, 392f, 440f },        // 0: Căn cứ Viễn Chinh (Khoa học viễn tưởng ấm)
                new[] { 293.66f, 349.23f, 440f, 523.25f, 587.33f, 659.25f },  // 1: Vùng Tuyết Lạnh (Pha lê băng lấp lánh)
                new[] { 196f, 246.94f, 293.66f, 349.23f, 392f, 493.88f },     // 2: Rừng Mưa Nhiệt Đới (Bộ gõ thổ dân sôi động)
                new[] { 146.83f, 155.56f, 196f, 220f, 261.63f, 293.66f },     // 3: Miệng Núi Lửa (Dồn dập công nghiệp nặng)
                new[] { 220f, 233.08f, 277.18f, 293.66f, 329.63f, 415.30f }   // 4: Sa Mạc Bão Cát (Âm hưởng Hoàng Môn Trung Đông)
            };

            float[] scale = scales[Mathf.Clamp(slot, 0, scales.Length - 1)];
            int eighthCount = beats * 2;
            float eighthSec = secPerBeat * 0.5f;

            for (int e = 0; e < eighthCount; e++)
            {
                int start = Mathf.RoundToInt(e * eighthSec * SampleRate);
                int noteIdx = (e * 3 + (e / 4)) % scale.Length;
                float leadFreq = scale[noteIdx];
                float bassFreq = scale[(e / 8) % 3] * 0.5f;
                bool isKick = (e % 2 == 0);
                bool isSnare = (e % 4 == 2);

                int segLen = Mathf.Min(Mathf.RoundToInt(eighthSec * 1.4f * SampleRate), totalSamples - start);
                for (int i = 0; i < segLen; i++)
                {
                    float t = i / (float)SampleRate;
                    float sample = 0f;

                    // Trống Kick
                    if (isKick && t < 0.16f)
                        sample += Mathf.Sin(t * Mathf.Lerp(130f, 42f, t / 0.16f) * Mathf.PI * 2f) * Mathf.Exp(-t * 22f) * 0.48f;

                    // Bộ gõ Snare / Trống rừng
                    if (isSnare && t < 0.12f)
                        sample += ((Mathf.PerlinNoise(i * 0.35f, e) - 0.5f) * 0.45f + Mathf.Sin(t * 210f * Mathf.PI * 2f) * 0.25f) * Mathf.Exp(-t * 26f);

                    // Bassline
                    sample += Mathf.Sin(t * bassFreq * Mathf.PI * 2f) * Mathf.Exp(-t * 5.5f) * 0.28f;

                    // Giai điệu Lead theo từng hệ sinh thái
                    float env = Mathf.Exp(-t * (slot == 1 ? 6.5f : 8.5f));
                    float harmonic = slot == 3 ? Mathf.Sign(Mathf.Sin(t * leadFreq * Mathf.PI * 2f)) * 0.35f : Mathf.Sin(t * leadFreq * 2f * Mathf.PI * 2f) * 0.35f;
                    sample += (Mathf.Sin(t * leadFreq * Mathf.PI * 2f) * 0.65f + harmonic) * env * 0.24f;

                    buf[start + i] = Mathf.Clamp(buf[start + i] + sample, -0.92f, 0.92f);
                }
            }

            var clip = AudioClip.Create("BiomeLoop_" + slot, totalSamples, 1, SampleRate, false);
            clip.SetData(buf, 0);
            return clip;
        }
    }
}
