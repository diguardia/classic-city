using System;
using System.Collections.Generic;
using ClassicCity.Game;
using ClassicCity.Sim;
using LosCocos.Juguetes;
using UnityEngine;

namespace ClassicCity.Skins.Toy
{
    /// <summary>
    /// House-style sounds, all synthesized at start (no audio files): soft pops for building, a crunch for the
    /// bulldozer, a wooden tic for buttons, and gentle versions of the engine's honks, sirens and explosions.
    /// </summary>
    public sealed class ToySounds : MonoBehaviour, ISkinSounds
    {
        const int Rate = 22050;
        AudioSource source;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        System.Random rng = new System.Random(5);

        public bool enabledSound { get; set; } = true;

        void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            clips["tic"] = Make(0.05f, (t, i) => Sine(1800f, t) * Env(t, 0.002f, 0.04f) * 0.35f);
            clips["pop"] = Make(0.16f, (t, i) => Sine(Mathf.Lerp(720f, 320f, t / 0.16f), t) * Env(t, 0.004f, 0.14f) * 0.6f);
            clips["plop"] = Make(0.22f, (t, i) => (Sine(Mathf.Lerp(420f, 260f, t / 0.22f), t) + 0.4f * Sine(840f, t)) * Env(t, 0.005f, 0.2f) * 0.45f);
            clips["click"] = Make(0.06f, (t, i) => (Noise() * 0.5f + Sine(900f, t)) * Env(t, 0.001f, 0.05f) * 0.35f);
            clips["crunch"] = Make(0.28f, (t, i) => Noise() * Env(t, 0.005f, 0.26f) * (0.5f + 0.5f * Mathf.Sign(Sine(28f, t))) * 0.45f);
            clips["boop"] = Make(0.36f, (t, i) => Sine(t < 0.16f ? 440f : 330f, t) * Env(t % 0.18f, 0.005f, 0.16f) * 0.45f);
            clips["buzz"] = Make(0.18f, (t, i) => Square(140f, t) * Env(t, 0.005f, 0.16f) * 0.18f);
            clips["honk"] = Make(0.3f, (t, i) => (Square(392f, t) + Square(494f, t)) * Env(t, 0.01f, 0.28f) * 0.12f);
            clips["siren"] = Make(1.6f, (t, i) => Sine(620f + 180f * Mathf.Sin(t * Mathf.PI * 2.5f), t) * Env(t, 0.05f, 1.5f) * 0.3f);
            clips["boom"] = Make(0.9f, (t, i) => LowNoise(0.08f) * Env(t, 0.003f, 0.85f) * 0.9f);
            clips["growl"] = Make(1.0f, (t, i) => (LowNoise(0.15f) * 0.7f + Sine(70f, t) * 0.5f) * (0.6f + 0.4f * Sine(5f, t)) * Env(t, 0.08f, 0.9f) * 0.7f);
            clips["horn"] = Make(1.2f, (t, i) => (Sine(110f, t) + 0.5f * Sine(220f, t)) * Env(t, 0.1f, 1.1f) * 0.4f);
            clips["chime"] = Make(0.6f, (t, i) => (Sine(784f, t) * Env(t, 0.005f, 0.3f) + Sine(1047f, Mathf.Max(0, t - 0.12f)) * Env(Mathf.Max(0, t - 0.12f), 0.005f, 0.45f)) * 0.35f);
            UIFactory.ButtonClicked += OnButton;
        }

        void OnDestroy() => UIFactory.ButtonClicked -= OnButton;

        void OnButton() => PlayClip("tic", 0.5f);

        public void OnToolResult(ToolInfo tool, ToolResult result)
        {
            if (tool == null) return;
            if (result == ToolResult.TOOLRESULT_NO_MONEY) { PlayClip("boop"); return; }
            if (result == ToolResult.TOOLRESULT_NEED_BULLDOZE || result == ToolResult.TOOLRESULT_FAILED) { PlayClip("buzz"); return; }
            switch (tool.tool)
            {
                case EditingTool.TOOL_BULLDOZER: PlayClip("crunch", 0.6f); break;
                case EditingTool.TOOL_ROAD:
                case EditingTool.TOOL_RAILROAD:
                case EditingTool.TOOL_WIRE:
                case EditingTool.TOOL_PARK: PlayClip("click", 0.5f); break;
                case EditingTool.TOOL_QUERY: PlayClip("tic"); break;
                case EditingTool.TOOL_RESIDENTIAL:
                case EditingTool.TOOL_COMMERCIAL:
                case EditingTool.TOOL_INDUSTRIAL: PlayClip("plop"); break;
                default: PlayClip("pop"); break;
            }
        }

        /// <summary>Engine sound names (HonkHonk-Low, Siren, Explosion-High...) mapped to the synthesized set.</summary>
        public void Play(string name, float volume = 0.8f)
        {
            if (string.IsNullOrEmpty(name)) return;
            string n = name.ToLowerInvariant();
            string clip = n.Contains("explosion") ? "boom"
                : n.Contains("siren") ? "siren"
                : n.Contains("honk") ? "honk"
                : n.Contains("monster") ? "growl"
                : n.Contains("foghorn") ? "horn"
                : n.Contains("sorry") ? "boop"
                : n.Contains("uhuh") ? "buzz"
                : n.Contains("beep") || n.Contains("query") ? "tic"
                : null;
            if (clip != null) PlayClip(clip, volume);
        }

        public void PlayClip(string name, float volume = 0.8f)
        {
            if (!enabledSound || !clips.TryGetValue(name, out var c)) return;
            if (lastPlayed.TryGetValue(name, out float t) && Time.unscaledTime - t < 0.08f) return;
            lastPlayed[name] = Time.unscaledTime;
            source.PlayOneShot(c, volume);
        }

        // ------------------------------------------------------------ synthesis

        AudioClip Make(float seconds, Func<float, int, float> f)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i / (float)Rate, i), -1f, 1f);
            var clip = AudioClip.Create("toy", n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Sine(float hz, float t) => Mathf.Sin(2f * Mathf.PI * hz * t);
        static float Square(float hz, float t) => Mathf.Sign(Mathf.Sin(2f * Mathf.PI * hz * t));
        float Noise() => (float)(rng.NextDouble() * 2 - 1);

        float low;
        float LowNoise(float k) { low += (Noise() - low) * k; return low * 2.5f; }

        /// <summary>Quick attack, exponential-ish release.</summary>
        static float Env(float t, float attack, float length)
        {
            if (t < 0) return 0;
            if (t < attack) return t / attack;
            float u = (t - attack) / Mathf.Max(0.001f, length - attack);
            return u >= 1f ? 0f : (1f - u) * (1f - u);
        }
    }
}
