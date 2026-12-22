using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BorrowedBody.Editor
{
    public static class MacOSReleaseBuilder
    {
        public static readonly string[] ProductionScenes =
        {
            "Assets/BorrowedBody/Scenes/Bootstrap/Bootstrap.unity",
            "Assets/BorrowedBody/Scenes/Hub/R00_GrandLobby.unity",
            "Assets/BorrowedBody/Scenes/Regions/MaintenanceWing_VerticalSlice.unity",
            "Assets/BorrowedBody/Scenes/Regions/M02_ServicePassage.unity",
            "Assets/BorrowedBody/Scenes/Regions/M03_SumpPumpRoom.unity",
            "Assets/BorrowedBody/Scenes/Regions/O01_TestingBay.unity",
            "Assets/BorrowedBody/Scenes/Regions/O02_LostAndFoundVault.unity",
            "Assets/BorrowedBody/Scenes/Regions/L01_ResidentialHallway.unity",
            "Assets/BorrowedBody/Scenes/Regions/L02_Apartment204.unity",
            "Assets/BorrowedBody/Scenes/Regions/L03_HousekeepingSuite.unity",
            "Assets/BorrowedBody/Scenes/Regions/L04_Conservatory.unity",
            "Assets/BorrowedBody/Scenes/Regions/A01_CatalogHall.unity",
            "Assets/BorrowedBody/Scenes/Regions/A02_RestrictedVault.unity",
            "Assets/BorrowedBody/Scenes/Regions/A03_AtticOffice.unity",
            "Assets/BorrowedBody/Scenes/Regions/O03_FreightSortingLoft.unity"
        };

        private const string BuildOutputPath = "/tmp/BorrowedBody_Build/BorrowedBody.app";

        public static void RefreshBuildSettingsGuids()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            var current = EditorBuildSettings.scenes.ToList();
            var seen = current.Select(s => s.path).ToHashSet();

            foreach (string path in ProductionScenes)
            {
                if (!seen.Contains(path))
                    current.Add(new EditorBuildSettingsScene(path, true));
            }

            // Reconstruct each entry with path + enabled so Unity resolves non-zero GUIDs from AssetDatabase.
            var refreshed = current
                .Select(s => new EditorBuildSettingsScene(s.path, s.enabled))
                .ToArray();

            EditorBuildSettings.scenes = refreshed;
            AssetDatabase.SaveAssets();
        }

        [MenuItem("BorrowedBody/Build macOS ARM64 Standalone")]
        public static void BuildMacOSArm64()
        {
            RefreshBuildSettingsGuids();

            string outDir = Path.GetDirectoryName(BuildOutputPath);
            if (!string.IsNullOrEmpty(outDir) && !Directory.Exists(outDir))
                Directory.CreateDirectory(outDir);

            PlayerSettings.productName = "Borrowed Body";
            PlayerSettings.companyName = "BorrowedBodyStudio";
            AssetDatabase.SaveAssets();

            var options = new BuildPlayerOptions
            {
                scenes = ProductionScenes,
                locationPathName = BuildOutputPath,
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            Debug.Log(
                $"[MacOSReleaseBuilder] Result={summary.result} " +
                $"Output={summary.outputPath} " +
                $"SizeMB={summary.totalSize / (1024f * 1024f):F2} " +
                $"TimeSec={summary.totalTime.TotalSeconds:F1} " +
                $"Errors={summary.totalErrors} Warnings={summary.totalWarnings}");

            if (summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"macOS standalone build failed: {summary.result} ({summary.totalErrors} errors)");
        }
    }
}
