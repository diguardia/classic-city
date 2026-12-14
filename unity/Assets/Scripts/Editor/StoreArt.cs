using System.IO;
using ClassicCity.Skins.Toy;
using LosCocos.Juguetes;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ClassicCity.EditorTools
{
    /// <summary>
    /// The app icon, made from the house look's own models: a little downtown (towers, shops, houses, trees) on a
    /// round island with a sandy beach, over a sky gradient. Writes the layers to Assets/Art/Icon (adaptive
    /// background and foreground, legacy, round), the 512 store icon to store/play-icon-512.png, and assigns them in
    /// Player Settings → Android. Store screenshots and the feature graphic come from the PlayMode test
    /// StoreCaptureTests (they need the game running). See docs/PLAY_STORE.md.
    /// Batch: Unity.exe -batchmode -quit -projectPath unity -executeMethod ClassicCity.EditorTools.StoreArt.GenerateIcons
    /// </summary>
    public static class StoreArt
    {
        public const string IconFolder = "Assets/Art/Icon";
        static string StoreFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "store"));
        const int Size = 1024;
        /// <summary>Visible share of an adaptive layer (72 of 108 dp).</summary>
        const float Visible = 72f / 108f;
        /// <summary>Drawing size inside the layer: within the 66 dp safe circle, with some air.</summary>
        const float ContentShare = 0.62f;

        [MenuItem("Classic City/Generar ícono de la app")]
        public static void GenerateFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            GenerateIcons();
        }

        public static void GenerateIcons()
        {
            Directory.CreateDirectory(IconFolder);
            Directory.CreateDirectory(StoreFolder);

            var foreground = RenderForeground();
            var background = PaintBackground();
            var legacy = Composite(background, foreground, round: false);
            var round = Composite(background, foreground, round: true);

            string bgPath = $"{IconFolder}/icon-background.png", fgPath = $"{IconFolder}/icon-foreground.png";
            string legacyPath = $"{IconFolder}/icon-legacy.png", roundPath = $"{IconFolder}/icon-round.png";
            File.WriteAllBytes(bgPath, background.EncodeToPNG());
            File.WriteAllBytes(fgPath, foreground.EncodeToPNG());
            File.WriteAllBytes(legacyPath, legacy.EncodeToPNG());
            File.WriteAllBytes(roundPath, round.EncodeToPNG());
            File.WriteAllBytes(Path.Combine(StoreFolder, "play-icon-512.png"), Scale(legacy, 512).EncodeToPNG());

            foreach (var p in new[] { bgPath, fgPath, legacyPath, roundPath }) ImportAsIcon(p);
            AssignAndroidIcons(Load(bgPath), Load(fgPath), Load(legacyPath), Load(roundPath));
            Debug.Log("[ClassicCity] Icons written to " + IconFolder + " and " + StoreFolder);
        }

        // ------------------------------------------------------------------ foreground: a tiny downtown

        static Texture2D RenderForeground()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ToyModels.ClearCache();
            var content = new GameObject("Icon").transform;
            var p = ToyKit.Parts;

            // Island: sand ring under a lawn disc, so the beach shows all around.
            p.Cylinder("Sand", content, "Sand", new Vector3(0, -0.22f, 0), 3.9f, 0.2f, 64);
            p.Cylinder("Lawn", content, ToyPalette.ParkLawn, new Vector3(0, -0.1f, 0), 3.45f, 0.1f, 64);

            // The camera looks from -X/-Z: the tall buildings go at the back, the small ones in front.
            // Zone models are 3x3 tiles centred on their model; houses and trees are one tile.
            Place(content, ToyModels.Id(ToyModels.Com, 4 + 5 * 3 + 20 * 2), new Vector3(1.0f, 0, 1.0f), 180);
            Place(content, ToyModels.Id(ToyModels.Res, 3 | 3 << 2 | 1 << 4), new Vector3(-1.6f, 0, 1.3f), 180);
            Place(content, ToyModels.Id(ToyModels.Com, 1 + 5 * 2 + 20 * 1), new Vector3(1.4f, 0, -1.5f), -90);
            Place(content, ToyModels.Id(ToyModels.House, (2 * 3) << 3 | 3), new Vector3(-1.2f, 0, -1.0f), 180);
            Place(content, ToyModels.Id(ToyModels.House, (1 * 3) << 3 | 5), new Vector3(-2.4f, 0, -0.2f), 180);
            Place(content, ToyModels.Id(ToyModels.Fountain, 0), new Vector3(-0.2f, 0, -0.3f), 0);
            Place(content, ToyModels.Id(ToyModels.Trees, 8 | 3), new Vector3(-0.3f, 0, -2.4f), 0);
            Place(content, ToyModels.Id(ToyModels.Trees, 8 | 6), new Vector3(-2.3f, 0, -1.6f), 0);
            Place(content, ToyModels.Id(ToyModels.Trees, 2), new Vector3(2.6f, 0, 0.2f), 0);

            var go = new GameObject("Icon Camera");
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0, 0, 0, 0);
            cam.orthographic = true;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 200f;
            cam.aspect = 1f;
            var urp = go.AddComponent<UniversalAdditionalCameraData>();
            urp.renderPostProcessing = false;
            urp.antialiasing = AntialiasingMode.None; // FXAA wipes the alpha: MSAA instead
            go.transform.rotation = Quaternion.Euler(30f, 45f, 0f);
            Frame(cam, content);

            var lightGo = new GameObject("Sun");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.93f, 0.82f);
            light.intensity = 1.25f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50, -35, 0);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.78f, 0.8f, 0.86f);
            RenderSettings.ambientEquatorColor = new Color(0.72f, 0.68f, 0.64f);
            RenderSettings.ambientGroundColor = new Color(0.5f, 0.44f, 0.4f);

            bool asyncWas = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            var rt = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
            cam.targetTexture = rt;
            cam.Render();
            cam.Render();
            var tex = ReadBack(rt);
            cam.targetTexture = null;
            rt.Release();
            ShaderUtil.allowAsyncCompilation = asyncWas;
            return tex;
        }

        static void Place(Transform parent, int id, Vector3 at, float yaw)
        {
            var root = new GameObject("Model").transform;
            root.SetParent(parent, false);
            root.localPosition = at;
            root.localRotation = Quaternion.Euler(0, yaw, 0);
            foreach (var part in ToyModels.Get(id).parts)
            {
                var go = new GameObject("Part");
                go.transform.SetParent(root, false);
                go.transform.localPosition = part.matrix.GetColumn(3);
                go.transform.localRotation = part.matrix.rotation;
                go.transform.localScale = part.matrix.lossyScale;
                go.AddComponent<MeshFilter>().sharedMesh = part.mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = part.material;
            }
        }

        /// <summary>Centres the content and scales it to fill <see cref="ContentShare"/> of the layer.</summary>
        static void Frame(Camera cam, Transform content)
        {
            var t = cam.transform;
            var renderers = content.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            t.position = bounds.center - t.forward * 50f;
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = -min;
            foreach (var r in renderers)
            {
                var b = r.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents,
                        new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector2 local = t.InverseTransformPoint(corner);
                    min = Vector2.Min(min, local);
                    max = Vector2.Max(max, local);
                }
            }
            Vector2 mid = (min + max) * 0.5f;
            t.position += t.right * mid.x + t.up * mid.y;
            float half = Mathf.Max(max.x - min.x, max.y - min.y) * 0.5f;
            cam.orthographicSize = half / ContentShare;
        }

        // ------------------------------------------------------------------ background: sky over the sea

        static Texture2D PaintBackground()
        {
            Color sky0 = Hex("#7CC7EE"), sky1 = Hex("#D9F1FA"), sea = Hex("#6CC3DF"), seaDeep = Hex("#4FA9CB");
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            var px = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                float v = y / (float)(Size - 1); // 0 bottom, 1 top
                var sky = Color.Lerp(sky1, sky0, Mathf.SmoothStep(0.45f, 1f, v));
                for (int x = 0; x < Size; x++)
                {
                    var c = sky;
                    float u = x / (float)(Size - 1);
                    float horizon = 0.5f + 0.008f * Mathf.Sin(u * 9f);
                    if (v < horizon) c = Color.Lerp(Color.Lerp(seaDeep, sea, v / horizon), sky, Mathf.Clamp01((v - horizon + 0.004f) * 250f));
                    c.a = 1f;
                    px[y * Size + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;

        // ------------------------------------------------------------------ compositing

        /// <summary>What shows of an adaptive icon (the middle 72/108 of the layers), square or round.</summary>
        static Texture2D Composite(Texture2D bg, Texture2D fg, bool round)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            var px = new Color[Size * Size];
            float margin = (1f - Visible) * 0.5f;
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float u = margin + Visible * (x + 0.5f) / Size, v = margin + Visible * (y + 0.5f) / Size;
                    var b = bg.GetPixelBilinear(u, v);
                    var f = fg.GetPixelBilinear(u, v);
                    var c = Color.Lerp(b, new Color(f.r, f.g, f.b, 1f), f.a);
                    c.a = 1f;
                    if (round)
                    {
                        float dx = (x + 0.5f) / Size - 0.5f, dy = (y + 0.5f) / Size - 0.5f;
                        c.a = Mathf.Clamp01((0.5f - Mathf.Sqrt(dx * dx + dy * dy)) * Size);
                    }
                    px[y * Size + x] = c;
                }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        static Texture2D Scale(Texture2D src, int size)
        {
            var rt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(src, rt);
            var tex = ReadBack(rt);
            RenderTexture.ReleaseTemporary(rt);
            return tex;
        }

        static Texture2D ReadBack(RenderTexture rt)
        {
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = previous;
            return tex;
        }

        // ------------------------------------------------------------------ Player Settings

        static void ImportAsIcon(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = Size;
            importer.SaveAndReimport();
        }

        static Texture2D Load(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>(path);

        static void AssignAndroidIcons(Texture2D bg, Texture2D fg, Texture2D legacy, Texture2D round)
        {
            var android = NamedBuildTarget.Android;
            var adaptive = PlayerSettings.GetPlatformIcons(android, AndroidPlatformIconKind.Adaptive);
            foreach (var icon in adaptive) icon.SetTextures(bg, fg);
            PlayerSettings.SetPlatformIcons(android, AndroidPlatformIconKind.Adaptive, adaptive);

            var rounds = PlayerSettings.GetPlatformIcons(android, AndroidPlatformIconKind.Round);
            foreach (var icon in rounds) icon.SetTexture(round);
            PlayerSettings.SetPlatformIcons(android, AndroidPlatformIconKind.Round, rounds);

            var legacies = PlayerSettings.GetPlatformIcons(android, AndroidPlatformIconKind.Legacy);
            foreach (var icon in legacies) icon.SetTexture(legacy);
            PlayerSettings.SetPlatformIcons(android, AndroidPlatformIconKind.Legacy, legacies);

            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { legacy }, IconKind.Application);
            AssetDatabase.SaveAssets();
        }
    }
}
