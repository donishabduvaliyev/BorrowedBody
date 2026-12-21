using BorrowedBody.Player;
using BorrowedBody.Possession;
using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Trigger volume beneath floors and outside room boundaries.
    /// Safely recovers Spirit, key/resettable props, and possessable bodies.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class PropOOBRecoveryVolume : MonoBehaviour
    {
        [SerializeField] private PossessionManager possessionManager;

        private void Reset()
        {
            var col = GetComponent<Collider>();
            if (col != null)
                col.isTrigger = true;
        }

        private void Awake()
        {
            if (possessionManager == null)
                possessionManager = FindAnyObjectByType<PossessionManager>();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other == null)
                return;

            var spirit = other.GetComponentInParent<SpiritController>();
            if (spirit != null)
            {
                spirit.RecoverToBreadcrumb();
                return;
            }

            var prop = other.GetComponentInParent<ResettableProp>();
            if (prop != null)
            {
                prop.RespawnAtSafePoint();
                return;
            }

            var possessable = other.GetComponentInParent<PossessableObject>();
            if (possessable != null)
            {
                if (possessionManager != null && possessionManager.ActiveObject == possessable)
                    possessionManager.ForceCancelAndReleaseForReset();
                possessable.ResetToInitialState(false);
            }
        }
    }
}
