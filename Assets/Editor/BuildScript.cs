// Sound Safe - تیم همدل
// ساخت خودکار بدون باز کردن ادیتور:
// Unity -batchmode -quit -projectPath . -executeMethod Hamdel.SoundSafe.Editor.BuildScript.BuildAndroid
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hamdel.SoundSafe.Editor
{
    public static class BuildScript
    {
        const string ScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("Sound Safe/Build Android APK")]
        public static void BuildAndroid()
        {
            EnsureScene();
            ApplySettings();
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26; // اندروید ۸، حداقل لازم برای دسترس‌پذیری
            EditorUserBuildSettings.buildAppBundle = false;
            Run(BuildTarget.Android, "Build/Android/SoundSafe.apk");
        }

        [MenuItem("Sound Safe/Build Windows")]
        public static void BuildWindows()
        {
            EnsureScene();
            ApplySettings();
            Run(BuildTarget.StandaloneWindows64, "Build/Windows/SoundSafe.exe");
        }

        static void ApplySettings()
        {
            PlayerSettings.companyName = "Hamdel";
            PlayerSettings.productName = "Sound Safe";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "cc.hamdel.soundsafe");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "cc.hamdel.soundsafe");
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.runInBackground = false;
        }

        // صحنهٔ خالی می‌سازیم؛ خود بازی با RuntimeInitializeOnLoadMethod سر هم می‌شه
        static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        static void Run(BuildTarget target, string output)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = output,
                target = target,
                options = BuildOptions.None,
            });
            var s = report.summary;
            Debug.Log($"[SoundSafe] {s.result} {output} {s.totalSize} bytes, {s.totalErrors} errors");
            if (Application.isBatchMode)
                EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
