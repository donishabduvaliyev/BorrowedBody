using System;
using UnityEngine;

namespace BorrowedBody.Core
{
    public enum PuzzleFeedbackKind
    {
        Info,
        Blocked,
        Progress,
        Completed
    }

    public readonly struct PuzzleFeedbackEvent
    {
        public readonly PuzzleFeedbackKind Kind;
        public readonly string Message;
        public readonly float UnscaledTimestamp;

        public PuzzleFeedbackEvent(PuzzleFeedbackKind kind, string message, float timestamp)
        {
            Kind = kind;
            Message = message;
            UnscaledTimestamp = timestamp;
        }
    }

    /// <summary>
    /// Centralized event bus for concise reason-specific puzzle and mechanism feedback.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class PuzzleFeedbackBus
    {
        public static PuzzleFeedbackEvent LastEvent { get; private set; }
        public static event Action<PuzzleFeedbackEvent> FeedbackPublished;

        public static void Publish(PuzzleFeedbackKind kind, string message)
        {
            if (string.IsNullOrWhiteSpace(message))
                return;

            var evt = new PuzzleFeedbackEvent(kind, message, Time.unscaledTime);
            LastEvent = evt;
            FeedbackPublished?.Invoke(evt);
        }

        public static void ClearLast()
        {
            LastEvent = default;
        }
    }
}
