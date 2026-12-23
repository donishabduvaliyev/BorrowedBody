using BorrowedBody.Core;
using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Live state-driven objective source for M01 (MaintenanceWing_VerticalSlice).
    /// Tracks the interconnected 4-stage electrical restoration chain from live mechanism states.
    /// </summary>
    public sealed class M01RoomObjectiveSource : MonoBehaviour, IRoomObjectiveSource
    {
        [SerializeField] private MaintenancePowerController powerController;
        [SerializeField] private PuzzleDoor boilerGate;
        [SerializeField] private PuzzleDoor northBulkhead;
        [SerializeField] private RoomExitGoalTrigger exitGoal;

        public RoomInfo Info => RoomMetadataCatalog.TryGet("MaintenanceWing_VerticalSlice", out var info)
            ? info
            : new RoomInfo("M01", "Maintenance Workshop", "Sub-Level — Maintenance Wing", "Restore the workshop's electrical supply.");

        public void Configure(MaintenancePowerController power, PuzzleDoor gate, PuzzleDoor bulkhead, RoomExitGoalTrigger goal)
        {
            powerController = power;
            boilerGate = gate;
            northBulkhead = bulkhead;
            exitGoal = goal;
        }

        public ObjectiveSnapshot EvaluateObjective()
        {
            if (exitGoal != null && exitGoal.IsCompleted)
                return new ObjectiveSnapshot("Restore Electrical Supply", "Workshop restored — proceed north", "", true);

            if (northBulkhead != null && northBulkhead.IsOpen)
                return new ObjectiveSnapshot("Restore Electrical Supply", "Proceed through the North Bulkhead Door", "");

            if (powerController != null && powerController.IsMainPowerRestored)
                return new ObjectiveSnapshot("Restore Electrical Supply", "Exit north through the energized Bulkhead Door", "");

            if (boilerGate != null && boilerGate.IsOpen)
                return new ObjectiveSnapshot("Restore Electrical Supply", "Retrieve the replacement fuse from the Boiler/HVAC bay", "Install it in the Main Breaker Panel");

            if (powerController != null && powerController.IsSupplyRestored)
                return new ObjectiveSnapshot("Restore Electrical Supply", "Inspect the UV wiring diagram and engage the Boiler Gate relay", "");

            if (powerController != null && powerController.IsDebrisCleared)
                return new ObjectiveSnapshot("Restore Electrical Supply", "Reconnect the detached main supply cable", "");

            return new ObjectiveSnapshot("Restore Electrical Supply", "Clear debris from the damaged electrical junction", "");
        }
    }
}
