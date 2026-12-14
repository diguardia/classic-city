// Translated from position.h and position.cpp (Micropolis, GPL-3).
// position.cpp is fully translated here (constructors + move), so no separate Position.cpp translation is needed.
//
// Position is a struct: the C++ code passes `const Position &` and copies it by value (`Position pos(startPos);`
// then mutates the copy with move()), which is exactly C# struct semantics.
// `const Position &pos` parameters -> `Position pos`; `Position *pos` out-params -> `ref Position pos`.

using System;

namespace ClassicCity.Sim
{
    /// <summary>Directions (C++ enum Direction2). Arithmetic on it works in C# (enum +/- int).</summary>
    public enum Direction2
    {
        DIR2_INVALID,
        DIR2_NORTH,
        DIR2_NORTH_EAST,
        DIR2_EAST,
        DIR2_SOUTH_EAST,
        DIR2_SOUTH,
        DIR2_SOUTH_WEST,
        DIR2_WEST,
        DIR2_NORTH_WEST,

        DIR2_BEGIN = DIR2_NORTH,
        DIR2_END = DIR2_NORTH_WEST + 1,
    }

    public partial class Micropolis
    {
        // Static inline helpers from position.h (usable unqualified inside Micropolis).

        public static Direction2 increment45(Direction2 dir, int count = 1)
        {
            return (Direction2)((int)dir + count);
        }

        public static Direction2 increment90(Direction2 dir)
        {
            return increment45(dir, 2);
        }

        public static Direction2 rotate45(Direction2 dir, int count = 1)
        {
            return (Direction2)((((int)dir - (int)Direction2.DIR2_NORTH + count) & 7) + (int)Direction2.DIR2_NORTH);
        }

        public static Direction2 rotate90(Direction2 dir)
        {
            return rotate45(dir, 2);
        }

        public static Direction2 rotate180(Direction2 dir)
        {
            return rotate45(dir, 4);
        }
    }

    /// <summary>Position on the world map (C++ class Position).</summary>
    public struct Position : IComparable<Position>, IEquatable<Position>
    {
        public int posX;
        public int posY;

        // Position() == default(Position): (0, 0).

        public Position(int x, int y)
        {
            posX = x;
            posY = y;
        }

        /// <summary>Copy constructor (C++ Position(const Position &amp;)). Plain assignment also copies.</summary>
        public Position(Position pos)
        {
            posX = pos.posX;
            posY = pos.posY;
        }

        /// <summary>Copy of pos moved one step in direction dir.</summary>
        public Position(Position pos, Direction2 dir)
        {
            posX = pos.posX;
            posY = pos.posY;
            move(dir);
        }

        /// <summary>Copy of pos offset by (dx, dy), without bounds checks.</summary>
        public Position(Position pos, int dx, int dy)
        {
            posX = pos.posX + dx;
            posY = pos.posY + dy;
        }

        /// <summary>
        /// Move one step in the given direction. Returns false (and clamps the position to the world) if the move
        /// was not possible.
        /// </summary>
        public bool move(Direction2 dir)
        {
            switch (dir) {
                case Direction2.DIR2_INVALID:
                    return true;

                case Direction2.DIR2_NORTH:
                    if (posY > 0) {
                        posY--;
                        return true;
                    }
                    break;

                case Direction2.DIR2_NORTH_EAST:
                    if (posX < Micropolis.WORLD_W - 1 && posY > 0) {
                        posX++;
                        posY--;
                        return true;
                    }
                    // ORIGINAL BUG: missing break in C++, falls through to DIR2_EAST.
                    goto case Direction2.DIR2_EAST;

                case Direction2.DIR2_EAST:
                    if (posX < Micropolis.WORLD_W - 1) {
                        posX++;
                        return true;
                    }
                    break;

                case Direction2.DIR2_SOUTH_EAST:
                    if (posX < Micropolis.WORLD_W - 1 && posY < Micropolis.WORLD_H - 1) {
                        posX++;
                        posY++;
                        return true;
                    }
                    break;

                case Direction2.DIR2_SOUTH:
                    if (posY < Micropolis.WORLD_H - 1) {
                        posY++;
                        return true;
                    }
                    break;

                case Direction2.DIR2_SOUTH_WEST:
                    // ORIGINAL BUG: C++ moves unconditionally and breaks, so the bounds check after it is dead
                    // code; the clamp below repairs the position and the function returns false.
                    posX--;
                    posY++;
                    break;

                case Direction2.DIR2_WEST:
                    if (posX > 0) {
                        posX--;
                        return true;
                    }
                    break;

                case Direction2.DIR2_NORTH_WEST:
                    if (posX > 0 && posY > 0) {
                        posX--;
                        posY--;
                        return true;
                    }
                    break;

                default:
                    throw new InvalidOperationException("NOT_REACHED: Position.move");
            }

            // Movement was not possible, silently repair the position.
            if (posX < 0) posX = 0;
            if (posX >= Micropolis.WORLD_W) posX = Micropolis.WORLD_W - 1;
            if (posY < 0) posY = 0;
            if (posY >= Micropolis.WORLD_H) posY = Micropolis.WORLD_H - 1;
            return false;
        }

        /// <summary>Is the position inside the world?</summary>
        public bool testBounds()
        {
            return (posX >= 0 && posX < Micropolis.WORLD_W
                    && posY >= 0 && posY < Micropolis.WORLD_H);
        }

        /// <summary>C++ operator&lt;: order by posX, then posY (std::map iteration order).</summary>
        public int CompareTo(Position other)
        {
            if (posX != other.posX) return posX < other.posX ? -1 : 1;
            if (posY != other.posY) return posY < other.posY ? -1 : 1;
            return 0;
        }

        public bool Equals(Position other)
        {
            return posX == other.posX && posY == other.posY;
        }

        public override bool Equals(object obj)
        {
            return obj is Position && Equals((Position)obj);
        }

        public override int GetHashCode()
        {
            return posX * 1031 + posY;
        }

        public static bool operator <(Position a, Position b)
        {
            return a.CompareTo(b) < 0;
        }

        public static bool operator >(Position a, Position b)
        {
            return a.CompareTo(b) > 0;
        }

        public override string ToString()
        {
            return "(" + posX + ", " + posY + ")";
        }
    }
}
