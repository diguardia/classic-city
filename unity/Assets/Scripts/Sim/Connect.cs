// Translated from connect.cpp (Micropolis, GPL-3).
// Laying roads, rails and wires, bulldozing, and fixing up connections of neighbouring tiles.

using System;
using static ClassicCity.Sim.ConnectTileCommand;
using static ClassicCity.Sim.ToolResult;

namespace ClassicCity.Sim
{
    public partial class Micropolis
    {
        private static readonly ushort[] RoadTable = {
            ROADS, ROADS2, ROADS, ROADS3,
            ROADS2, ROADS2, ROADS4, ROADS8,
            ROADS, ROADS6, ROADS, ROADS7,
            ROADS5, ROADS10, ROADS9, INTERSECTION,
        };

        private static readonly ushort[] RailTable = {
            LHRAIL, LVRAIL, LHRAIL, LVRAIL2,
            LVRAIL, LVRAIL, LVRAIL3, LVRAIL7,
            LHRAIL, LVRAIL5, LHRAIL, LVRAIL6,
            LVRAIL4, LVRAIL9, LVRAIL8, LVRAIL10,
        };

        private static readonly ushort[] WireTable = {
            LHPOWER, LVPOWER, LHPOWER, LVPOWER2,
            LVPOWER, LVPOWER, LVPOWER3, LVPOWER7,
            LHPOWER, LVPOWER5, LHPOWER, LVPOWER6,
            LVPOWER4, LVPOWER9, LVPOWER8, LVPOWER10,
        };

        /// <summary>Remove road traffic from a tile (map traffic road tiles to their plain road equivalent).</summary>
        private static ushort neutralizeRoad(ushort tile)
        {
            if (tile >= 64 && tile <= 207) {
                tile = (ushort)((tile & 0x000F) + 64);
            }
            return tile;
        }

        /// <summary>Perform a connect-tile command at (x, y), auto-bulldozing where appropriate.</summary>
        public ToolResult connectTile(short x, short y, ConnectTileCommand cmd, ToolEffects effects)
        {
            ToolResult result = TOOLRESULT_OK;

            // Make sure the array subscripts are in bounds.
            if (!testBounds(x, y)) {
                return TOOLRESULT_FAILED;
            }

            // Perform auto-doze if appropriate.
            switch (cmd) {

                case CONNECT_TILE_ROAD:
                case CONNECT_TILE_RAILROAD:
                case CONNECT_TILE_WIRE:

                    // Silently skip auto-bulldoze if no money.
                    if (autoBulldoze) {

                        ushort mapVal = effects.getMapValue(x, y);

                        if ((mapVal & BULLBIT) != 0) {
                            mapVal = (ushort)(mapVal & LOMASK);
                            mapVal = neutralizeRoad(mapVal);

                            /* Maybe this should check BULLBIT instead of checking tile values? */
                            if ((mapVal >= TINYEXP && mapVal <= LASTTINYEXP) ||
                                    (mapVal < HBRIDGE && mapVal != DIRT)) {

                                effects.addCost(1);

                                effects.setMapValue(x, y, DIRT);

                            }
                        }
                    }
                    break;

                default:
                    // Do nothing.
                    break;

            }

            // Perform the command.
            switch (cmd) {

            case CONNECT_TILE_FIX: // Fix zone.
                fixZone(x, y, effects);
                break;

            case CONNECT_TILE_BULLDOZE: // Bulldoze zone.
                result = layDoze(x, y, effects);
                fixZone(x, y, effects);
                break;

            case CONNECT_TILE_ROAD: // Lay road.
                result = layRoad(x, y, effects);
                fixZone(x, y, effects);
                break;

            case CONNECT_TILE_RAILROAD: // Lay railroad.
                result = layRail(x, y, effects);
                fixZone(x, y, effects);
                break;

            case CONNECT_TILE_WIRE: // Lay wire.
                result = layWire(x, y, effects);
                fixZone(x, y, effects);
                break;

            default:
                throw new InvalidOperationException("connectTile: unknown command");

            }

            return result;
        }

        /// <summary>Builldoze a tile (make it a river or dirt).</summary>
        public ToolResult layDoze(int x, int y, ToolEffects effects)
        {
            ushort tile = effects.getMapValue(x, y);

            if ((tile & BULLBIT) == 0) {
                return TOOLRESULT_FAILED;         /* Check dozeable bit. */
            }

            tile = (ushort)(tile & LOMASK);
            tile = neutralizeRoad(tile);

            switch (tile) {
            case HBRIDGE:
            case VBRIDGE:
            case BRWV:
            case BRWH:
            case HBRDG0:
            case HBRDG1:
            case HBRDG2:
            case HBRDG3:
            case VBRDG0:
            case VBRDG1:
            case VBRDG2:
            case VBRDG3:
            case HPOWER:
            case VPOWER:
            case HRAIL:
            case VRAIL:           /* Dozing over water, replace with water. */
                effects.setMapValue(x, y, RIVER);
                break;

            default:              /* Dozing on land, replace with land.  Simple, eh? */
                effects.setMapValue(x, y, DIRT);
                break;
            }

            effects.addCost(1);                     /* Costs $1.00.... */

            return TOOLRESULT_OK;
        }

        /// <summary>Lay a road, and update road around it.</summary>
        public ToolResult layRoad(int x, int y, ToolEffects effects)
        {
            int cost = 10;

            ushort tile = effects.getMapTile(x, y);

            switch (tile) {

            case DIRT:
                effects.setMapValue(x, y, ROADS | BULLBIT | BURNBIT);
                break;

            case RIVER:                   /* Road on Water */
            case REDGE:
            case CHANNEL:                 /* Check how to build bridges, if possible. */
                cost = 50;

                if (x < WORLD_W - 1) {
                    tile = effects.getMapTile(x + 1, y);
                    tile = neutralizeRoad(tile);
                    if (tile == VRAILROAD || tile == HBRIDGE
                                        || (tile >= ROADS && tile <= HROADPOWER)) {
                        effects.setMapValue(x, y, HBRIDGE | BULLBIT);
                        break;
                    }
                }

                if (x > 0) {
                    tile = effects.getMapTile(x - 1, y);
                    tile = neutralizeRoad(tile);
                    if (tile == VRAILROAD || tile == HBRIDGE
                                        || (tile >= ROADS && tile <= INTERSECTION)) {
                        effects.setMapValue(x, y, HBRIDGE | BULLBIT);
                        break;
                    }
                }

                if (y < WORLD_H - 1) {
                    tile = effects.getMapTile(x, y + 1);
                    tile = neutralizeRoad(tile);
                    if (tile == HRAILROAD || tile == VROADPOWER
                                        || (tile >= VBRIDGE && tile <= INTERSECTION)) {
                        effects.setMapValue(x, y, VBRIDGE | BULLBIT);
                        break;
                    }
                }

                if (y > 0) {
                    tile = effects.getMapTile(x, y - 1);
                    tile = neutralizeRoad(tile);
                    if (tile == HRAILROAD || tile == VROADPOWER
                                        || (tile >= VBRIDGE && tile <= INTERSECTION)) {
                        effects.setMapValue(x, y, VBRIDGE | BULLBIT);
                        break;
                    }
                }

                /* Can't do road... */
                return TOOLRESULT_FAILED;

            case LHPOWER:         /* Road on power */
                effects.setMapValue(x, y, VROADPOWER | CONDBIT | BURNBIT | BULLBIT);
                break;

            case LVPOWER:         /* Road on power #2 */
                effects.setMapValue(x, y, HROADPOWER | CONDBIT | BURNBIT | BULLBIT);
                break;

            case LHRAIL:          /* Road on rail */
                effects.setMapValue(x, y, HRAILROAD | BURNBIT | BULLBIT);
                break;

            case LVRAIL:          /* Road on rail #2 */
                effects.setMapValue(x, y, VRAILROAD | BURNBIT | BULLBIT);
                break;

            default:              /* Can't do road */
                return TOOLRESULT_FAILED;

            }

            effects.addCost(cost);
            return TOOLRESULT_OK;
        }

        /// <summary>Lay a rail, and update connections (rail, road, and wire) around it.</summary>
        public ToolResult layRail(int x, int y, ToolEffects effects)
        {
            int cost = 20;

            ushort tile = effects.getMapTile(x, y);

            tile = neutralizeRoad(tile);

            switch (tile) {
            case DIRT:                   /* Rail on Dirt */

                effects.setMapValue(x, y, LHRAIL | BULLBIT | BURNBIT);

                break;

            case RIVER:      /* Rail on Water */
            case REDGE:
            case CHANNEL:    /* Check how to build underwater tunnel, if possible. */

                cost = 100;

                if (x < WORLD_W - 1) {
                    tile = effects.getMapTile(x + 1, y);
                    tile = neutralizeRoad(tile);
                    if (tile == RAILHPOWERV || tile == HRAIL
                                            || (tile >= LHRAIL && tile <= HRAILROAD)) {
                        effects.setMapValue(x, y, HRAIL | BULLBIT);
                        break;
                    }
                }

                if (x > 0) {
                    tile = effects.getMapTile(x - 1, y);
                    tile = neutralizeRoad(tile);
                    if (tile == RAILHPOWERV || tile == HRAIL
                                            || (tile > VRAIL && tile < VRAILROAD)) {
                        effects.setMapValue(x, y, HRAIL | BULLBIT);
                        break;
                    }
                }

                if (y < WORLD_H - 1) {
                    tile = effects.getMapTile(x, y + 1);
                    tile = neutralizeRoad(tile);
                    if (tile == RAILVPOWERH || tile == VRAILROAD
                                            || (tile > HRAIL && tile < HRAILROAD)) {
                        effects.setMapValue(x, y, VRAIL | BULLBIT);
                        break;
                    }
                }

                if (y > 0) {
                    tile = effects.getMapTile(x, y - 1);
                    tile = neutralizeRoad(tile);
                    if (tile == RAILVPOWERH || tile == VRAILROAD
                                            || (tile > HRAIL && tile < HRAILROAD)) {
                        effects.setMapValue(x, y, VRAIL | BULLBIT);
                        break;
                    }
                }

                /* Can't do rail... */
                return TOOLRESULT_FAILED;

            case LHPOWER:             /* Rail on power */
                effects.setMapValue(x, y, RAILVPOWERH | CONDBIT | BURNBIT | BULLBIT);
                break;

            case LVPOWER:             /* Rail on power #2 */
                effects.setMapValue(x, y, RAILHPOWERV | CONDBIT | BURNBIT | BULLBIT);
                break;

            case ROADS:              /* Rail on road */
                effects.setMapValue(x, y, VRAILROAD | BURNBIT | BULLBIT);
                break;

            case ROADS2:              /* Rail on road #2 */
                effects.setMapValue(x, y, HRAILROAD | BURNBIT | BULLBIT);
                break;

            default:              /* Can't do rail */
                return TOOLRESULT_FAILED;
            }

            effects.addCost(cost);
            return TOOLRESULT_OK;
        }

        /// <summary>Lay a wire, and update connections (rail, road, and wire) around it.</summary>
        public ToolResult layWire(int x, int y, ToolEffects effects)
        {
            int cost = 5;

            ushort tile = effects.getMapTile(x, y);

            tile = neutralizeRoad(tile);

            switch (tile) {

            case DIRT:            /* Wire on Dirt */

                effects.setMapValue(x, y, LHPOWER | CONDBIT | BURNBIT | BULLBIT);

                break;

            case RIVER:           /* Wire on Water */
            case REDGE:
            case CHANNEL:         /* Check how to lay underwater wire, if possible. */

                cost = 25;

                if (x < WORLD_W - 1) {
                    tile = effects.getMapValue(x + 1, y);
                    if ((tile & CONDBIT) != 0) {
                        tile = (ushort)(tile & LOMASK);
                        tile = neutralizeRoad(tile);
                        if (tile != HROADPOWER && tile != RAILHPOWERV && tile != HPOWER) {
                            effects.setMapValue(x, y, VPOWER | CONDBIT | BULLBIT);
                            break;
                        }
                    }
                }

                if (x > 0) {
                    tile = effects.getMapValue(x - 1, y);
                    if ((tile & CONDBIT) != 0) {
                        tile = (ushort)(tile & LOMASK);
                        tile = neutralizeRoad(tile);
                        if (tile != HROADPOWER && tile != RAILHPOWERV && tile != HPOWER) {
                            effects.setMapValue(x, y, VPOWER | CONDBIT | BULLBIT);
                            break;
                        }
                    }
                }

                if (y < WORLD_H - 1) {
                    tile = effects.getMapValue(x, y + 1);
                    if ((tile & CONDBIT) != 0) {
                        tile = (ushort)(tile & LOMASK);
                        tile = neutralizeRoad(tile);
                        if (tile != VROADPOWER && tile != RAILVPOWERH && tile != VPOWER) {
                            effects.setMapValue(x, y, HPOWER | CONDBIT | BULLBIT);
                            break;
                        }
                    }
                }

                if (y > 0) {
                    tile = effects.getMapValue(x, y - 1);
                    if ((tile & CONDBIT) != 0) {
                        tile = (ushort)(tile & LOMASK);
                        tile = neutralizeRoad(tile);
                        if (tile != VROADPOWER && tile != RAILVPOWERH && tile != VPOWER) {
                            effects.setMapValue(x, y, HPOWER | CONDBIT | BULLBIT);
                            break;
                        }
                    }
                }

                /* Can't do wire... */
                return TOOLRESULT_FAILED;

            case ROADS:              /* Wire on Road */
                effects.setMapValue(x, y, HROADPOWER | CONDBIT | BURNBIT | BULLBIT);
                break;

            case ROADS2:              /* Wire on Road #2 */
                effects.setMapValue(x, y, VROADPOWER | CONDBIT | BURNBIT | BULLBIT);
                break;

            case LHRAIL:             /* Wire on rail */
                effects.setMapValue(x, y, RAILHPOWERV | CONDBIT | BURNBIT | BULLBIT);
                break;

            case LVRAIL:             /* Wire on rail #2 */
                effects.setMapValue(x, y, RAILVPOWERH | CONDBIT | BURNBIT | BULLBIT);
                break;

            default:              /* Can't do wire */
                return TOOLRESULT_FAILED;

            }

            effects.addCost(cost);
            return TOOLRESULT_OK;
        }

        /// <summary>Update connections (rails, and wire connections) to a zone.</summary>
        public void fixZone(int x, int y, ToolEffects effects)
        {
            fixSingle(x, y, effects);

            if (y > 0) {
                fixSingle(x, y - 1, effects);
            }

            if (x < WORLD_W - 1) {
                fixSingle(x + 1, y, effects);
            }

            if (y < WORLD_H - 1) {
                fixSingle(x, y + 1, effects);
            }

            if (x > 0) {
                fixSingle(x - 1, y, effects);
            }
        }

        /// <summary>Modify road, rails, and wire connections at a given tile.</summary>
        public void fixSingle(int x, int y, ToolEffects effects)
        {
            int adjTile = 0;

            ushort tile = effects.getMapTile(x, y);

            tile = neutralizeRoad(tile);

            if (tile >= ROADS && tile <= INTERSECTION) {           /* Cleanup Road */

                if (y > 0) {
                    tile = effects.getMapTile(x, y - 1);
                    tile = neutralizeRoad(tile);
                    if ((tile == HRAILROAD || (tile >= ROADBASE && tile <= VROADPOWER))
                                        && tile != HROADPOWER && tile != VRAILROAD
                                        && tile != ROADBASE) {
                        adjTile |= 0x0001;
                    }
                }

                if (x < WORLD_W - 1) {
                    tile = effects.getMapTile(x + 1, y);
                    tile = neutralizeRoad(tile);
                    if ((tile == VRAILROAD || (tile >= ROADBASE && tile <= VROADPOWER))
                                        && tile != VROADPOWER && tile != HRAILROAD
                                        && tile != VBRIDGE) {
                        adjTile |= 0x0002;
                    }
                }

                if (y < WORLD_H - 1) {
                    tile = effects.getMapTile(x, y + 1);
                    tile = neutralizeRoad(tile);
                    if ((tile == HRAILROAD || (tile >= ROADBASE && tile <= VROADPOWER))
                                        && tile != HROADPOWER && tile != VRAILROAD
                                        && tile != ROADBASE) {
                        adjTile |= 0x0004;
                    }
                }

                if (x > 0) {
                    tile = effects.getMapTile(x - 1, y);
                    tile = neutralizeRoad(tile);
                    if ((tile == VRAILROAD || (tile >= ROADBASE && tile <= VROADPOWER))
                                        && tile != VROADPOWER && tile != HRAILROAD
                                        && tile != VBRIDGE) {
                        adjTile |= 0x0008;
                    }
                }

                effects.setMapValue(x, y, (ushort)(RoadTable[adjTile] | BULLBIT | BURNBIT));
                return;
            }

            if (tile >= LHRAIL && tile <= LVRAIL10) {         /* Cleanup Rail */

                if (y > 0) {
                    tile = effects.getMapTile(x, y - 1);
                    tile = neutralizeRoad(tile);
                    if (tile >= RAILHPOWERV && tile <= VRAILROAD
                                        && tile != RAILHPOWERV && tile != HRAILROAD
                                        && tile != HRAIL) {
                        adjTile |= 0x0001;
                    }
                }

                if (x < WORLD_W - 1) {
                    tile = effects.getMapTile(x + 1, y);
                    tile = neutralizeRoad(tile);
                    if (tile >= RAILHPOWERV && tile <= VRAILROAD
                                        && tile != RAILVPOWERH && tile != VRAILROAD
                                        && tile != VRAIL) {
                        adjTile |= 0x0002;
                    }
                }

                if (y < WORLD_H - 1) {
                    tile = effects.getMapTile(x, y + 1);
                    tile = neutralizeRoad(tile);
                    if (tile >= RAILHPOWERV && tile <= VRAILROAD
                                        && tile != RAILHPOWERV && tile != HRAILROAD
                                        && tile != HRAIL) {
                        adjTile |= 0x0004;
                    }
                }

                if (x > 0) {
                    tile = effects.getMapTile(x - 1, y);
                    tile = neutralizeRoad(tile);
                    if (tile >= RAILHPOWERV && tile <= VRAILROAD
                                        && tile != RAILVPOWERH && tile != VRAILROAD
                                        && tile != VRAIL) {
                        adjTile |= 0x0008;
                    }
                }

                effects.setMapValue(x, y, (ushort)(RailTable[adjTile] | BULLBIT | BURNBIT));
                return;
            }

            if (tile >= LHPOWER && tile <= LVPOWER10) {         /* Cleanup Wire */

                if (y > 0) {
                    tile = effects.getMapValue(x, y - 1);
                    if ((tile & CONDBIT) != 0) {
                        tile = (ushort)(tile & LOMASK);
                        tile = neutralizeRoad(tile);
                        if (tile != VPOWER && tile != VROADPOWER && tile != RAILVPOWERH) {
                            adjTile |= 0x0001;
                        }
                    }
                }

                if (x < WORLD_W - 1) {
                    tile = effects.getMapValue(x + 1, y);
                    if ((tile & CONDBIT) != 0) {
                        tile = (ushort)(tile & LOMASK);
                        tile = neutralizeRoad(tile);
                        if (tile != HPOWER && tile != HROADPOWER && tile != RAILHPOWERV) {
                            adjTile |= 0x0002;
                        }
                    }
                }

                if (y < WORLD_H - 1) {
                    tile = effects.getMapValue(x, y + 1);
                    if ((tile & CONDBIT) != 0) {
                        tile = (ushort)(tile & LOMASK);
                        tile = neutralizeRoad(tile);
                        if (tile != VPOWER && tile != VROADPOWER && tile != RAILVPOWERH) {
                            adjTile |= 0x0004;
                        }
                    }
                }

                if (x > 0) {
                    tile = effects.getMapValue(x - 1, y);
                    if ((tile & CONDBIT) != 0) {
                        tile = (ushort)(tile & LOMASK);
                        tile = neutralizeRoad(tile);
                        if (tile != HPOWER && tile != HROADPOWER && tile != RAILHPOWERV) {
                            adjTile |= 0x0008;
                        }
                    }
                }

                effects.setMapValue(x, y, (ushort)(WireTable[adjTile] | BLBNCNBIT));
                return;
            }
        }
    }
}
