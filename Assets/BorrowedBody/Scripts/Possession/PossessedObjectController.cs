using UnityEngine;

namespace BorrowedBody.Possession
{
    /// <summary>
    /// Shared contract for all possessed object controllers (Chair, Fan, Lamp, Vacuum, Magnet, Trolley).
    /// Receives input exclusively from PossessionManager while active — never reads InputRouter directly.
    /// </summary>
    public abstract class PossessedObjectController : MonoBehaviour
    {
        public bool IsPossessed { get; protected set; }
        public int MoveCallsReceived { get; protected set; }
        public int PrimaryActionCallsReceived { get; protected set; }
        public int SecondaryActionCallsReceived { get; protected set; }
        public int SelfRightCallsReceived { get; protected set; }

        public virtual Rigidbody Body => GetComponent<Rigidbody>();

        public virtual void OnPossessed()
        {
            IsPossessed = true;
        }

        public virtual void OnReleased()
        {
            IsPossessed = false;
        }

        public abstract void HandleMove(Vector2 moveInput, Vector3 cameraForward, Vector3 cameraRight);

        public virtual void HandleLook(Vector2 lookInput) { }

        public virtual string ControlsHint => "WASD Move  |  LMB Primary  |  F Secondary  |  Space Self-Right";

        public virtual void HandleActionHoldState(bool primaryHeld, bool secondaryHeld) { }

        public virtual void HandlePrimaryAction()
        {
            PrimaryActionCallsReceived++;
        }

        public virtual void HandleSecondaryAction()
        {
            SecondaryActionCallsReceived++;
        }

        public virtual void HandleSelfRight()
        {
            SelfRightCallsReceived++;
        }
    }
}
