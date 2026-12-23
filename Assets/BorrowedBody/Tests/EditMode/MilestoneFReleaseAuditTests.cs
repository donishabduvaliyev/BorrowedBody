using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BorrowedBody.Core;
using BorrowedBody.Input;
using BorrowedBody.Objects;
using BorrowedBody.Player;
using BorrowedBody.Possession;
using BorrowedBody.Puzzles;
using BorrowedBody.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BorrowedBody.Tests.EditMode
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class MilestoneFReleaseAuditTests
    {
        private static readonly string[] ProductionScenePaths =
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

        private static readonly HashSet<string> EarlyNoSpoilerScenes = new HashSet<string>
        {
            "R00_GrandLobby",
            "MaintenanceWing_VerticalSlice",
            "M02_ServicePassage",
            "M03_SumpPumpRoom",
            "L01_ResidentialHallway",
            "L02_Apartment204",
            "L03_HousekeepingSuite",
            "L04_Conservatory",
            "O01_TestingBay"
        };

        private string _originalScenePath;

        [SetUp]
        public void SetUp()
        {
            _originalScenePath = SceneManager.GetActiveScene().path;
        }

        [TearDown]
        public void TearDown()
        {
            if (!string.IsNullOrEmpty(_originalScenePath) && File.Exists(_originalScenePath))
                EditorSceneManager.OpenScene(_originalScenePath, OpenSceneMode.Single);
            else
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void All15ProductionScenes_ExistInBuildSettings_HaveZeroMissingScripts_AndMeetM1Budgets()
        {
            var buildPaths = new HashSet<string>(
                EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path));

            var issues = new List<string>();

            foreach (string path in ProductionScenePaths)
            {
                if (!File.Exists(path))
                {
                    issues.Add($"Missing scene file: {path}");
                    continue;
                }

                if (!buildPaths.Contains(path))
                    issues.Add($"Scene not enabled in EditorBuildSettings: {path}");

                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                string sceneName = scene.name;

                int missingScripts = 0;
                var allGameObjects = new List<GameObject>();
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    {
                        allGameObjects.Add(t.gameObject);
                        missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                    }
                }

                if (missingScripts > 0)
                    issues.Add($"{sceneName}: {missingScripts} missing script(s)");

                var lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude);
                int realtimeShadowCasters = lights.Count(l =>
                    l.shadows != LightShadows.None &&
                    l.lightmapBakeType != LightmapBakeType.Baked);
                if (realtimeShadowCasters > 1)
                    issues.Add($"{sceneName}: {realtimeShadowCasters} real-time shadow-casting lights (budget <= 1)");

                var lamps = UnityEngine.Object.FindObjectsByType<LampController>(FindObjectsInactive.Exclude);
                if (lamps.Length > 1)
                    issues.Add($"{sceneName}: {lamps.Length} active LampController(s) (UV slot budget <= 1)");

                if (sceneName != "Bootstrap")
                {
                    int audioListeners = UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude).Length;
                    int spirits = UnityEngine.Object.FindObjectsByType<SpiritController>(FindObjectsInactive.Exclude).Length;
                    int managers = UnityEngine.Object.FindObjectsByType<PossessionManager>(FindObjectsInactive.Exclude).Length;
                    int routers = UnityEngine.Object.FindObjectsByType<InputRouter>(FindObjectsInactive.Exclude).Length;
                    int huds = UnityEngine.Object.FindObjectsByType<PossessionHudController>(FindObjectsInactive.Exclude).Length;
                    int spawns = UnityEngine.Object.FindObjectsByType<SceneSpawnPoint>(FindObjectsInactive.Include).Length;

                    if (audioListeners != 1)
                        issues.Add($"{sceneName}: expected 1 AudioListener, found {audioListeners}");
                    if (spirits != 1)
                        issues.Add($"{sceneName}: expected 1 SpiritController, found {spirits}");
                    if (managers != 1)
                        issues.Add($"{sceneName}: expected 1 PossessionManager, found {managers}");
                    if (routers != 1)
                        issues.Add($"{sceneName}: expected 1 InputRouter, found {routers}");
                    if (huds != 1)
                        issues.Add($"{sceneName}: expected 1 PossessionHudController, found {huds}");
                    if (spawns < 1)
                        issues.Add($"{sceneName}: expected >= 1 SceneSpawnPoint, found {spawns}");

                    bool hasCeilingCollider = false;
                    foreach (GameObject go in allGameObjects)
                    {
                        bool isCeilingName = go.name.StartsWith("Ceiling_", StringComparison.OrdinalIgnoreCase) ||
                                             string.Equals(go.name, "Skylight_Dome", StringComparison.OrdinalIgnoreCase);
                        if (isCeilingName)
                        {
                            var col = go.GetComponent<Collider>();
                            if (col == null || col.isTrigger)
                                issues.Add($"{sceneName}: '{go.name}' is missing a solid Collider.");
                            else if (go.layer != PhysicsLayers.CameraBlocker && go.layer != PhysicsLayers.Walkable)
                                issues.Add($"{sceneName}: '{go.name}' must be on CameraBlocker or Walkable layer (was {go.layer}).");
                            else if (go.transform.position.y >= 3.0f)
                                hasCeilingCollider = true;
                        }
                    }

                    if (!hasCeilingCollider)
                        issues.Add($"{sceneName}: no solid CameraBlocker/Walkable ceiling collider found above y=3.0m.");
                }

                if (EarlyNoSpoilerScenes.Contains(sceneName))
                {
                    foreach (GameObject go in allGameObjects)
                    {
                        if (go.name.IndexOf("claire", StringComparison.OrdinalIgnoreCase) >= 0)
                            issues.Add($"{sceneName}: anti-spoiler violation on GameObject '{go.name}'");
                    }
                }
            }

            Assert.IsEmpty(issues, "Production scene audit failures:\n" + string.Join("\n", issues));
        }

        [Test]
        public void AllScenePortals_ResolveToValidScenesAndMatchingSpawnPoints()
        {
            var spawnIdsByScene = new Dictionary<string, HashSet<string>>();
            var defaultSpawnScenes = new HashSet<string>();
            var portals = new List<(string sourceScene, string portalName, string targetScene, string targetSpawn)>();

            foreach (string path in ProductionScenePaths)
            {
                if (!File.Exists(path))
                    continue;

                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                if (scene.name == "Bootstrap")
                    continue;

                var spawnSet = new HashSet<string>();
                foreach (var sp in UnityEngine.Object.FindObjectsByType<SceneSpawnPoint>(FindObjectsInactive.Include))
                {
                    if (!string.IsNullOrWhiteSpace(sp.SpawnId))
                        spawnSet.Add(sp.SpawnId);
                    if (sp.IsDefault)
                        defaultSpawnScenes.Add(scene.name);
                }

                spawnIdsByScene[scene.name] = spawnSet;

                foreach (var portal in UnityEngine.Object.FindObjectsByType<ScenePortalTrigger>(FindObjectsInactive.Include))
                    portals.Add((scene.name, portal.gameObject.name, portal.TargetSceneName, portal.TargetSpawnId));
            }

            var issues = new List<string>();
            Assert.Greater(portals.Count, 0, "Expected at least one ScenePortalTrigger across Alder House.");

            foreach (var p in portals)
            {
                if (!spawnIdsByScene.TryGetValue(p.targetScene, out HashSet<string> targetSpawns))
                {
                    issues.Add($"{p.sourceScene}/{p.portalName}: target scene '{p.targetScene}' is not a valid production scene.");
                    continue;
                }

                bool matchesExact = targetSpawns.Contains(p.targetSpawn);
                bool matchesDefaultFallback = string.Equals(p.targetSpawn, "Default", StringComparison.Ordinal) &&
                                              defaultSpawnScenes.Contains(p.targetScene);

                if (!matchesExact && !matchesDefaultFallback)
                    issues.Add($"{p.sourceScene}/{p.portalName}: spawn '{p.targetSpawn}' not found in '{p.targetScene}' (available: {string.Join(", ", targetSpawns)}).");
            }

            Assert.IsEmpty(issues, "Scene portal audit failures:\n" + string.Join("\n", issues));
        }
    }
}
