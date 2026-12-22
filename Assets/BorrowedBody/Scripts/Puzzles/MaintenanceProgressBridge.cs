using BorrowedBody.Core;
using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Non-invasive bridge recording M01 Maintenance Wing milestones into WorldProgressState
    /// without altering existing M01 puzzle controllers or mechanics.
    /// </summary>
    public sealed class MaintenanceProgressBridge : MonoBehaviour
    {
        [SerializeField] private MaintenancePowerController powerController;
        [SerializeField] private RoomExitGoalTrigger exitGoalTrigger;

        public void Configure(MaintenancePowerController power, RoomExitGoalTrigger exitGoal)
        {
            if (isActiveAndEnabled)
                Unsubscribe();

            powerController = power;
            exitGoalTrigger = exitGoal;

            if (isActiveAndEnabled)
                Subscribe();
        }

        private void Awake()
        {
            if (powerController == null)
                powerController = FindAnyObjectByType<MaintenancePowerController>();
            if (exitGoalTrigger == null)
                exitGoalTrigger = FindAnyObjectByType<RoomExitGoalTrigger>();
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Subscribe()
        {
            if (powerController != null)
            {
                powerController.BoilerBayPowered += OnBoilerBayPowered;
                powerController.MainPowerRestored += OnMainPowerRestored;
            }
            if (exitGoalTrigger != null)
                exitGoalTrigger.RoomCompleted += OnRoomCompleted;
        }

        private void Unsubscribe()
        {
            if (powerController != null)
            {
                powerController.BoilerBayPowered -= OnBoilerBayPowered;
                powerController.MainPowerRestored -= OnMainPowerRestored;
            }
            if (exitGoalTrigger != null)
                exitGoalTrigger.RoomCompleted -= OnRoomCompleted;
        }

        private static void OnBoilerBayPowered() => RecordFlag(WorldProgressFlags.M01BoilerPowered);
        private static void OnMainPowerRestored() => RecordFlag(WorldProgressFlags.M01MainPowerRestored);
        private static void OnRoomCompleted(float _) => RecordFlag(WorldProgressFlags.M01Completed);

        private static void RecordFlag(string flag)
        {
            if (GameBootstrapper.Instance == null || GameBootstrapper.Instance.Progress == null)
                return;

            if (GameBootstrapper.Instance.Progress.SetFlag(flag))
                GameBootstrapper.Instance.SaveProgress();
        }
    }
}
