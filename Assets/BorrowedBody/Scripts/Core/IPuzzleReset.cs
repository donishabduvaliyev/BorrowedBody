namespace BorrowedBody.Core
{
    /// <summary>
    /// Snapshot/reset contract used by RoomResetController (Unsolved-Only Room Reset).
    /// </summary>
    public interface IPuzzleReset
    {
        bool IsSolved { get; }
        void CaptureInitialState();
        void ResetToInitialState(bool forceResetSolved = false);
    }
}
