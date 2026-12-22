using BorrowedBody.Core;
using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Restores and persists R00 Grand Lobby hub state from WorldProgressState:
    /// breached basement door stays open and Elevator Floor B indicator lights up once M01 is restored.
    /// </summary>
    public sealed class LobbyProgressPresenter : MonoBehaviour
    {
        [SerializeField] private SimpleBreakableStopper basementStopper;
        [SerializeField] private Renderer elevatorFloorBLed;
        [SerializeField] private Light elevatorFloorBLight;
        [SerializeField] private GameObject elevatorFaultSign;
        [SerializeField] private Renderer elevatorFloor1Led;
        [SerializeField] private GameObject frontEntranceDoors;
        [SerializeField] private GameObject hollisDawnNoteHighlight;

        private MaterialPropertyBlock _mpb;

        public bool IsBasementPowerLit { get; private set; }
        public bool IsFloor1PowerLit { get; private set; }
        public bool IsFrontEntrancePassable { get; private set; }

        public void Configure(
            SimpleBreakableStopper stopper,
            Renderer floorBLed,
            Light floorBLight = null,
            GameObject faultSign = null,
            Renderer floor1Led = null,
            GameObject frontDoors = null,
            GameObject dawnNoteHighlight = null)
        {
            basementStopper = stopper;
            elevatorFloorBLed = floorBLed;
            elevatorFloorBLight = floorBLight;
            elevatorFaultSign = faultSign;
            elevatorFloor1Led = floor1Led;
            frontEntranceDoors = frontDoors;
            hollisDawnNoteHighlight = dawnNoteHighlight;
        }

        private void OnEnable()
        {
            if (basementStopper != null)
                basementStopper.Cleared += OnBasementStopperCleared;
        }

        private void OnDisable()
        {
            if (basementStopper != null)
                basementStopper.Cleared -= OnBasementStopperCleared;
        }

        private void Start()
        {
            ApplyFromProgress();
        }

        public void ApplyFromProgress()
        {
            WorldProgressState progress = GameBootstrapper.Instance != null ? GameBootstrapper.Instance.Progress : null;
            if (progress == null)
            {
                SetElevatorFloorBIndicator(false);
                SetElevatorFloor1Indicator(false);
                return;
            }

            if (basementStopper != null && progress.HasFlag(WorldProgressFlags.R00BasementDoorBreached))
                basementStopper.ForceSetCleared(instant: true);

            SetElevatorFloorBIndicator(progress.HasFlag(WorldProgressFlags.M01MainPowerRestored));
            SetElevatorFloor1Indicator(progress.HasFlag(WorldProgressFlags.ElevatorFloor1Powered));

            bool tetherBroken = progress.HasFlag(WorldProgressFlags.A03TetherBroken);
            IsFrontEntrancePassable = tetherBroken;
            if (frontEntranceDoors != null)
                frontEntranceDoors.layer = tetherBroken ? PhysicsLayers.ThinBarrier : PhysicsLayers.Walkable;
            if (hollisDawnNoteHighlight != null)
                hollisDawnNoteHighlight.SetActive(tetherBroken);
        }

        private void SetElevatorFloor1Indicator(bool powered)
        {
            IsFloor1PowerLit = powered;
            if (elevatorFloor1Led == null)
                return;

            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            Color col = powered ? new Color(0.20f, 0.90f, 0.45f) : new Color(0.95f, 0.25f, 0.20f);
            elevatorFloor1Led.GetPropertyBlock(_mpb);
            _mpb.SetColor("_BaseColor", col);
            _mpb.SetColor("_EmissionColor", col * (powered ? 2.0f : 1.3f));
            elevatorFloor1Led.SetPropertyBlock(_mpb);
        }

        private void SetElevatorFloorBIndicator(bool powered)
        {
            IsBasementPowerLit = powered;

            if (elevatorFloorBLed != null)
            {
                if (_mpb == null) _mpb = new MaterialPropertyBlock();
                Color col = powered ? new Color(0.20f, 0.90f, 0.45f) : new Color(0.95f, 0.25f, 0.20f);
                elevatorFloorBLed.GetPropertyBlock(_mpb);
                _mpb.SetColor("_BaseColor", col);
                _mpb.SetColor("_EmissionColor", col * (powered ? 2.0f : 1.3f));
                elevatorFloorBLed.SetPropertyBlock(_mpb);
            }

            if (elevatorFloorBLight != null)
            {
                elevatorFloorBLight.color = powered ? new Color(0.25f, 0.95f, 0.50f) : new Color(1f, 0.30f, 0.22f);
                elevatorFloorBLight.intensity = powered ? 3.5f : 1.6f;
            }

            if (elevatorFaultSign != null)
                elevatorFaultSign.SetActive(!powered);
        }

        private void OnBasementStopperCleared()
        {
            if (GameBootstrapper.Instance == null || GameBootstrapper.Instance.Progress == null)
                return;

            WorldProgressState progress = GameBootstrapper.Instance.Progress;
            bool changed = progress.SetFlag(WorldProgressFlags.R00BasementDoorBreached);
            changed |= progress.UnlockShortcut(WorldProgressFlags.ShortcutR00M01);
            if (changed)
                GameBootstrapper.Instance.SaveProgress();
        }
    }
}
