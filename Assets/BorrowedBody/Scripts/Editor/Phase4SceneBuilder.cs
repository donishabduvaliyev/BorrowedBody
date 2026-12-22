using System.Collections.Generic;
using BorrowedBody.Atmosphere;
using BorrowedBody.CameraRig;
using BorrowedBody.Core;
using BorrowedBody.Input;
using BorrowedBody.Objects;
using BorrowedBody.Player;
using BorrowedBody.Possession;
using BorrowedBody.Puzzles;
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
    public static class Phase4SceneBuilder
    {
        private const string RootDir = "Assets/BorrowedBody";
        private const string MaterialsDir = RootDir + "/Art/Materials";
        private const string PrefabsPlayerDir = RootDir + "/Prefabs/Player";
        private const string PrefabsPossessDir = RootDir + "/Prefabs/PossessableObjects";
        private const string SettingsDir = RootDir + "/ScriptableObjects/GameSettings";
        private const string EventChannelsDir = RootDir + "/ScriptableObjects/EventChannels";
        private const string CameraProfilesDir = RootDir + "/ScriptableObjects/CameraProfiles";
        private const string BootstrapScenePath = RootDir + "/Scenes/Bootstrap/Bootstrap.unity";
        private const string Phase1ScenePath = RootDir + "/Scenes/TestScenes/Phase1_TestRoom.unity";
        private const string Phase2ScenePath = RootDir + "/Scenes/TestScenes/Phase2_PossessionTest.unity";
        private const string Phase3ScenePath = RootDir + "/Scenes/TestScenes/Phase3_ObjectsTest.unity";
        private const string Phase4ScenePath = RootDir + "/Scenes/TestScenes/Phase4_PuzzleRoom_Archive.unity";

        [MenuItem("BorrowedBody/Build Phase 4 Archive Puzzle Room")]
        public static void BuildAll()
        {
            EnsureLayerExists(PhysicsLayers.DynamicProp, "DynamicProp");
            PhysicsLayers.ApplyCollisionMatrixDefaults();

            var soundBus = CreateOrLoadAsset<SoundBus>(EventChannelsDir + "/GlobalSoundBus.asset");
            AttachNoiseEmitterToPrefab(PrefabsPossessDir + "/OfficeChair.prefab", soundBus, SurfaceType.Metal);
            AttachNoiseEmitterToPrefab(PrefabsPossessDir + "/DeskFan.prefab", soundBus, SurfaceType.Metal);
            AttachNoiseEmitterToPrefab(PrefabsPossessDir + "/UVLamp.prefab", soundBus, SurfaceType.Metal);
            AttachNoiseEmitterToPrefab(PrefabsPossessDir + "/VacuumCleaner.prefab", soundBus, SurfaceType.Concrete);

            var accessibility = AssetDatabase.LoadAssetAtPath<AccessibilitySettings>(SettingsDir + "/DefaultAccessibilitySettings.asset");
            var spiritCamProfile = AssetDatabase.LoadAssetAtPath<CameraProfile>(CameraProfilesDir + "/SpiritCameraProfile.asset");
            var volumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(MaterialsDir + "/Phase1VolumeProfile.asset");
            var panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(SettingsDir + "/HUD_PanelSettings.asset");

            var spiritPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPlayerDir + "/Spirit.prefab");
            var chairPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPossessDir + "/OfficeChair.prefab");
            var fanPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPossessDir + "/DeskFan.prefab");
            var lampPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPossessDir + "/UVLamp.prefab");
            var vacuumPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPossessDir + "/VacuumCleaner.prefab");

            var textures = ArchiveTextureGenerator.EnsureAllTextures();

            var floorMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/Mat_Floor_Concrete.mat");
            var wallMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/Mat_Wall_Slate.mat");
            var accentMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/Mat_Accent_Amber.mat");
            var barrierMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/Mat_ThinBarrier_Grate.mat");
            var foamBoxMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/Mat_Foam_Box.mat");
            var goldKeyMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/Mat_Gold_Key.mat");
            var uvRevealMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/Mat_UVReveal_Clue.mat");

            ApplyTexture(floorMat, textures.Concrete, Color.white, new Vector2(6f, 6f), 0.24f);
            ApplyTexture(wallMat, textures.Plaster, Color.white, new Vector2(4f, 1.5f), 0.14f);

            var woodMat = CreateLitMaterial(MaterialsDir + "/Mat_Archive_Wood.mat", Color.white, 0.28f, 0.02f);
            ApplyTexture(woodMat, textures.WoodPlanks, Color.white, new Vector2(2f, 2f), 0.28f);
            var tileMat = CreateLitMaterial(MaterialsDir + "/Mat_Exit_Tile.mat", Color.white, 0.50f, 0.05f);
            ApplyTexture(tileMat, textures.ExitTiles, Color.white, new Vector2(2f, 2f), 0.50f);
            var carpetMat = CreateLitMaterial(MaterialsDir + "/Mat_Archive_Carpet.mat", Color.white, 0.06f, 0.0f);
            ApplyTexture(carpetMat, textures.Carpet, Color.white, Vector2.one, 0.06f);
            var doorMat = CreateLitMaterial(MaterialsDir + "/Mat_Archive_Door.mat", new Color(0.36f, 0.43f, 0.50f), 0.45f, 0.38f);
            var indicatorMat = CreateEmissiveMaterial(MaterialsDir + "/Mat_Lock_Indicator.mat", new Color(0.9f, 0.25f, 0.2f), new Color(0.6f, 0.1f, 0.1f));

            BuildArchiveRoomScene(
                soundBus, accessibility, spiritCamProfile, volumeProfile, panelSettings,
                spiritPrefab, chairPrefab, fanPrefab, lampPrefab, vacuumPrefab,
                floorMat, wallMat, accentMat, barrierMat, foamBoxMat, goldKeyMat, uvRevealMat,
                woodMat, tileMat, carpetMat, doorMat, indicatorMat, textures);

            UpdateBootstrapInitialScene();
            UpdateBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Phase4SceneBuilder] Built complete Archive Puzzle Room (Phase4_PuzzleRoom_Archive.unity).");
        }

        private static void AttachNoiseEmitterToPrefab(string prefabPath, SoundBus bus, SurfaceType fallbackSurface)
        {
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null)
                return;

            try
            {
                var emitter = root.GetComponent<PhysicsNoiseEmitter>();
                if (emitter == null)
                    emitter = root.AddComponent<PhysicsNoiseEmitter>();
                emitter.Configure(bus, fallbackSurface, spatialAudio: true);
                EditorUtility.SetDirty(emitter);
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void BuildArchiveRoomScene(
            SoundBus soundBus,
            AccessibilitySettings accessibility,
            CameraProfile spiritCamProfile,
            VolumeProfile volumeProfile,
            PanelSettings panelSettings,
            GameObject spiritPrefab,
            GameObject chairPrefab,
            GameObject fanPrefab,
            GameObject lampPrefab,
            GameObject vacuumPrefab,
            Material floorMat,
            Material wallMat,
            Material accentMat,
            Material barrierMat,
            Material foamBoxMat,
            Material goldKeyMat,
            Material uvRevealMat,
            Material woodMat,
            Material tileMat,
            Material carpetMat,
            Material doorMat,
            Material indicatorMat,
            ArchiveTextureSet textures)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Warm-cool moody Archive lighting derived from BorrowedBodyPalette
            var sunGo = new GameObject("Directional Light");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = BorrowedBodyPalette.KeyLightWarm;
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(42f, -36f, 0f);

            var exitLightGo = new GameObject("ExitAlcoveLight");
            var exitLight = exitLightGo.AddComponent<Light>();
            exitLight.type = LightType.Point;
            exitLight.color = BorrowedBodyPalette.PendantWarm;
            exitLight.intensity = 12f;
            exitLight.range = 12f;
            exitLight.shadows = LightShadows.None;
            exitLightGo.transform.position = new Vector3(0f, 3.6f, 15.8f);

            ArchiveSceneryBuilder.ConfigureAtmosphereAndVolume(volumeProfile);

            var volumeGo = new GameObject("Global Volume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = volumeProfile;

            var inputGo = new GameObject("InputRouter");
            var inputRouter = inputGo.AddComponent<InputRouter>();

            var foleyGo = new GameObject("SurfaceFoleyRouter");
            var foley = foleyGo.AddComponent<SurfaceFoleyRouter>();
            foley.Configure(soundBus);

            var env = new GameObject("Environment");

            // Main concrete archive floor (26m x 26m) + exit alcove tiled floor
            CreateTaggedBox("MainFloor", env.transform, new Vector3(0f, -0.5f, 0f), new Vector3(26f, 1f, 26f), floorMat, PhysicsLayers.Walkable, SurfaceType.Concrete);
            CreateTaggedBox("ExitAlcoveFloor", env.transform, new Vector3(0f, -0.5f, 16f), new Vector3(8f, 1f, 6f), tileMat, PhysicsLayers.Walkable, SurfaceType.Tile);
            CreateTaggedBox("OfficeCarpet", env.transform, new Vector3(0f, 0.01f, -3.5f), new Vector3(6.5f, 0.02f, 5.5f), carpetMat, PhysicsLayers.Walkable, SurfaceType.Carpet);

            // Outer walls (North wall has a 4.4m doorway centered at x = 0)
            CreateTaggedBox("Wall_South", env.transform, new Vector3(0f, 2.5f, -13f), new Vector3(26f, 5f, 0.6f), wallMat, PhysicsLayers.Walkable, SurfaceType.Concrete);
            CreateTaggedBox("Wall_West", env.transform, new Vector3(-13f, 2.5f, 0f), new Vector3(0.6f, 5f, 26f), wallMat, PhysicsLayers.Walkable, SurfaceType.Concrete);
            CreateTaggedBox("Wall_East", env.transform, new Vector3(13f, 2.5f, 0f), new Vector3(0.6f, 5f, 26f), wallMat, PhysicsLayers.Walkable, SurfaceType.Concrete);
            CreateTaggedBox("Wall_North_Left", env.transform, new Vector3(-7.6f, 2.5f, 13f), new Vector3(10.8f, 5f, 0.6f), wallMat, PhysicsLayers.Walkable, SurfaceType.Concrete);
            CreateTaggedBox("Wall_North_Right", env.transform, new Vector3(7.6f, 2.5f, 13f), new Vector3(10.8f, 5f, 0.6f), wallMat, PhysicsLayers.Walkable, SurfaceType.Concrete);
            CreateTaggedBox("Wall_North_Lintel", env.transform, new Vector3(0f, 4.3f, 13f), new Vector3(4.4f, 1.4f, 0.6f), wallMat, PhysicsLayers.Walkable, SurfaceType.Concrete);

            // Exit Alcove walls
            CreateTaggedBox("Exit_Left", env.transform, new Vector3(-4f, 2.5f, 16f), new Vector3(0.5f, 5f, 6f), tileMat, PhysicsLayers.Walkable, SurfaceType.Tile);
            CreateTaggedBox("Exit_Right", env.transform, new Vector3(4f, 2.5f, 16f), new Vector3(0.5f, 5f, 6f), tileMat, PhysicsLayers.Walkable, SurfaceType.Tile);
            CreateTaggedBox("Exit_Back", env.transform, new Vector3(0f, 2.5f, 19f), new Vector3(8.5f, 5f, 0.5f), tileMat, PhysicsLayers.Walkable, SurfaceType.Tile);

            // === LOCK 1: WEIGHT PRESSURE PLATE (West-Center, >=10 kg) ===
            var plateBase = CreateTaggedBox("PressurePlate_Frame", env.transform, new Vector3(-5.0f, 0.03f, 2.5f), new Vector3(2.8f, 0.06f, 2.8f), doorMat, PhysicsLayers.Walkable, SurfaceType.Metal);
            var plateVisual = CreateTaggedBox("PressurePlate_Pad", plateBase.transform, new Vector3(0f, 1.0f, 0f), new Vector3(0.86f, 0.8f, 0.86f), indicatorMat, PhysicsLayers.Default, SurfaceType.Metal);
            Object.DestroyImmediate(plateVisual.GetComponent<Collider>());

            var plateTriggerGo = new GameObject("PressurePlate_Lock1");
            plateTriggerGo.transform.position = new Vector3(-5.0f, 0.6f, 2.5f);
            var plateCol = plateTriggerGo.AddComponent<BoxCollider>();
            plateCol.isTrigger = true;
            plateCol.size = new Vector3(2.5f, 1.2f, 2.5f);
            var pressurePlate = plateTriggerGo.AddComponent<PressurePlate>();
            pressurePlate.Configure(10f, 0.25f, plateVisual.transform, plateVisual.GetComponent<Renderer>(), latch: false);

            // Alternative Solution A props: 4 lightweight wooden crates (4 x 3.5 kg = 14 kg) in front of the Fan!
            for (int i = 0; i < 4; i++)
            {
                var crate = CreateTaggedBox($"ArchiveCrate_{i + 1}", env.transform,
                    new Vector3(-5.0f + ((i % 2) - 0.5f) * 0.9f, 0.42f, -3.5f - (i / 2) * 0.9f),
                    new Vector3(0.75f, 0.75f, 0.75f), foamBoxMat, PhysicsLayers.DynamicProp, SurfaceType.Wood);
                var crb = crate.AddComponent<Rigidbody>();
                crb.mass = 3.5f;
                crb.linearDamping = 0.5f;
                crb.interpolation = RigidbodyInterpolation.Interpolate;
                crb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                crate.AddComponent<PhysicsNoiseEmitter>().Configure(soundBus, SurfaceType.Wood);
                crate.AddComponent<ResettableProp>().Configure($"crate_{i + 1}", keyItem: false, minY: -0.5f);
            }

            // === LOCK 2: KEY ALCOVE (East) + LOW SLIT + KEY SOCKET (North-East) ===
            // Enclosed alcove with solid North/East walls, ThinBarrier West grate raised 0.75m (floor slit!) & South side intake window for Fan alt solution
            CreateTaggedBox("KeyAlcove_North", env.transform, new Vector3(9.5f, 1.5f, 3.8f), new Vector3(6.4f, 3.0f, 0.4f), wallMat, PhysicsLayers.Walkable, SurfaceType.Concrete);
            // West ThinBarrier grate with 0.75m slit beneath for key extraction (Vacuum OR Fan!)
            var westGrate = CreateTaggedBox("KeyAlcove_WestGrate", env.transform, new Vector3(6.4f, 1.88f, 1.0f), new Vector3(0.2f, 2.25f, 5.4f), barrierMat, PhysicsLayers.ThinBarrier, SurfaceType.Metal);
            westGrate.GetComponent<MeshRenderer>().enabled = false;
            CreateTaggedBox("KeyAlcove_SlitStop_Left", env.transform, new Vector3(6.4f, 0.375f, 3.1f), new Vector3(0.3f, 0.75f, 1.2f), doorMat, PhysicsLayers.Walkable, SurfaceType.Metal);
            CreateTaggedBox("KeyAlcove_SlitStop_Right", env.transform, new Vector3(6.4f, 0.375f, -1.1f), new Vector3(0.3f, 0.75f, 1.2f), doorMat, PhysicsLayers.Walkable, SurfaceType.Metal);
            // South side grate raised 0.75m so Fan can also blow the key straight out the West slit!
            var southGrate = CreateTaggedBox("KeyAlcove_SouthGrate", env.transform, new Vector3(9.5f, 1.88f, -1.8f), new Vector3(6.2f, 2.25f, 0.2f), barrierMat, PhysicsLayers.ThinBarrier, SurfaceType.Metal);
            southGrate.GetComponent<MeshRenderer>().enabled = false;

            // Golden Archive Key inside the alcove
            var key = CreateTaggedBox("ArchiveKey", env.transform, new Vector3(8.5f, 0.30f, 1.0f), new Vector3(0.45f, 0.32f, 0.65f), goldKeyMat, PhysicsLayers.DynamicProp, SurfaceType.Metal);
            var keyRb = key.AddComponent<Rigidbody>();
            keyRb.mass = 1.0f;
            keyRb.interpolation = RigidbodyInterpolation.Interpolate;
            keyRb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            key.AddComponent<PhysicsNoiseEmitter>().Configure(soundBus, SurfaceType.Metal);
            key.AddComponent<ResettableProp>().Configure("archive_key", keyItem: true, minY: -0.35f);

            // KeySocket Pedestal (North-East near Exit Door)
            CreateTaggedBox("KeySocket_Pedestal", env.transform, new Vector3(5.2f, 0.35f, 10.6f), new Vector3(1.1f, 0.70f, 1.1f), doorMat, PhysicsLayers.Walkable, SurfaceType.Metal);
            var socketLed = CreateTaggedBox("KeySocket_Glow", env.transform, new Vector3(5.2f, 0.72f, 10.6f), new Vector3(0.90f, 0.08f, 0.90f), indicatorMat, PhysicsLayers.Default, SurfaceType.Metal);
            Object.DestroyImmediate(socketLed.GetComponent<Collider>());
            var socketMount = new GameObject("SocketMount").transform;
            socketMount.position = new Vector3(5.2f, 0.92f, 10.6f);

            var socketTriggerGo = new GameObject("KeySocket_Lock2");
            socketTriggerGo.transform.position = new Vector3(5.2f, 0.95f, 10.6f);
            var socketCol = socketTriggerGo.AddComponent<BoxCollider>();
            socketCol.isTrigger = true;
            socketCol.size = new Vector3(2.4f, 1.9f, 2.4f);
            var keySocket = socketTriggerGo.AddComponent<KeySocket>();
            keySocket.Configure("archive_key", socketMount, socketLed.GetComponent<Renderer>());

            // === LOCK 3: ELEVATED UV LOCK & CLUE PLAQUE (North-West) ===
            var ramp = CreateTaggedBox("WoodRamp_18deg", env.transform, new Vector3(-9.5f, 0.9f, 4.0f), new Vector3(3.4f, 0.35f, 6.8f), woodMat, PhysicsLayers.Walkable, SurfaceType.Wood);
            ramp.transform.rotation = Quaternion.Euler(-18f, 0f, 0f);
            CreateTaggedBox("WoodPlatform", env.transform, new Vector3(-9.5f, 0.98f, 9.2f), new Vector3(5.4f, 1.96f, 4.4f), woodMat, PhysicsLayers.Walkable, SurfaceType.Wood);

            // Hidden UV clue plaque + UVLightSensor mounted on North-West wall
            var uvPlaque = GameObject.CreatePrimitive(PrimitiveType.Quad);
            uvPlaque.name = "UVReveal_ArchivePlaque";
            uvPlaque.transform.SetParent(env.transform, false);
            uvPlaque.transform.position = new Vector3(-6.2f, 2.3f, 12.62f);
            uvPlaque.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            uvPlaque.transform.localScale = new Vector3(2.8f, 2.8f, 1f);
            uvPlaque.GetComponent<MeshRenderer>().sharedMaterial = uvRevealMat;
            Object.DestroyImmediate(uvPlaque.GetComponent<Collider>());

            var uvSensorGo = CreateTaggedBox("UVLock_Sensor3", env.transform, new Vector3(-6.2f, 2.3f, 12.45f), new Vector3(0.85f, 0.85f, 0.35f), indicatorMat, PhysicsLayers.Default, SurfaceType.Metal);
            var uvSensor = uvSensorGo.AddComponent<UVLightSensor>();

            // === NORTH EXIT PUZZLE DOOR (3 Lock LEDs + Leaf + Goal Trigger) ===
            var doorRoot = new GameObject("ArchiveExitDoor");
            doorRoot.transform.position = new Vector3(0f, 0f, 13f);
            var doorLeaf = CreateTaggedBox("DoorLeaf", doorRoot.transform, new Vector3(0f, 1.8f, 0f), new Vector3(4.4f, 3.6f, 0.45f), doorMat, PhysicsLayers.Walkable, SurfaceType.Metal);

            Renderer[] leds = new Renderer[3];
            for (int i = 0; i < 3; i++)
            {
                var led = CreateTaggedBox($"DoorLockLED_{i + 1}", doorRoot.transform, new Vector3((i - 1) * 1.1f, 4.15f, -0.35f), new Vector3(0.55f, 0.32f, 0.14f), indicatorMat, PhysicsLayers.Default, SurfaceType.Metal);
                Object.DestroyImmediate(led.GetComponent<Collider>());
                leds[i] = led.GetComponent<Renderer>();
            }

            var puzzleDoor = doorRoot.AddComponent<PuzzleDoor>();
            puzzleDoor.Configure(
                new[] { pressurePlate },
                new[] { keySocket },
                new[] { uvSensor },
                doorLeaf.transform,
                leds,
                new Vector3(0f, 3.6f, 0f));

            var goalGo = new GameObject("RoomExitGoalTrigger");
            goalGo.transform.position = new Vector3(0f, 1.5f, 16.0f);
            var goalCol = goalGo.AddComponent<BoxCollider>();
            goalCol.isTrigger = true;
            goalCol.size = new Vector3(6.0f, 3.0f, 3.5f);
            var goalTrigger = goalGo.AddComponent<RoomExitGoalTrigger>();
            goalTrigger.Configure(puzzleDoor);

            // === POSSESSABLE OBJECTS (All 4 Core Tools!) ===
            var chair = (GameObject)PrefabUtility.InstantiatePrefab(chairPrefab);
            chair.name = "OfficeChair_Archive";
            chair.transform.position = new Vector3(0f, 0.05f, -3.5f);

            var fan = (GameObject)PrefabUtility.InstantiatePrefab(fanPrefab);
            fan.name = "DeskFan_Archive";
            fan.transform.position = new Vector3(-5.0f, 0.05f, -7.2f);
            fan.transform.rotation = Quaternion.Euler(0f, 0f, 0f);

            var lamp = (GameObject)PrefabUtility.InstantiatePrefab(lampPrefab);
            lamp.name = "UVLamp_Archive";
            lamp.transform.position = new Vector3(-5.2f, 0.05f, 7.2f);

            var vacuum = (GameObject)PrefabUtility.InstantiatePrefab(vacuumPrefab);
            vacuum.name = "VacuumCleaner_Archive";
            vacuum.transform.position = new Vector3(3.2f, 0.05f, -1.5f);

            // === SPIRIT & CAMERA & POSSESSION ===
            var spiritGo = (GameObject)PrefabUtility.InstantiatePrefab(spiritPrefab);
            spiritGo.transform.position = new Vector3(0f, 1.35f, -8.5f);
            var spiritController = spiritGo.GetComponent<SpiritController>();

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 200f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CinemachineBrain>();
            camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            camGo.transform.position = new Vector3(0f, 3.0f, -11.5f);

            var proxyGo = new GameObject("CameraAnchorProxy");
            proxyGo.transform.position = spiritController.CameraAnchor.position;

            var vcamGo = new GameObject("PlayerCinemachineCamera");
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            var orbital = vcamGo.AddComponent<CinemachineOrbitalFollow>();
            vcamGo.AddComponent<CinemachineRotationComposer>();
            var deoccluder = vcamGo.AddComponent<CinemachineDeoccluder>();
            var wallGuard = vcamGo.AddComponent<CameraWallGuardExtension>();
            wallGuard.Configure(PhysicsLayers.CameraObstacleMask, 0.30f, 0.14f);

            orbital.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
            orbital.Radius = spiritCamProfile.orbitRadius;
            var tracker = orbital.TrackerSettings;
            tracker.BindingMode = Unity.Cinemachine.TargetTracking.BindingMode.WorldSpace;
            tracker.PositionDamping = spiritCamProfile.positionDamping;
            orbital.TrackerSettings = tracker;

            deoccluder.CollideAgainst = PhysicsLayers.CameraObstacleMask;
            deoccluder.TransparentLayers = 1 << PhysicsLayers.SpiritTransparent;
            deoccluder.MinimumDistanceFromTarget = 0.05f;
            var avoid = deoccluder.AvoidObstacles;
            avoid.Enabled = true;
            avoid.CameraRadius = 0.30f;
            avoid.MinimumOcclusionTime = 0f;
            avoid.DampingWhenOccluded = 0f;
            avoid.SmoothingTime = 0f;
            avoid.Damping = 0.25f;
            avoid.Strategy = CinemachineDeoccluder.ObstacleAvoidance.ResolutionStrategy.PullCameraForward;
            var useFollow = avoid.UseFollowTarget;
            useFollow.Enabled = true;
            useFollow.YOffset = 0f;
            avoid.UseFollowTarget = useFollow;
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

            var possGo = new GameObject("PossessionSystem");
            var selector = possGo.AddComponent<TargetSelector>();
            var exitSolver = possGo.AddComponent<SafeExitSolver>();
            exitSolver.SetPlayableBounds(new Bounds(new Vector3(0f, 3f, 3f), new Vector3(25f, 12f, 32f)), true);
            var manager = possGo.AddComponent<PossessionManager>();
            manager.ConfigureReferences(spiritController, director, spiritCamProfile, inputRouter, selector, exitSolver);

            // Reset Controller + OOB Recovery Volume
            var resetGo = new GameObject("RoomResetController");
            var resetController = resetGo.AddComponent<RoomResetController>();
            resetController.ConfigureReferences(manager, inputRouter);

            var oobGo = new GameObject("PropOOBRecoveryVolume");
            oobGo.transform.position = new Vector3(0f, -6f, 0f);
            var oobCol = oobGo.AddComponent<BoxCollider>();
            oobCol.isTrigger = true;
            oobCol.size = new Vector3(100f, 2f, 100f);
            var oobComp = oobGo.AddComponent<PropOOBRecoveryVolume>();
            var oobSo = new SerializedObject(oobComp);
            oobSo.FindProperty("possessionManager").objectReferenceValue = manager;
            oobSo.ApplyModifiedPropertiesWithoutUndo();

            // UI Toolkit HUD + Debug Overlay
            var hudGo = new GameObject("HUD");
            var uiDoc = hudGo.AddComponent<UIDocument>();
            uiDoc.panelSettings = panelSettings;
            var hud = hudGo.AddComponent<PossessionHudController>();
            var hudSo = new SerializedObject(hud);
            hudSo.FindProperty("possessionManager").objectReferenceValue = manager;
            hudSo.FindProperty("inputRouter").objectReferenceValue = inputRouter;
            hudSo.FindProperty("puzzleDoor").objectReferenceValue = puzzleDoor;
            hudSo.FindProperty("roomResetController").objectReferenceValue = resetController;
            hudSo.FindProperty("exitGoalTrigger").objectReferenceValue = goalTrigger;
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

            ArchiveSceneryBuilder.BuildArchiveScenery(env.transform, textures);

            EditorSceneManager.SaveScene(scene, Phase4ScenePath);
        }

        private static void UpdateBootstrapInitialScene()
        {
            Scene bootstrap = EditorSceneManager.OpenScene(BootstrapScenePath, OpenSceneMode.Single);
            var boot = Object.FindAnyObjectByType<GameBootstrapper>();
            if (boot != null)
            {
                var so = new SerializedObject(boot);
                so.FindProperty("initialWorldSceneName").stringValue = "Phase4_PuzzleRoom_Archive";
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
                new EditorBuildSettingsScene(Phase4ScenePath, true),
                new EditorBuildSettingsScene(Phase3ScenePath, true),
                new EditorBuildSettingsScene(Phase2ScenePath, true),
                new EditorBuildSettingsScene(Phase1ScenePath, true)
            };
            EditorBuildSettings.scenes = scenes.ToArray();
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
            var mat = CreateLitMaterial(path, baseColor, 0.55f, 0.1f);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureLayerExists(int index, string layerName)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0)
                return;

            var tagManager = new SerializedObject(assets[0]);
            var layersProp = tagManager.FindProperty("layers");
            if (layersProp == null || index < 0 || index >= layersProp.arraySize)
                return;

            var elem = layersProp.GetArrayElementAtIndex(index);
            if (elem.stringValue != layerName)
            {
                elem.stringValue = layerName;
                tagManager.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
            }
        }

        private static void ApplyTexture(Material mat, Texture2D tex, Color tint, Vector2 tiling, float smoothness)
        {
            if (mat == null)
                return;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (tex != null && mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", tex);
                mat.SetTextureScale("_BaseMap", tiling);
            }
            EditorUtility.SetDirty(mat);
        }

        private static GameObject CreateTaggedBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, int layer, SurfaceType surface)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            go.AddComponent<SurfaceTag>().SetSurface(surface);
            return go;
        }
    }
}
