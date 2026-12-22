using System;
using System.Collections.Generic;

namespace BorrowedBody.Core
{
    /// <summary>
    /// Well-known progression flag and shortcut identifiers persisted by SaveSystem.
    /// </summary>
    public static class WorldProgressFlags
    {
        public const string R00BasementDoorBreached = "r00_basement_door_breached";
        public const string M01BoilerPowered = "m01_boiler_powered";
        public const string M01MainPowerRestored = "m01_main_power_restored";
        public const string M01Completed = "m01_completed";
        public const string ShortcutR00M01 = "shortcut_r00_m01";

        // Milestone B1 — Maintenance Wing & Early Optionals
        public const string M02LaundryChuteOpened = "m02_laundry_chute_opened";
        public const string M03SumpDrained = "m03_sump_drained";
        public const string ElevatorFloor1Powered = "elevator_floor1_powered";
        public const string O01BellRung = "o01_bell_rung";
        public const string O02KeepsakesSorted = "o02_keepsakes_sorted";
        public const string Echo1Sump = "echo_1_sump";
        public const string ShortcutM02L03 = "shortcut_m02_l03";

        // Milestone D — Living Quarters
        public const string L02StudyUnbarred = "l02_study_unbarred";
        public const string Floor2StairsUnlocked = "floor2_stairs_unlocked";
        public const string L03DumbwaiterActivated = "l03_dumbwaiter_activated";
        public const string L04ConservatoryAligned = "l04_conservatory_aligned";
        public const string ArchiveFloor3Unlocked = "archive_floor3_unlocked";
        public const string ShortcutL03L04 = "shortcut_l03_l04";
        public const string ShortcutL04R00 = "shortcut_l04_r00";
        public const string Echo2Apt204 = "echo_2_apt204";
        public const string Echo3Conservatory = "echo_3_conservatory";

        // Milestone E — Archive, Finale & Optional Loft
        public const string A01CatwalkBridged = "a01_catwalk_bridged";
        public const string A02AtticStairsUnfolded = "a02_attic_stairs_unfolded";
        public const string A03FalseWallOpened = "a03_false_wall_opened";
        public const string A03TetherBroken = "a03_tether_broken";
        public const string GameCompleted = "game_completed";
        public const string O03UrnDelivered = "o03_urn_delivered";
        public const string Echo4Attic = "echo_4_attic";
    }

    /// <summary>
    /// Versioned, JSON-serializable snapshot of persistent game progression.
    /// Zero loose Rigidbodies or scene object references ever cross scene loads.
    /// </summary>
    [Serializable]
    public sealed class WorldProgressData
    {
        public int schemaVersion = SaveSystem.CurrentSchemaVersion;
        public string lastSceneName = "R00_GrandLobby";
        public string lastSpawnId = "Lobby_Awakening";
        public List<string> visitedScenes = new List<string>();
        public List<string> completedFlags = new List<string>();
        public List<string> unlockedShortcuts = new List<string>();
        public List<string> collectedEchoIds = new List<string>();
        public int hubRevisitCount;
        public string savedTimestampUtc = string.Empty;
    }

    /// <summary>
    /// Runtime authority for cross-scene progression flags, visited rooms, shortcuts,
    /// Memory Echoes, and last safe spawn location.
    /// </summary>
    public sealed class WorldProgressState
    {
        private readonly HashSet<string> _visitedScenes = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _completedFlags = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _unlockedShortcuts = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _collectedEchoIds = new HashSet<string>(StringComparer.Ordinal);

        public int SchemaVersion { get; private set; } = SaveSystem.CurrentSchemaVersion;
        public string LastSceneName { get; private set; } = "R00_GrandLobby";
        public string LastSpawnId { get; private set; } = "Lobby_Awakening";
        public int HubRevisitCount { get; private set; }
        public string SavedTimestampUtc { get; private set; } = string.Empty;

        public IReadOnlyCollection<string> VisitedScenes => _visitedScenes;
        public IReadOnlyCollection<string> CompletedFlags => _completedFlags;
        public IReadOnlyCollection<string> UnlockedShortcuts => _unlockedShortcuts;
        public IReadOnlyCollection<string> CollectedEchoIds => _collectedEchoIds;

        public event Action StateChanged;

        public static WorldProgressState CreateDefault(
            string defaultScene = "R00_GrandLobby",
            string defaultSpawn = "Lobby_Awakening")
        {
            var state = new WorldProgressState
            {
                SchemaVersion = SaveSystem.CurrentSchemaVersion,
                LastSceneName = string.IsNullOrWhiteSpace(defaultScene) ? "R00_GrandLobby" : defaultScene,
                LastSpawnId = string.IsNullOrWhiteSpace(defaultSpawn) ? "Lobby_Awakening" : defaultSpawn,
                HubRevisitCount = 0,
                SavedTimestampUtc = string.Empty
            };
            return state;
        }

        public bool HasFlag(string flag) =>
            !string.IsNullOrWhiteSpace(flag) && _completedFlags.Contains(flag);

        public bool SetFlag(string flag)
        {
            if (string.IsNullOrWhiteSpace(flag) || !_completedFlags.Add(flag))
                return false;

            StateChanged?.Invoke();
            return true;
        }

        public bool HasVisitedScene(string sceneName) =>
            !string.IsNullOrWhiteSpace(sceneName) && _visitedScenes.Contains(sceneName);

        public bool MarkSceneVisited(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName) || !_visitedScenes.Add(sceneName))
                return false;

            StateChanged?.Invoke();
            return true;
        }

        public bool HasShortcut(string shortcutId) =>
            !string.IsNullOrWhiteSpace(shortcutId) && _unlockedShortcuts.Contains(shortcutId);

        public bool UnlockShortcut(string shortcutId)
        {
            if (string.IsNullOrWhiteSpace(shortcutId) || !_unlockedShortcuts.Add(shortcutId))
                return false;

            StateChanged?.Invoke();
            return true;
        }

        public bool HasEcho(string echoId) =>
            !string.IsNullOrWhiteSpace(echoId) && _collectedEchoIds.Contains(echoId);

        public bool CollectEcho(string echoId)
        {
            if (string.IsNullOrWhiteSpace(echoId) || !_collectedEchoIds.Add(echoId))
                return false;

            StateChanged?.Invoke();
            return true;
        }

        public void SetLastLocation(string sceneName, string spawnId)
        {
            bool changed = false;
            if (!string.IsNullOrWhiteSpace(sceneName) && LastSceneName != sceneName)
            {
                LastSceneName = sceneName;
                changed = true;
            }
            if (!string.IsNullOrWhiteSpace(spawnId) && LastSpawnId != spawnId)
            {
                LastSpawnId = spawnId;
                changed = true;
            }
            if (changed)
                StateChanged?.Invoke();
        }

        public void IncrementHubRevisit()
        {
            HubRevisitCount++;
            StateChanged?.Invoke();
        }

        public WorldProgressData ToDataCopy()
        {
            var data = new WorldProgressData
            {
                schemaVersion = SaveSystem.CurrentSchemaVersion,
                lastSceneName = LastSceneName,
                lastSpawnId = LastSpawnId,
                visitedScenes = new List<string>(_visitedScenes),
                completedFlags = new List<string>(_completedFlags),
                unlockedShortcuts = new List<string>(_unlockedShortcuts),
                collectedEchoIds = new List<string>(_collectedEchoIds),
                hubRevisitCount = Math.Max(0, HubRevisitCount),
                savedTimestampUtc = SavedTimestampUtc ?? string.Empty
            };
            data.visitedScenes.Sort(StringComparer.Ordinal);
            data.completedFlags.Sort(StringComparer.Ordinal);
            data.unlockedShortcuts.Sort(StringComparer.Ordinal);
            data.collectedEchoIds.Sort(StringComparer.Ordinal);
            return data;
        }

        public void LoadFromData(WorldProgressData data)
        {
            _visitedScenes.Clear();
            _completedFlags.Clear();
            _unlockedShortcuts.Clear();
            _collectedEchoIds.Clear();

            if (data == null)
            {
                SchemaVersion = SaveSystem.CurrentSchemaVersion;
                LastSceneName = "R00_GrandLobby";
                LastSpawnId = "Lobby_Awakening";
                HubRevisitCount = 0;
                SavedTimestampUtc = string.Empty;
                StateChanged?.Invoke();
                return;
            }

            SchemaVersion = SaveSystem.CurrentSchemaVersion;
            LastSceneName = string.IsNullOrWhiteSpace(data.lastSceneName) ? "R00_GrandLobby" : data.lastSceneName;
            LastSpawnId = string.IsNullOrWhiteSpace(data.lastSpawnId) ? "Lobby_Awakening" : data.lastSpawnId;
            HubRevisitCount = Math.Max(0, data.hubRevisitCount);
            SavedTimestampUtc = data.savedTimestampUtc ?? string.Empty;

            CopyValidEntries(data.visitedScenes, _visitedScenes);
            CopyValidEntries(data.completedFlags, _completedFlags);
            CopyValidEntries(data.unlockedShortcuts, _unlockedShortcuts);
            CopyValidEntries(data.collectedEchoIds, _collectedEchoIds);

            StateChanged?.Invoke();
        }

        private static void CopyValidEntries(List<string> source, HashSet<string> target)
        {
            if (source == null)
                return;
            for (int i = 0; i < source.Count; i++)
            {
                string entry = source[i];
                if (!string.IsNullOrWhiteSpace(entry))
                    target.Add(entry);
            }
        }
    }
}
