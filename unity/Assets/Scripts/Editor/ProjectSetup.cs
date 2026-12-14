using System.IO;
using System.Linq;
using ClassicCity.Game;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ClassicCity.EditorTools
{
    /// <summary>
    /// Configures the project from code so it can be rebuilt from scratch:
    ///   Unity.exe -batchmode -quit -projectPath unity -executeMethod ClassicCity.EditorTools.ProjectSetup.Run
    /// URP pipeline, player settings for Android, the tile material and the Game scene.
    /// </summary>
    public static class ProjectSetup
    {
        const string SettingsFolder = "Assets/Settings";
        const string PipelinePath = SettingsFolder + "/ClassicCity_RPAsset.asset";
        const string RendererPath = SettingsFolder + "/ClassicCity_Renderer.asset";
        const string ScenePath = "Assets/Scenes/Game.unity";
        const string TileMaterialPath = "Assets/Resources/Classic/TileMaterial.mat";

        [MenuItem("Classic City/Configurar proyecto")]
        public static void Run()
        {
            Pipeline();
            Player();
            TileMaterial();
            ToyMaterials();
            Scene();
            AssetDatabase.SaveAssets();
            Debug.Log("[ClassicCity] Proyecto configurado.");
        }

        static void Pipeline()
        {
            Directory.CreateDirectory(SettingsFolder);
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (asset == null)
            {
                var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
                if (renderer == null)
                {
                    renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(renderer, RendererPath);
                }
                asset = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(asset, PipelinePath);
            }
            asset.msaaSampleCount = 1;
            asset.supportsHDR = false;
            asset.shadowDistance = 80f;
            asset.shadowCascadeCount = 1;
            asset.mainLightShadowmapResolution = 2048;
            EditorUtility.SetDirty(asset);
            GraphicsSettings.defaultRenderPipeline = asset;

            // Every quality level uses the same pipeline.
            var settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset").First();
            var so = new SerializedObject(settings);
            var levels = so.FindProperty("m_QualitySettings");
            for (int i = 0; i < levels.arraySize; i++)
                levels.GetArrayElementAtIndex(i).FindPropertyRelative("customRenderPipeline").objectReferenceValue = asset;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Player()
        {
            PlayerSettings.companyName = "Los Cocos";
            PlayerSettings.productName = "Classic City";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.loscocos.classiccity");
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Android, ApiCompatibilityLevel.NET_Standard);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);
            PlayerSettings.SplashScreen.showUnityLogo = false;

            // Input System only (the game uses UnityEngine.InputSystem).
            var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").First();
            var so = new SerializedObject(ps);
            var handler = so.FindProperty("activeInputHandler");
            if (handler != null) { handler.intValue = 1; so.ApplyModifiedPropertiesWithoutUndo(); }
        }

        static void TileMaterial()
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Classic/tiles.png");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(TileMaterialPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(mat, TileMaterialPath);
            }
            mat.shader = Shader.Find("Universal Render Pipeline/Unlit");
            mat.SetTexture("_BaseMap", tex);
            mat.mainTexture = tex;
            mat.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(mat);
        }

        /// <summary>
        /// Materials of the house skin kept in Resources: the tool preview (transparent) and one Simple Lit material
        /// with and without emission, so the shaders the kit creates at runtime are in the Android build.
        /// </summary>
        static void ToyMaterials()
        {
            Directory.CreateDirectory("Assets/Resources/Toy");
            var preview = LoadOrCreate("Assets/Resources/Toy/Preview.mat", "Universal Render Pipeline/Unlit");
            preview.SetFloat("_Surface", 1f);
            preview.SetFloat("_Blend", 0f);
            preview.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            preview.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            preview.SetFloat("_ZWrite", 0f);
            preview.SetOverrideTag("RenderType", "Transparent");
            preview.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            preview.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            preview.SetColor("_BaseColor", new Color(1f, 0.86f, 0.35f, 0.45f));
            EditorUtility.SetDirty(preview);

            var lit = LoadOrCreate("Assets/Resources/Toy/SimpleLitRef.mat", "Universal Render Pipeline/Simple Lit");
            EditorUtility.SetDirty(lit);
            var glow = LoadOrCreate("Assets/Resources/Toy/SimpleLitEmissionRef.mat", "Universal Render Pipeline/Simple Lit");
            glow.EnableKeyword("_EMISSION");
            glow.SetColor("_EmissionColor", Color.white);
            glow.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(glow);
        }

        static Material LoadOrCreate(string path, string shader)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = Shader.Find(shader);
            return mat;
        }

        static void Scene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Game").AddComponent<GameShell>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }

    /// <summary>Pixel-art import settings for everything under Resources/Classic.</summary>
    public sealed class ClassicTextureImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/Classic/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.filterMode = FilterMode.Point;
            ti.mipmapEnabled = false;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.alphaIsTransparency = true;
            ti.sRGBTexture = true;
            ti.maxTextureSize = 2048;
        }
    }
}
