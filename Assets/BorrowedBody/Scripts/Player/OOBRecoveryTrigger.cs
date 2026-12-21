using UnityEngine;

namespace BorrowedBody.Player
{
    /// <summary>
    /// Trigger volume placed beneath ledges and outside playable room boundaries.
    /// Immediately recovers the Spirit back to its last safe grounded breadcrumb.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class OOBRecoveryTrigger : MonoBehaviour
    {
        private void Reset()
        {
            var col = GetComponent<Collider>();
            if (col != null)
                col.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            var spirit = other.GetComponentInParent<SpiritController>();
            if (spirit != null)
                spirit.RecoverToBreadcrumb();
        }
    }
}
