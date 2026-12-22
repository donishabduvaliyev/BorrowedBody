using System;
using BorrowedBody.Atmosphere;
using BorrowedBody.Core;
using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Opens a hinged/sliding door once all required MagneticRailBody constraints
    /// reach their target ends (e.g. L02 Study deadbolt + rolling filing cabinet).
    /// Persists completion flags across hub revisits and reloads.
    /// </summary>
    public sealed class DualRailDoorController : MonoBehaviour, IPuzzleReset
    {
        [SerializeField] private MagneticRailBody[] requiredRails = Array.Empty<MagneticRailBody>();
        [SerializeField] private Transform doorLeaf;
        [SerializeField] private Vector3 openLocalEulerOffset = new Vector3(0f, -92f, 0f);
        [SerializeField] private Collider doorBlockingCollider;
        [SerializeField] private float swingSpeed = 3.2f;
        [SerializeField] private string primaryFlag = string.Empty;
        [SerializeField] private string secondaryFlag = string.Empty;

        private Quaternion _closedLocalRot;
        private Quaternion _openLocalRot;
        private bool _captured;

        public bool IsOpen { get; private set; }
        public bool IsSolved => IsOpen;

        public event Action Opened;

        private void Awake()
        {
            CaptureDoorOrigin();
        }

        private void Start()
        {
            WorldProgressState progress = GameBootstrapper.Instance != null ? GameBootstrapper.Instance.Progress : null;
            if (progress != null && !string.IsNullOrWhiteSpace(primaryFlag) && progress.HasFlag(primaryFlag))
                ForceOpen(instant: true);
        }

        public void Configure(
            MagneticRailBody[] rails,
            Transform leaf,
            Vector3 openEuler,
            Collider blockingCol,
            string flag1,
            string flag2 = "")
        {
            requiredRails = rails ?? Array.Empty<MagneticRailBody>();
            doorLeaf = leaf;
            openLocalEulerOffset = openEuler;
            doorBlockingCollider = blockingCol;
            primaryFlag = flag1 ?? string.Empty;
            secondaryFlag = flag2 ?? string.Empty;
            _captured = false;
            CaptureDoorOrigin();
        }

        private void CaptureDoorOrigin()
        {
            if (_captured || doorLeaf == null)
                return;
            _captured = true;
            _closedLocalRot = doorLeaf.localRotation;
            _openLocalRot = _closedLocalRot * Quaternion.Euler(openLocalEulerOffset);
        }

        private void FixedUpdate()
        {
            if (IsOpen || requiredRails == null || requiredRails.Length == 0)
                return;

            for (int i = 0; i < requiredRails.Length; i++)
            {
                if (requiredRails[i] == null || !requiredRails[i].IsAtTargetEnd)
                    return;
            }

            OpenDoor();
        }

        private void Update()
        {
            if (doorLeaf == null)
                return;

            Quaternion target = IsOpen ? _openLocalRot : _closedLocalRot;
            doorLeaf.localRotation = Quaternion.Slerp(doorLeaf.localRotation, target, 1f - Mathf.Exp(-swingSpeed * Time.deltaTime));
        }

        private void OpenDoor()
        {
            if (IsOpen)
                return;

            CaptureDoorOrigin();
            IsOpen = true;
            if (doorBlockingCollider != null)
                doorBlockingCollider.enabled = false;

            SurfaceFoleyRouter.PlayFeedbackCue(FeedbackCueType.DoorSlide, doorLeaf != null ? doorLeaf.position : transform.position, 0.72f);

            if (GameBootstrapper.Instance != null && GameBootstrapper.Instance.Progress != null)
            {
                WorldProgressState progress = GameBootstrapper.Instance.Progress;
                bool changed = false;
                if (!string.IsNullOrWhiteSpace(primaryFlag)) changed |= progress.SetFlag(primaryFlag);
                if (!string.IsNullOrWhiteSpace(secondaryFlag)) changed |= progress.SetFlag(secondaryFlag);
                if (changed) GameBootstrapper.Instance.SaveProgress();
            }

            Opened?.Invoke();
        }

        public void ForceOpen(bool instant = true)
        {
            CaptureDoorOrigin();
            IsOpen = true;
            if (doorBlockingCollider != null)
                doorBlockingCollider.enabled = false;
            if (instant && doorLeaf != null)
                doorLeaf.localRotation = _openLocalRot;
        }

        public void CaptureInitialState()
        {
            CaptureDoorOrigin();
        }

        public void ResetToInitialState(bool forceResetSolved = false)
        {
            if (!forceResetSolved && IsOpen)
                return;

            IsOpen = false;
            if (doorBlockingCollider != null)
                doorBlockingCollider.enabled = true;
            if (doorLeaf != null)
                doorLeaf.localRotation = _closedLocalRot;
        }
    }
}
