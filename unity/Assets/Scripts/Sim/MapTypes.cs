// Translated from map_type.h (Micropolis, GPL-3).
//
// C++ `template <typename DATA, int BLKSIZE> class Map` becomes the generic base Map<DATA> (block size passed
// to the constructor) plus one concrete class per typedef used in the engine:
//   MapByte1 = Map<Byte, 1>, MapByte2 = Map<Byte, 2>, MapByte4 = Map<Byte, 4>, MapShort8 = Map<short, 8>.
//
// NOTE for translators: C++ `mapA = mapB;` (operator=, a data copy, e.g. scan.cpp
// `fireStationEffectMap = fireStationMap;`) must be written `mapA.assign(mapB);` in C#.
// A plain C# `=` would alias the two maps.

namespace ClassicCity.Sim
{
    /// <summary>Reduced-resolution map over the world (C++ Map&lt;DATA, BLKSIZE&gt;).</summary>
    public class Map<DATA>
    {
        public readonly int MAP_BLOCKSIZE;
        public readonly int MAP_W;
        public readonly int MAP_H;

        private readonly DATA[] _mapData;
        private readonly DATA _MAP_DEFAULT_VALUE;

        protected Map(int blkSize, DATA defaultValue)
        {
            MAP_BLOCKSIZE = blkSize;
            MAP_W = (Micropolis.WORLD_W + blkSize - 1) / blkSize;
            MAP_H = (Micropolis.WORLD_H + blkSize - 1) / blkSize;
            _MAP_DEFAULT_VALUE = defaultValue;
            // C++ leaves the array uninitialized (the owner clears it); C# zero-fills.
            _mapData = new DATA[MAP_W * MAP_H];
        }

        /// <summary>Copy constructor.</summary>
        protected Map(Map<DATA> map)
        {
            MAP_BLOCKSIZE = map.MAP_BLOCKSIZE;
            MAP_W = map.MAP_W;
            MAP_H = map.MAP_H;
            _MAP_DEFAULT_VALUE = map._MAP_DEFAULT_VALUE;
            _mapData = new DATA[MAP_W * MAP_H];
            for (int i = 0; i < MAP_W * MAP_H; i++) {
                _mapData[i] = map._mapData[i];
            }
        }

        /// <summary>C++ operator=: copy the data (not the default value) from another map.</summary>
        public void assign(Map<DATA> map)
        {
            if (!ReferenceEquals(this, map)) {
                for (int i = 0; i < MAP_W * MAP_H; i++) {
                    _mapData[i] = map._mapData[i];
                }
            }
        }

        public void fill(DATA value)
        {
            for (int i = 0; i < MAP_W * MAP_H; i++) {
                _mapData[i] = value;
            }
        }

        public void clear()
        {
            fill(_MAP_DEFAULT_VALUE);
        }

        /// <summary>Raw storage, indexed [x * MAP_H + y].</summary>
        public DATA[] getBase()
        {
            return _mapData;
        }

        public int getTotalByteSize()
        {
            return System.Runtime.InteropServices.Marshal.SizeOf(typeof(DATA)) * MAP_W * MAP_H;
        }

        public void set(int x, int y, DATA value)
        {
            if (onMap(x, y)) {
                _mapData[x * MAP_H + y] = value;
            }
        }

        public DATA get(int x, int y)
        {
            if (!onMap(x, y)) {
                return _MAP_DEFAULT_VALUE;
            }
            return _mapData[x * MAP_H + y];
        }

        public bool onMap(int x, int y)
        {
            return (x >= 0 && x < MAP_W) && (y >= 0 && y < MAP_H);
        }

        public void worldSet(int x, int y, DATA value)
        {
            if (worldOnMap(x, y)) {
                x /= MAP_BLOCKSIZE;
                y /= MAP_BLOCKSIZE;
                _mapData[x * MAP_H + y] = value;
            }
        }

        public DATA worldGet(int x, int y)
        {
            if (!worldOnMap(x, y)) {
                return _MAP_DEFAULT_VALUE;
            }
            x /= MAP_BLOCKSIZE;
            y /= MAP_BLOCKSIZE;
            return _mapData[x * MAP_H + y];
        }

        public bool worldOnMap(int x, int y)
        {
            return (x >= 0 && x < Micropolis.WORLD_W) && (y >= 0 && y < Micropolis.WORLD_H);
        }
    }

    /// <summary>Map of byte, cluster size 1 (C++ Map&lt;Byte, 1&gt;).</summary>
    public sealed class MapByte1 : Map<byte>
    {
        public MapByte1(byte defaultValue) : base(1, defaultValue) { }
        public MapByte1(MapByte1 map) : base(map) { }
    }

    /// <summary>Map of byte, cluster size 2 (C++ Map&lt;Byte, 2&gt;).</summary>
    public sealed class MapByte2 : Map<byte>
    {
        public MapByte2(byte defaultValue) : base(2, defaultValue) { }
        public MapByte2(MapByte2 map) : base(map) { }
    }

    /// <summary>Map of byte, cluster size 4 (C++ Map&lt;Byte, 4&gt;).</summary>
    public sealed class MapByte4 : Map<byte>
    {
        public MapByte4(byte defaultValue) : base(4, defaultValue) { }
        public MapByte4(MapByte4 map) : base(map) { }
    }

    /// <summary>Map of short, cluster size 8 (C++ Map&lt;short, 8&gt;).</summary>
    public sealed class MapShort8 : Map<short>
    {
        public MapShort8(short defaultValue) : base(8, defaultValue) { }
        public MapShort8(MapShort8 map) : base(map) { }
    }
}
