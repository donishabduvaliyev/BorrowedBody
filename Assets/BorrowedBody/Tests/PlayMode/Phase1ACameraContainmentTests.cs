using System;
using System.Collections;
using BorrowedBody.CameraRig;
using BorrowedBody.Core;
using BorrowedBody.Player;
using BorrowedBody.Possession;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BorrowedBody.Tests.PlayMode
{
    public sealed class Phase1ACameraContainmentTests
    {
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (GameBootstrapper.Instance != null)
                UnityEngine.Object.Destroy(GameBootstrapper.Instance.gameObject);

            Scene blank = SceneManager.CreateScene("P1ACleanup_" + Guid.NewGuid().ToString("N"));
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

        [UnityTest]
        public IEnumerator R00_GrandLobby_CeilingAndWalls_ContainCameraAcrossFullOrbitAndPitch()
        {
            yield return SceneManager.LoadSceneAsync("R00_GrandLobby", LoadSceneMode.Single);
            yield return null;
            yield return null;

            CameraDirector dir = UnityEngine.Object.FindAnyObjectByType<CameraDirector>();
            SpiritController spirit = UnityEngine.Object.FindAnyObjectByType<SpiritController>();
            Camera mainCam = Camera.main;
            Assert.IsNotNull(dir);
            Assert.IsNotNull(spirit);
            Assert.IsNotNull(mainCam);

            // Confirm ceiling colliders exist on CameraBlocker layer.
            var ceilN = GameObject.Find("Ceiling_N");
            Assert.IsNotNull(ceilN);
            Assert.IsNotNull(ceilN.GetComponent<Collider>(), "Ceiling_N must have a Collider.");
            Assert.AreEqual(PhysicsLayers.CameraBlocker, ceilN.layer, "Ceiling_N must be on CameraBlocker layer.");

            Vector3[] positions =
            {
                new Vector3(0f, 1.35f, 0f),
                new Vector3(4.2f, 1.35f, -4.8f),
                new Vector3(-9.5f, 1.35f, 7.2f)
            };
            float[] yaws = { 0f, 90f, 180f, 270f };
            float[] pitches = { 22f, 58f };

            foreach (Vector3 pos in positions)
            {
                spirit.transform.position = pos;
                foreach (float pitch in pitches)
                {
                    foreach (float yaw in yaws)
                    {
                        dir.SetOrbitAngles(yaw, pitch);
                        yield return null;
                        yield return null;

                        Vector3 camPos = mainCam.transform.position;
                        Assert.Less(camPos.y, 8.95f,
                            $"R00 camera clipped above ceiling/skylight at spirit={pos}, yaw={yaw}, pitch={pitch}, cam={camPos}.");
                        Assert.Greater(camPos.y, 0.05f,
                            $"R00 camera dipped below floor at spirit={pos}, yaw={yaw}, pitch={pitch}, cam={camPos}.");
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator M01_AllPossessablesAndTightSpaces_NeverClipCeilingOrEnterWall()
        {
            yield return SceneManager.LoadSceneAsync("MaintenanceWing_VerticalSlice", LoadSceneMode.Single);
            yield return null;
            yield return null;

            CameraDirector dir = UnityEngine.Object.FindAnyObjectByType<CameraDirector>();
            SpiritController spirit = UnityEngine.Object.FindAnyObjectByType<SpiritController>();
            PossessionManager mgr = UnityEngine.Object.FindAnyObjectByType<PossessionManager>();
            Camera mainCam = Camera.main;
            Assert.IsNotNull(dir);
            Assert.IsNotNull(spirit);
            Assert.IsNotNull(mgr);
            Assert.IsNotNull(mainCam);

            // Confirm M01 ceilings are solid CameraBlockers.
            foreach (string cname in new[] { "Ceiling_Corridor", "Ceiling_MainWing", "Ceiling_LobbyHall" })
            {
                var c = GameObject.Find(cname);
                Assert.IsNotNull(c, $"Missing {cname}.");
                Assert.IsNotNull(c.GetComponent<Collider>(), $"{cname} must have a Collider.");
                Assert.AreEqual(PhysicsLayers.CameraBlocker, c.layer, $"{cname} must be on CameraBlocker layer.");
            }

            // Test Spirit inside narrow entry corridor, archway doorway, and workshop corners.
            Vector3[] spiritPoints =
            {
                new Vector3(0f, 1.35f, -10.5f),
                new Vector3(0f, 1.35f, -5.5f),
                new Vector3(-10.2f, 1.35f, 10.2f)
            };
            float[] yaws = { 0f, 90f, 180f, 270f };
            int mask = PhysicsLayers.CameraObstacleMask;

            foreach (Vector3 pt in spiritPoints)
            {
                spirit.transform.position = pt;
                Physics.SyncTransforms();
                dir.SetTarget(spirit.CameraAnchor, dir.ActiveProfile, snapImmediately: true);
                foreach (float yaw in yaws)
                {
                    dir.SetOrbitAngles(yaw, 58f);
                    dir.VirtualCamera.PreviousStateIsValid = false;
                    yield return null;
                    yield return null;

                    Vector3 camPos = mainCam.transform.position;
                    Assert.Less(camPos.y, 4.98f,
                        $"M01 Spirit camera clipped ceiling at pt={pt}, yaw={yaw}, cam={camPos}.");
                    Assert.IsFalse(Physics.Linecast(dir.ActiveTarget.position, camPos, out RaycastHit hit, mask, QueryTriggerInteraction.Ignore),
                        $"M01 Spirit camera LOS occluded by '{hit.collider?.name}' at pt={pt}, yaw={yaw}, cam={camPos}.");
                }
            }

            // Test all 4 possessable bodies across full yaw & max pitch.
            string[] bodyNames = { "OfficeChair_Maint", "UVLamp_Maint", "VacuumCleaner_Maint", "DeskFan_Maint" };
            foreach (string bname in bodyNames)
            {
                GameObject go = GameObject.Find(bname);
                Assert.IsNotNull(go, $"Missing {bname}.");
                PossessableObject pObj = go.GetComponent<PossessableObject>();
                Assert.IsNotNull(pObj, $"{bname} missing PossessableObject.");

                dir.SetTarget(pObj.CameraAnchor, pObj.Profile.cameraProfile, snapImmediately: true);
                for (int i = 0; i < 4; i++)
                {
                    dir.SetOrbitAngles(i * 90f, pObj.Profile.cameraProfile.maxPitch);
                    yield return null;
                    yield return null;

                    Vector3 camPos = mainCam.transform.position;
                    Assert.Less(camPos.y, 4.98f,
                        $"M01 {bname} camera clipped ceiling at yaw={i * 90f}, cam={camPos}.");
                    Assert.Greater(camPos.y, 0.05f,
                        $"M01 {bname} camera went under floor at yaw={i * 90f}, cam={camPos}.");
                    Assert.IsFalse(Physics.Linecast(pObj.CameraAnchor.position, camPos, out RaycastHit hit, mask, QueryTriggerInteraction.Ignore),
                        $"M01 {bname} camera LOS blocked by '{hit.collider?.name}' at yaw={i * 90f}, cam={camPos}.");
                }
            }
        }

        [UnityTest]
        public IEnumerator M01_PossessingWallAdjacentObject_SmoothlyRepositionsToClearSide()
        {
            yield return SceneManager.LoadSceneAsync("MaintenanceWing_VerticalSlice", LoadSceneMode.Single);
            yield return null;
            yield return null;

            CameraDirector dir = UnityEngine.Object.FindAnyObjectByType<CameraDirector>();
            PossessableObject chair = GameObject.Find("OfficeChair_Maint")?.GetComponent<PossessableObject>();
            Assert.IsNotNull(dir);
            Assert.IsNotNull(chair);

            // Park chair right next to the West wall (x = -12.0 is solid wall).
            chair.transform.position = new Vector3(-10.8f, 0.05f, 3.0f);
            Physics.SyncTransforms();

            // Aim orbit straight INTO the West wall (camera looks East -> back sits at West wall).
            dir.SetOrbitAngles(90f, 18f);
            yield return null;
            float startYaw = dir.Yaw;

            // Smooth switch onto the wall-adjacent chair triggers Smart Possession Repositioning.
            dir.SetTarget(chair.CameraAnchor, chair.Profile.cameraProfile, snapImmediately: false);
            float elapsed = 0f;
            while (elapsed < 0.65f)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            float yawDelta = Mathf.Abs(Mathf.DeltaAngle(startYaw, dir.Yaw));
            Assert.Greater(yawDelta, 15f,
                $"Expected CameraDirector to smoothly reposition away from West wall (startYaw={startYaw:F1}, endYaw={dir.Yaw:F1}, elapsed={elapsed:F2}s).");
            Assert.Less(Camera.main.transform.position.y, 4.98f);
        }

        [UnityTest]
        public IEnumerator LivingQuartersAndArchive_MagnetAndTrolley_StayBelowLowCeilingsAndInsideRooms()
        {
            var cases = new (string scene, float maxY, string[] bodies)[]
            {
                ("L02_Apartment204", 3.62f, new[] { "Electromagnet_L02" }),
                ("L03_HousekeepingSuite", 4.02f, new[] { "UtilityTrolley_L03" }),
                ("L04_Conservatory", 7.46f, new[] { "UtilityTrolley_L04", "Electromagnet_L04" }),
                ("A03_AtticOffice", 4.46f, new[] { "Electromagnet_A03", "UVLamp_A03" })
            };

            int mask = PhysicsLayers.CameraObstacleMask;

            foreach (var c in cases)
            {
                yield return SceneManager.LoadSceneAsync(c.scene, LoadSceneMode.Single);
                yield return null;
                yield return null;

                CameraDirector dir = UnityEngine.Object.FindAnyObjectByType<CameraDirector>();
                Camera mainCam = Camera.main;
                Assert.IsNotNull(dir, $"{c.scene}: missing CameraDirector.");
                Assert.IsNotNull(mainCam, $"{c.scene}: missing MainCamera.");

                foreach (string bname in c.bodies)
                {
                    GameObject go = GameObject.Find(bname);
                    Assert.IsNotNull(go, $"{c.scene}: missing '{bname}'.");
                    PossessableObject pObj = go.GetComponent<PossessableObject>();
                    Assert.IsNotNull(pObj, $"{c.scene}/{bname}: missing PossessableObject.");

                    dir.SetTarget(pObj.CameraAnchor, pObj.Profile.cameraProfile, snapImmediately: true);
                    for (int i = 0; i < 4; i++)
                    {
                        dir.SetOrbitAngles(i * 90f, pObj.Profile.cameraProfile.maxPitch);
                        dir.VirtualCamera.PreviousStateIsValid = false;
                        yield return null;
                        yield return null;

                        Vector3 camPos = mainCam.transform.position;
                        Assert.Less(camPos.y, c.maxY,
                            $"{c.scene}/{bname}: camera clipped ceiling (cam={camPos}, maxY={c.maxY}, yaw={i * 90f}).");
                        Assert.Greater(camPos.y, 0.05f,
                            $"{c.scene}/{bname}: camera clipped below floor (cam={camPos}, yaw={i * 90f}).");
                        Assert.IsFalse(Physics.Linecast(pObj.CameraAnchor.position, camPos, out RaycastHit hit, mask, QueryTriggerInteraction.Ignore),
                            $"{c.scene}/{bname}: camera LOS occluded by '{hit.collider?.name}' (cam={camPos}, yaw={i * 90f}).");
                    }
                }
            }
        }
    }
}
