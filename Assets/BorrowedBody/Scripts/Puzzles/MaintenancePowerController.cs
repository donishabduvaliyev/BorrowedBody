using System;
using BorrowedBody.Atmosphere;
using BorrowedBody.Core;
using BorrowedBody.Objects;
using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Coordinates the Maintenance Wing's interconnected 4-stage electrical restoration chain:
    /// Stage 1: Clear debris from damaged supply junction (Vacuum).
    /// Stage 2: Reconnect physical cable coupler (Vacuum or Chair) -> workshop lights & panels power ON.
    /// Stage 3: Inspect UV wiring diagram -> engage Boiler Bay circuit relay -> Boiler Gate unlocks.
    /// Stage 4: Retrieve replacement fuse via Boiler HVAC duct -> restore Main Breaker -> Bulkhead unlocks.
    /// Retains legacy Configure(...) overload for backwards compatibility.
    /// </summary>
    public sealed class MaintenancePowerController : MonoBehaviour, IPuzzleReset
    {
        [SerializeField] private ClogSocket junctionDebrisSocket;
        [SerializeField] private KeySocket cableJunctionSocket;
        [SerializeField] private CircuitRelaySwitch[] circuitRelays = Array.Empty<CircuitRelaySwitch>();
        [SerializeField] private CircuitRelaySwitch boilerGateRelay;
        [SerializeField] private UVLightSensor opticalRelay;
        [SerializeField] private KeySocket breakerSocket;
        [SerializeField] private PressurePlate hydraulicScale;
        [SerializeField] private Light[] emergencyLights = Array.Empty<Light>();
        [SerializeField] private Light[] boilerLights = Array.Empty<Light>();
        [SerializeField] private Light[] poweredWorkLights = Array.Empty<Light>();
        [SerializeField] private Renderer[] fixtureBulbs = Array.Empty<Renderer>();
        [SerializeField] private MaintenanceAmbienceController ambienceController;

        private float[] _emergencyBaseIntensities = Array.Empty<float>();
        private MaterialPropertyBlock _mpb;
        private bool _usingElectricalChain;

        public bool IsDebrisCleared { get; private set; }
        public bool IsSupplyRestored { get; private set; }
        public bool IsBoilerBayPowered { get; private set; }
        public bool IsMainPowerRestored { get; private set; }
        public bool IsSolved => IsMainPowerRestored;

        public event Action DebrisCleared;
        public event Action SupplyRestored;
        public event Action BoilerBayPowered;
        public event Action MainPowerRestored;

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            _usingElectricalChain = cableJunctionSocket != null || junctionDebrisSocket != null || boilerGateRelay != null;
            CacheEmergencyIntensities();
            ApplyInitialStates();
        }

        public void ConfigureElectricalChain(
            ClogSocket debris,
            KeySocket cableSocket,
            CircuitRelaySwitch[] relays,
            CircuitRelaySwitch boilerRelay,
            KeySocket breaker,
            Light[] emergency,
            Light[] boiler,
            Light[] poweredWork,
            Renderer[] bulbs,
            MaintenanceAmbienceController ambience)
        {
            junctionDebrisSocket = debris;
            cableJunctionSocket = cableSocket;
            circuitRelays = relays ?? Array.Empty<CircuitRelaySwitch>();
            boilerGateRelay = boilerRelay;
            opticalRelay = null;
            breakerSocket = breaker;
            hydraulicScale = null;
            emergencyLights = emergency ?? Array.Empty<Light>();
            boilerLights = boiler ?? Array.Empty<Light>();
            poweredWorkLights = poweredWork ?? Array.Empty<Light>();
            fixtureBulbs = bulbs ?? Array.Empty<Renderer>();
            ambienceController = ambience;
            _usingElectricalChain = true;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            CacheEmergencyIntensities();
            ApplyInitialStates();
        }

        public void Configure(
            UVLightSensor relay,
            KeySocket breaker,
            PressurePlate scale,
            Light[] emergency,
            Light[] boiler,
            Light[] poweredWork,
            Renderer[] bulbs,
            MaintenanceAmbienceController ambience)
        {
            opticalRelay = relay;
            breakerSocket = breaker;
            hydraulicScale = scale;
            emergencyLights = emergency ?? Array.Empty<Light>();
            boilerLights = boiler ?? Array.Empty<Light>();
            poweredWorkLights = poweredWork ?? Array.Empty<Light>();
            fixtureBulbs = bulbs ?? Array.Empty<Renderer>();
            ambienceController = ambience;
            _usingElectricalChain = false;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            CacheEmergencyIntensities();
            ApplyInitialStates();
        }

        private void Update()
        {
            EvaluateState();

            if (!IsMainPowerRestored && emergencyLights.Length > 0)
            {
                float pulse = 0.6f + 0.4f * Mathf.Sin(Time.time * 3.2f);
                for (int i = 0; i < emergencyLights.Length; i++)
                {
                    if (emergencyLights[i] != null && i < _emergencyBaseIntensities.Length)
                        emergencyLights[i].intensity = _emergencyBaseIntensities[i] * pulse;
                }
            }
        }

        private void FixedUpdate()
        {
            EvaluateState();
        }

        public void EvaluateState()
        {
            if (_usingElectricalChain)
            {
                if (junctionDebrisSocket != null && junctionDebrisSocket.IsCleared && !IsDebrisCleared)
                {
                    IsDebrisCleared = true;
                    PuzzleFeedbackBus.Publish(PuzzleFeedbackKind.Progress, "Debris cleared — damaged electrical junction exposed");
                    DebrisCleared?.Invoke();
                }

                if (cableJunctionSocket != null && cableJunctionSocket.IsUnlocked && !IsSupplyRestored)
                {
                    IsSupplyRestored = true;
                    SetLightsEnabled(poweredWorkLights, true);
                    SetBulbEmission(true);
                    SetRelaysPowered(true);
                    breakerSocket?.SetPowered(true);
                    SurfaceFoleyRouter.PlayFeedbackCue(FeedbackCueType.PowerUp, cableJunctionSocket.transform.position, 0.72f);
                    PuzzleFeedbackBus.Publish(PuzzleFeedbackKind.Completed, "Electrical supply restored — workshop lights online");
                    SupplyRestored?.Invoke();
                }

                if (boilerGateRelay != null && boilerGateRelay.IsActivated && !IsBoilerBayPowered)
                {
                    IsBoilerBayPowered = true;
                    SetLightsEnabled(boilerLights, true);
                    SurfaceFoleyRouter.PlayFeedbackCue(FeedbackCueType.UVLockComplete, boilerGateRelay.transform.position, 0.55f);
                    BoilerBayPowered?.Invoke();
                }

                if (breakerSocket != null && breakerSocket.IsUnlocked && !IsMainPowerRestored)
                {
                    IsMainPowerRestored = true;
                    SetLightsEnabled(emergencyLights, false);
                    SetLightsEnabled(boilerLights, true);
                    SetLightsEnabled(poweredWorkLights, true);
                    SetBulbEmission(true);
                    ambienceController?.SetPowerRestored(true);
                    SurfaceFoleyRouter.PlayFeedbackCue(FeedbackCueType.PowerUp, breakerSocket.transform.position, 0.78f);
                    PuzzleFeedbackBus.Publish(PuzzleFeedbackKind.Completed, "Main breaker restored — North Bulkhead Door unlocked");
                    MainPowerRestored?.Invoke();
                }
                return;
            }

            if (opticalRelay != null && opticalRelay.IsActivated && !IsBoilerBayPowered)
            {
                IsBoilerBayPowered = true;
                SetLightsEnabled(boilerLights, true);
                SurfaceFoleyRouter.PlayFeedbackCue(FeedbackCueType.UVLockComplete, opticalRelay.transform.position, 0.55f);
                BoilerBayPowered?.Invoke();
            }

            if (breakerSocket != null && breakerSocket.IsUnlocked && !IsMainPowerRestored)
            {
                IsMainPowerRestored = true;
                SetLightsEnabled(emergencyLights, false);
                SetLightsEnabled(boilerLights, true);
                SetLightsEnabled(poweredWorkLights, true);
                SetBulbEmission(true);
                hydraulicScale?.SetPowered(true);
                ambienceController?.SetPowerRestored(true);
                SurfaceFoleyRouter.PlayFeedbackCue(FeedbackCueType.PowerUp, breakerSocket.transform.position, 0.72f);
                MainPowerRestored?.Invoke();
            }
        }

        private void CacheEmergencyIntensities()
        {
            _emergencyBaseIntensities = new float[emergencyLights.Length];
            for (int i = 0; i < emergencyLights.Length; i++)
                _emergencyBaseIntensities[i] = emergencyLights[i] != null ? emergencyLights[i].intensity : 4f;
        }

        private void ApplyInitialStates()
        {
            IsDebrisCleared = false;
            IsSupplyRestored = false;
            IsBoilerBayPowered = false;
            IsMainPowerRestored = false;
            SetLightsEnabled(emergencyLights, true);
            SetLightsEnabled(boilerLights, false);
            SetLightsEnabled(poweredWorkLights, false);
            SetBulbEmission(false);
            if (_usingElectricalChain)
            {
                SetRelaysPowered(false);
                breakerSocket?.SetPowered(false);
            }
            if (hydraulicScale != null)
                hydraulicScale.SetPowered(false);
            if (ambienceController != null)
                ambienceController.SetPowerRestored(false);
        }

        private void SetRelaysPowered(bool powered)
        {
            if (circuitRelays == null)
                return;
            for (int i = 0; i < circuitRelays.Length; i++)
                circuitRelays[i]?.SetPowered(powered);
        }

        private void SetLightsEnabled(Light[] lights, bool enabledState)
        {
            if (lights == null)
                return;
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] != null)
                    lights[i].enabled = enabledState;
            }
        }

        private void SetBulbEmission(bool lit)
        {
            if (fixtureBulbs == null)
                return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            Color col = lit ? BorrowedBodyPalette.PendantWarm : BorrowedBodyPalette.ShadowCool;
            Color em = lit ? BorrowedBodyPalette.PendantWarm * 1.9f : Color.black;

            for (int i = 0; i < fixtureBulbs.Length; i++)
            {
                Renderer r = fixtureBulbs[i];
                if (r == null)
                    continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor("_BaseColor", col);
                _mpb.SetColor("_EmissionColor", em);
                r.SetPropertyBlock(_mpb);
            }
        }

        public void CaptureInitialState() { }

        public void ResetToInitialState(bool forceResetSolved = false)
        {
            if (!forceResetSolved && IsMainPowerRestored)
                return;

            if (forceResetSolved)
                ApplyInitialStates();
        }
    }
}
