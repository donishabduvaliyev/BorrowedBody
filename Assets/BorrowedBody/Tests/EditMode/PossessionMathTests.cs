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
