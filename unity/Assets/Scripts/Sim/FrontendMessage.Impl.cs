// Translated from frontendmessage.cpp (Micropolis, GPL-3).
// Constructors and sendMessage overrides of the classes declared in FrontendMessage.cs.

namespace ClassicCity.Sim
{
    public partial class FrontendMessageDidTool
    {
        public FrontendMessageDidTool(string tool, int x, int y)
        {
            this.tool = tool;
            this.x = x;
            this.y = y;
        }

        /// <summary>Report the tool use to the simulator (C++ narrows x/y to short for didTool).</summary>
        public override void sendMessage(Micropolis sim)
        {
            sim.didTool(this.tool, unchecked((short)this.x), unchecked((short)this.y));
        }
    }

    public partial class FrontendMessageMakeSound
    {
        public FrontendMessageMakeSound(string channel, string sound, int x, int y)
        {
            this.channel = channel;
            this.sound = sound;
            this.x = x;
            this.y = y;
        }

        public override void sendMessage(Micropolis sim)
        {
            sim.makeSound(this.channel, this.sound, this.x, this.y);
        }
    }
}
