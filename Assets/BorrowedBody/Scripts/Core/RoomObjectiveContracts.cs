using System.Collections.Generic;

namespace BorrowedBody.Core
{
    public readonly struct RoomInfo
    {
        public readonly string RoomId;
        public readonly string RoomName;
        public readonly string RegionName;
        public readonly string Subtitle;

        public RoomInfo(string roomId, string roomName, string regionName, string subtitle)
        {
            RoomId = roomId;
            RoomName = roomName;
            RegionName = regionName;
            Subtitle = subtitle;
        }
    }

    public readonly struct ObjectiveSnapshot
    {
        public readonly string MainObjective;
        public readonly string CurrentStep;
        public readonly string NextStep;
        public readonly bool IsCompleted;

        public ObjectiveSnapshot(string mainObjective, string currentStep, string nextStep = "", bool isCompleted = false)
        {
            MainObjective = mainObjective;
            CurrentStep = currentStep;
            NextStep = nextStep;
            IsCompleted = isCompleted;
        }
    }

    public interface IRoomObjectiveSource
    {
        RoomInfo Info { get; }
        ObjectiveSnapshot EvaluateObjective();
    }

    /// <summary>
    /// Clean display metadata (Room Name + Region + Subtitle) for all 14 Alder House scenes.
    /// Intentionally contains ZERO generic filler objectives — step-by-step objectives come
    /// solely from live per-scene IRoomObjectiveSource implementations.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class RoomMetadataCatalog
    {
        private static readonly Dictionary<string, RoomInfo> s_Rooms = new Dictionary<string, RoomInfo>
        {
            ["R00_GrandLobby"] = new RoomInfo("R00", "Grand Lobby", "Alder House — Central Hub", "Chained front doors. Unanswered mail."),
            ["MaintenanceWing_VerticalSlice"] = new RoomInfo("M01", "Maintenance Workshop", "Sub-Level — Maintenance Wing", "Restore the workshop's electrical supply."),
            ["M02_ServicePassage"] = new RoomInfo("M02", "Service Passage", "Sub-Level — Maintenance Wing", "Utility trench beneath the laundry chute."),
            ["M03_SumpPumpRoom"] = new RoomInfo("M03", "Sump Pump Room", "Sub-Level — Maintenance Wing", "Auxiliary floor generator and flooded pit."),
            ["O01_TestingBay"] = new RoomInfo("O01", "Testing Bay", "Sub-Level — Optional Wing", "Old workshop calibration range."),
            ["O02_LostAndFoundVault"] = new RoomInfo("O02", "Lost & Found Vault", "Ground Floor — Optional Wing", "Unclaimed tenant keepsakes."),
            ["L01_ResidentialHallway"] = new RoomInfo("L01", "Residential Hallway", "Floor 1 — Living Quarters", "Closed doors and silent mail slots."),
            ["L02_Apartment204"] = new RoomInfo("L02", "Apartment 204", "Floor 1 — Living Quarters", "An unfinished move behind locked glass."),
            ["L03_HousekeepingSuite"] = new RoomInfo("L03", "Housekeeping Suite", "Floor 1 — Living Quarters", "Linen carts and the upper dumbwaiter."),
            ["L04_Conservatory"] = new RoomInfo("L04", "The Conservatory", "Floor 2 — Living Quarters", "Glass dome above the freight lift."),
            ["A01_CatalogHall"] = new RoomInfo("A01", "Catalog Hall", "Floor 3 — Archive Wing", "Rolling steel stacks and microfiche readers."),
            ["A02_RestrictedVault"] = new RoomInfo("A02", "Restricted Vault", "Floor 3 — Archive Wing", "Sorting bay and pneumatic records tube."),
            ["A03_AtticOffice"] = new RoomInfo("A03", "Attic Observation Office", "Top Floor — Archive Wing", "Quiet dust under the central skylight."),
            ["O03_FreightSortingLoft"] = new RoomInfo("O03", "Freight Sorting Loft", "Floor 3 — Optional Wing", "Fragile cargo waiting for delivery.")
        };

        public static IReadOnlyCollection<string> RegisteredSceneNames => s_Rooms.Keys;

        public static bool TryGet(string sceneName, out RoomInfo info)
        {
            if (!string.IsNullOrEmpty(sceneName) && s_Rooms.TryGetValue(sceneName, out info))
                return true;

            info = new RoomInfo(sceneName ?? "?", FormatFallbackName(sceneName), "Alder House", string.Empty);
            return false;
        }

        private static string FormatFallbackName(string sceneName)
        {
            return string.IsNullOrWhiteSpace(sceneName) ? "Unknown Room" : sceneName.Replace('_', ' ');
        }
    }
}
