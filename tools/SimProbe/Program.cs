// Save/load round trip check: which tiles change when a running city is saved and loaded back?
using System;
using System.IO;
using ClassicCity.Sim;

string root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../.."));
string cities = Path.Combine(root, "unity", "Assets", "Resources", "Cities");
var m = new Micropolis();
m.resourceLoader = p => File.ReadAllBytes(Path.Combine(cities, Path.GetFileNameWithoutExtension(p) + ".bytes"));
m.init();
m.loadScenario(Scenario.SC_DULLSVILLE);
m.setSpeed(3); m.resume(); m.setPasses(4);
for (int i = 0; i < 90; i++) { m.simTick(); m.animateTiles(); }
var before = (ushort[,])m.map.Clone();
m.saveCityToBytes(out var data);
var m2 = new Micropolis(); m2.init();
m2.loadCityFromBytes(data, "x.cty");
int n = 0;
for (int x = 0; x < Micropolis.WORLD_W; x++)
    for (int y = 0; y < Micropolis.WORLD_H; y++)
    {
        int a = before[x, y], b = m2.map[x, y];
        bool road = (a & 0x3ff) >= Micropolis.ROADBASE && (a & 0x3ff) <= Micropolis.LASTROAD;
        if (!road && (a & Micropolis.LOMASK) != (b & Micropolis.LOMASK))
        {
            if (n++ < 12) Console.WriteLine($"({x},{y}) before {a & 0x3ff} bits {a >> 10:x} after {b & 0x3ff} bits {b >> 10:x}");
        }
    }
Console.WriteLine("differ " + n);
