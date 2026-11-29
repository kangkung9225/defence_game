using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DefenceGame.EditorTools
{
    /// <summary>
    /// CI/에이전트가 커맨드 라인에서 Android APK를 만들 때 쓰는 진입점.
    /// 사용: unity build &lt;project&gt; --target Android --execute-method DefenceGame.EditorTools.BuildAndroid.Perform
    /// </summary>
    public static class BuildAndroid
    {
        private const string OutputDirectory = "Builds/Android";
        private const string OutputFileName = "defence_game.apk";
        private const string RequiredScenePath = "Assets/Scenes/Battle.unity";

        public static void Perform()
        {
            string[] scenes = CollectScenes();
            if (scenes.Length == 0)
            {
                throw new BuildFailedException("Build Settings에 활성화된 씬이 없습니다.");
            }

            if (System.Array.IndexOf(scenes, RequiredScenePath) < 0)
            {
                throw new BuildFailedException(
                    "Build Settings에 Battle 씬이 없습니다. " + RequiredScenePath + "를 활성화하세요.");
            }

            if (scenes[0] != RequiredScenePath)
            {
                Debug.LogWarning("Battle 씬을 첫 번째 빌드 씬으로 이동합니다.");
            }

            Directory.CreateDirectory(OutputDirectory);
            string outputPath = Path.Combine(OutputDirectory, OutputFileName);

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
            {
                throw new BuildFailedException(
                    "Android 빌드 실패: " + summary.result +
                    " (errors=" + summary.totalErrors + ")");
            }

            Debug.Log(
                "Android 빌드 성공: " + outputPath +
                " (" + summary.totalSize + " bytes, " + summary.totalTime + ")");
        }

        private static string[] CollectScenes()
        {
            var scenes = new System.Collections.Generic.List<string>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled)
                {
                    scenes.Add(scene.path);
                }
            }

            if (scenes.Contains(RequiredScenePath))
            {
                scenes.Remove(RequiredScenePath);
                scenes.Insert(0, RequiredScenePath);
            }

            return scenes.ToArray();
        }
    }
}
