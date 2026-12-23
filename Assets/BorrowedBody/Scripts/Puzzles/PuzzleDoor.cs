using System;
using BorrowedBody.Atmosphere;
using BorrowedBody.Core;
using BorrowedBody.Objects;
using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Multi-condition sliding exit door aggregating PressurePlates, KeySockets, and UVLightSensors.
    /// Latches open once solved and remains open across Unsolved-Only Room Resets.
    /// </summary>
    public sealed class PuzzleDoor : MonoBehaviour, IPuzzleReset
    {
        [SerializeField] private PressurePlate[] requiredPlates = Array.Empty<PressurePlate>();
        [SerializeField] private KeySocket[] requiredKeySockets = Array.Empty<KeySocket>();
        [SerializeField] private UVLightSensor[] requiredUVSensors = Array.Empty<UVLightSensor>();
        [SerializeField] private CircuitRelaySwitch[] requiredRelays = Array.Empty<CircuitRelaySwitch>();
        [SerializeField] private Transform doorLeaf;
        [SerializeField] private Collider doorBlockingCollider;
        [SerializeField] private Vector3 openOffset = new Vector3(0f, 3.6f, 0f);
        [SerializeField] private float slideSpeed = 3.2f;
        [SerializeField] private Renderer[] lockLedRenderers = Array.Empty<Renderer>();
        [SerializeField] private bool latchOpenOnSolve = true;

        private Vector3 _closedLocalPos;
        private MaterialPropertyBlock _mpb;
        private bool _isOpen;
        private bool _isSolved;

        public PressurePlate[] RequiredPlates => requiredPlates;
        public KeySocket[] RequiredKeySockets => requiredKeySockets;
        public UVLightSensor[] RequiredUVSensors => requiredUVSensors;
        public CircuitRelaySwitch[] RequiredRelays => requiredRelays;
        public bool IsOpen => _isOpen;
        public bool IsSolved => _isSolved;
        public bool ArePlatesSatisfied { get; private set; }
        public bool AreSocketsSatisfied { get; private set; }
        public bool AreUVSensorsSatisfied { get; private set; }
        public bool AreRelaysSatisfied { get; private set; }
        public int TotalConditionCount => requiredPlates.Length + requiredKeySockets.Length + requiredUVSensors.Length + requiredRelays.Length;
        public int SatisfiedCount { get; private set; }

        public event Action DoorOpened;

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            if (doorLeaf != null)
            {
                _closedLocalPos = doorLeaf.localPosition;
                if (doorBlockingCollider == null)
                    doorBlockingCollider = doorLeaf.GetComponent<Collider>();
            }
            EvaluateConditions();
        }

        public void Configure(
            PressurePlate[] plates,
            KeySocket[] sockets,
            UVLightSensor[] uvSensors,
            Transform leaf,
            Renderer[] leds,
            Vector3 offset)
        {
            requiredPlates = plates ?? Array.Empty<PressurePlate>();
            requiredKeySockets = sockets ?? Array.Empty<KeySocket>();
            requiredUVSensors = uvSensors ?? Array.Empty<UVLightSensor>();
            doorLeaf = leaf;
            lockLedRenderers = leds ?? Array.Empty<Renderer>();
            openOffset = offset;
            if (doorLeaf != null)
            {
                _closedLocalPos = doorLeaf.localPosition;
                doorBlockingCollider = doorLeaf.GetComponent<Collider>();
            }
            EvaluateConditions();
        }

        public void SetRequiredRelays(CircuitRelaySwitch[] relays)
        {
            requiredRelays = relays ?? Array.Empty<CircuitRelaySwitch>();
            EvaluateConditions();
        }

        private void FixedUpdate()
        {
            EvaluateConditions();
            AnimateDoorLeaf(Time.fixedDeltaTime);
        }

        private void EvaluateConditions()
        {
            int satisfied = 0;
            int ledIdx = 0;

            int platesOk = 0;
            for (int i = 0; i < requiredPlates.Length; i++)
            {
                bool ok = requiredPlates[i] != null && requiredPlates[i].IsPressed;
                if (ok) { satisfied++; platesOk++; }
                SetLedColor(ledIdx++, ok);
            }
            ArePlatesSatisfied = requiredPlates.Length == 0 || platesOk == requiredPlates.Length;

            int socketsOk = 0;
            for (int i = 0; i < requiredKeySockets.Length; i++)
            {
                bool ok = requiredKeySockets[i] != null && requiredKeySockets[i].IsUnlocked;
                if (ok) { satisfied++; socketsOk++; }
                SetLedColor(ledIdx++, ok);
            }
            AreSocketsSatisfied = requiredKeySockets.Length == 0 || socketsOk == requiredKeySockets.Length;

            int uvOk = 0;
            for (int i = 0; i < requiredUVSensors.Length; i++)
            {
                bool ok = requiredUVSensors[i] != null && requiredUVSensors[i].IsActivated;
                if (ok) { satisfied++; uvOk++; }
                SetLedColor(ledIdx++, ok);
            }
            AreUVSensorsSatisfied = requiredUVSensors.Length == 0 || uvOk == requiredUVSensors.Length;

            int relaysOk = 0;
            for (int i = 0; i < requiredRelays.Length; i++)
            {
                bool ok = requiredRelays[i] != null && requiredRelays[i].IsActivated;
                if (ok) { satisfied++; relaysOk++; }
                SetLedColor(ledIdx++, ok);
            }
            AreRelaysSatisfied = requiredRelays.Length == 0 || relaysOk == requiredRelays.Length;

            SatisfiedCount = satisfied;
            bool allMet = TotalConditionCount > 0 && satisfied == TotalConditionCount;

            if ((allMet || _isSolved) && !_isOpen)
            {
                _isOpen = true;
                if (latchOpenOnSolve)
                    _isSolved = true;

                if (doorBlockingCollider != null)
                    doorBlockingCollider.enabled = false;

                SurfaceFoleyRouter.PlayFeedbackCue(FeedbackCueType.DoorSlide, transform.position, 0.7f);
                DoorOpened?.Invoke();
            }
            else if (!allMet && !_isSolved && _isOpen)
            {
                _isOpen = false;
                if (doorBlockingCollider != null)
                    doorBlockingCollider.enabled = true;
            }
        }

        private void AnimateDoorLeaf(float dt)
        {
            if (doorLeaf == null)
                return;

            Vector3 target = _isOpen ? _closedLocalPos + openOffset : _closedLocalPos;
            doorLeaf.localPosition = Vector3.MoveTowards(doorLeaf.localPosition, target, slideSpeed * dt);
        }

        private void SetLedColor(int index, bool satisfied)
        {
            if (lockLedRenderers == null || index < 0 || index >= lockLedRenderers.Length)
                return;

            Renderer r = lockLedRenderers[index];
            if (r == null)
                return;

            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            Color c = satisfied ? new Color(0.24f, 0.96f, 0.45f) : new Color(0.90f, 0.25f, 0.20f);
            r.GetPropertyBlock(_mpb);
            _mpb.SetColor("_BaseColor", c);
            _mpb.SetColor("_EmissionColor", c * (satisfied ? 2.2f : 0.7f));
            r.SetPropertyBlock(_mpb);
        }

        public void CaptureInitialState() { }

        public void ResetToInitialState(bool forceResetSolved = false)
        {
            if (_isSolved && !forceResetSolved)
                return;

            if (forceResetSolved)
            {
                _isSolved = false;
                _isOpen = false;
                if (doorLeaf != null)
                    doorLeaf.localPosition = _closedLocalPos;
                if (doorBlockingCollider != null)
                    doorBlockingCollider.enabled = true;
            }
            EvaluateConditions();
        }
    }
}
