using BorrowedBody.Core;
using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Heavy wheeled brass mirror pedestal (35 kg) moved by Utility Trolley to redirect
    /// sunlight shafts toward a Conservatory optical/thermal receptor.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class MirrorPedestal : MonoBehaviour, IPuzzleReset
    {
        [SerializeField] private Transform mirrorFace;
        [SerializeField] private float mass = 35f;

        private Rigidbody _rb;
        private Vector3 _initialPos;
        private Quaternion _initialRot;
        private bool _captured;

        public Vector3 MirrorCenter => mirrorFace != null ? mirrorFace.position : transform.position + Vector3.up * 1.15f;
        public Vector3 MirrorNormal => mirrorFace != null ? mirrorFace.forward.normalized : transform.forward.normalized;
        public bool IsSolved => false;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.mass = mass;
            _rb.linearDamping = 2.6f;
            _rb.angularDamping = 4.0f;
            _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            _rb.centerOfMass = new Vector3(0f, -0.2f, 0f);
            CaptureInitialState();
        }

        public void Configure(Transform face, float pedestalMass = 35f)
        {
            mirrorFace = face;
            mass = pedestalMass;
            if (_rb == null) _rb = GetComponent<Rigidbody>();
            if (_rb != null) _rb.mass = mass;
        }

        public void CaptureInitialState()
        {
            if (_captured)
                return;
            _captured = true;
            _initialPos = transform.position;
            _initialRot = transform.rotation;
        }

        public void ResetToInitialState(bool forceResetSolved = false)
        {
            CaptureInitialState();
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
