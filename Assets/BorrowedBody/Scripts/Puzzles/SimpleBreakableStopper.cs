using System;
using BorrowedBody.Atmosphere;
using BorrowedBody.Core;
using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Physical doorstop/wedge cleared by sufficient impulse or displacement from a possessed body.
    /// Spirit ignores DynamicProp layer so it cannot push or clear this stopper.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class SimpleBreakableStopper : MonoBehaviour, IPuzzleReset
    {
        [SerializeField] private string stopperId = "r00_basement_stopper";
        [SerializeField] private float clearDistanceThreshold = 0.65f;
        [SerializeField] private float minImpulseToClear = 10f;
        [SerializeField] private Transform doorLeaf;
        [SerializeField] private Vector3 openLocalEulerOffset = new Vector3(0f, -95f, 0f);
        [SerializeField] private float doorSwingSpeed = 3.2f;
        [SerializeField] private Collider doorBlockingCollider;

        private Rigidbody _rb;
        private Vector3 _initialPos;
        private Quaternion _initialRot;
        private Quaternion _doorClosedLocalRot;
        private Quaternion _doorOpenLocalRot;
        private bool _initialized;

        public string StopperId => stopperId;
        public bool IsCleared { get; private set; }
        public bool IsSolved => IsCleared;

        public event Action Cleared;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (_initialized)
                return;

            _initialized = true;
            _rb = GetComponent<Rigidbody>();
            _initialPos = transform.position;
            _initialRot = transform.rotation;

            if (doorLeaf != null)
            {
                _doorClosedLocalRot = doorLeaf.localRotation;
                _doorOpenLocalRot = _doorClosedLocalRot * Quaternion.Euler(openLocalEulerOffset);
            }
        }

        public void Configure(
            string id,
            Transform targetDoorLeaf,
            Vector3 openEulerOffset,
            float distanceThreshold = 0.65f,
            float impulseThreshold = 10f,
            Collider blockingCollider = null)
        {
            stopperId = id;
            doorLeaf = targetDoorLeaf;
            openLocalEulerOffset = openEulerOffset;
            clearDistanceThreshold = distanceThreshold;
            minImpulseToClear = impulseThreshold;
            doorBlockingCollider = blockingCollider;

            _initialized = false;
            EnsureInitialized();
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (IsCleared || collision == null || collision.gameObject == null)
                return;

            if (collision.gameObject.layer == PhysicsLayers.Spirit)
                return;

            if (collision.impulse.magnitude >= minImpulseToClear)
                MarkCleared();
        }

        private void FixedUpdate()
        {
            if (IsCleared)
                return;

            if (Vector3.Distance(transform.position, _initialPos) >= clearDistanceThreshold)
                MarkCleared();
        }

        private void Update()
        {
            if (doorLeaf == null)
                return;

            Quaternion targetRot = IsCleared ? _doorOpenLocalRot : _doorClosedLocalRot;
            doorLeaf.localRotation = Quaternion.Slerp(doorLeaf.localRotation, targetRot, 1f - Mathf.Exp(-doorSwingSpeed * Time.deltaTime));
        }

        public void MarkCleared()
        {
            if (IsCleared)
                return;

            EnsureInitialized();
            IsCleared = true;

            if (doorBlockingCollider != null)
                doorBlockingCollider.enabled = false;

            SurfaceFoleyRouter.PlayFeedbackCue(FeedbackCueType.DoorSlide, doorLeaf != null ? doorLeaf.position : transform.position, 0.72f);
            PuzzleFeedbackBus.Publish(PuzzleFeedbackKind.Completed, "Passage cleared");
            Cleared?.Invoke();
        }

        public void ForceSetCleared(bool instant = true)
        {
            EnsureInitialized();
            IsCleared = true;

            if (doorBlockingCollider != null)
                doorBlockingCollider.enabled = false;

            Vector3 nudgedPos = _initialPos + new Vector3(1.1f, 0f, 0.6f);
            transform.position = nudgedPos;
            if (_rb != null)
            {
                _rb.position = nudgedPos;
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
                _rb.Sleep();
            }

            if (instant && doorLeaf != null)
                doorLeaf.localRotation = _doorOpenLocalRot;
        }

        public void CaptureInitialState()
        {
            if (IsCleared)
                return;

            EnsureInitialized();
            _initialPos = transform.position;
            _initialRot = transform.rotation;
        }

        public void ResetToInitialState(bool forceResetSolved = false)
        {
            if (!forceResetSolved && IsCleared)
                return;

            EnsureInitialized();

            if (forceResetSolved)
            {
                IsCleared = false;
                if (doorBlockingCollider != null)
                    doorBlockingCollider.enabled = true;
                if (doorLeaf != null)
                    doorLeaf.localRotation = _doorClosedLocalRot;
            }

            transform.SetPositionAndRotation(_initialPos, _initialRot);
            if (_rb != null)
            {
                _rb.position = _initialPos;
                _rb.rotation = _initialRot;
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
                _rb.Sleep();
            }
        }
    }
}
