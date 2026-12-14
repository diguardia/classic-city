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
    /// Dev = IL2CPP ARM64 APK (for the phone); Release = IL2CPP ARM64 AAB (needs signing set up, not done yet).
    /// </summary>
    public static class BuildScript
    {
        [MenuItem("Classic City/Build Android (prueba, APK)")]
        public static void BuildAndroidDev() => Build(false);

        public static void BuildAndroidRelease() => Build(true);

        static void Build(bool release)
        {
            ProjectSetup.Run();
            // Same choice as Los Cocos Tycoon: IL2CPP always (64-bit-only phones), faster codegen for test builds.
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android,
                release ? Il2CppCodeGeneration.OptimizeSpeed : Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.Android.targetArchitectures = release
                ? AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7 : AndroidArchitecture.ARM64;
            EditorUserBuildSettings.buildAppBundle = release;
            // Test APKs get the measuring helpers (launch options, fps log); store builds never do.
            PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Android, release ? "" : "CLASSICCITY_DEVTOOLS");

            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", "Android"));
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, release ? "ClassicCity.aab" : "ClassicCity-dev.apk");
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Game.unity" },
                locationPathName = file,
                target = BuildTarget.Android,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[ClassicCity] Build Android: {report.summary.result} -> {file} ({(System.IO.File.Exists(file) ? new System.IO.FileInfo(file).Length : 0) / (1024 * 1024)} MB)");
            if (report.summary.result != BuildResult.Succeeded && Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
}
