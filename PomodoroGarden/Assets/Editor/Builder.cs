
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PomodoroGarden.Editor
{
    public static class Builder
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string AdConfigPath = "Assets/Resources/AdConfig.asset";

        [MenuItem("Pomodoro Garden/Edit ad ids")]
        static void SelectAdConfig() => Selection.activeObject = AssetDatabase.LoadAssetAtPath<AdConfig>(AdConfigPath);

        /// <summary>One-time project setup. Safe to run again: it never overwrites the ad ids.</summary>
        public static void Setup()
        {

            if (AssetDatabase.LoadAssetAtPath<AdConfig>(AdConfigPath) == null)
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<AdConfig>(), AdConfigPath);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" }.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Background;
            cam.orthographic = true;
            cam.cullingMask = 0;
            new GameObject("App", typeof(App));
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            PlayerSettings.companyName = "Pomodoro Garden";
            PlayerSettings.productName = "Pomodoro Garden";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SplashScreen.backgroundColor = Palette.Background;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.anubhav.pomodorogarden");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.forceInternetPermission = true;
            PlayerSettings.Android.bundleVersionCode = 1;
            AssetDatabase.SaveAssets();
            Debug.Log("[Builder] setup done");
        }

        public static void BuildWindowsCheck()
        {
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.runInBackground = true;
            Build(BuildTarget.StandaloneWindows64, "Builds/Check/PomodoroGarden.exe", BuildOptions.Development);
        }

        [MenuItem("Pomodoro Garden/Build test APK")]
        public static void BuildAndroidTest() => Build(BuildTarget.Android, "Builds/PomodoroGarden-test.apk", BuildOptions.Development);

        static void Build(BuildTarget target, string path, BuildOptions options)
        {
            PlayerSettings.SplashScreen.backgroundColor = Palette.Background;
            var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, path, target, options);
            Debug.Log($"[Builder] {target} {report.summary.result}: {path}, errors {report.summary.totalErrors}");
            if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("Build failed: " + path);
        }
    }
}
