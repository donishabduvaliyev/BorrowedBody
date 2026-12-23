using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace BorrowedBody.Core
{
    public enum SaveLoadStatus
    {
        Success,
        MissingCreatedDefault,
        Migrated,
        RecoveredFromBackup,
        CorruptedFallbackToDefault
    }

    public readonly struct SaveLoadResult
    {
        public readonly SaveLoadStatus Status;
        public readonly WorldProgressData Data;
        public readonly string Message;

        public SaveLoadResult(SaveLoadStatus status, WorldProgressData data, string message)
        {
            Status = status;
            Data = data;
            Message = message;
        }
    }

    /// <summary>
    /// Atomic, versioned JSON persistence with backup recovery, older-schema migration,
    /// and safe fallback to defaults on missing, corrupted, or unsupported future files.
    /// </summary>
    public sealed class SaveSystem
    {
        public const int CurrentSchemaVersion = 1;
        public const string DefaultSlotName = "save_slot_0";

        private readonly string _saveDirectory;

        public string SaveDirectory => _saveDirectory;

        public SaveSystem(string saveDirectory)
        {
            _saveDirectory = string.IsNullOrWhiteSpace(saveDirectory)
                ? Path.Combine(Application.persistentDataPath, "Saves")
                : saveDirectory;
        }

        public string GetSlotPath(string slotName = DefaultSlotName) =>
            Path.Combine(_saveDirectory, $"{SanitizeSlotName(slotName)}.json");

        public string GetBackupPath(string slotName = DefaultSlotName) =>
            Path.Combine(_saveDirectory, $"{SanitizeSlotName(slotName)}.json.bak");

        public bool SlotExists(string slotName = DefaultSlotName) =>
            File.Exists(GetSlotPath(slotName)) || File.Exists(GetBackupPath(slotName));

        public bool TrySave(WorldProgressState state, string slotName, out string error)
        {
            error = null;
            if (state == null)
            {
                error = "WorldProgressState is null.";
                return false;
            }

            string slotPath = GetSlotPath(slotName);
            string backupPath = GetBackupPath(slotName);
            string tmpPath = slotPath + ".tmp";

            try
            {
                Directory.CreateDirectory(_saveDirectory);

                WorldProgressData data = state.ToDataCopy();
                data.schemaVersion = CurrentSchemaVersion;
                data.savedTimestampUtc = DateTime.UtcNow.ToString("O");

                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(tmpPath, json);

                if (File.Exists(slotPath))
                    File.Copy(slotPath, backupPath, overwrite: true);

                if (File.Exists(slotPath))
                    File.Delete(slotPath);

                File.Move(tmpPath, slotPath);
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                try
                {
                    if (File.Exists(tmpPath))
                        File.Delete(tmpPath);
                }
                catch
                {
                    // Swallow cleanup failure so original error is reported cleanly.
                }
                Debug.LogWarning($"[SaveSystem] Failed to save slot '{slotName}': {error}");
                return false;
            }
        }

        public SaveLoadResult Load(string slotName = DefaultSlotName)
        {
            string slotPath = GetSlotPath(slotName);
            string backupPath = GetBackupPath(slotName);

            bool hasPrimary = File.Exists(slotPath);
            bool hasBackup = File.Exists(backupPath);

            if (!hasPrimary && !hasBackup)
            {
                return new SaveLoadResult(
                    SaveLoadStatus.MissingCreatedDefault,
                    CreateDefaultData(),
                    "No save file found; initialized fresh default state.");
            }

            string primaryReason = "Primary save missing.";
            if (hasPrimary)
            {
                if (TryReadAndMigrate(slotPath, out WorldProgressData primaryData, out bool migrated, out primaryReason))
                {
                    return new SaveLoadResult(
                        migrated ? SaveLoadStatus.Migrated : SaveLoadStatus.Success,
                        primaryData,
                        migrated ? primaryReason : "Loaded save successfully.");
                }

                Debug.LogWarning($"[SaveSystem] Primary save invalid ({primaryReason}). Attempting backup recovery.");
            }

            string backupReason = "No backup file found.";
            if (hasBackup)
            {
                if (TryReadAndMigrate(backupPath, out WorldProgressData backupData, out bool _, out backupReason))
                {
                    Debug.LogWarning($"[SaveSystem] Recovered save from backup for slot '{slotName}'.");
                    return new SaveLoadResult(
                        SaveLoadStatus.RecoveredFromBackup,
                        backupData,
                        $"Recovered from backup after primary failure: {primaryReason}");
                }

                Debug.LogWarning($"[SaveSystem] Backup save invalid ({backupReason}). Falling back to defaults.");
            }

            return new SaveLoadResult(
                SaveLoadStatus.CorruptedFallbackToDefault,
                CreateDefaultData(),
                $"Save and backup invalid (primary: {primaryReason}; backup: {backupReason}).");
        }

        public void DeleteSlot(string slotName = DefaultSlotName)
        {
            DeleteIfExists(GetSlotPath(slotName));
            DeleteIfExists(GetBackupPath(slotName));
            DeleteIfExists(GetSlotPath(slotName) + ".tmp");
        }

        private static bool TryReadAndMigrate(
            string path,
            out WorldProgressData data,
            out bool migrated,
            out string reason)
        {
            data = null;
            migrated = false;
            reason = null;

            string raw;
            try
            {
                raw = File.ReadAllText(path);
            }
            catch (Exception ex)
            {
                reason = $"IO error: {ex.Message}";
                return false;
            }

            return TryParseAndMigrate(raw, out data, out migrated, out reason);
        }

        public static bool TryParseAndMigrate(
            string json,
            out WorldProgressData data,
            out bool migrated,
            out string reason)
        {
            data = null;
            migrated = false;
            reason = null;

            if (string.IsNullOrWhiteSpace(json))
            {
                reason = "File is empty.";
                return false;
            }

            string trimmed = json.Trim();
            if (!trimmed.StartsWith("{", StringComparison.Ordinal) || !trimmed.EndsWith("}", StringComparison.Ordinal))
            {
                reason = "Content is not a valid JSON object.";
                return false;
            }

            WorldProgressData parsed;
            try
            {
                parsed = JsonUtility.FromJson<WorldProgressData>(trimmed);
            }
            catch (Exception ex)
            {
                reason = $"JSON parse error: {ex.Message}";
                return false;
            }

            if (parsed == null)
            {
                reason = "Deserialized save data is null.";
                return false;
            }

            // Detect completely unrelated JSON objects that lack any expected schema fields.
            bool hasKnownKey =
                trimmed.Contains("\"schemaVersion\"") ||
                trimmed.Contains("\"lastSceneName\"") ||
                trimmed.Contains("\"completedFlags\"") ||
                trimmed.Contains("\"visitedScenes\"") ||
                trimmed.Contains("\"unlockedShortcuts\"") ||
                trimmed.Contains("\"collectedEchoIds\"");

            if (!hasKnownKey)
            {
                reason = "JSON object does not contain any BorrowedBody save schema keys.";
                return false;
            }

            // Note: JsonUtility applies field initializers before overwriting present fields.
            // Detect explicit pre-versioned v0 save when schemaVersion is absent or 0.
            bool hasSchemaKey = trimmed.Contains("\"schemaVersion\"");
            int version = hasSchemaKey ? parsed.schemaVersion : 0;

            if (version < 0)
            {
                reason = $"Invalid negative schemaVersion ({version}).";
                return false;
            }

            if (version > CurrentSchemaVersion)
            {
                reason = $"Unsupported future schemaVersion ({version} > {CurrentSchemaVersion}).";
                return false;
            }

            if (version < CurrentSchemaVersion)
            {
                migrated = true;
                reason = $"Migrated save data from schema v{version} to v{CurrentSchemaVersion}.";
            }

            data = Sanitize(parsed);
            return true;
        }

        private static WorldProgressData Sanitize(WorldProgressData raw)
        {
            return new WorldProgressData
            {
                schemaVersion = CurrentSchemaVersion,
                lastSceneName = string.IsNullOrWhiteSpace(raw.lastSceneName) ? "R00_GrandLobby" : raw.lastSceneName,
                lastSpawnId = string.IsNullOrWhiteSpace(raw.lastSpawnId) ? "Lobby_Awakening" : raw.lastSpawnId,
                visitedScenes = DedupeList(raw.visitedScenes),
                completedFlags = DedupeList(raw.completedFlags),
                unlockedShortcuts = DedupeList(raw.unlockedShortcuts),
                collectedEchoIds = DedupeList(raw.collectedEchoIds),
                hubRevisitCount = Math.Max(0, raw.hubRevisitCount),
                savedTimestampUtc = raw.savedTimestampUtc ?? string.Empty
            };
        }

        private static List<string> DedupeList(List<string> source)
        {
            var result = new List<string>();
            if (source == null)
                return result;

            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < source.Count; i++)
            {
                string item = source[i];
                if (!string.IsNullOrWhiteSpace(item) && seen.Add(item))
                    result.Add(item);
            }
            return result;
        }

        private static WorldProgressData CreateDefaultData() =>
            WorldProgressState.CreateDefault().ToDataCopy();

        private static string SanitizeSlotName(string slotName)
        {
            if (string.IsNullOrWhiteSpace(slotName))
                return DefaultSlotName;

            char[] invalid = Path.GetInvalidFileNameChars();
            string cleaned = slotName.Trim();
            for (int i = 0; i < invalid.Length; i++)
                cleaned = cleaned.Replace(invalid[i], '_');
            return cleaned;
        }

        private static void DeleteIfExists(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch
            {
                // Best-effort cleanup.
            }
        }
    }
}
