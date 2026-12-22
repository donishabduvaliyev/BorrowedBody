using System.Collections.Generic;
using BorrowedBody.CameraRig;
using BorrowedBody.Core;
using BorrowedBody.Input;
using BorrowedBody.Objects;
using BorrowedBody.Player;
using BorrowedBody.Possession;
using BorrowedBody.UI;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace BorrowedBody.Editor
{
    public static class Phase3SceneBuilder
    {
        private const string RootDir = "Assets/BorrowedBody";
        private const string MaterialsDir = RootDir + "/Art/Materials";
        private const string PrefabsPlayerDir = RootDir + "/Prefabs/Player";
        private const string PrefabsPossessDir = RootDir + "/Prefabs/PossessableObjects";
        private const string SettingsDir = RootDir + "/ScriptableObjects/GameSettings";
        private const string ObjectProfilesDir = RootDir + "/ScriptableObjects/ObjectProfiles";
        private const string CameraProfilesDir = RootDir + "/ScriptableObjects/CameraProfiles";
        private const string BootstrapScenePath = RootDir + "/Scenes/Bootstrap/Bootstrap.unity";
        private const string Phase1ScenePath = RootDir + "/Scenes/TestScenes/Phase1_TestRoom.unity";
        private const string Phase2ScenePath = RootDir + "/Scenes/TestScenes/Phase2_PossessionTest.unity";
        private const string Phase3ScenePath = RootDir + "/Scenes/TestScenes/Phase3_ObjectsTest.unity";

        [MenuItem("BorrowedBody/Build Phase 3 Scene & Assets")]
        public static void BuildAll()
        {
            var accessibility = AssetDatabase.LoadAssetAtPath<AccessibilitySettings>(SettingsDir + "/DefaultAccessibilitySettings.asset");
            var spiritCamProfile = AssetDatabase.LoadAssetAtPath<CameraProfile>(CameraProfilesDir + "/SpiritCameraProfile.asset");
            var spiritPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPlayerDir + "/Spirit.prefab");
            var chairPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPossessDir + "/OfficeChair.prefab");
            var volumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(MaterialsDir + "/Phase1VolumeProfile.asset");
            var panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(SettingsDir + "/HUD_PanelSettings.asset");

            var floorMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/Mat_Floor_Concrete.mat");
            var wallMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/Mat_Wall_Slate.mat");
            var accentMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/Mat_Accent_Amber.mat");
            var barrierMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/Mat_ThinBarrier_Grate.mat");
            var propMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/Mat_TestProp_Teal.mat");

            var fanBodyMat = CreateLitMaterial(MaterialsDir + "/Mat_Fan_Body.mat", new Color(0.24f, 0.42f, 0.46f), 0.45f, 0.35f);
            var fanBladeMat = CreateLitMaterial(MaterialsDir + "/Mat_Fan_Blades.mat", new Color(0.86f, 0.62f, 0.22f), 0.50f, 0.25f);
            var lampMetalMat = CreateLitMaterial(MaterialsDir + "/Mat_Lamp_Metal.mat", new Color(0.18f, 0.19f, 0.24f), 0.68f, 0.80f);
            var lampLensMat = CreateEmissiveMaterial(MaterialsDir + "/Mat_Lamp_UVLens.mat", new Color(0.45f, 0.60f, 1.0f), new Color(0.40f, 0.70f, 1.80f));
            var vacuumBodyMat = CreateLitMaterial(MaterialsDir + "/Mat_Vacuum_Body.mat", new Color(0.72f, 0.24f, 0.22f), 0.55f, 0.18f);
            var foamBoxMat = CreateLitMaterial(MaterialsDir + "/Mat_Foam_Box.mat", new Color(0.88f, 0.84f, 0.72f), 0.08f, 0.0f);
            var goldKeyMat = CreateEmissiveMaterial(MaterialsDir + "/Mat_Gold_Key.mat", new Color(1.0f, 0.80f, 0.22f), new Color(0.60f, 0.42f, 0.05f));
            var sensorMat = CreateLitMaterial(MaterialsDir + "/Mat_UV_Sensor.mat", new Color(0.22f, 0.25f, 0.30f), 0.50f, 0.20f);
            var uvRevealMat = CreateShaderMaterial(MaterialsDir + "/Mat_UVReveal_Clue.mat", "BorrowedBody/UVRevealSurface");

            // Configs & Profiles
            var fanConfig = CreateOrLoadAsset<FanConfig>(ObjectProfilesDir + "/DefaultFanConfig.asset");
            var fanCam = CreateOrLoadAsset<CameraProfile>(CameraProfilesDir + "/FanCameraProfile.asset");
            ConfigureCamProfile(fanCam, "DeskFan", 3.4f, 0.75f, new Vector3(0f, 0.25f, 0f), 60f);
            var fanProfile = CreateOrLoadAsset<PossessableProfile>(ObjectProfilesDir + "/DeskFanProfile.asset");
            ConfigurePossessProfile(fanProfile, "desk_fan", "Desk Fan", 9.0f, fanCam);

            var lampConfig = CreateOrLoadAsset<LampConfig>(ObjectProfilesDir + "/DefaultLampConfig.asset");
            var lampCam = CreateOrLoadAsset<CameraProfile>(CameraProfilesDir + "/LampCameraProfile.asset");
            ConfigureCamProfile(lampCam, "UVLamp", 2.5f, 0.85f, new Vector3(0.35f, 0.15f, 0f), 58f);
            var lampProfile = CreateOrLoadAsset<PossessableProfile>(ObjectProfilesDir + "/UVLampProfile.asset");
            ConfigurePossessProfile(lampProfile, "uv_lamp", "UV Lamp", 9.0f, lampCam);

            var vacuumConfig = CreateOrLoadAsset<VacuumConfig>(ObjectProfilesDir + "/DefaultVacuumConfig.asset");
            var vacuumCam = CreateOrLoadAsset<CameraProfile>(CameraProfilesDir + "/VacuumCameraProfile.asset");
            ConfigureCamProfile(vacuumCam, "VacuumCleaner", 3.3f, 0.65f, new Vector3(0f, 0.2f, 0f), 62f);
            var vacuumProfile = CreateOrLoadAsset<PossessableProfile>(ObjectProfilesDir + "/VacuumCleanerProfile.asset");
            ConfigurePossessProfile(vacuumProfile, "vacuum_cleaner", "Vacuum Cleaner", 9.0f, vacuumCam);

            // Prefabs
            var fanPrefab = CreateFanPrefab(fanConfig, fanProfile, fanBodyMat, fanBladeMat);
            var lampPrefab = CreateLampPrefab(lampConfig, lampProfile, lampMetalMat, lampLensMat);
            var vacuumPrefab = CreateVacuumPrefab(vacuumConfig, vacuumProfile, vacuumBodyMat, lampMetalMat);

            BuildPhase3Scene(
                spiritPrefab, chairPrefab, fanPrefab, lampPrefab, vacuumPrefab,
                spiritCamProfile, accessibility, volumeProfile, panelSettings,
                floorMat, wallMat, accentMat, barrierMat, propMat,
                foamBoxMat, goldKeyMat, sensorMat, uvRevealMat);

            UpdateBootstrapInitialScene();
            UpdateBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Phase3SceneBuilder] Built Fan, Lamp, Vacuum prefabs and Phase3_ObjectsTest scene.");
        }

        private static GameObject CreateFanPrefab(FanConfig config, PossessableProfile profile, Material bodyMat, Material bladeMat)
        {
            string path = PrefabsPossessDir + "/DeskFan.prefab";
            var root = new GameObject("DeskFan");
            root.layer = PhysicsLayers.Possessable;

            var rb = root.AddComponent<Rigidbody>();
            rb.mass = config.mass;
            rb.linearDamping = config.brakedLinearDamping;
            rb.angularDamping = config.angularDamping;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var baseCol = root.AddComponent<BoxCollider>();
            baseCol.center = new Vector3(0f, 0.45f, 0f);
            baseCol.size = new Vector3(0.76f, 0.90f, 0.72f);

            AddPart("PedestalBase", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.06f, 0f), new Vector3(0.68f, 0.06f, 0.68f), bodyMat);
            AddPart("StandPost", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.36f, 0f), new Vector3(0.14f, 0.28f, 0.14f), bodyMat);

            var headPivot = new GameObject("HeadPivot").transform;
            headPivot.SetParent(root.transform, false);
            headPivot.localPosition = new Vector3(0f, 0.72f, 0f);

            AddPart("MotorHousing", headPivot, PrimitiveType.Cylinder, new Vector3(0f, 0f, -0.10f), new Vector3(0.28f, 0.18f, 0.28f), bodyMat)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            AddPart("CageRing", headPivot, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.18f), new Vector3(0.84f, 0.04f, 0.84f), bodyMat)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            var bladePivot = new GameObject("BladePivot").transform;
            bladePivot.SetParent(headPivot, false);
            bladePivot.localPosition = new Vector3(0f, 0f, 0.18f);
            AddPart("BladeH", bladePivot, PrimitiveType.Cube, Vector3.zero, new Vector3(0.72f, 0.14f, 0.03f), bladeMat);
            AddPart("BladeV", bladePivot, PrimitiveType.Cube, Vector3.zero, new Vector3(0.14f, 0.72f, 0.03f), bladeMat);

            var nozzle = new GameObject("NozzleOrigin").transform;
            nozzle.SetParent(headPivot, false);
            nozzle.localPosition = new Vector3(0f, 0f, 0.32f);

            var anchor = new GameObject("CameraAnchor").transform;
            anchor.SetParent(root.transform, false);
            anchor.localPosition = new Vector3(0f, 0.75f, 0f);

            var ctrl = root.AddComponent<FanController>();
            ctrl.Configure(config, headPivot, bladePivot, nozzle);

            var poss = root.AddComponent<PossessableObject>();
            poss.Configure(profile, ctrl, anchor);
            EditorUtility.SetDirty(poss);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateLampPrefab(LampConfig config, PossessableProfile profile, Material metalMat, Material lensMat)
        {
            string path = PrefabsPossessDir + "/UVLamp.prefab";
            var root = new GameObject("UVLamp");
            root.layer = PhysicsLayers.Possessable;

            var rb = root.AddComponent<Rigidbody>();
            rb.mass = config.mass;
            rb.linearDamping = config.linearDamping;
            rb.angularDamping = config.angularDamping;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.55f, 0f);
            col.size = new Vector3(0.55f, 1.10f, 0.55f);

            AddPart("Base", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.05f, 0f), new Vector3(0.48f, 0.05f, 0.48f), metalMat);
            AddPart("Stem", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.52f, 0f), new Vector3(0.08f, 0.48f, 0.08f), metalMat);

            var headPivot = new GameObject("HeadPivot").transform;
            headPivot.SetParent(root.transform, false);
            headPivot.localPosition = new Vector3(0f, 1.02f, 0f);

            AddPart("Shade", headPivot, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.14f), new Vector3(0.32f, 0.18f, 0.32f), metalMat)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            AddPart("UVLens", headPivot, PrimitiveType.Sphere, new Vector3(0f, 0f, 0.30f), new Vector3(0.22f, 0.22f, 0.10f), lensMat);

            var beamOrigin = new GameObject("BeamOrigin").transform;
            beamOrigin.SetParent(headPivot, false);
            beamOrigin.localPosition = new Vector3(0f, 0f, 0.36f);

            var spotGo = new GameObject("UVSpotLight");
            spotGo.transform.SetParent(beamOrigin, false);
            var spot = spotGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(0.50f, 0.72f, 1.0f);
            spot.intensity = 18f;
            spot.range = config.wideRange;
            spot.spotAngle = config.wideHalfAngleDeg * 2f;
            spot.shadows = LightShadows.None;
            spot.enabled = false;

            var anchor = new GameObject("CameraAnchor").transform;
            anchor.SetParent(root.transform, false);
            anchor.localPosition = new Vector3(0f, 0.95f, 0f);

            var ctrl = root.AddComponent<LampController>();
            ctrl.Configure(config, headPivot, beamOrigin, spot, beamOn: false);

            var poss = root.AddComponent<PossessableObject>();
            poss.Configure(profile, ctrl, anchor);
            EditorUtility.SetDirty(poss);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateVacuumPrefab(VacuumConfig config, PossessableProfile profile, Material bodyMat, Material metalMat)
        {
            string path = PrefabsPossessDir + "/VacuumCleaner.prefab";
            var root = new GameObject("VacuumCleaner");
            root.layer = PhysicsLayers.Possessable;

            var rb = root.AddComponent<Rigidbody>();
            rb.mass = config.mass;
            rb.linearDamping = config.linearDamping;
            rb.angularDamping = config.angularDamping;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.36f, 0f);
            col.size = new Vector3(0.72f, 0.72f, 0.95f);

            AddPart("CanisterBody", root.transform, PrimitiveType.Capsule, new Vector3(0f, 0.34f, -0.05f), new Vector3(0.58f, 0.36f, 0.72f), bodyMat)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            AddPart("WheelLeft", root.transform, PrimitiveType.Cylinder, new Vector3(-0.34f, 0.16f, -0.18f), new Vector3(0.32f, 0.05f, 0.32f), metalMat)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            AddPart("WheelRight", root.transform, PrimitiveType.Cylinder, new Vector3(0.34f, 0.16f, -0.18f), new Vector3(0.32f, 0.05f, 0.32f), metalMat)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            AddPart("Handle", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.62f, -0.12f), new Vector3(0.10f, 0.14f, 0.36f), metalMat);
            AddPart("NozzleCone", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.34f, 0.50f), new Vector3(0.24f, 0.22f, 0.24f), metalMat)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            var nozzle = new GameObject("NozzleOrigin").transform;
            nozzle.SetParent(root.transform, false);
            nozzle.localPosition = new Vector3(0f, 0.34f, 0.68f);

            var holdSocket = new GameObject("HoldSocket").transform;
            holdSocket.SetParent(nozzle, false);
            holdSocket.localPosition = new Vector3(0f, 0f, 0.35f);

            var anchor = new GameObject("CameraAnchor").transform;
            anchor.SetParent(root.transform, false);
            anchor.localPosition = new Vector3(0f, 0.60f, 0f);

            var ctrl = root.AddComponent<VacuumController>();
            ctrl.Configure(config, nozzle, holdSocket);

            var poss = root.AddComponent<PossessableObject>();
            poss.Configure(profile, ctrl, anchor);
            EditorUtility.SetDirty(poss);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void BuildPhase3Scene(
            GameObject spiritPrefab,
            GameObject chairPrefab,
            GameObject fanPrefab,
            GameObject lampPrefab,
            GameObject vacuumPrefab,
            CameraProfile spiritCamProfile,
            AccessibilitySettings accessibility,
            VolumeProfile volumeProfile,
            PanelSettings panelSettings,
            Material floorMat,
            Material wallMat,
            Material accentMat,
            Material barrierMat,
            Material propMat,
            Material foamBoxMat,
            Material goldKeyMat,
            Material sensorMat,
            Material uvRevealMat)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Lighting (slightly moodier so UV Lamp cone pops cleanly)
            var sunGo = new GameObject("Directional Light");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(0.92f, 0.94f, 1.0f);
            sun.intensity = 1.05f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(46f, -32f, 0f);

            var volumeGo = new GameObject("Global Volume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = volumeProfile;

            var inputGo = new GameObject("InputRouter");
            var inputRouter = inputGo.AddComponent<InputRouter>();

            var env = new GameObject("Environment");
            CreateBox("MainFloor", env.transform, new Vector3(0f, -0.5f, 0f), new Vector3(32f, 1f, 32f), floorMat, PhysicsLayers.Walkable);
            CreateBox("Wall_North", env.transform, new Vector3(0f, 2.5f, 16f), new Vector3(32f, 5f, 0.6f), wallMat, PhysicsLayers.Walkable);
            CreateBox("Wall_South", env.transform, new Vector3(0f, 2.5f, -16f), new Vector3(32f, 5f, 0.6f), wallMat, PhysicsLayers.Walkable);
            CreateBox("Wall_West", env.transform, new Vector3(-16f, 2.5f, 0f), new Vector3(0.6f, 5f, 32f), wallMat, PhysicsLayers.Walkable);
            CreateBox("Wall_East", env.transform, new Vector3(16f, 2.5f, 0f), new Vector3(0.6f, 5f, 32f), wallMat, PhysicsLayers.Walkable);

            // === BAY 1: FAN (West) ===
            var fan = (GameObject)PrefabUtility.InstantiatePrefab(fanPrefab);
            fan.name = "DeskFan_Bay";
            fan.transform.position = new Vector3(-5.5f, 0.05f, 2.0f);
            fan.transform.rotation = Quaternion.Euler(0f, 0f, 0f);

            for (int i = 0; i < 3; i++)
            {
                var foam = CreateBox($"FoamBox_{i + 1}", env.transform, new Vector3(-5.5f + (i - 1) * 0.9f, 0.45f, 5.2f), new Vector3(0.7f, 0.7f, 0.7f), foamBoxMat, PhysicsLayers.Default);
                var frb = foam.AddComponent<Rigidbody>();
                frb.mass = 1.2f;
                frb.linearDamping = 0.6f;
                frb.interpolation = RigidbodyInterpolation.Interpolate;
            }
            // Wind-blocking divider on side of Fan Bay
            CreateBox("FanOcclusionWall", env.transform, new Vector3(-8.5f, 1.2f, 5.0f), new Vector3(2.4f, 2.4f, 0.4f), wallMat, PhysicsLayers.Walkable);
            var blockedFoam = CreateBox("FoamBox_BehindWall", env.transform, new Vector3(-8.5f, 0.45f, 6.8f), new Vector3(0.7f, 0.7f, 0.7f), foamBoxMat, PhysicsLayers.Default);
            blockedFoam.AddComponent<Rigidbody>().mass = 1.2f;

            // === BAY 2: UV LAMP (North) ===
            var lamp = (GameObject)PrefabUtility.InstantiatePrefab(lampPrefab);
            lamp.name = "UVLamp_Bay";
            lamp.transform.position = new Vector3(0f, 0.05f, 4.5f);

            var uvPlaque = GameObject.CreatePrimitive(PrimitiveType.Quad);
            uvPlaque.name = "UVReveal_CluePlaque";
            uvPlaque.transform.SetParent(env.transform, false);
            uvPlaque.transform.position = new Vector3(0f, 2.1f, 15.62f);
            uvPlaque.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            uvPlaque.transform.localScale = new Vector3(3.2f, 3.2f, 1f);
            uvPlaque.GetComponent<MeshRenderer>().sharedMaterial = uvRevealMat;
            Object.DestroyImmediate(uvPlaque.GetComponent<Collider>());

            var sensorGo = CreateBox("UVLock_Sensor", env.transform, new Vector3(0f, 1.3f, 11.2f), new Vector3(0.75f, 0.75f, 0.35f), sensorMat, PhysicsLayers.Default);
            sensorGo.AddComponent<UVLightSensor>();

            // Pillar off to the side to demonstrate occlusion when Lamp aims behind it
            CreateBox("LampOcclusionPillar", env.transform, new Vector3(2.6f, 1.8f, 9.0f), new Vector3(1.2f, 3.6f, 1.2f), wallMat, PhysicsLayers.Walkable);

            // === BAY 3: VACUUM CLEANER (East) ===
            var vacuum = (GameObject)PrefabUtility.InstantiatePrefab(vacuumPrefab);
            vacuum.name = "VacuumCleaner_Bay";
            vacuum.transform.position = new Vector3(6.2f, 0.05f, 1.5f);

            var key = CreateBox("GoldenKey_Pickup", env.transform, new Vector3(6.2f, 0.35f, 4.8f), new Vector3(0.45f, 0.28f, 0.65f), goldKeyMat, PhysicsLayers.Default);
            var keyRb = key.AddComponent<Rigidbody>();
            keyRb.mass = 1.0f;
            keyRb.interpolation = RigidbodyInterpolation.Interpolate;

            for (int i = 0; i < 3; i++)
            {
                var small = CreateBox($"SuctionCube_{i + 1}", env.transform, new Vector3(7.4f + i * 0.65f, 0.30f, 4.5f), new Vector3(0.45f, 0.45f, 0.45f), propMat, PhysicsLayers.Default);
                var srb = small.AddComponent<Rigidbody>();
                srb.mass = 1.1f;
                srb.interpolation = RigidbodyInterpolation.Interpolate;
            }
            // ThinBarrier gap guarding an extra cube (Vacuum/Spirit feel showcase)
            CreateBox("VacuumGap_Grate", env.transform, new Vector3(10.0f, 1.1f, 3.2f), new Vector3(2.8f, 2.2f, 0.16f), barrierMat, PhysicsLayers.ThinBarrier);

            // Central Office Chair (for fast Spirit Hop across all 4 objects!)
            var chair = (GameObject)PrefabUtility.InstantiatePrefab(chairPrefab);
            chair.name = "OfficeChair_Center";
            chair.transform.position = new Vector3(0f, 0.05f, -1.5f);

            // Accent floor pads marking each bay
            CreateBox("Pad_Fan", env.transform, new Vector3(-5.5f, 0.01f, 2.0f), new Vector3(2.2f, 0.02f, 2.2f), accentMat, PhysicsLayers.Walkable);
            CreateBox("Pad_Lamp", env.transform, new Vector3(0f, 0.01f, 4.5f), new Vector3(2.2f, 0.02f, 2.2f), accentMat, PhysicsLayers.Walkable);
            CreateBox("Pad_Vacuum", env.transform, new Vector3(6.2f, 0.01f, 1.5f), new Vector3(2.2f, 0.02f, 2.2f), accentMat, PhysicsLayers.Walkable);

            // OOB Recovery Volume
            var oobGo = new GameObject("OOBRecoveryVolume");
            oobGo.transform.position = new Vector3(0f, -6f, 0f);
            var oobCol = oobGo.AddComponent<BoxCollider>();
            oobCol.isTrigger = true;
            oobCol.size = new Vector3(100f, 2f, 100f);
            oobGo.AddComponent<OOBRecoveryTrigger>();

            // Spirit Player
            var spiritGo = (GameObject)PrefabUtility.InstantiatePrefab(spiritPrefab);
            spiritGo.transform.position = new Vector3(0f, 1.35f, -5.0f);
            var spiritController = spiritGo.GetComponent<SpiritController>();

            // Main Camera + Cinemachine 3
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 200f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CinemachineBrain>();
            camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            camGo.transform.position = new Vector3(0f, 2.8f, -9.2f);

            var proxyGo = new GameObject("CameraAnchorProxy");
            proxyGo.transform.position = spiritController.CameraAnchor.position;

            var vcamGo = new GameObject("PlayerCinemachineCamera");
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            var orbital = vcamGo.AddComponent<CinemachineOrbitalFollow>();
            vcamGo.AddComponent<CinemachineRotationComposer>();
            var deoccluder = vcamGo.AddComponent<CinemachineDeoccluder>();

            orbital.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
            orbital.Radius = spiritCamProfile.orbitRadius;
            var tracker = orbital.TrackerSettings;
            tracker.BindingMode = Unity.Cinemachine.TargetTracking.BindingMode.WorldSpace;
            tracker.PositionDamping = spiritCamProfile.positionDamping;
            orbital.TrackerSettings = tracker;

            deoccluder.CollideAgainst = PhysicsLayers.CameraObstacleMask;
            deoccluder.TransparentLayers = 1 << PhysicsLayers.SpiritTransparent;
            deoccluder.MinimumDistanceFromTarget = 0.35f;
            var avoid = deoccluder.AvoidObstacles;
            avoid.Enabled = true;
            avoid.CameraRadius = 0.28f;
            avoid.Strategy = CinemachineDeoccluder.ObstacleAvoidance.ResolutionStrategy.PullCameraForward;
            deoccluder.AvoidObstacles = avoid;

            var directorGo = new GameObject("CameraDirector");
            var director = directorGo.AddComponent<CameraDirector>();
            director.ConfigureReferences(vcam, inputRouter, accessibility, proxyGo.transform);
            var dirSo = new SerializedObject(director);
            dirSo.FindProperty("initialTarget").objectReferenceValue = spiritController.CameraAnchor;
            dirSo.FindProperty("initialProfile").objectReferenceValue = spiritCamProfile;
            dirSo.ApplyModifiedPropertiesWithoutUndo();

            var spSo = new SerializedObject(spiritController);
            spSo.FindProperty("inputRouter").objectReferenceValue = inputRouter;
            spSo.FindProperty("cameraReference").objectReferenceValue = cam.transform;
            spSo.ApplyModifiedPropertiesWithoutUndo();

            // PossessionManager
            var possGo = new GameObject("PossessionSystem");
            var selector = possGo.AddComponent<TargetSelector>();
            var exitSolver = possGo.AddComponent<SafeExitSolver>();
            exitSolver.SetPlayableBounds(new Bounds(new Vector3(0f, 3f, 0f), new Vector3(30f, 12f, 30f)), true);
            var manager = possGo.AddComponent<PossessionManager>();
            manager.ConfigureReferences(spiritController, director, spiritCamProfile, inputRouter, selector, exitSolver);

            // HUD + Dev Debug Overlay
            var hudGo = new GameObject("HUD");
            var uiDoc = hudGo.AddComponent<UIDocument>();
            uiDoc.panelSettings = panelSettings;
            var hud = hudGo.AddComponent<PossessionHudController>();
            var hudSo = new SerializedObject(hud);
            hudSo.FindProperty("possessionManager").objectReferenceValue = manager;
            hudSo.FindProperty("inputRouter").objectReferenceValue = inputRouter;
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            var dbgGo = new GameObject("DebugOverlay");
            dbgGo.transform.SetParent(hudGo.transform, false);
            var dbgDoc = dbgGo.AddComponent<UIDocument>();
            dbgDoc.panelSettings = panelSettings;
            dbgDoc.sortingOrder = 10;
            var dbg = dbgGo.AddComponent<RuntimeDebugPanel>();
            var dbgSo = new SerializedObject(dbg);
            dbgSo.FindProperty("possessionManager").objectReferenceValue = manager;
            dbgSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, Phase3ScenePath);
        }

        private static void UpdateBootstrapInitialScene()
        {
            Scene bootstrap = EditorSceneManager.OpenScene(BootstrapScenePath, OpenSceneMode.Single);
            var boot = Object.FindAnyObjectByType<GameBootstrapper>();
            if (boot != null)
            {
                var so = new SerializedObject(boot);
                so.FindProperty("initialWorldSceneName").stringValue = "Phase3_ObjectsTest";
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(boot);
                EditorSceneManager.SaveScene(bootstrap);
            }
        }

        private static void UpdateBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(BootstrapScenePath, true),
                new EditorBuildSettingsScene(Phase3ScenePath, true),
                new EditorBuildSettingsScene(Phase2ScenePath, true),
                new EditorBuildSettingsScene(Phase1ScenePath, true)
            };
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void ConfigureCamProfile(CameraProfile cp, string name, float radius, float vOffset, Vector3 shoulder, float fov)
        {
            cp.profileName = name;
            cp.orbitRadius = radius;
            cp.verticalOffset = vOffset;
            cp.shoulderOffset = shoulder;
            cp.targetFov = fov;
            cp.minPitch = -22f;
            cp.maxPitch = 65f;
            cp.positionDamping = new Vector3(0.14f, 0.18f, 0.14f);
            cp.blendTime = 0.25f;
            EditorUtility.SetDirty(cp);
        }

        private static void ConfigurePossessProfile(PossessableProfile pp, string id, string displayName, float range, CameraProfile cam)
        {
            pp.objectId = id;
            pp.displayName = displayName;
            pp.possessionRange = range;
            pp.cameraProfile = cam;
            pp.preferredLocalExitOffset = new Vector3(0f, 0f, -1.4f);
            pp.enterDuration = 0.24f;
            pp.exitDuration = 0.22f;
            pp.hopDuration = 0.28f;
            pp.hopArcHeight = 1.25f;
            pp.hopTimeoutSeconds = 0.6f;
            EditorUtility.SetDirty(pp);
        }

        private static T CreateOrLoadAsset<T>(string path) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
                return existing;
            var asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static Material CreateShaderMaterial(string path, string shaderName)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null)
                return mat;
            var shader = Shader.Find(shaderName);
            if (shader == null)
                throw new System.InvalidOperationException($"Shader not found: {shaderName}");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Material CreateLitMaterial(string path, Color baseColor, float smoothness, float metallic)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                mat = shader != null ? new Material(shader) : new Material(GraphicsSettings.currentRenderPipeline.defaultMaterial);
                AssetDatabase.CreateAsset(mat, path);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateEmissiveMaterial(string path, Color baseColor, Color emission)
        {
            var mat = CreateLitMaterial(path, baseColor, 0.72f, 0.1f);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject AddPart(string name, Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.layer = PhysicsLayers.Possessable;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, int layer)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }
    }
}
