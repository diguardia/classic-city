// Translated from tool.h (Micropolis, GPL-3).
//
// MapValue / MapTile (`unsigned short`) are plain `ushort` in C#.
// The MapTileBits enum (PWRBIT, LOMASK, ...) lives as `const int` in Micropolis.Fields.cs.
//
// Left for the tool.cpp translator (ToolEffects is partial):
//   public ToolEffects(Micropolis mpolis)                    // constructor (collections are created here)
//   public void clear()
//   public void modifyWorld()
//   public bool modifyIfEnoughFunding()
//   public ushort getMapValue(Position pos)
//   public void setMapValue(Position pos, ushort mapVal)
//   and these header inlines, omitted here because they call the two methods above:
//   public ushort getMapValue(int x, int y)        { return getMapValue(new Position(x, y)); }
//   public ushort getMapTile(Position pos)         { return (ushort)(getMapValue(pos) & Micropolis.LOMASK); }
//   public ushort getMapTile(int x, int y)         { return (ushort)(getMapValue(new Position(x, y)) & Micropolis.LOMASK); }
//   public void setMapValue(int x, int y, ushort mapVal) { setMapValue(new Position(x, y), mapVal); }
// BuildingProperties is partial: its constructor
//   public BuildingProperties(int xs, int ys, ushort baseTile, EditingTool tool, string tName, bool anim)
// is in tool.cpp (readonly fields may be assigned there).

using System.Collections.Generic;
using System.Diagnostics;

namespace ClassicCity.Sim
{
    /// <summary>Available tools (C++ enum EditingTool). Cast to int to index tables.</summary>
    public enum EditingTool
    {
        TOOL_RESIDENTIAL,
        TOOL_COMMERCIAL,
        TOOL_INDUSTRIAL,
        TOOL_FIRESTATION,
        TOOL_POLICESTATION,
        TOOL_QUERY,
        TOOL_WIRE,
        TOOL_BULLDOZER,
        TOOL_RAILROAD,
        TOOL_ROAD,
        TOOL_STADIUM,
        TOOL_PARK,
        TOOL_SEAPORT,
        TOOL_COALPOWER,
        TOOL_NUCLEARPOWER,
        TOOL_AIRPORT,
        TOOL_NETWORK,
        TOOL_WATER,
        TOOL_LAND,
        TOOL_FOREST,

        TOOL_COUNT,
        TOOL_FIRST = TOOL_RESIDENTIAL,
        TOOL_LAST = TOOL_FOREST,
    }

    /// <summary>
    /// Pending world modifications and costs of a tool action, applied only if the city can pay
    /// (C++ class ToolEffects).
    /// </summary>
    public partial class ToolEffects
    {
        private Micropolis sim;
        private int cost;
        /// <summary>C++ std::map&lt;Position, MapValue&gt; (WorldModificationsMap): iterated in Position order.</summary>
        private SortedDictionary<Position, ushort> modifications = new SortedDictionary<Position, ushort>();
        /// <summary>C++ std::list&lt;FrontendMessage *&gt; (FrontendMessages).</summary>
        private List<FrontendMessage> frontendMessages = new List<FrontendMessage>();

        public int getCost()
        {
            return cost;
        }

        public void addCost(int amount)
        {
            Debug.Assert(amount >= 0);
            cost += amount;
        }

        public void addFrontendMessage(FrontendMessage msg)
        {
            frontendMessages.Add(msg);
        }
    }

    /// <summary>Properties of a building placed by a tool (C++ class BuildingProperties).</summary>
    public partial class BuildingProperties
    {
        public readonly int sizeX;
        public readonly int sizeY;

        /// <summary>Tile value at the top-left of the building.</summary>
        public readonly ushort baseTile;

        public readonly EditingTool tool;

        /// <summary>Name of the tool.</summary>
        public string toolName;

        public readonly bool buildingIsAnimated;
    }
}
