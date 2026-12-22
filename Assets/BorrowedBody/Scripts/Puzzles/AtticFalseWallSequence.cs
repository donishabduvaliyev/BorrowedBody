using System;
using BorrowedBody.Atmosphere;
using BorrowedBody.Core;
using BorrowedBody.Objects;
using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Coordinates A03 Attic Office's exact UV -> Magnet (3 framing pins) -> Vacuum (latch ring)
    /// false-wall reveal of Claire Mercer's stylized body silhouette.
    /// Triggers AtmosphereDirector silence override upon opening.
    /// </summary>
    public sealed class AtticFalseWallSequence : MonoBehaviour, IPuzzleReset
    {
        [SerializeField] private UVLightSensor dragMarksSensor;
        [SerializeField] private MagneticRailBody[] trimPins = Array.Empty<MagneticRailBody>();
        [SerializeField] private KeySocket latchReleaseSocket;
        [SerializeField] private Transform falseWallPivot;
        [SerializeField] private Collider falseWallCollider;
        [SerializeField] private GameObject dragMarksVisual;
        [SerializeField] private AtmosphereDirector atmosphereDirector;
        [SerializeField] private Vector3 openEulerOffset = new Vector3(-90f, 0f, 0f);
        [SerializeField] private float openSpeed = 2.4f;

        private Quaternion _closedRot;
        private Quaternion _openRot;
        private bool _captured;

        public bool IsDragMarksRevealed { get; private set; }
        public bool AreAllPinsExtracted { get; private set; }
        public bool IsWallOpened { get; private set; }
        public bool IsSolved => IsWallOpened;

        public event Action FalseWallOpened;

        private void Awake()
        {
            CaptureOrigin();
            if (dragMarksVisual != null)
                dragMarksVisual.SetActive(false);
        }

        private void Start()
        {
            if (GameBootstrapper.Instance != null &&
                GameBootstrapper.Instance.Progress != null &&
                GameBootstrapper.Instance.Progress.HasFlag(WorldProgressFlags.A03FalseWallOpened))
            {
                ForceOpen(instant: true);
            }
        }

        public void Configure(
            UVLightSensor uvSensor,
            MagneticRailBody[] pins,
            KeySocket latchSocket,
            Transform wallPivot,
            Collider wallCollider,
            GameObject dragVisual,
            AtmosphereDirector director)
        {
            dragMarksSensor = uvSensor;
            trimPins = pins ?? Array.Empty<MagneticRailBody>();
            latchReleaseSocket = latchSocket;
            falseWallPivot = wallPivot;
            falseWallCollider = wallCollider;
            dragMarksVisual = dragVisual;
            atmosphereDirector = director;
            _captured = false;
            CaptureOrigin();
            if (dragMarksVisual != null)
                dragMarksVisual.SetActive(false);
        }

        private void CaptureOrigin()
        {
            if (_captured || falseWallPivot == null) return;
            _captured = true;
            _closedRot = falseWallPivot.localRotation;
            _openRot = _closedRot * Quaternion.Euler(openEulerOffset);
        }

        private void FixedUpdate()
        {
            if (IsWallOpened)
                return;

            if (!IsDragMarksRevealed && dragMarksSensor != null && dragMarksSensor.IsActivated)
            {
                IsDragMarksRevealed = true;
                if (dragMarksVisual != null)
                    dragMarksVisual.SetActive(true);
            }

            AreAllPinsExtracted = CheckPinsExtracted();

            if (IsDragMarksRevealed && AreAllPinsExtracted && latchReleaseSocket != null && latchReleaseSocket.IsUnlocked)
            {
                IsWallOpened = true;
                if (falseWallCollider != null)
                    falseWallCollider.enabled = false;

                atmosphereDirector?.SetSilenceOverride(true);
                if (GameBootstrapper.Instance != null &&
                    GameBootstrapper.Instance.Progress != null &&
                    GameBootstrapper.Instance.Progress.SetFlag(WorldProgressFlags.A03FalseWallOpened))
                {
                    GameBootstrapper.Instance.SaveProgress();
                }
                FalseWallOpened?.Invoke();
            }
        }

        private void Update()
        {
            if (falseWallPivot == null) return;
            Quaternion target = IsWallOpened ? _openRot : _closedRot;
            falseWallPivot.localRotation = Quaternion.Slerp(falseWallPivot.localRotation, target, 1f - Mathf.Exp(-openSpeed * Time.deltaTime));
        }

        private bool CheckPinsExtracted()
        {
            if (trimPins == null || trimPins.Length == 0)
                return true;
            for (int i = 0; i < trimPins.Length; i++)
            {
                if (trimPins[i] == null || !trimPins[i].IsAtTargetEnd)
                    return false;
            }
            return true;
        }

        public void ForceOpen(bool instant = true)
        {
            CaptureOrigin();
            IsDragMarksRevealed = true;
            AreAllPinsExtracted = true;
            IsWallOpened = true;
            if (dragMarksVisual != null) dragMarksVisual.SetActive(true);
            if (falseWallCollider != null) falseWallCollider.enabled = false;
            if (instant && falseWallPivot != null) falseWallPivot.localRotation = _openRot;
            atmosphereDirector?.SetSilenceOverride(true);
        }

        public void CaptureInitialState() => CaptureOrigin();

        public void ResetToInitialState(bool forceResetSolved = false)
        {
            if (!forceResetSolved && IsWallOpened)
                return;

            IsDragMarksRevealed = false;
            AreAllPinsExtracted = false;
            IsWallOpened = false;
            if (dragMarksVisual != null) dragMarksVisual.SetActive(false);
            if (falseWallCollider != null) falseWallCollider.enabled = true;
            if (falseWallPivot != null) falseWallPivot.localRotation = _closedRot;
        }
    }
}
