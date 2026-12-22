using System;
using System.Collections.Generic;
using BorrowedBody.Core;
using UnityEngine;

namespace BorrowedBody.Atmosphere
{
    /// <summary>
    /// Low-frequency tracker measuring displacement of possessable/tracked bodies
    /// so AtmosphereDirector can react without per-frame allocations.
    /// </summary>
    public sealed class ObjectDisplacementTracker : MonoBehaviour
    {
        private struct TrackedEntry
        {
            public Transform Transform;
            public string Label;
            public Vector3 InitialPosition;
            public bool Reported;
        }

        [SerializeField] private float pollIntervalSeconds = 0.5f;
        [SerializeField] private float displacementThresholdMeters = 1.25f;
        [SerializeField] private bool autoDiscoverPossessables = true;

        private readonly List<TrackedEntry> _entries = new List<TrackedEntry>(16);
        private float _nextPollTime;

        public int TrackedCount => _entries.Count;
        public int DisplacedCount { get; private set; }
        public float MaxDisplacementMeters { get; private set; }

        public event Action<string, Vector3, float> ObjectDisplaced;

        public bool HasSignificantDisplacement(float threshold = 1.25f) =>
            MaxDisplacementMeters >= threshold;

        private void Start()
        {
            if (autoDiscoverPossessables)
                DiscoverPossessablesInScene();
        }

        public void DiscoverPossessablesInScene()
        {
            _entries.Clear();
            Rigidbody[] bodies = FindObjectsByType<Rigidbody>(FindObjectsInactive.Exclude);
            for (int i = 0; i < bodies.Length; i++)
            {
                Rigidbody rb = bodies[i];
                if (rb == null || rb.gameObject.scene != gameObject.scene)
                    continue;
                if (rb.gameObject.layer == PhysicsLayers.Possessable)
                    RegisterTrackedObject(rb.transform, rb.name);
            }
        }

        public void RegisterTrackedObject(Transform target, string label = null)
        {
            if (target == null)
                return;

            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].Transform == target)
                    return;
            }

            _entries.Add(new TrackedEntry
            {
                Transform = target,
                Label = string.IsNullOrWhiteSpace(label) ? target.name : label,
                InitialPosition = target.position,
                Reported = false
            });
        }

        public void PollNow()
        {
            int count = 0;
            float maxDist = 0f;

            for (int i = 0; i < _entries.Count; i++)
            {
                TrackedEntry entry = _entries[i];
                if (entry.Transform == null)
                    continue;

                float dist = Vector3.Distance(entry.Transform.position, entry.InitialPosition);
                if (dist > maxDist)
                    maxDist = dist;

                if (dist >= displacementThresholdMeters)
                {
                    count++;
                    if (!entry.Reported)
                    {
                        entry.Reported = true;
                        _entries[i] = entry;
                        ObjectDisplaced?.Invoke(entry.Label, entry.Transform.position, dist);
                    }
                }
            }

            DisplacedCount = count;
            MaxDisplacementMeters = maxDist;
        }

        private void Update()
        {
            if (Time.unscaledTime < _nextPollTime)
                return;

            _nextPollTime = Time.unscaledTime + Mathf.Max(0.1f, pollIntervalSeconds);
            PollNow();
        }
    }
}
