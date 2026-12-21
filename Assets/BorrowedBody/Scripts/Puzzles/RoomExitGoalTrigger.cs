using System;
using BorrowedBody.Atmosphere;
using BorrowedBody.Player;
using BorrowedBody.Possession;
using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Exit trigger placed beyond the PuzzleDoor that records room completion time
    /// and plays a celebratory chime when the player exits.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class RoomExitGoalTrigger : MonoBehaviour
    {
        [SerializeField] private PuzzleDoor requiredDoor;

        private float _startTime;

        public bool IsCompleted { get; private set; }
        public float ElapsedSeconds { get; private set; }

        public event Action<float> RoomCompleted;

        private void Reset()
        {
            var col = GetComponent<Collider>();
            if (col != null)
                col.isTrigger = true;
        }

        private void Start()
        {
            _startTime = Time.time;
        }

        public void Configure(PuzzleDoor door)
        {
            requiredDoor = door;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (IsCompleted || other == null)
                return;

            if (requiredDoor != null && !requiredDoor.IsOpen)
                return;

            bool isSpirit = other.GetComponentInParent<SpiritController>() != null;
            var possessable = other.GetComponentInParent<PossessableObject>();
            bool isPossessedObj = possessable != null && possessable.Controller != null && possessable.Controller.IsPossessed;

            if (!isSpirit && !isPossessedObj)
                return;

            IsCompleted = true;
            ElapsedSeconds = Mathf.Max(0f, Time.time - _startTime);
            SurfaceFoleyRouter.PlayFeedbackCue(FeedbackCueType.RoomCompleteChime, transform.position, 0.75f);
            RoomCompleted?.Invoke(ElapsedSeconds);
        }
    }
}
