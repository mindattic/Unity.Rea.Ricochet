// A bare build of the standalone Windows player (U.RICO-T71) into the project's Build/ folder, for CI's game-ci
// builder (buildMethod in .github/workflows/ci.yml). Local players are built by the run menu (run.ps1 -Redeploy, or
// Tools/build.ps1) into R:\MindAttic\Apps\Unity.Rea.Ricochet\{Debug,Release}, which Tools/play.ps1 launches:
// Unity -batchmode -quit -projectPath . -executeMethod Rea.Ricochet.Tooling.RicochetBuild.BuildWindows
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Rea.Ricochet.Tooling
{
    public static class RicochetBuild
    {
        public const string WindowsPath = "Build/Ricochet/Ricochet.exe";

        [MenuItem("Ricochet/Build Windows Player (dev)")]
        public static void BuildWindows()
        {
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            Directory.CreateDirectory(Path.GetDirectoryName(WindowsPath));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = WindowsPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            });

            BuildSummary summary = report.summary;
            Debug.Log("[Ricochet] build: " + summary.result + ", " + summary.totalErrors + " errors, " + summary.totalSize + " bytes -> " + WindowsPath);
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
            }
        }
    }
}
