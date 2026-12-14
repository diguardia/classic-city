using System.Collections.Generic;
using ClassicCity.Game;
using ClassicCity.Sim;
using UnityEngine;

namespace ClassicCity.Skins.Classic
{
    /// <summary>Plays the original sound effects (Resources/Classic/Sounds) by the names the engine uses.</summary>
    public sealed class ClassicSounds : MonoBehaviour, ISkinSounds
    {
        AudioSource source;
        readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        public bool enabledSound { get; set; } = true;

        public void OnToolResult(ToolInfo tool, ToolResult result)
        {
            if (tool == null) return;
            if (result == ToolResult.TOOLRESULT_NO_MONEY) { Play("Sorry"); return; }
            if (result == ToolResult.TOOLRESULT_NEED_BULLDOZE || result == ToolResult.TOOLRESULT_FAILED) { Play("UhUh"); return; }
            Play(ToolSound(tool.tool), 0.6f);
        }

        static string ToolSound(EditingTool t) => t switch
        {
            EditingTool.TOOL_RESIDENTIAL => "res",
            EditingTool.TOOL_COMMERCIAL => "zone",
            EditingTool.TOOL_INDUSTRIAL => "ind",
            EditingTool.TOOL_FIRESTATION => "fire",
            EditingTool.TOOL_POLICESTATION => "police",
            EditingTool.TOOL_QUERY => "query",
            EditingTool.TOOL_WIRE => "wire",
            EditingTool.TOOL_BULLDOZER => "bulldozer",
            EditingTool.TOOL_RAILROAD => "rail",
            EditingTool.TOOL_ROAD => "road",
            EditingTool.TOOL_STADIUM => "stadium",
            EditingTool.TOOL_PARK => "park",
            EditingTool.TOOL_SEAPORT => "seaport",
            EditingTool.TOOL_COALPOWER => "coal",
            EditingTool.TOOL_NUCLEARPOWER => "build",
            EditingTool.TOOL_AIRPORT => "airport",
            _ => "build",
        };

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
