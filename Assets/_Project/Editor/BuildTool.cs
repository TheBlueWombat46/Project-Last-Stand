using System;
using System.Diagnostics;
using System.IO;
using LastStand.Game;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace LastStand.Editor
{
    /// <summary>
    /// Windows development build. Batch mode:
    /// Unity.exe -batchmode -projectPath . -executeMethod LastStand.Editor.BuildTool.BuildWindowsDevFromCommandLine [-buildOutput &lt;folder&gt;]
    /// Default output: ../Builds/M1 next to the repository.
    /// </summary>
    public static class BuildTool
    {
        public static string DefaultOutput => Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds/M1"));

        [MenuItem("Last Stand/Build Windows (Development)")]
        public static void BuildWindowsDevMenu() => BuildWindowsDev(DefaultOutput);

        public static void BuildWindowsDevFromCommandLine()
        {
            string output = GetArg("-buildOutput") ?? DefaultOutput;
            bool ok = BuildWindowsDev(output);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        public static bool BuildWindowsDev(string outputFolder)
        {
            string[] scenes = Array.ConvertAll(EditorBuildSettings.scenes, s => s.path);
            if (scenes.Length == 0) scenes = new[] { CombatRoomBuilder.ScenePath };
            Directory.CreateDirectory(outputFolder);
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Path.Combine(outputFolder, "LastStand.exe"),
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.Development,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary s = report.summary;
            Debug.Log($"[BuildTool] {s.result}: {options.locationPathName} ({s.totalSize / (1024 * 1024)} MB, {s.totalErrors} errors, {s.totalWarnings} warnings, {s.totalTime.TotalSeconds:0}s)");
            return s.result == BuildResult.Succeeded;
        }

        private static string GetArg(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }
    }

    /// <summary>
    /// Writes Resources/LastStandBuildId.txt (git short hash + UTC time) for the duration of a player build,
    /// so BuildInfo.Id is shown in the dev overlay and run logs. The folder is git-ignored and removed afterwards.
    /// </summary>
    public sealed class BuildIdWriter : IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        private const string Folder = "Assets/_Project/Generated";
        private const string ResourcesFolder = Folder + "/Resources";

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            Directory.CreateDirectory(ResourcesFolder);
            string id = $"{GitShortHash()}-{DateTime.UtcNow:yyyyMMdd-HHmm}";
            File.WriteAllText(Path.Combine(ResourcesFolder, BuildInfo.ResourceName + ".txt"), id);
            AssetDatabase.Refresh();
            Debug.Log($"[BuildId] {id}");
        }

        public void OnPostprocessBuild(BuildReport report) => Cleanup();

        [InitializeOnLoadMethod]
        private static void CleanupLeftovers()
        {
            // A failed build skips post-process; remove the file on the next editor load.
            if (AssetDatabase.IsValidFolder(Folder)) EditorApplication.delayCall += Cleanup;
        }

        private static void Cleanup()
        {
            if (AssetDatabase.IsValidFolder(Folder)) AssetDatabase.DeleteAsset(Folder);
        }

        private static string GitShortHash()
        {
            try
            {
                var psi = new ProcessStartInfo("git", "rev-parse --short HEAD")
                {
                    WorkingDirectory = Path.GetFullPath(Path.Combine(Application.dataPath, "..")),
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                };
                using (Process p = Process.Start(psi))
                {
                    string output = p.StandardOutput.ReadToEnd().Trim();
                    p.WaitForExit(5000);
                    return string.IsNullOrEmpty(output) ? "nogit" : output;
                }
            }
            catch
            {
                return "nogit";
            }
        }
    }
}
