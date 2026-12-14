// Translated from tool.cpp (Micropolis, GPL-3): ToolEffects and BuildingProperties members.
// The Micropolis tool methods of tool.cpp are in Tool.Impl.cs.

using System.Collections.Generic;

namespace ClassicCity.Sim
{
    public partial class ToolEffects
    {
        /// <summary>Constructor.</summary>
        public ToolEffects(Micropolis mpolis)
        {
            this.sim = mpolis;

            this.clear();
        }

        /// <summary>Reset all effects.</summary>
        public void clear()
        {
            this.cost = 0;
            this.modifications.Clear();
            this.frontendMessages.Clear();
        }

        /// <summary>Apply the stored effects to the simulator world, then clear.</summary>
        public void modifyWorld()
        {
            Micropolis mpolis = this.sim;

            mpolis.spend(this.cost); // Spend the costs
            mpolis.updateFunds();

            /* Modify the world (std::map order = Position operator<). */
            foreach (KeyValuePair<Position, ushort> mod in this.modifications) {
                Position pos = mod.Key;
                mpolis.map[pos.posX, pos.posY] = mod.Value;
            }

            /* And finally send the messages. */
            foreach (FrontendMessage msg in this.frontendMessages) {
                msg.sendMessage(mpolis);
            }

            this.clear();
        }

        /// <summary>If there are enough funds, apply the effects.</summary>
        public bool modifyIfEnoughFunding()
        {
            if (this.sim.totalFunds < this.cost) {
                return false; // Not enough money
            }

            this.modifyWorld();
            return true;
        }

        /// <summary>Map value at pos, taking pending modifications into account.</summary>
        public ushort getMapValue(Position pos)
        {
            ushort value;
            if (!this.modifications.TryGetValue(pos, out value)) {
                return this.sim.map[pos.posX, pos.posY];
            }

            return value;
        }

        /// <summary>Set a new map value.</summary>
        public void setMapValue(Position pos, ushort mapVal)
        {
            this.modifications[pos] = mapVal;
        }

        // Header inlines (tool.h).

        public ushort getMapValue(int x, int y)
        {
            return getMapValue(new Position(x, y));
        }

        public ushort getMapTile(Position pos)
        {
            return (ushort)(getMapValue(pos) & Micropolis.LOMASK);
        }

        public ushort getMapTile(int x, int y)
        {
            return (ushort)(getMapValue(new Position(x, y)) & Micropolis.LOMASK);
        }

        public void setMapValue(int x, int y, ushort mapVal)
        {
            setMapValue(new Position(x, y), mapVal);
        }
    }

    public partial class BuildingProperties
    {
        public BuildingProperties(int xs, int ys, ushort baseTile, EditingTool tool, string tName, bool anim)
        {
            this.sizeX = xs;
            this.sizeY = ys;
            this.baseTile = baseTile;
            this.tool = tool;
            this.toolName = tName;
            this.buildingIsAnimated = anim;
        }
    }
}
