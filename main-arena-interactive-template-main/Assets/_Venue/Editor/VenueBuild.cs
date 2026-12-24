using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LedVenue.EditorTools
{
    /// <summary>
    /// LED Venue > Build for Windows: every scene in the Scene List into Builds/(product name)/(product name).exe.
    /// Build.bat runs the same without opening the Editor. Copy that whole folder to the venue PC.
    /// </summary>
    public static class VenueBuild
    {
        const string LogTag = "[VenueBuild] ";
        const string OutputFolder = "Builds";
        const float BytesPerMegabyte = 1024f * 1024f;
        const int FailedExitCode = 1;

        /// <summary>Builds the Windows player.</summary>
        [MenuItem("LED Venue/Build for Windows")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogError(LogTag + "Stop Play mode before building."); return; }
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            string name = PlayerSettings.productName;
            string exe = Path.GetFullPath(Path.Combine(Application.dataPath, "..", OutputFolder, name, name + ".exe"));
            BuildSummary summary = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = exe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            }).summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"{LogTag}Built {exe} ({summary.totalSize / BytesPerMegabyte:0.0} MB, {scenes.Length} scene(s))");
                if (!Application.isBatchMode) EditorUtility.RevealInFinder(exe);
                return;
            }
            Debug.LogError($"{LogTag}Build {summary.result}: {summary.totalErrors} error(s). See the Console.");
            if (Application.isBatchMode) EditorApplication.Exit(FailedExitCode);
        }
    }
}
