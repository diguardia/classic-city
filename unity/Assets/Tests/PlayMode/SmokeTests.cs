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
                    if (road || zone || (a & Micropolis.ANIMBIT) != 0) continue;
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
            for (int i = 0; i < 60; i++) yield return null;
            shell.Input.CenterOn(60, 50);
            shell.Cam.orthographicSize = 7;
            shell.Input.CenterOn(60, 50);
            yield return Capture("toy-haight.png");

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

            shell.UseSkin("Clásico");
        }

        IEnumerator Capture(string file)
        {
            yield return null; // WaitForEndOfFrame never fires in batch mode
            // Overlay canvases are not drawn into a camera target: switch them to camera space for the shot.
            var canvases = Object.FindObjectsByType<Canvas>();
            foreach (var c in canvases) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = shell.Cam; c.planeDistance = 1f; }
            Canvas.ForceUpdateCanvases();

            const int w = 1920, h = 1080;
            var rt = new RenderTexture(w, h, 24);
            var prev = shell.Cam.targetTexture;
            shell.Cam.targetTexture = rt;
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
