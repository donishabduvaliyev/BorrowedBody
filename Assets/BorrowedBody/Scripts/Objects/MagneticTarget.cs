using BorrowedBody.Core;
using UnityEngine;

namespace BorrowedBody.Objects
{
    /// <summary>
    /// Marks a physical prop as responsive to MagnetController dipole fields.
    /// Automatically registers/unregisters with MagneticRegistry.
    /// </summary>
    public sealed class MagneticTarget : MonoBehaviour, IMagnetic
    {
        [SerializeField] private MagneticClassification classification = MagneticClassification.Movable;
        [SerializeField] private float magneticStrength = 1.0f;
        [SerializeField] private bool allowGrappleReaction;

        private Rigidbody _rb;

        public MagneticClassification Classification => classification;
        public float MagneticStrength => magneticStrength;
        public bool AllowGrappleReaction => allowGrappleReaction;
        public Rigidbody Body => _rb != null ? _rb : (_rb = GetComponent<Rigidbody>());
        public Vector3 MagneticCenter => Body != null ? Body.worldCenterOfMass : transform.position;

        public void Configure(MagneticClassification cls, float strength = 1.0f, bool grapple = false)
        {
            classification = cls;
            magneticStrength = strength;
            allowGrappleReaction = grapple;
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
        }

        private void OnEnable()
        {
            MagneticRegistry.Register(this);
        }

        private void OnDisable()
        {
            MagneticRegistry.Unregister(this);
        }
    }
}
