using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ThesisBoss.Editor
{
    public static class DemoBuild
    {
        const string ScenePath = "Assets/Scenes/TezDemo.unity";

        [MenuItem("Thesis/Demo/Create demo scene")]
        public static void CreateScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)); cam.tag = "MainCamera";
            cam.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
            var demo = new GameObject("ThesisDemo").AddComponent<ThesisDemo>();
            demo.hmmJson = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Thesis/Models/hmm_outcome_close_old_emission_v1.json");
            if (demo.hmmJson == null) throw new Exception("HMM model missing");
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        [MenuItem("Thesis/Demo/Build Windows demo")]
        public static string Build()
        {
            CreateScene();
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "OgrenenBoss_TezDemo_" + DateTime.Now.ToString("yyyyMMdd")));
            var options = new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = Path.Combine(dir, "OgrenenBoss_TezDemo.exe"),
                target = BuildTarget.StandaloneWindows64, options = BuildOptions.None };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded) throw new Exception("Build failed: " + report.summary.result + " errors " + report.summary.totalErrors);
            return "TEZDEMO_BUILD " + options.locationPathName;
        }

        public static void BatchBuild()
        {
            try { Debug.Log(Build()); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogError("TEZDEMO_BUILD_FAILED\n" + e); EditorApplication.Exit(1); }
        }
    }
}
