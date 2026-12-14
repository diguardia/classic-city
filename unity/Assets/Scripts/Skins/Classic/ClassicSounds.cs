using System.Collections.Generic;
using UnityEngine;

namespace ClassicCity.Skins.Classic
{
    /// <summary>Plays the original sound effects (Resources/Classic/Sounds) by the names the engine uses.</summary>
    public sealed class ClassicSounds : MonoBehaviour
    {
        AudioSource source;
        readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        public bool enabledSound = true;

        void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
        }

        AudioClip Find(string name)
        {
            if (cache.TryGetValue(name, out var c)) return c;
            c = Resources.Load<AudioClip>("Classic/Sounds/" + name)
                ?? Resources.Load<AudioClip>("Classic/Sounds/" + name.ToLowerInvariant())
                ?? Resources.Load<AudioClip>("Classic/Sounds/" + name.Replace("-", "").ToLowerInvariant());
            cache[name] = c;
            return c;
        }

        public void Play(string name, float volume = 0.8f)
        {
            if (!enabledSound || string.IsNullOrEmpty(name)) return;
            if (lastPlayed.TryGetValue(name, out float t) && Time.unscaledTime - t < 0.25f) return;
            var clip = Find(name);
            if (clip == null) return;
            lastPlayed[name] = Time.unscaledTime;
            source.PlayOneShot(clip, volume);
        }
    }
}
