using System;
using UnityEngine;

namespace BorrowedBody.Core
{
    /// <summary>
    /// Decoupled ScriptableObject event channel for physics impact noise events.
    /// Powers surface-aware Foley in Release 1; dormant AI hook for Caretaker in Release 2.
    /// </summary>
    [CreateAssetMenu(fileName = "SoundBus", menuName = "BorrowedBody/Events/Sound Bus")]
    public sealed class SoundBus : ScriptableObject
    {
        public event Action<NoiseEvent> NoiseEmitted;

        public bool HasLastEvent { get; private set; }
        public NoiseEvent LastNoiseEvent { get; private set; }
        public int PublishedCount { get; private set; }

        public void Publish(NoiseEvent evt)
        {
            HasLastEvent = true;
            LastNoiseEvent = evt;
            PublishedCount++;
            NoiseEmitted?.Invoke(evt);
        }

        public void ClearStats()
        {
            HasLastEvent = false;
            PublishedCount = 0;
        }
    }
}
