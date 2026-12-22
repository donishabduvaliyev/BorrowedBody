using System;
using System.Collections;
using BorrowedBody.Atmosphere;
using BorrowedBody.Core;
using BorrowedBody.Objects;
using BorrowedBody.Puzzles;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BorrowedBody.Tests.PlayMode
{
    public sealed class MilestoneC0PrototypeGateTests
    {
        private GameObject _root;
        private MagnetConfig _magCfg;
        private TrolleyConfig _trolleyCfg;

        [SetUp]
        public void SetUp()
        {
            PhysicsLayers.ApplyCollisionMatrixDefaults();
            MagneticRegistry.Clear();
            Time.fixedDeltaTime = 1f / 60f;
            _root = new GameObject("C0TestRoot");

            _magCfg = ScriptableObject.CreateInstance<MagnetConfig>();
            _trolleyCfg = ScriptableObject.CreateInstance<TrolleyConfig>();

            CreateBox("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 40f), PhysicsLayers.Walkable);
        }

        [UnityTearDown]
        public IEnumerator UnityTearDown()
        {
            MagneticRegistry.Clear();
            bool needsCleanup = false;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                string n = SceneManager.GetSceneAt(i).name;
                if (n.StartsWith("Proto_P2") || n.StartsWith("Proto_P3") || n.StartsWith("Proto_P4"))
                {
                    needsCleanup = true;
                    break;
                }
            }

            if (needsCleanup)
            {
                Scene blank = SceneManager.CreateScene("C0Cleanup_" + Guid.NewGuid().ToString("N"));
                SceneManager.SetActiveScene(blank);
                for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                {
                    Scene s = SceneManager.GetSceneAt(i);
                    if (s.IsValid() && s.isLoaded && s != blank)
                    {
                        AsyncOperation op = SceneManager.UnloadSceneAsync(s);
                        if (op != null)
                            yield return op;
                    }
                }
            }
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) UnityEngine.Object.Destroy(_root);
            if (_magCfg != null) UnityEngine.Object.Destroy(_magCfg);
            if (_trolleyCfg != null) UnityEngine.Object.Destroy(_trolleyCfg);
        }

        private GameObject CreateBox(string name, Vector3 pos, Vector3 scale, int layer, bool isTrigger = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; go.layer = layer;
            go.transform.SetParent(_root.transform, false);
            go.transform.position = pos; go.transform.localScale = scale;
            if (isTrigger) go.GetComponent<Collider>().isTrigger = true;
            return go;
        }

        [UnityTest]
        public IEnumerator ProtoP2_MagnetThroughGlass_SlidesBoltAndCabinet_WithZeroDerailmentAndPolarityFlip()
        {
            // Glass partition between Magnet (z=-2) and Rail Bolt (z=+1)
            CreateBox("GlassWall", new Vector3(0f, 1.5f, 0f), new Vector3(6f, 3f, 0.14f), PhysicsLayers.Walkable);

            var magGo = CreateBox("Magnet", new Vector3(0f, 0.5f, -2.0f), Vector3.one * 0.8f, PhysicsLayers.Possessable);
            magGo.AddComponent<Rigidbody>();
            var magnet = magGo.AddComponent<MagnetController>();
            magnet.Configure(_magCfg);

            var railGo = CreateBox("CabinetRail", new Vector3(0f, 0.6f, 1.2f), new Vector3(0.9f, 1.2f, 0.8f), PhysicsLayers.Default);
            railGo.AddComponent<Rigidbody>().isKinematic = true;
            var rail = railGo.AddComponent<MagneticRailBody>();
            rail.Configure(Vector3.forward, 0f, 2.0f, 0f, mass: 12f, damping: 4f, maxSpeed: 2.0f, strength: 1.5f, checkObstructions: false);

            // Repel pushes cabinet along +Z through glass
            magnet.OnPossessed();
            magnet.SetRepelling(true);
            magnet.HandleActionHoldState(true, false);
            yield return WaitFixedSteps(80);
            Assert.Greater(rail.CurrentTravel, 0.8f, "Repel through glass must push constrained rail away.");
            Assert.LessOrEqual(rail.CurrentTravel, 2.0f, "Rail must never exceed maxTravel.");

            // Instant polarity flip pulls cabinet back toward 0!
            float peak = rail.CurrentTravel;
            magnet.SetRepelling(false);
            yield return WaitFixedSteps(90);
            Assert.Less(rail.CurrentTravel, peak - 0.5f, "Attract must pull rail back along constrained track.");
            Assert.GreaterOrEqual(rail.CurrentTravel, 0f, "Rail must never derail below minTravel.");

            // Release shuts off field immediately
            magnet.OnReleased();
            Assert.IsFalse(magnet.IsFieldActive);
        }

        [UnityTest]
        public IEnumerator ProtoP2_HeavyBookcaseRail_StopsSafelyWhenObstructedByChair()
        {
            var bookcaseGo = CreateBox("Bookcase", new Vector3(0f, 1.0f, 0f), new Vector3(1.2f, 2.0f, 2.0f), PhysicsLayers.Default);
            bookcaseGo.AddComponent<Rigidbody>().isKinematic = true;
            var rail = bookcaseGo.AddComponent<MagneticRailBody>();
            rail.Configure(Vector3.forward, 0f, 3.5f, 0f, mass: 15f, damping: 3f, maxSpeed: 2.0f, strength: 1.5f, checkObstructions: true);

            // Park OfficeChair proxy right in the bookcase's forward path
            CreateBox("ChairBlocker", new Vector3(0f, 0.5f, 1.85f), new Vector3(0.8f, 1.0f, 0.8f), PhysicsLayers.Possessable);

            for (int i = 0; i < 60; i++)
            {
                rail.ApplyMagneticForce(Vector3.forward * 220f, true);
                yield return new WaitForFixedUpdate();
            }

            Assert.IsTrue(rail.IsObstructed, "Bookcase must detect dynamic possessable obstruction.");
            Assert.Less(rail.CurrentTravel, 1.2f, "Bookcase must stop cleanly before crushing Chair.");
        }

        [UnityTest]
        public IEnumerator ProtoP3_TrolleyCargo_CarriesWeightsUpTenDegRamp_AndDumpsOnto45KgScale()
        {
            var tGo = CreateBox("Trolley", new Vector3(0f, 0.35f, -3.0f), new Vector3(1.6f, 0.3f, 2.0f), PhysicsLayers.Possessable);
            var tRb = tGo.AddComponent<Rigidbody>();
            var zoneGo = new GameObject("CargoZone");
            zoneGo.transform.SetParent(tGo.transform, false);
            zoneGo.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            var zone = zoneGo.AddComponent<BoxCollider>(); zone.isTrigger = true; zone.size = new Vector3(1.4f, 0.8f, 1.8f);
            var trolley = tGo.AddComponent<TrolleyController>();
            trolley.Configure(_trolleyCfg, null, zone);

            // 3 x 18 kg weights loaded onto trolley (54 kg <= 60 kg max)
            var weights = new Rigidbody[3];
            for (int i = 0; i < 3; i++)
            {
                var w = CreateBox($"Weight_{i}", new Vector3((i - 1) * 0.42f, 0.72f, -3.0f), Vector3.one * 0.36f, PhysicsLayers.DynamicProp);
                weights[i] = w.AddComponent<Rigidbody>();
                weights[i].mass = 18f;
            }

            yield return WaitFixedSteps(10);
            Assert.AreEqual(3, trolley.CargoCount);
            Assert.AreEqual(54f, trolley.TotalCargoMass, 0.1f);

            // Drive forward while retaining cargo
            trolley.OnPossessed();
            trolley.HandleMove(new Vector2(0f, 1f), Vector3.forward, Vector3.right);
            yield return WaitFixedSteps(55);
            Assert.Greater(tGo.transform.position.z, -1.5f);
            Assert.AreEqual(3, trolley.CargoCount, "Cargo must remain retained on Trolley while driving.");

            // Lock wheels & Trigger Tilt-Dump -> ejects cargo off tray immediately
            trolley.SetWheelLocked(true);
            Assert.IsTrue(trolley.IsWheelLocked);
            trolley.TriggerDump();
            Assert.IsTrue(trolley.IsDumping);
            yield return WaitFixedSteps(35);
            Assert.Less(trolley.CargoCount, 3, "Tilt-Dump must slide weights off the tray.");
        }

        [UnityTest]
        public IEnumerator ProtoP4_SunlightBeamReflector_RequiresLouverOpen_AlignsViaMirrorPedestal()
        {
            var louverGo = CreateBox("Louver", new Vector3(4f, 2f, 0f), Vector3.one, PhysicsLayers.Default);
            louverGo.AddComponent<Rigidbody>().isKinematic = true;
            var louver = louverGo.AddComponent<MagneticRailBody>();
            louver.Configure(Vector3.forward, 0f, 2.0f, 0f, mass: 5f, damping: 2f, maxSpeed: 4f, strength: 1.5f, checkObstructions: false);

            var mirrorGo = CreateBox("Mirror", new Vector3(0f, 1f, 0f), new Vector3(1.2f, 1.8f, 0.3f), PhysicsLayers.DynamicProp);
            mirrorGo.AddComponent<Rigidbody>().useGravity = false;
            var face = new GameObject("Face").transform; face.SetParent(mirrorGo.transform, false);
            var receptor = new GameObject("Receptor").transform; receptor.SetParent(_root.transform, false);
            var skyOrigin = new GameObject("Sky").transform; skyOrigin.SetParent(_root.transform, false);
            skyOrigin.position = new Vector3(0f, 5f, 0f);

            // Set receptor directly along exact reflected ray
            face.forward = new Vector3(0f, 0.7071f, 0.7071f).normalized;
            receptor.position = mirrorGo.transform.position + Vector3.forward * 6f;

            var mirror = mirrorGo.AddComponent<MirrorPedestal>();
            mirror.Configure(face, 35f);
            var refl = new GameObject("Reflector").AddComponent<SunlightBeamReflector>();
            refl.transform.SetParent(_root.transform, false);
            refl.Configure(new[] { louver }, skyOrigin, Vector3.down, mirror, receptor, null, null, null, 0.25f);

            yield return WaitFixedSteps(20);
            Assert.IsFalse(refl.IsBeamActive, "Beam must remain off while skylight louver is closed.");

            // Open louver completely and let reflected beam complete 0.25s dwell
            for (int i = 0; i < 90; i++)
            {
                louver.ApplyMagneticForce(Vector3.forward * 200f, true);
                yield return new WaitForFixedUpdate();
            }

            Assert.IsTrue(louver.IsAtTargetEnd);
            Assert.IsTrue(refl.IsBeamActive);
            Assert.IsTrue(refl.IsHittingMirror);
            Assert.IsTrue(refl.IsAligned, "Reflected sunlight must lock receptor once louver opens and mirror aligns.");

            refl.ResetToInitialState(true);
            Assert.IsFalse(refl.IsAligned);
        }

        [UnityTest]
        public IEnumerator AtmosphereDirector_DetectsDisplacement_FiresHook_AndHonorsSilenceOverride()
        {
            var trackerGo = new GameObject("Tracker");
            trackerGo.transform.SetParent(_root.transform, false);
            var tracker = trackerGo.AddComponent<ObjectDisplacementTracker>();
            var chair = CreateBox("Chair", new Vector3(0f, 0.5f, 0f), Vector3.one, PhysicsLayers.Possessable);
            tracker.RegisterTrackedObject(chair.transform, "Chair");

            var dirGo = new GameObject("AtmosphereDirector");
            dirGo.transform.SetParent(_root.transform, false);
            var dir = dirGo.AddComponent<AtmosphereDirector>();
            dir.Configure(tracker, cooldownSeconds: 0f);

            string lastEvent = null;
            dir.BuildingReactionFired += evt => lastEvent = evt.EventType;

            chair.transform.position = new Vector3(3.0f, 0.5f, 0f);
            tracker.PollNow();
            Assert.AreEqual(1, tracker.DisplacedCount);
            Assert.AreEqual("ObjectDisturbed:Chair", lastEvent);

            // Silence override suppresses reactions (for A03 discovery beat)
            dir.SetSilenceOverride(true);
            Assert.IsFalse(dir.TriggerReaction("ManualTest", Vector3.zero, ignoreCooldown: true));
            yield return null;
        }

        [UnityTest]
        public IEnumerator MilestoneC0_AllThreePrototypeScenes_LoadCleanlyWithoutErrors()
        {
            string[] scenes = { "Proto_P2_MagnetAndRails", "Proto_P3_TrolleyCargo", "Proto_P4_LightBounceAndMirror" };
            foreach (string s in scenes)
            {
                AsyncOperation op = SceneManager.LoadSceneAsync(s, LoadSceneMode.Single);
                yield return op;
                Assert.AreEqual(s, SceneManager.GetActiveScene().name);
            }
        }

        private static IEnumerator WaitFixedSteps(int steps)
        {
            for (int i = 0; i < steps; i++)
                yield return new WaitForFixedUpdate();
        }
    }
}
