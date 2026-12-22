using System;
using BorrowedBody.Atmosphere;
using BorrowedBody.Core;
using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Fragile 3.5 kg ceramic urn for O03 Freight Sorting Loft. Breaks and cleanly respawns
    /// at its starting pedestal if dropped above breakImpactSpeed.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(ResettableProp))]
    public sealed class FragileUrnProp : MonoBehaviour, IPuzzleReset
    {
        [SerializeField] private float breakImpactSpeed = 7.0f;
        [SerializeField] private float mass = 3.5f;

        private Rigidbody _rb;
        private ResettableProp _resettable;

        public int ShatterCount { get; private set; }
        public bool IsSolved => _resettable != null && _resettable.IsSolved;

        public event Action Shattered;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _resettable = GetComponent<ResettableProp>();
            _rb.mass = mass;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        public void Configure(float maxSpeed, float urnMass = 3.5f)
        {
            breakImpactSpeed = Mathf.Max(0.5f, maxSpeed);
            mass = urnMass;
            if (_rb == null) _rb = GetComponent<Rigidbody>();
            if (_rb != null) _rb.mass = mass;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision == null || collision.gameObject == null || IsSolved)
                return;
            if (collision.gameObject.layer == PhysicsLayers.Spirit)
                return;

            if (collision.relativeVelocity.magnitude >= breakImpactSpeed)
                ShatterAndRespawn();
        }

        public void ShatterAndRespawn()
        {
            ShatterCount++;
            SurfaceFoleyRouter.PlayFeedbackCue(FeedbackCueType.ResetWhoosh, transform.position, 0.55f);
            if (_resettable == null) _resettable = GetComponent<ResettableProp>();
            _resettable?.ResetToInitialState(false);
            Shattered?.Invoke();
        }

        public void CaptureInitialState() { }

        public void ResetToInitialState(bool forceResetSolved = false)
        {
            if (forceResetSolved) ShatterCount = 0;
        }
    }
}
