using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SansadSurfers.EditorTools
{
    public static class SansadWebBuild
    {
        [MenuItem("Tools/Sansad Surfers/Build WebGL")]
        public static void Build()
        {
            WebOptimizer.ApplyWebReleaseSettings();
            PlayerSettings.bundleVersion = BuildVersion();
            string output = Environment.GetEnvironmentVariable("SANSAD_WEB_BUILD_DIR");
            if (string.IsNullOrEmpty(output)) output = "Builds/PerformanceWebGL";
            Directory.CreateDirectory(output);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Main.unity" },
                locationPathName = output,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[SansadWebBuild] {report.summary.result}, bytes={report.summary.totalSize}, time={report.summary.totalTime}");
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("WebGL build failed. See the build log.");
        }

        private static string BuildVersion()
        {
            string revision = "local";
            try
            {
                var info = new System.Diagnostics.ProcessStartInfo("git", "rev-parse --short HEAD")
                {
                    UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true
                };
                using (var process = System.Diagnostics.Process.Start(info))
                {
                    revision = process.StandardOutput.ReadToEnd().Trim();
                    process.WaitForExit();
                }
            }
            catch (Exception) { }
            return "1.0.0+" + revision + "." + DateTime.UtcNow.ToString("yyyyMMddHHmmss");
        }
    }
}
