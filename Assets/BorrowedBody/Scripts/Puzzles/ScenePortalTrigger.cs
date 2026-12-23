using System;
using BorrowedBody.Atmosphere;
using BorrowedBody.Core;
using BorrowedBody.Player;
using BorrowedBody.Possession;
using UnityEngine;

namespace BorrowedBody.Puzzles
{
    /// <summary>
    /// Cross-scene transition portal with spawn grace period, duplicate-trigger suppression,
    /// optional door/stopper lock gating, and pre-transition save persistence.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class ScenePortalTrigger : MonoBehaviour
    {
        [SerializeField] private string targetSceneName;
        [SerializeField] private string targetSpawnId = "Default";
        [SerializeField] private PuzzleDoor requiredDoor;
        [SerializeField] private SimpleBreakableStopper requiredStopper;
        [SerializeField] private PressurePlate requiredPlate;
        [SerializeField] private string requiredProgressFlag = string.Empty;
        [SerializeField] private float spawnGraceSeconds = 1.0f;
        [SerializeField] private bool autoSaveOnTransition = true;
        [SerializeField] private bool incrementHubRevisitOnUse;
        [SerializeField] private string requiredFlagForRevisitIncrement = string.Empty;

        private float _armedAtUnscaledTime;
        private bool _hasTriggered;
        private float _lastBlockedFeedbackTime = -10f;

        public string TargetSceneName => targetSceneName;
        public string TargetSpawnId => targetSpawnId;
        public bool HasTriggered => _hasTriggered;
        public bool IsArmed => Time.unscaledTime >= _armedAtUnscaledTime;
        public bool IsUnlocked =>
            (requiredDoor == null || requiredDoor.IsOpen) &&
            (requiredStopper == null || requiredStopper.IsCleared) &&
            (requiredPlate == null || requiredPlate.IsPressed) &&
            (string.IsNullOrWhiteSpace(requiredProgressFlag) ||
             (GameBootstrapper.Instance != null && GameBootstrapper.Instance.Progress != null && GameBootstrapper.Instance.Progress.HasFlag(requiredProgressFlag)));

        public event Action<string, string> TransitionRequested;

        private void Reset()
        {
            var col = GetComponent<Collider>();
            if (col != null)
                col.isTrigger = true;
        }

        private void OnEnable()
        {
            _hasTriggered = false;
            _armedAtUnscaledTime = Time.unscaledTime + Mathf.Max(0f, spawnGraceSeconds);
        }

        public void Configure(
            string sceneName,
            string spawnId,
            PuzzleDoor door = null,
            SimpleBreakableStopper stopper = null,
            float graceSeconds = 1.0f,
            bool saveOnTransition = true,
            bool incrementHubRevisit = false,
            string revisitFlag = "",
            string progressFlag = "",
            PressurePlate plate = null)
        {
            targetSceneName = sceneName;
            targetSpawnId = spawnId;
            requiredDoor = door;
            requiredStopper = stopper;
            requiredPlate = plate;
            requiredProgressFlag = progressFlag ?? string.Empty;
            spawnGraceSeconds = graceSeconds;
            autoSaveOnTransition = saveOnTransition;
            incrementHubRevisitOnUse = incrementHubRevisit;
            requiredFlagForRevisitIncrement = revisitFlag ?? string.Empty;
            _hasTriggered = false;
            _armedAtUnscaledTime = Time.unscaledTime + Mathf.Max(0f, spawnGraceSeconds);
        }

        private void OnTriggerEnter(Collider other)
        {
            TryActivate(other);
        }

        private void OnTriggerStay(Collider other)
        {
            TryActivate(other);
        }

        public bool TryActivate(Collider other)
        {
            if (_hasTriggered || other == null || !IsArmed)
                return false;

            bool isSpirit = other.GetComponentInParent<SpiritController>() != null;
            var possessable = other.GetComponentInParent<PossessableObject>();
            bool isPossessedObj = possessable != null && possessable.Controller != null && possessable.Controller.IsPossessed;

            if (!isSpirit && !isPossessedObj)
                return false;

            if (!IsUnlocked)
            {
                if (Time.unscaledTime - _lastBlockedFeedbackTime >= 2.0f)
                {
                    _lastBlockedFeedbackTime = Time.unscaledTime;
                    PuzzleFeedbackBus.Publish(PuzzleFeedbackKind.Blocked, "Route locked — mechanism or power required");
                }
                return false;
            }

            SceneFlowManager sceneFlow = GameBootstrapper.Instance != null && GameBootstrapper.Instance.SceneFlow != null
                ? GameBootstrapper.Instance.SceneFlow
                : FindAnyObjectByType<SceneFlowManager>();

            if (sceneFlow == null || sceneFlow.IsLoading)
                return false;

            if (string.IsNullOrWhiteSpace(targetSceneName) || !Application.CanStreamedLevelBeLoaded(targetSceneName))
            {
                Debug.LogWarning($"[ScenePortalTrigger] Target scene '{targetSceneName}' is not loadable. Portal remains open.");
                return false;
            }

            if (GameBootstrapper.Instance != null && GameBootstrapper.Instance.Progress != null)
            {
                WorldProgressState progress = GameBootstrapper.Instance.Progress;
                progress.SetLastLocation(targetSceneName, targetSpawnId);

                if (incrementHubRevisitOnUse &&
                    (string.IsNullOrWhiteSpace(requiredFlagForRevisitIncrement) || progress.HasFlag(requiredFlagForRevisitIncrement)))
                {
                    progress.IncrementHubRevisit();
                }

                if (autoSaveOnTransition)
                    GameBootstrapper.Instance.SaveProgress();
            }

            _hasTriggered = true;
            SurfaceFoleyRouter.PlayFeedbackCue(FeedbackCueType.ResetWhoosh, transform.position, 0.45f);
            TransitionRequested?.Invoke(targetSceneName, targetSpawnId);

            if (!sceneFlow.TryLoadWorldScene(targetSceneName, targetSpawnId))
            {
                _hasTriggered = false;
                return false;
            }

            return true;
        }
    }
}
