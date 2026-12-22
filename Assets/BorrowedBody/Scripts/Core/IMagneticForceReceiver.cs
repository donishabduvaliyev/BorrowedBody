using UnityEngine;

namespace BorrowedBody.Core
{
    /// <summary>
    /// Implemented by constrained magnetic mechanisms (e.g. MagneticRailBody) that receive
    /// world dipole force vectors directly from MagnetController without circular dependencies.
    /// </summary>
    public interface IMagneticForceReceiver
    {
        void ApplyMagneticForce(Vector3 worldForce, bool isRepelling);
    }
}
