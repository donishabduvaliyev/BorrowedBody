using BorrowedBody.Core;
using BorrowedBody.Input;
using BorrowedBody.Possession;
using NUnit.Framework;
using UnityEngine;

namespace BorrowedBody.Tests.EditMode
{
    public sealed class PossessionMathTests
    {
        [Test]
        public void UtilityScore_PrefersCenteredTargetOverSideTarget()
        {
            float center = TargetScoringMath.ComputeUtilityScore(
                Vector3.zero, Vector3.forward, new Vector3(0f, 0f, 4f), 10f, 40f, 0.65f, 0.35f, false, 0.12f, out bool cIn);
            float side = TargetScoringMath.ComputeUtilityScore(
                Vector3.zero, Vector3.forward, new Vector3(2.2f, 0f, 3.3f), 10f, 40f, 0.65f, 0.35f, false, 0.12f, out bool sIn);

            Assert.IsTrue(cIn);
            Assert.IsTrue(sIn);
            Assert.Greater(center, side);
        }

        [Test]
        public void UtilityScore_OutsideAimConeOrRange_FlaggedCorrectly()
        {
            TargetScoringMath.ComputeUtilityScore(
                Vector3.zero, Vector3.forward, new Vector3(5f, 0f, 0f), 10f, 40f, 0.65f, 0.35f, false, 0.12f, out bool sideIn);
            Assert.IsFalse(sideIn);

            float outOfRange = TargetScoringMath.ComputeUtilityScore(
                Vector3.zero, Vector3.forward, new Vector3(0f, 0f, 15f), 10f, 40f, 0.65f, 0.35f, false, 0.12f, out bool rangeIn);
            Assert.IsFalse(rangeIn);
            Assert.Less(outOfRange, 0f);
        }

        [Test]
        public void UtilityScore_HysteresisBonus_PreventsFlickerOnNearlyEqualTargets()
        {
            Vector3 pA = new Vector3(0.25f, 0f, 4f);
            Vector3 pB = new Vector3(-0.20f, 0f, 4f);

            float scoreA = TargetScoringMath.ComputeUtilityScore(
                Vector3.zero, Vector3.forward, pA, 10f, 40f, 0.65f, 0.35f, isCurrentTarget: true, hysteresisBonus: 0.12f, out _);
            float scoreB = TargetScoringMath.ComputeUtilityScore(
                Vector3.zero, Vector3.forward, pB, 10f, 40f, 0.65f, 0.35f, isCurrentTarget: false, hysteresisBonus: 0.12f, out _);

            Assert.Greater(scoreA, scoreB, "Current target with hysteresis bonus should beat nearly tied challenger.");
        }

        [Test]
        public void BodyAwareUtilityScore_PrefersNearbyNewTarget_OverOldTargetBetweenCameraAndSpirit()
        {
            Vector3 cameraPos = new Vector3(0f, 1.5f, -3.5f);
            Vector3 bodyPos = new Vector3(0f, 1.15f, 0f);
            Vector3 oldObjectA = new Vector3(0f, 0.5f, -1.2f);
            Vector3 newObjectB = new Vector3(0.4f, 0.5f, 1.6f);

            float scoreA = TargetScoringMath.ComputeBodyAwareUtilityScore(
                bodyPos, cameraPos, Vector3.forward, oldObjectA, 10f, 45f, 0.65f, 0.35f,
                isCurrentTarget: true, hysteresisBonus: 0.05f, isRecentlyReleased: true, out bool aIn);
            float scoreB = TargetScoringMath.ComputeBodyAwareUtilityScore(
                bodyPos, cameraPos, Vector3.forward, newObjectB, 10f, 45f, 0.65f, 0.35f,
                isCurrentTarget: false, hysteresisBonus: 0.05f, isRecentlyReleased: false, out bool bIn);

            Assert.IsTrue(aIn);
            Assert.IsTrue(bIn);
            Assert.Greater(scoreB, scoreA, "Nearby new target in front of Spirit must beat recently released object between camera and Spirit.");
        }

        [Test]
        public void InputRouter_TransitioningMode_DisablesGameplayMapsAndKeepsLookMap()
        {
            var go = new GameObject("TestInputRouter_Trans");
            var router = go.AddComponent<InputRouter>();
            try
            {
                router.InitializeForTests();
                router.SetMode(InputMode.Transitioning);

                Assert.IsFalse(router.IsSpiritMapEnabled);
                Assert.IsFalse(router.IsPossessedMapEnabled);
                Assert.IsFalse(router.IsUiMapEnabled);
                Assert.IsTrue(router.IsTransitionLookMapEnabled);
            }
            finally
            {
                router.DisposeForTests();
                Object.DestroyImmediate(go);
            }
        }
    }
}
