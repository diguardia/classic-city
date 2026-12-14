// Runs the C# port against the golden data produced by tools/golden/gen.mjs (original engine in WASM).
//
//   dotnet run --project tools/GoldenRunner -- [filter] [--ticks N] [--all-diffs]
//
// Exit code 0 when every case matches. On the first divergence of a case it prints the tick and what differs;
// for map differences it asks node for the reference map at that tick and lists the differing cells.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using ClassicCity.Sim;

static class Program
{
    static string root;
    static int maxTicks = int.MaxValue;
    static bool allDiffs;

    static int Main(string[] args)
    {
        root = FindRoot();
        string filter = null;
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--ticks") maxTicks = int.Parse(args[++i]);
            else if (args[i] == "--all-diffs") allDiffs = true;
            else filter = args[i];
        }

        int failed = 0, passed = 0;
        if (filter == null || "rng".Contains(filter))
        {
            if (CheckRng()) passed++; else failed++;
        }
        foreach (var file in Directory.GetFiles(Path.Combine(root, "tests", "golden"), "*.json").OrderBy(f => f))
        {
            string name = Path.GetFileNameWithoutExtension(file);
            if (name == "rng" || name == "build_script") continue;
            if (filter != null && !name.Contains(filter)) continue;
            bool ok;
            try { ok = RunCase(file); }
            catch (Exception e)
            {
                Console.WriteLine($"{name,-30} EXCEPTION {e.GetType().Name}: {e.Message}");
                Console.WriteLine(string.Join("\n", (e.StackTrace ?? "").Split('\n').Take(8)));
                ok = false;
            }
            if (ok) passed++; else failed++;
        }
        Console.WriteLine($"\n{passed} ok, {failed} failed");
        return failed == 0 ? 0 : 1;
    }

    static string FindRoot()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !Directory.Exists(Path.Combine(d.FullName, "tests", "golden"))) d = d.Parent;
        if (d == null) throw new Exception("tests/golden not found");
        return d.FullName;
    }

    static Micropolis NewSim(Recorder rec)
    {
        var m = new Micropolis();
        m.clockMs = () => 1000; // same frozen clock as gen.mjs
        m.callback = rec;
        m.init();
        return m;
    }

    // ---------------------------------------------------------------- RNG

    static bool CheckRng()
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "tests", "golden", "rng.json")));
        var m = NewSim(new Recorder());
        foreach (var s in doc.RootElement.GetProperty("seeds").EnumerateArray())
        {
            int seed = s.GetProperty("seed").GetInt32();
            var expected = s.GetProperty("vals").EnumerateArray().Select(v => v.GetInt32()).ToArray();
            m.seedRandom(seed);
            var got = new List<int>();
            for (int i = 0; i < 64; i++) got.Add(m.simRandom());
            for (int i = 0; i < 32; i++) got.Add(m.getRandom(100));
            for (int i = 0; i < 32; i++) got.Add(m.getRandom16());
            for (int i = 0; i < 32; i++) got.Add(m.getRandom16Signed());
            for (int i = 0; i < 32; i++) got.Add(m.getERandom(50));
            for (int i = 0; i < expected.Length; i++)
            {
                if (expected[i] != got[i])
                {
                    Console.WriteLine($"{"rng",-30} FAIL seed {seed} value #{i}: expected {expected[i]} got {got[i]}");
                    return false;
                }
            }
        }
        Console.WriteLine($"{"rng",-30} ok");
        return true;
    }

    // ---------------------------------------------------------------- cases

    static bool RunCase(string file)
    {
        string name = Path.GetFileNameWithoutExtension(file);
        using var doc = JsonDocument.Parse(File.ReadAllText(file));
        var rootEl = doc.RootElement;
        var setup = rootEl.GetProperty("setup");
        var frames = rootEl.GetProperty("frames");
        var rec = new Recorder();
        var m = NewSim(rec);

        if (setup.TryGetProperty("city", out var city))
        {
            string path = Path.Combine(root, "reference", "MicropolisCore", "content", "micropolis",
                city.GetString().TrimStart('/'));
            if (!m.loadCityFromBytes(File.ReadAllBytes(path), path))
            {
                Console.WriteLine($"{name,-30} FAIL loadCity returned false");
                return false;
            }
        }
        else if (setup.TryGetProperty("generate", out var seedEl))
        {
            m.generateMap(seedEl.GetInt32());
        }
        m.setSpeed(3);
        m.setPasses(1);
        m.seedRandom(12345);
        if (setup.TryGetProperty("script", out var script) && script.GetString() == "buildCity") BuildCity(m, rec);

        int n = frames.GetArrayLength();
        int last = Math.Min(n - 1, maxTicks);
        for (int t = 0; t <= last; t++)
        {
            if (t > 0)
            {
                m.simTick();
                if (m.doAnimation) m.animateTiles();
            }
            var f = frames[t];
            var diffs = Compare(m, rec, f, t);
            rec.events.Clear();
            if (diffs.Count > 0)
            {
                Console.WriteLine($"{name,-30} FAIL at tick {t}");
                foreach (var d in diffs.Take(allDiffs ? 1000 : 12)) Console.WriteLine("    " + d);
                if (diffs.Any(d => d.StartsWith("mapHash"))) PrintMapDiff(name, m, t, f);
                return false;
            }
        }
        string crash = rootEl.TryGetProperty("crash", out var c) && c.ValueKind != JsonValueKind.Null
            ? " (reference engine crashed after this)" : "";
        Console.WriteLine($"{name,-30} ok ({last} ticks){crash}");
        return true;
    }

    static void BuildCity(Micropolis m, Recorder rec)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "tests", "golden", "build_script.json")));
        for (int x = 30; x < 90; x++) for (int y = 30; y < 70; y++) m.setTile(x, y, 0);
        m.setFunds(100000);
        var results = new List<string>();
        foreach (var step in doc.RootElement.EnumerateArray())
        {
            var a = step.EnumerateArray().Select(v => v.GetInt32()).ToArray();
            results.Add(((int)m.doTool((EditingTool)a[0], (short)a[1], (short)a[2])).ToString());
        }
        rec.events.Add("[\"toolResults\",\"" + string.Join(",", results) + "\"]");
    }

    // ---------------------------------------------------------------- comparison

    static readonly HashSet<string> skipKeys = new HashSet<string> { "tick", "map", "events", "sprites", "mapHash" };

    static List<string> Compare(Micropolis m, Recorder rec, JsonElement f, int tick)
    {
        var diffs = new List<string>();
        uint hash = HashMap(m.map);
        uint expectedHash = f.GetProperty("mapHash").GetUInt32();
        if (hash != expectedHash) diffs.Add($"mapHash expected {expectedHash:x8} got {hash:x8}");

        foreach (var p in f.EnumerateObject())
        {
            if (skipKeys.Contains(p.Name)) continue;
            if (p.Value.ValueKind != JsonValueKind.Number && p.Value.ValueKind != JsonValueKind.True &&
                p.Value.ValueKind != JsonValueKind.False) continue; // embind enum objects, e.g. cityClass
            object got = GetMember(m, p.Name);
            if (got == null) { diffs.Add($"{p.Name}: member not found in C#"); continue; }
            double g = Convert.ToDouble(got is Enum ? Convert.ToInt32(got) : got);
            double e = p.Value.ValueKind == JsonValueKind.Number ? p.Value.GetDouble() : (p.Value.GetBoolean() ? 1 : 0);
            if (Math.Abs(g - e) > 1e-3) diffs.Add($"{p.Name}: expected {e} got {g}");
        }

        var expSprites = f.GetProperty("sprites").EnumerateArray()
            .Select(s => string.Join(",", s.EnumerateArray().Select(v => v.GetInt32()))).ToList();
        var gotSprites = new List<string>();
        for (var s = m.spriteList; s != null; s = s.next)
            if (s.frame != 0) gotSprites.Add($"{s.type},{s.frame},{s.x},{s.y}");
        if (!expSprites.SequenceEqual(gotSprites))
            diffs.Add($"sprites expected [{string.Join(" | ", expSprites)}] got [{string.Join(" | ", gotSprites)}]");

        var expEvents = f.GetProperty("events").EnumerateArray().Select(ev => ev.GetRawText().Replace(" ", "")).ToList();
        var gotEvents = rec.events.Select(ev => ev.Replace(" ", "")).ToList();
        if (!expEvents.SequenceEqual(gotEvents))
        {
            int i = 0;
            while (i < expEvents.Count && i < gotEvents.Count && expEvents[i] == gotEvents[i]) i++;
            diffs.Add($"events differ at #{i}: expected {(i < expEvents.Count ? expEvents[i] : "<end>")} got {(i < gotEvents.Count ? gotEvents[i] : "<end>")} " +
                      $"(expected {expEvents.Count} events, got {gotEvents.Count})");
        }

        if (tick == 0 && f.TryGetProperty("map", out var mapB64))
        {
            var exp = DecodeMap(mapB64.GetString());
            var cells = MapCellDiffs(exp, m.map);
            if (cells.Count > 0) diffs.Add($"map cells differ: {cells.Count}; first: {string.Join(" ", cells.Take(10))}");
        }
        return diffs;
    }

    static object GetMember(object o, string name)
    {
        var t = o.GetType();
        var fi = t.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (fi != null) return fi.GetValue(o);
        var pi = t.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        return pi?.GetValue(o);
    }

    static uint HashMap(ushort[,] map)
    {
        uint h = 0x811c9dc5;
        int w = map.GetLength(0), hgt = map.GetLength(1);
        for (int x = 0; x < w; x++)
            for (int y = 0; y < hgt; y++)
            {
                ushort v = map[x, y];
                h ^= (uint)(v & 0xff); h *= 0x01000193;
                h ^= (uint)(v >> 8); h *= 0x01000193;
            }
        return h;
    }

    static ushort[] DecodeMap(string b64)
    {
        var bytes = Convert.FromBase64String(b64);
        var r = new ushort[bytes.Length / 2];
        for (int i = 0; i < r.Length; i++) r[i] = (ushort)(bytes[2 * i] | (bytes[2 * i + 1] << 8));
        return r;
    }

    static List<string> MapCellDiffs(ushort[] exp, ushort[,] map)
    {
        var r = new List<string>();
        int w = map.GetLength(0), hgt = map.GetLength(1);
        for (int x = 0; x < w; x++)
            for (int y = 0; y < hgt; y++)
            {
                ushort e = exp[x * hgt + y], g = map[x, y];
                if (e != g) r.Add($"({x},{y}) exp {e:x4}/tile {e & 0x3ff} got {g:x4}/tile {g & 0x3ff}");
            }
        return r;
    }

    static void PrintMapDiff(string caseName, Micropolis m, int tick, JsonElement f)
    {
        if (tick == 0) return; // already compared cell by cell
        try
        {
            var psi = new ProcessStartInfo("node", $"\"{Path.Combine(root, "tools", "golden", "gen.mjs")}\" dump {caseName} {tick}")
            { RedirectStandardOutput = true, UseShellExecute = false };
            using var p = Process.Start(psi);
            string json = p.StandardOutput.ReadToEnd();
            p.WaitForExit();
            using var doc = JsonDocument.Parse(json);
            var exp = DecodeMap(doc.RootElement.GetProperty("map").GetString());
            var cells = MapCellDiffs(exp, m.map);
            Console.WriteLine($"    map cells differ: {cells.Count}");
            foreach (var c in cells.Take(allDiffs ? 1000 : 15)) Console.WriteLine("      " + c);
        }
        catch (Exception e)
        {
            Console.WriteLine("    (could not get reference map: " + e.Message + ")");
        }
    }

    // ---------------------------------------------------------------- callback recorder

    sealed class Recorder : NullSimCallback
    {
        public readonly List<string> events = new List<string>();

        static string N(float v) => (Math.Round(v * 1e4) / 1e4).ToString(System.Globalization.CultureInfo.InvariantCulture);
        static string S(string s) => JsonSerializer.Serialize(s);
        static string B(bool b) => b ? "true" : "false";

        public override void autoGoto(int x, int y, string message) => events.Add($"[\"autoGoto\",{x},{y},{S(message)}]");
        public override void didLoseGame() => events.Add("[\"didLoseGame\"]");
        public override void didWinGame() => events.Add("[\"didWinGame\"]");
        public override void makeSound(string channel, string sound, int x, int y) => events.Add($"[\"makeSound\",{S(channel)},{S(sound)},{x},{y}]");
        public override void sendMessage(int messageIndex, int x, int y, bool picture, bool important) =>
            events.Add($"[\"sendMessage\",{messageIndex},{x},{y},{B(picture)},{B(important)}]");
        public override void showZoneStatus(int a, int b, int c, int d, int e, int f, int x, int y) =>
            events.Add($"[\"showZoneStatus\",{a},{b},{c},{d},{e},{f},{x},{y}]");
        public override void startEarthquake(int strength) => events.Add($"[\"startEarthquake\",{strength}]");
        public override void updateDemand(float r, float c, float i) => events.Add($"[\"updateDemand\",{N(r)},{N(c)},{N(i)}]");
        public override void updateDate(int year, int month) => events.Add($"[\"updateDate\",{year},{month}]");
    }
}
