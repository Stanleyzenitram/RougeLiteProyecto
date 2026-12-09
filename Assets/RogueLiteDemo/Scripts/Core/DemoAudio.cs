using System;
using System.Collections.Generic;
using UnityEngine;

namespace RogueLiteDemo
{
    public enum Sfx
    {
        Slash,
        Hit,
        HeavyHit,
        Dash,
        Power,
        Hurt,
        EnemyDeath,
        Spawn,
        Heal,
        Wave,
        Coin
    }

    /// <summary>
    /// Placeholder audio. Every clip is synthesized at runtime so the demo has
    /// no external dependencies. Replace Play() later with real AudioClips.
    /// </summary>
    public class DemoAudio : MonoBehaviour
    {
        public static DemoAudio Instance { get; private set; }

        private const int SampleRate = 44100;
        private readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
        private AudioSource[] voices;
        private int cursor;
        private bool muted;

        public static DemoAudio Create(Transform parent)
        {
            GameObject go = new GameObject("DemoAudio");
            go.transform.SetParent(parent, false);
            return go.AddComponent<DemoAudio>();
        }

        private void Awake()
        {
            Instance = this;
            muted = false;
            AudioListener.volume = 1f;

            voices = new AudioSource[10];
            for (int i = 0; i < voices.Length; i++)
            {
                AudioSource source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                source.volume = 1f;
                voices[i] = source;
            }

            BuildClips();
        }

        public void Play(Sfx sfx, float volume = 0.65f, float pitchJitter = 0.07f)
        {
            if (voices == null || !clips.TryGetValue(sfx, out AudioClip clip) || clip == null)
                return;

            AudioSource source = voices[cursor];
            cursor = (cursor + 1) % voices.Length;
            source.Stop();
            source.clip = clip;
            source.volume = Mathf.Clamp01(volume);
            source.pitch = 1f + UnityEngine.Random.Range(-pitchJitter, pitchJitter);
            source.Play();
        }

        public bool ToggleMute()
        {
            SetMuted(!muted);
            return muted;
        }

        public void SetMuted(bool value)
        {
            muted = value;
            AudioListener.volume = muted ? 0f : 1f;
        }

        public bool Muted => muted;

        private void OnDestroy()
        {
            foreach (AudioClip clip in clips.Values)
            {
                if (clip != null)
                    DemoAssets.SafeDestroy(clip);
            }

            clips.Clear();
            if (Instance == this)
                Instance = null;
        }

        private void BuildClips()
        {
            // Sword whoosh ------------------------------------------------------
            {
                System.Random rng = new System.Random(11);
                float lp = 0f;
                clips[Sfx.Slash] = MakeClip("Slash", 0.19f, t =>
                {
                    float d = 0.19f;
                    float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                    lp += (n - lp) * 0.28f;
                    float env = Mathf.Pow(Mathf.Clamp01(1f - t / d), 2.2f) * Mathf.Clamp01(t / 0.012f);
                    return lp * env * 2.2f;
                });
            }

            // Light impact ------------------------------------------------------
            {
                System.Random rng = new System.Random(23);
                clips[Sfx.Hit] = MakeClip("Hit", 0.16f, t =>
                {
                    float d = 0.16f;
                    float env = Mathf.Exp(-t * 34f);
                    float freq = Mathf.Lerp(170f, 72f, t / d);
                    float body = Mathf.Sin(2f * Mathf.PI * freq * t);
                    float click = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 90f);
                    return (body * 0.7f + click * 0.6f) * env;
                });
            }

            // Heavy impact ------------------------------------------------------
            {
                System.Random rng = new System.Random(29);
                clips[Sfx.HeavyHit] = MakeClip("HeavyHit", 0.34f, t =>
                {
                    float d = 0.34f;
                    float env = Mathf.Exp(-t * 12f);
                    float freq = Mathf.Lerp(105f, 38f, t / d);
                    float body = Mathf.Sin(2f * Mathf.PI * freq * t);
                    float grit = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 45f);
                    return (body * 0.9f + grit * 0.35f) * env;
                });
            }

            // Dash whoosh -------------------------------------------------------
            {
                System.Random rng = new System.Random(37);
                float lp = 0f;
                clips[Sfx.Dash] = MakeClip("Dash", 0.26f, t =>
                {
                    float d = 0.26f;
                    float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                    lp += (n - lp) * 0.16f;
                    float env = Mathf.Sin(Mathf.Clamp01(t / d) * Mathf.PI * 0.5f) *
                                Mathf.Pow(Mathf.Clamp01(1f - t / d), 1.4f);
                    return lp * env * 2.8f;
                });
            }

            // Zeus power --------------------------------------------------------
            {
                System.Random rng = new System.Random(43);
                float lp = 0f;
                clips[Sfx.Power] = MakeClip("Power", 1.05f, t =>
                {
                    float d = 1.05f;
                    float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                    lp += (n - lp) * 0.08f;

                    float sweep = Mathf.Sin(2f * Mathf.PI *
                        (Mathf.Lerp(720f, 85f, t / d) * t + 0.5f * (85f - 720f) / d * t * t));
                    float sub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(65f, 32f, t / d) * t);
                    float env = Mathf.Exp(-t * 3.2f) * Mathf.Clamp01(t / 0.015f);
                    float crack = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 18f);
                    return (sweep * 0.25f + sub * 0.8f + lp * 0.6f + crack * 0.5f) * env;
                });
            }

            // Player hurt -------------------------------------------------------
            {
                System.Random rng = new System.Random(53);
                clips[Sfx.Hurt] = MakeClip("Hurt", 0.36f, t =>
                {
                    float d = 0.36f;
                    float env = Mathf.Exp(-t * 9f);
                    float body = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(150f, 52f, t / d) * t);
                    float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 28f);
                    return (body * 0.8f + noise * 0.4f) * env;
                });
            }

            // Enemy death -------------------------------------------------------
            {
                System.Random rng = new System.Random(61);
                float lp = 0f;
                clips[Sfx.EnemyDeath] = MakeClip("EnemyDeath", 0.8f, t =>
                {
                    float d = 0.8f;
                    float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                    lp += (n - lp) * 0.1f;
                    float env = Mathf.Exp(-t * 4.5f);
                    float body = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(92f, 30f, t / d) * t);
                    return (body * 0.75f + lp * 0.8f) * env;
                });
            }

            // Spawn portal ------------------------------------------------------
            {
                System.Random rng = new System.Random(67);
                clips[Sfx.Spawn] = MakeClip("Spawn", 1.1f, t =>
                {
                    float d = 1.1f;
                    float env = Mathf.Sin(Mathf.Clamp01(t / d) * Mathf.PI);
                    float freq = Mathf.Lerp(180f, 520f, t / d);
                    float tone = Mathf.Sin(2f * Mathf.PI * freq * t);
                    float air = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.25f;
                    return (tone * 0.45f + air) * env * 0.65f;
                });
            }

            // Heal chime --------------------------------------------------------
            {
                clips[Sfx.Heal] = MakeClip("Heal", 0.75f, t =>
                {
                    float env = Mathf.Exp(-t * 4.5f) * Mathf.Clamp01(t / 0.01f);
                    float a = Mathf.Sin(2f * Mathf.PI * 523.25f * t);
                    float b = Mathf.Sin(2f * Mathf.PI * 783.99f * t) * 0.5f;
                    return (a + b) * env * 0.45f;
                });
            }

            // Wave clear --------------------------------------------------------
            {
                clips[Sfx.Wave] = MakeClip("Wave", 1.0f, t =>
                {
                    float env = Mathf.Exp(-t * 3.2f);
                    float tone = Mathf.Sin(2f * Mathf.PI * 392f * t) * 0.5f +
                                 Mathf.Sin(2f * Mathf.PI * 587.33f * t) * 0.35f;
                    return tone * env * 0.6f;
                });
            }

            // Coin pickup -------------------------------------------------------
            {
                clips[Sfx.Coin] = MakeClip("Coin", 0.28f, t =>
                {
                    float env = Mathf.Exp(-t * 16f) * Mathf.Clamp01(t / 0.008f);
                    float high = Mathf.Sin(2f * Mathf.PI * 1318.5f * t);
                    float low = Mathf.Sin(2f * Mathf.PI * 987.77f * t) * 0.6f;
                    return (high + low) * env * 0.55f;
                });
            }
        }

        private static AudioClip MakeClip(string name, float duration, Func<float, float> sample)
        {
            int count = Mathf.Max(16, Mathf.CeilToInt(duration * SampleRate));
            float[] data = new float[count];
            float peak = 0.0001f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float value = sample(t);
                data[i] = value;
                float abs = Mathf.Abs(value);
                if (abs > peak)
                    peak = abs;
            }

            float gain = 0.88f / peak;
            int fade = Mathf.Max(8, SampleRate / 200);
            for (int i = 0; i < count; i++)
            {
                float fadeIn = Mathf.Clamp01(i / (float)fade);
                float fadeOut = Mathf.Clamp01((count - 1 - i) / (float)fade);
                data[i] *= gain * fadeIn * fadeOut;
            }

            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
