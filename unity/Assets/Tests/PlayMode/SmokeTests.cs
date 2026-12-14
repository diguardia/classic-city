using System.Collections;
using System.IO;
using ClassicCity.Game;
using ClassicCity.Sim;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ClassicCity.Tests
{
    /// <summary>
    /// Loads the real Game scene, lets the city run, uses a few tools and saves screenshots to docs/images
    /// (category "Capture"). Run headless:
    ///   Unity.exe -batchmode -projectPath unity -runTests -testPlatform PlayMode -testResults r.xml
    /// </summary>
    public class SmokeTests
    {
        static string ImagesDir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "images"));

        GameShell shell;

        IEnumerator LoadGame()
        {
            if (File.Exists(SimHost.SavePath)) File.Delete(SimHost.SavePath);
            PlayerPrefs.DeleteKey("skin"); // as on a fresh install
            Debug.Log("[Smoke] loading scene");
            SceneManager.LoadScene("Game");
            yield return null;
            yield return null;
            shell = Object.FindAnyObjectByType<GameShell>();
            Assert.IsNotNull(shell, "GameShell not found in scene");
            Assert.AreEqual("Juguete", shell.SkinName, "a fresh install starts with the house look");
            shell.UseSkin("Clásico"); // each test picks its look explicitly
            Debug.Log("[Smoke] scene ready");
        }

        [UnityTest]
        public IEnumerator CityRunsAndToolsWork()
        {
            yield return LoadGame();
            var host = shell.Host;
            Assert.IsNotNull(host.Sim.map);

            Debug.Log("[Smoke] load scenario");
            host.LoadScenario(Scenario.SC_DULLSVILLE, "Dullsville");
            Debug.Log("[Smoke] scenario loaded");
            host.Sim.setEnableDisasters(false); // a random flood keeps spreading on reload and muddies the comparison
            int startTime = host.Sim.cityTime;
            host.SetSpeed(4);
            for (int i = 0; i < 90; i++) yield return null;
            Debug.Log("[Smoke] ran frames, cityTime " + host.Sim.cityTime);
            Assert.Greater(host.Sim.cityTime, startTime, "simulation should advance");

            // Bulldoze and lay a road somewhere in the middle; at least one cell must succeed.
            int ok = 0;
            for (int x = 40; x < 50; x++)
            {
                host.ApplyTool(EditingTool.TOOL_BULLDOZER, x, 50);
                if (host.ApplyTool(EditingTool.TOOL_ROAD, x, 50) == ToolResult.TOOLRESULT_OK) ok++;
            }
            Assert.Greater(ok, 0, "road tool should build");

            host.Save();
            Assert.IsTrue(File.Exists(SimHost.SavePath), "save file written");
            int funds = host.Sim.totalFunds;
            var before = (ushort[,])host.Sim.map.Clone();
            Assert.IsTrue(host.LoadSave(), "save loads back");
            Assert.AreEqual(funds, host.Sim.totalFunds, "funds survive save/load");
            int differ = 0;
            for (int x = 0; x < Micropolis.WORLD_W; x++)
                for (int y = 0; y < Micropolis.WORLD_H; y++)
                {
                    // Traffic density is not stored in .cty files (roads reload plain) and animations restart:
                    // the original game behaves the same way.
                    int a = before[x, y], tile = a & Micropolis.LOMASK;
                    bool road = tile >= Micropolis.ROADBASE && tile <= Micropolis.LASTROAD;
                    // Loading runs the original's initial map scan, which can grow or shrink zones: compare the rest.
                    bool zone = tile >= Micropolis.RESBASE;
                    int after = host.Sim.map[x, y] & Micropolis.LOMASK;
                    bool flood = (tile >= Micropolis.FLOOD && tile <= Micropolis.LASTFLOOD) || (after >= Micropolis.FLOOD && after <= Micropolis.LASTFLOOD);
                    if (road || zone || flood || (a & Micropolis.ANIMBIT) != 0) continue;
                    if (tile != (host.Sim.map[x, y] & Micropolis.LOMASK))
                    {
                        differ++;
                        Debug.Log($"[Smoke] tile ({x},{y}) {tile} -> {host.Sim.map[x, y] & Micropolis.LOMASK}");
                    }
                }
            Assert.LessOrEqual(differ, 2, "map tiles survive save/load");
        }

        [UnityTest, Category("Capture")]
        public IEnumerator CaptureScenarios()
        {
            yield return LoadGame();
            var host = shell.Host;
            Directory.CreateDirectory(ImagesDir);

            host.LoadBundledCity("haight", "Haight");
            host.SetSpeed(4);
            for (int i = 0; i < 60; i++) yield return null;
            shell.Input.CenterOn(60, 50);
            shell.Cam.orthographicSize = 14;
            yield return Capture("classic-haight.png");

            shell.Cam.orthographicSize = 40;
            yield return Capture("classic-haight-far.png");

            host.SetOverlay(OverlayKind.Pollution);
            yield return Capture("classic-overlay-pollution.png");
            host.SetOverlay(OverlayKind.None);

            host.LoadScenario(Scenario.SC_TOKYO, "Tokio");
            for (int i = 0; i < 60; i++) yield return null;
            shell.Cam.orthographicSize = 22;
            yield return Capture("classic-tokyo.png");
        }

        [UnityTest, Category("Capture")]
        public IEnumerator CaptureToySkin()
        {
            yield return LoadGame();
            var host = shell.Host;
            Directory.CreateDirectory(ImagesDir);
            shell.UseSkin("Juguete");

            host.LoadBundledCity("haight", "Haight");
            host.SetSpeed(4);
            // Real seconds, not frames: traffic builds up with the simulation and the cars come in by the second.
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 6f) yield return null;
            shell.Input.CenterOn(60, 50);
            shell.Cam.orthographicSize = 7;
            shell.Input.CenterOn(60, 50);
            yield return Capture("toy-haight.png");

            // Information map and the graphs window, in the house look.
            host.SetOverlay(OverlayKind.Traffic);
            yield return null;
            yield return Capture("toy-overlay-traffic.png");
            host.SetOverlay(OverlayKind.None);
            var hud = Object.FindAnyObjectByType<ClassicCity.Skins.CityHud>();
            hud.ShowGraphs();
            yield return Capture("toy-graphs.png");
            hud.CloseModal();

            // Touch picking in the isometric view: the middle of the screen is the cell we centred on.
            var picked = shell.Input.CellPicker(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
            Assert.LessOrEqual(Mathf.Abs(picked.x - 60) + Mathf.Abs(picked.y - 50), 1, $"picked {picked}");

            shell.Cam.orthographicSize = 20;
            shell.Input.CenterOn(60, 50);
            yield return Capture("toy-haight-far.png");

            host.LoadScenario(Scenario.SC_TOKYO, "Tokio");
            for (int i = 0; i < 90; i++) yield return null;
            shell.Cam.orthographicSize = 11;
            shell.Input.CenterOn(70, 35);
            yield return Capture("toy-tokyo.png");

            host.NewCity(1234, GameLevel.LEVEL_EASY, "Nueva");
            for (int i = 0; i < 10; i++) yield return null;
            shell.Cam.orthographicSize = 9;
            shell.Input.CenterOn(60, 50);
            yield return Capture("toy-new.png");
            Debug.Log("[Smoke] " + ClassicCity.Skins.Toy.ToyMapView.LastStats);

            // The beach up close: a rounded coast, sand sloping into the water.
            var coast = FindCoast(host.Sim);
            shell.Cam.orthographicSize = 4;
            shell.Input.CenterOn(coast.x, coast.y);
            for (int i = 0; i < 3; i++) yield return null;
            yield return Capture("toy-coast.png");

            // Zones with no power line: each one shows the lightning bolt above it.
            int zoned = 0;
            for (int y = 30; y < 80 && zoned < 3; y += 4)
                for (int x = 20; x < 100 && zoned < 3; x += 4)
                {
                    bool clear = true;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                            if ((host.Sim.map[x + dx, y + dy] & Micropolis.LOMASK) >= Micropolis.WATER_LOW &&
                                (host.Sim.map[x + dx, y + dy] & Micropolis.LOMASK) <= Micropolis.WATER_HIGH) clear = false;
                    if (!clear) continue;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++) host.ApplyTool(EditingTool.TOOL_BULLDOZER, x + dx, y + dy);
                    var zone = zoned == 1 ? EditingTool.TOOL_COMMERCIAL : EditingTool.TOOL_RESIDENTIAL;
                    if (host.ApplyTool(zone, x, y) == ToolResult.TOOLRESULT_OK && ++zoned == 1) { noPowerX = x; noPowerY = y; }
                    x += 4;
                }
            Assert.Greater(zoned, 0, "could not place a zone");
            host.SetSpeed(3);
            for (int i = 0; i < 60; i++) yield return null;
            shell.Cam.orthographicSize = 6;
            shell.Input.CenterOn(noPowerX + 3, noPowerY);
            yield return Capture("toy-no-power.png");

            shell.UseSkin("Clásico");
        }

        int noPowerX, noPowerY;

        /// <summary>A land tile with water around it in a staircase (several directions): the hardest coast to draw.</summary>
        static Vector2Int FindCoast(Micropolis sim)
        {
            bool W(int x, int y) { int t = sim.map[x, y] & Micropolis.LOMASK; return t >= Micropolis.WATER_LOW && t <= Micropolis.WATER_HIGH; }
            var best = new Vector2Int(60, 50);
            int bestScore = -1;
            for (int y = 8; y < Micropolis.WORLD_H - 8; y++)
                for (int x = 8; x < Micropolis.WORLD_W - 8; x++)
                {
                    int water = 0;
                    for (int dy = -3; dy <= 3; dy++) for (int dx = -3; dx <= 3; dx++) if (W(x + dx, y + dy)) water++;
                    int score = 49 - System.Math.Abs(water - 24) * 2; // about half water
                    if (score > bestScore) { bestScore = score; best = new Vector2Int(x, y); }
                }
            return best;
        }

        /// <summary>
        /// A whole scenario from start to the verdict, through the real game: a scripted player builds a
        /// powered block, the simulation runs flat out (many ticks a frame) with the HUD, the views, the
        /// information maps and the graphs alive, until the engine declares the scenario won or lost.
        /// Any exception or error logged on the way fails the test.
        /// </summary>
        [UnityTest]
        public IEnumerator ScenarioPlaysToTheEnd()
        {
            yield return LoadGame();
            var host = shell.Host;
            shell.UseSkin("Juguete");
            bool won = false, lost = false;
            host.Events.Won += () => won = true;
            host.Events.Lost += () => lost = true;

            host.LoadScenario(Scenario.SC_DULLSVILLE, "Dullsville");
            host.SetSpeed(0); // the test drives the clock
            host.Sim.setAutoBudget(true);
            host.Sim.setEnableDisasters(false);
            int built = BuildBlock(host);
            Debug.Log($"[Smoke] scripted player built {built} things");
            Assert.Greater(built, 0, "the scripted player should be able to build");

            yield return null; // the previous skin's HUD is destroyed at the end of the frame
            var hud = Object.FindAnyObjectByType<ClassicCity.Skins.CityHud>();
            int start = host.Sim.cityTime, lastYear = host.Sim.cityYear;
            var overlays = MapOverlays.All;
            int frame = 0;
            const int MaxCityTime = 48 * 40; // the scenario lasts 30 years; leave room
            while (!won && !lost && host.Sim.cityTime - start < MaxCityTime)
            {
                for (int k = 0; k < 64; k++) host.Sim.simTick();
                host.Sim.animateTiles();
                if (host.Sim.cityYear != lastYear)
                {
                    lastYear = host.Sim.cityYear;
                    host.SetOverlay(overlays[lastYear % overlays.Length]);
                    if (lastYear % 5 == 0) { hud.ShowGraphs(); }
                    else hud.CloseModal();
                }
                frame++;
                yield return null;
            }
            host.SetOverlay(OverlayKind.None);
            Debug.Log($"[Smoke] Dullsville ended in {host.Sim.cityYear} after {frame} frames: won={won} lost={lost}, pop {host.Sim.cityPop}, class {host.Sim.cityClass}");
            Assert.IsTrue(won || lost, "the scenario should reach its verdict within 40 years");
            yield return null;
            shell.UseSkin("Clásico");
        }

        /// <summary>
        /// Every screen of both skins in English: menus, windows, maps, graphs, every engine message, tool and
        /// level. Any text shown without an English translation fails the test (and is listed in the log).
        /// </summary>
        [UnityTest]
        public IEnumerator EverythingIsTranslated()
        {
            yield return LoadGame();
            var host = shell.Host;
            Loc.Missing.Clear();
            Loc.SetForSession(Language.English);
            try
            {
                foreach (var skinName in new[] { "Clásico", "Juguete" })
                {
                    shell.UseSkin(skinName);
                    yield return null;
                    yield return null;
                    var hud = Object.FindAnyObjectByType<ClassicCity.Skins.CityHud>();
                    hud.ShowMenu(); yield return null;
                    hud.ShowOptions(); yield return null;
                    hud.ShowNewCity(); yield return null;
                    hud.ShowScenarios(); yield return null;
                    hud.ShowBundledCities(); yield return null;
                    hud.ShowAbout(); yield return null;
                    hud.ShowBudget(); yield return null;
                    hud.ShowEvaluation(); yield return null;
                    hud.ShowGraphs(); yield return null;
                    hud.ShowOverlays(); yield return null;
                    hud.OnZoneStatus(new SimEvents.ZoneStatus { tileCategory = 11, populationDensity = 2, landValue = 6, crimeRate = 10, pollution = 14, growthRate = 18 });
                    yield return null;
                    hud.OnWon(); yield return null;
                    hud.OnLost(); yield return null;
                    hud.CloseModal();
                    foreach (var k in MapOverlays.All) { host.SetOverlay(k); yield return null; }
                    host.SetOverlay(OverlayKind.None);
                    foreach (var t in ToolCatalog.All) { shell.Input.SelectTool(t); yield return null; }
                    shell.Input.SelectTool(null);
                    if (skinName == "Juguete") yield return Capture("toy-english.png");
                }
                for (int i = 0; i < 70; i++) Texts.Message(i);
                for (int i = 0; i < 32; i++) Texts.TileCategory(i);
                for (int i = 0; i < 22; i++) Texts.Level(i);
                for (int i = 0; i < 12; i++) Texts.Month(i);
                for (int i = 0; i < 6; i++) Texts.CityClass(i);
                for (int i = -1; i < 8; i++) Texts.Problem(i);
                foreach (var t in ToolCatalog.All) Loc.T(t.label);
                foreach (var n in new[] { "Clásico", "Juguete", "Mi ciudad", "Nueva ciudad", "Nueva" }) Loc.T(n);

                if (Loc.Missing.Count > 0)
                    Debug.Log("[Smoke] missing English: \n" + string.Join("\n", Loc.Missing));
                Assert.AreEqual(0, Loc.Missing.Count, "texts without an English translation: " + string.Join(" | ", Loc.Missing));
            }
            finally
            {
                Loc.SetForSession(Language.Spanish);
                shell.UseSkin("Clásico");
            }
        }

        /// <summary>A coal plant, a road grid and some zones on the first clear patch found.</summary>
        static int BuildBlock(SimHost host)
        {
            for (int oy = 10; oy < 90; oy += 6)
                for (int ox = 10; ox < 100; ox += 6)
                {
                    if (host.ApplyTool(EditingTool.TOOL_COALPOWER, ox + 1, oy + 1) != ToolResult.TOOLRESULT_OK) continue;
                    int built = 1;
                    for (int x = ox - 1; x <= ox + 14; x++)
                    {
                        if (host.ApplyTool(EditingTool.TOOL_ROAD, x, oy + 4) == ToolResult.TOOLRESULT_OK) built++;
                        if (host.ApplyTool(EditingTool.TOOL_ROAD, x, oy + 8) == ToolResult.TOOLRESULT_OK) built++;
                    }
                    EditingTool[] zones = { EditingTool.TOOL_RESIDENTIAL, EditingTool.TOOL_COMMERCIAL, EditingTool.TOOL_INDUSTRIAL, EditingTool.TOOL_RESIDENTIAL };
                    for (int i = 0; i < zones.Length; i++)
                        if (host.ApplyTool(zones[i], ox + 4 + i * 3, oy + 6) == ToolResult.TOOLRESULT_OK) built++;
                    for (int x = ox + 3; x <= ox + 4; x++)
                        if (host.ApplyTool(EditingTool.TOOL_WIRE, x, oy + 2) == ToolResult.TOOLRESULT_OK) built++;
                    return built;
                }
            return 0;
        }

        /// <summary>The toy HUD and its main windows the shape of a 20:9 phone (2400×1080), where space is tightest.</summary>
        [UnityTest]
        public IEnumerator PhoneLayout()
        {
            yield return LoadGame();
            shell.UseSkin("Juguete");
            yield return null;
            yield return null;
            var hud = Object.FindAnyObjectByType<ClassicCity.Skins.CityHud>();
            try
            {
                yield return Capture("toy-phone-hud.png", 2400, 1080);
                hud.ShowMenu();
                yield return Capture("toy-phone-menu.png", 2400, 1080);
                hud.ShowOptions();
                yield return Capture("toy-phone-options.png", 2400, 1080);
                hud.ShowScenarios();
                yield return Capture("toy-phone-scenarios.png", 2400, 1080);
                hud.CloseModal();
            }
            finally { shell.UseSkin("Clásico"); }
        }

        IEnumerator Capture(string file, int w = 1920, int h = 1080)
        {
            yield return null; // WaitForEndOfFrame never fires in batch mode
            var rt = new RenderTexture(w, h, 24);
            var prev = shell.Cam.targetTexture;
            shell.Cam.targetTexture = rt;
            // Overlay canvases are not drawn into a camera target: switch them to camera space for the shot.
            var canvases = Object.FindObjectsByType<Canvas>();
            foreach (var c in canvases) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = shell.Cam; c.planeDistance = 1f; }
            yield return null; // let the scalers and layouts follow the target size
            yield return null;
            Canvas.ForceUpdateCanvases();
            shell.Cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(ImagesDir, file), tex.EncodeToPNG());
            shell.Cam.targetTexture = prev;
            RenderTexture.active = null;
            Object.Destroy(rt);
            Object.Destroy(tex);
            foreach (var c in canvases) c.renderMode = RenderMode.ScreenSpaceOverlay;
            yield return null;
        }
    }
}
