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
    /// Google Play images: phone screenshots (1920x1080) in each store language, written to store/screenshots/&lt;lang&gt;,
    /// and the 1024x500 feature graphic (store/feature.png). Not part of the normal run (category "StoreCapture"):
    ///   Unity.exe -batchmode -projectPath unity -runTests -testPlatform PlayMode -testCategory StoreCapture -testResults r.xml
    /// Re-run it whenever the look or the HUD changes. See docs/PLAY_STORE.md.
    /// </summary>
    [Category("StoreCapture")]
    public class StoreCaptureTests
    {
        static string StoreDir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "store"));

        GameShell shell;

        [UnityTest]
        public IEnumerator CaptureStoreImages()
        {
            if (File.Exists(SimHost.SavePath)) File.Delete(SimHost.SavePath);
            SceneManager.LoadScene("Game");
            yield return null;
            yield return null;
            shell = Object.FindAnyObjectByType<GameShell>();
            Assert.IsNotNull(shell, "GameShell not found in scene");

            yield return Shots(Language.Spanish, "es-419");
            yield return Shots(Language.English, "en-US");

            // Feature graphic: the toy city from a bit further away, no HUD.
            Loc.SetForSession(Language.Spanish);
            shell.UseSkin("Juguete");
            shell.Host.LoadBundledCity("haight", "Haight");
            yield return Run(4f);
            shell.Cam.orthographicSize = 9;
            shell.Input.CenterOn(60, 50);
            yield return Capture(Path.Combine(StoreDir, "feature.png"), 1024, 500, hud: false);
        }

        IEnumerator Shots(Language lang, string folder)
        {
            string dir = Path.Combine(StoreDir, "screenshots", folder);
            Directory.CreateDirectory(dir);
            foreach (var old in Directory.GetFiles(dir, "*.png")) File.Delete(old);
            Loc.SetForSession(lang);
            shell.UseSkin("Juguete");
            yield return null;
            var host = shell.Host;
            int n = 0;
            string Next() => Path.Combine(dir, $"{++n}.png");

            host.LoadBundledCity("haight", "Haight");
            host.SetSpeed(4);
            yield return Run(6f);
            shell.Cam.orthographicSize = 7;
            shell.Input.CenterOn(60, 50);
            yield return Capture(Next());

            shell.Cam.orthographicSize = 18;
            shell.Input.CenterOn(60, 50);
            yield return Capture(Next());

            host.SetOverlay(OverlayKind.Traffic);
            yield return null;
            yield return Capture(Next());
            host.SetOverlay(OverlayKind.None);

            var hud = Object.FindAnyObjectByType<ClassicCity.Skins.CityHud>();
            hud.ShowGraphs();
            yield return Capture(Next());
            hud.CloseModal();

            host.LoadScenario(Scenario.SC_TOKYO, lang == Language.Spanish ? "Tokio" : "Tokyo");
            yield return Run(2f);
            shell.Cam.orthographicSize = 11;
            shell.Input.CenterOn(70, 35);
            yield return Capture(Next());

            // The original look, for those who remember it.
            shell.UseSkin("Clásico");
            host.LoadBundledCity("haight", "Haight");
            yield return Run(1f);
            shell.Input.CenterOn(60, 50);
            shell.Cam.orthographicSize = 14;
            yield return Capture(Next());
            shell.UseSkin("Juguete");
        }

        static IEnumerator Run(float seconds)
        {
            // Real seconds, not frames: traffic builds up with the simulation and the cars come in by the second.
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < seconds) yield return null;
        }

        IEnumerator Capture(string path, int w = 1920, int h = 1080, bool hud = true)
        {
            yield return null; // WaitForEndOfFrame never fires in batch mode
            var canvases = Object.FindObjectsByType<Canvas>();
            // Overlay canvases are not drawn into a camera target: switch them to camera space for the shot.
            foreach (var c in canvases)
            {
                if (!hud) { c.enabled = false; continue; }
                c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = shell.Cam; c.planeDistance = 1f;
            }
            Canvas.ForceUpdateCanvases();

            var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            var prev = shell.Cam.targetTexture;
            shell.Cam.targetTexture = rt;
            shell.Cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            shell.Cam.targetTexture = prev;
            RenderTexture.active = null;
            Object.Destroy(rt);
            Object.Destroy(tex);
            foreach (var c in canvases)
            {
                if (!hud) { c.enabled = true; continue; }
                c.renderMode = RenderMode.ScreenSpaceOverlay;
            }
            yield return null;
        }
    }
}
