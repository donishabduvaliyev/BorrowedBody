using System;
using BorrowedBody.Atmosphere;
using BorrowedBody.Core;
using BorrowedBody.Puzzles;
using NUnit.Framework;
using UnityEngine;

namespace BorrowedBody.Tests.EditMode
{
    public sealed class Phase4PuzzleTests
    {
        [Test]
        public void SoundBus_PublishesNoiseEvent_WithSurfaceAndIntensity()
        {
            var bus = ScriptableObject.CreateInstance<SoundBus>();
            try
            {
                bool received = false;
                NoiseEvent captured = default;
                bus.NoiseEmitted += e => { received = true; captured = e; };

                bus.Publish(new NoiseEvent(new Vector3(1f, 2f, 3f), 0.75f, SurfaceType.Metal));

                Assert.IsTrue(received);
                Assert.IsTrue(bus.HasLastEvent);
                Assert.AreEqual(1, bus.PublishedCount);
                Assert.AreEqual(SurfaceType.Metal, captured.Surface);
                Assert.That(captured.Intensity, Is.EqualTo(0.75f).Within(1e-5f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(bus);
            }
        }

        [Test]
        public void ResettableProp_UnsolvedOnlyReset_PreservesSolvedState()
        {
            var go = new GameObject("TestKey");
            try
            {
                go.transform.position = new Vector3(1f, 0.5f, 2f);
                var prop = go.AddComponent<ResettableProp>();
                prop.Configure("archive_key", keyItem: true);
                prop.CaptureInitialState();

                go.transform.position = new Vector3(5f, 1.3f, 10f);
                prop.MarkSolved(true);

                // Unsolved-only reset must keep solved key in socket!
                prop.ResetToInitialState(forceResetSolved: false);
                Assert.IsTrue(prop.IsSolved);
                Assert.That(go.transform.position.z, Is.EqualTo(10f).Within(1e-4f));

                // Forced reset restores initial pose.
                prop.ResetToInitialState(forceResetSolved: true);
                Assert.IsFalse(prop.IsSolved);
                Assert.That(go.transform.position.z, Is.EqualTo(2f).Within(1e-4f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void ProceduralAudioBank_SynthesizesValidClipsForAllSurfaceTypes()
        {
            foreach (SurfaceType s in Enum.GetValues(typeof(SurfaceType)))
            {
                AudioClip clip = ProceduralAudioBank.GetSurfaceImpactClip(s);
                Assert.IsNotNull(clip, $"Clip for {s} should not be null.");
                Assert.Greater(clip.samples, 0);
                Assert.Greater(clip.length, 0f);
            }

            foreach (FeedbackCueType cue in Enum.GetValues(typeof(FeedbackCueType)))
            {
                AudioClip clip = ProceduralAudioBank.GetFeedbackCueClip(cue);
                Assert.IsNotNull(clip, $"Cue clip for {cue} should not be null.");
                Assert.Greater(clip.samples, 0);
            }
        }
    }
}
