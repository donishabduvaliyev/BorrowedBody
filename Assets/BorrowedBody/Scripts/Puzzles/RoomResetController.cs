using System;
using System.Collections.Generic;
using BorrowedBody.Atmosphere;
using BorrowedBody.Core;
using BorrowedBody.Input;
using BorrowedBody.Objects;
using BorrowedBody.Possession;
using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Executes the 8-step ordered Unsolved-Only Room Reset (Hold R for 1.0s).
    /// Safely cancels active possession transitions, releases held Vacuum items,
    /// zeroes velocities, restores unsolved snapshots, and preserves solved locks/doors.
    /// </summary>
    public sealed class RoomResetController : MonoBehaviour
    {
        [SerializeField] private PossessionManager possessionManager;
        [SerializeField] private InputRouter inputRouter;
        [SerializeField] private float holdDurationSeconds = 1.0f;

        private readonly List<IPuzzleReset> _resettables = new List<IPuzzleReset>();
        private readonly List<VacuumController> _vacuums = new List<VacuumController>();
        private float _holdTimer;
        private bool _resetTriggeredThisHold;

        public float HoldProgress => Mathf.Clamp01(_holdTimer / Mathf.Max(0.1f, holdDurationSeconds));
        public bool IsHoldingReset => _holdTimer > 0.01f;
        public int ResetCount { get; private set; }

        public event Action RoomResetCompleted;

        private void Awake()
        {
            if (possessionManager == null)
                possessionManager = FindAnyObjectByType<PossessionManager>();
            if (inputRouter == null)
                inputRouter = FindAnyObjectByType<InputRouter>();
        }

        private void Start()
        {
            DiscoverSceneObjects();
        }

        private void Update()
        {
            if (inputRouter == null)
                return;

            if (inputRouter.IsResetHeld)
            {
                if (_resetTriggeredThisHold)
                    return;

                _holdTimer += Time.unscaledDeltaTime;
                if (_holdTimer >= holdDurationSeconds)
                {
                    _resetTriggeredThisHold = true;
                    _holdTimer = 0f;
                    ResetRoom(forceResetSolved: false);
                }
            }
            else
            {
                _holdTimer = 0f;
                _resetTriggeredThisHold = false;
            }
        }

        public void ConfigureReferences(PossessionManager manager, InputRouter router)
        {
            possessionManager = manager;
            inputRouter = router;
        }

        public void DiscoverSceneObjects()
        {
            _resettables.Clear();
            _vacuums.Clear();

            var behaviours = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include);
            for (int i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] is IPuzzleReset resettable)
                {
                    _resettables.Add(resettable);
                    resettable.CaptureInitialState();
                }

                if (behaviours[i] is VacuumController vac)
                    _vacuums.Add(vac);
            }
        }

        public void RegisterResettable(IPuzzleReset resettable)
        {
            if (resettable != null && !_resettables.Contains(resettable))
                _resettables.Add(resettable);
        }

        public void RegisterVacuum(VacuumController vacuum)
        {
            if (vacuum != null && !_vacuums.Contains(vacuum))
                _vacuums.Add(vacuum);
        }

        public void ResetRoom(bool forceResetSolved = false)
        {
            // Step 1: Lock new possession transitions
            possessionManager?.SetTransitionsLocked(true);

            try
            {
                // Step 2: Cancel active transition and safely exit possession
                possessionManager?.ForceCancelAndReleaseForReset();

                // Step 3: Release held Vacuum cargo cleanly
                for (int i = 0; i < _vacuums.Count; i++)
                {
                    if (_vacuums[i] != null)
                        _vacuums[i].ForceReleaseHeldForReset();
                }

                // Steps 4–7: Restore unsolved snapshots, zero velocities, sleep rigidbodies
                for (int i = 0; i < _resettables.Count; i++)
                {
                    IPuzzleReset r = _resettables[i];
                    if (r == null)
                        continue;

                    r.ResetToInitialState(forceResetSolved);

                    if (r is Component comp)
                    {
                        var rb = comp.GetComponent<Rigidbody>();
                        if (rb != null && !rb.isKinematic && (!r.IsSolved || forceResetSolved))
                        {
                            rb.linearVelocity = Vector3.zero;
                            rb.angularVelocity = Vector3.zero;
                            rb.Sleep();
                        }
                    }
                }

                ResetCount++;
                Vector3 cuePos = possessionManager != null && possessionManager.Spirit != null
                    ? possessionManager.Spirit.transform.position
                    : transform.position;
                SurfaceFoleyRouter.PlayFeedbackCue(FeedbackCueType.ResetWhoosh, cuePos, 0.45f);
            }
            finally
            {
                // Step 8: Re-enable input and transitions
                possessionManager?.SetTransitionsLocked(false);
            }

            RoomResetCompleted?.Invoke();
        }
    }
}
