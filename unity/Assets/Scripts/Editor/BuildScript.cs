using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ClassicCity.EditorTools
{
    /// <summary>
    /// Android builds from the command line:
    ///   Unity.exe -batchmode -quit -projectPath unity -buildTarget Android -executeMethod ClassicCity.EditorTools.BuildScript.BuildAndroidDev
    ///   Unity.exe -batchmode -quit -projectPath unity -buildTarget Android -executeMethod ClassicCity.EditorTools.BuildScript.BuildAndroidRelease -versionName 1.0.0 -versionCode 1
    /// Dev = IL2CPP ARM64 APK for the phone (Builds/Android/ClassicCity-dev.apk).
    /// Release = signed AAB for Google Play, IL2CPP optimised, ARM64 + ARMv7, native symbols
    /// (Builds/Android/ClassicCity-&lt;version&gt;-&lt;code&gt;.aab). The upload key comes from environment variables, never
    /// from the repo: CLASSICCITY_KEYSTORE, CLASSICCITY_KEYSTORE_PASS, CLASSICCITY_KEY_ALIAS, CLASSICCITY_KEY_PASS
    /// (tools/build-release.ps1 sets them). See docs/PLAY_STORE.md.
    /// </summary>
    public static class BuildScript
    {
        /// <summary>API level Google Play requires for new apps and updates (check every August).</summary>
        public const int TargetSdk = 36;

        [MenuItem("Classic City/Build Android (prueba, APK)")]
        public static void BuildAndroidDev() => Build(false);

        [MenuItem("Classic City/Build Android (release para Google Play)")]
        public static void BuildAndroidRelease() => Build(true);

        static void Build(bool release)
        {
            ProjectSetup.Run();
            var android = NamedBuildTarget.Android;
            // Same choice as Los Cocos Tycoon: IL2CPP always (64-bit-only phones), faster codegen for test builds.
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetIl2CppCodeGeneration(android, release ? Il2CppCodeGeneration.OptimizeSpeed : Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.Android.targetArchitectures = release
                ? AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7 : AndroidArchitecture.ARM64;
            EditorUserBuildSettings.buildAppBundle = release;
            // Test APKs get the measuring helpers (launch options, fps log); store builds never do.
            PlayerSettings.SetScriptingDefineSymbols(android, release ? "" : "CLASSICCITY_DEVTOOLS");

            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", "Android"));
            Directory.CreateDirectory(dir);
            if (!release)
            {
                Run(Path.Combine(dir, "ClassicCity-dev.apk"));
                return;
            }

            string versionName = Arg("-versionName"), versionCode = Arg("-versionCode");
            if (!string.IsNullOrEmpty(versionName)) PlayerSettings.bundleVersion = versionName;
            if (!string.IsNullOrEmpty(versionCode)) PlayerSettings.Android.bundleVersionCode = int.Parse(versionCode);
            PlayerSettings.SetIl2CppCompilerConfiguration(android, Il2CppCompilerConfiguration.Release);
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)TargetSdk;
            // Native symbols so Play Console shows crashes with function names.
            UnityEditor.Android.UserBuildSettings.DebugSymbols.level = Unity.Android.Types.DebugSymbolLevel.SymbolTable;
            UnityEditor.Android.UserBuildSettings.DebugSymbols.format = Unity.Android.Types.DebugSymbolFormat.Zip;
            Debug.Log($"[ClassicCity] Version: {PlayerSettings.bundleVersion} (code {PlayerSettings.Android.bundleVersionCode})");

            // Signed with the upload key (Play App Signing signs what reaches the phones).
            string keystore = Environment.GetEnvironmentVariable("CLASSICCITY_KEYSTORE");
            string storePass = Environment.GetEnvironmentVariable("CLASSICCITY_KEYSTORE_PASS");
            string alias = Environment.GetEnvironmentVariable("CLASSICCITY_KEY_ALIAS");
            string keyPass = Environment.GetEnvironmentVariable("CLASSICCITY_KEY_PASS");
            if (string.IsNullOrEmpty(keystore) || !File.Exists(keystore) || string.IsNullOrEmpty(storePass) || string.IsNullOrEmpty(alias))
            {
                Debug.LogError("[ClassicCity] Missing upload key: set CLASSICCITY_KEYSTORE (existing path), CLASSICCITY_KEYSTORE_PASS, CLASSICCITY_KEY_ALIAS and CLASSICCITY_KEY_PASS.");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }

            string savedKeystore = PlayerSettings.Android.keystoreName, savedAlias = PlayerSettings.Android.keyaliasName;
            bool savedCustom = PlayerSettings.Android.useCustomKeystore;
            try
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = keystore;
                PlayerSettings.Android.keystorePass = storePass;
                PlayerSettings.Android.keyaliasName = alias;
                PlayerSettings.Android.keyaliasPass = string.IsNullOrEmpty(keyPass) ? storePass : keyPass;
                Run(Path.Combine(dir, $"ClassicCity-{PlayerSettings.bundleVersion}-{PlayerSettings.Android.bundleVersionCode}.aab"));
            }
            finally
            {
                // The key path belongs to this machine: it never stays in ProjectSettings.
                PlayerSettings.Android.keystorePass = "";
                PlayerSettings.Android.keyaliasPass = "";
                PlayerSettings.Android.keystoreName = savedKeystore;
                PlayerSettings.Android.keyaliasName = savedAlias;
                PlayerSettings.Android.useCustomKeystore = savedCustom;
            }
        }

        static void Run(string file)
        {
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Game.unity" },
                locationPathName = file,
                target = BuildTarget.Android,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[ClassicCity] Build Android: {report.summary.result} -> {file} ({(File.Exists(file) ? new FileInfo(file).Length : 0) / (1024 * 1024)} MB)");
            if (report.summary.result != BuildResult.Succeeded && Application.isBatchMode) EditorApplication.Exit(1);
        }

        /// <summary>Value of the command-line argument after <paramref name="name"/>, or null.</summary>
        static string Arg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }
    }
}
