using BorrowedBody.Core;
using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Live state-driven objective source for R00_GrandLobby.
    /// Reads actual stopper, world progression flags, and ending state.
    /// </summary>
    public sealed class R00RoomObjectiveSource : MonoBehaviour, IRoomObjectiveSource
    {
        [SerializeField] private SimpleBreakableStopper basementStopper;

        public RoomInfo Info => RoomMetadataCatalog.TryGet("R00_GrandLobby", out var info)
            ? info
            : new RoomInfo("R00", "Grand Lobby", "Alder House", string.Empty);

        public void Configure(SimpleBreakableStopper stopper)
        {
            basementStopper = stopper;
        }

        public ObjectiveSnapshot EvaluateObjective()
        {
            WorldProgressState progress = GameBootstrapper.Instance != null ? GameBootstrapper.Instance.Progress : null;

            if (progress != null && progress.HasFlag(WorldProgressFlags.GameCompleted))
                return new ObjectiveSnapshot("Leave Alder House", "Journey complete", "", true);

            if (progress != null && progress.HasFlag(WorldProgressFlags.A03TetherBroken))
                return new ObjectiveSnapshot("Leave Alder House", "Step through the unchained front doors", "");

            if (progress != null && progress.HasFlag(WorldProgressFlags.ArchiveFloor3Unlocked))
                return new ObjectiveSnapshot("Investigate Alder House", "Ascend to the Archive Wing via the Conservatory", "");

            if (progress != null && progress.HasFlag(WorldProgressFlags.ElevatorFloor1Powered))
                return new ObjectiveSnapshot("Investigate Alder House", "Take the Lobby Elevator to the Living Quarters", "");

            bool basementOpen = (basementStopper != null && basementStopper.IsCleared) ||
                                (progress != null && progress.HasFlag(WorldProgressFlags.R00BasementDoorBreached));

            if (!basementOpen)
                return new ObjectiveSnapshot("Explore Alder House", "Find a way past the wedged Maintenance door", "Use a physical body to clear the door stopper");

            return new ObjectiveSnapshot("Restore Building Power", "Enter the Maintenance Wing", "Restore auxiliary floor power");
        }
    }
}
