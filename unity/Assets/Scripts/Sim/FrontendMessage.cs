// Translated from frontendmessage.h (Micropolis, GPL-3).
//
// Bodies (constructors and sendMessage overrides) come from frontendmessage.cpp:
//   public FrontendMessageDidTool(string tool, int x, int y)
//   public override void sendMessage(Micropolis sim)          // sim.didTool(tool, x, y)
//   public FrontendMessageMakeSound(string channel, string sound, int x, int y)
//   public override void sendMessage(Micropolis sim)          // sim.makeSound(channel, sound, x, y)
// The C++ base sendMessage is pure virtual; here it is an empty virtual so the subclasses compile before
// frontendmessage.cpp is translated (the base class is still abstract).

namespace ClassicCity.Sim
{
    /// <summary>A message to the front-end, queued by ToolEffects and sent after the tool is applied.</summary>
    public abstract class FrontendMessage
    {
        /// <summary>Send the message to the front-end. Overridden in each subclass.</summary>
        public virtual void sendMessage(Micropolis sim)
        {
        }
    }

    /// <summary>Report that a tool was used.</summary>
    public partial class FrontendMessageDidTool : FrontendMessage
    {
        public string tool;
        public int x;
        public int y;
    }

    /// <summary>Request a sound to be played.</summary>
    public partial class FrontendMessageMakeSound : FrontendMessage
    {
        public string channel;
        public string sound;
        public int x;
        public int y;
    }
}
