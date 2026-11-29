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

        public static void Perform()
        {
            string[] scenes = CollectScenes();
            if (scenes.Length == 0)
            {
                throw new BuildFailedException("Build Settings에 활성화된 씬이 없습니다.");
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

            return scenes.ToArray();
        }
    }
}
