using BorrowedBody.Puzzles;
using NUnit.Framework;

namespace BorrowedBody.Tests.EditMode
{
    public sealed class MilestoneB0MechanicMathTests
    {
        [Test]
        public void WindTurbineMath_ChargesFullInConfiguredTime_AndDecaysOverTwelveSeconds()
        {
            float charge = 0f;
            float dt = 1f / 60f;

            // Charge at full intensity for 2.2s -> reaches 1.0
            for (int i = 0; i < 132; i++)
                charge = WindTurbineMath.ComputeNextCharge(charge, true, 1.0f, dt, 2.2f, 12.0f);
            Assert.AreEqual(1.0f, charge, 0.01f);

            // Decay for 6.0s -> ~0.5
            for (int i = 0; i < 360; i++)
                charge = WindTurbineMath.ComputeNextCharge(charge, false, 0f, dt, 2.2f, 12.0f);
            Assert.AreEqual(0.5f, charge, 0.02f);

            // Decay remaining 6.5s -> 0.0
            for (int i = 0; i < 390; i++)
                charge = WindTurbineMath.ComputeNextCharge(charge, false, 0f, dt, 2.2f, 12.0f);
            Assert.AreEqual(0.0f, charge, 0.001f);
        }

        [Test]
        public void WindTurbineMath_IgnoresSubThresholdWind_AndClampsZeroToOne()
        {
            float c = WindTurbineMath.ComputeNextCharge(0.5f, true, 0.10f, 0.5f, 2.2f, 12.0f, minWindIntensity: 0.20f);
            Assert.Less(c, 0.5f, "Sub-threshold wind must not charge turbine.");

            float over = WindTurbineMath.ComputeNextCharge(0.95f, true, 2.0f, 5.0f, 2.2f, 12.0f);
            Assert.AreEqual(1.0f, over, 0.0001f);

            float under = WindTurbineMath.ComputeNextCharge(0.05f, false, 0f, 5.0f, 2.2f, 12.0f);
            Assert.AreEqual(0.0f, under, 0.0001f);
        }

        [Test]
        public void WindTurbineMath_HysteresisHoldsActiveUntilBelowDeactivationThreshold()
        {
            Assert.IsFalse(WindTurbineMath.EvaluateActivatedState(false, 0.80f));
            Assert.IsTrue(WindTurbineMath.EvaluateActivatedState(false, 0.99f));
            Assert.IsTrue(WindTurbineMath.EvaluateActivatedState(true, 0.50f));
            Assert.IsTrue(WindTurbineMath.EvaluateActivatedState(true, 0.20f));
            Assert.IsFalse(WindTurbineMath.EvaluateActivatedState(true, 0.14f));
        }
    }
}
