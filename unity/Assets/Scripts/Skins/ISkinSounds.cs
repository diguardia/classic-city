using ClassicCity.Game;
using ClassicCity.Sim;

namespace ClassicCity.Skins
{
    /// <summary>Sound side of a skin, so menus can toggle it and tools can give feedback.</summary>
    public interface ISkinSounds
    {
        bool enabledSound { get; set; }
        void Play(string name, float volume = 0.8f);
        void OnToolResult(ToolInfo tool, ToolResult result);
    }
}
