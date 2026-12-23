using System.IO;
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
    /// <summary>
    /// Builds Milestone C0 reusable prefabs (Electromagnet, UtilityTrolley) + Configs/Profiles
    /// and all 3 isolated prototype gate scenes:
    /// Proto_P2_MagnetAndRails, Proto_P3_TrolleyCargo, Proto_P4_LightBounceAndMirror.
    /// </summary>
    public static class MilestoneC0PrototypesBuilder
    {
        private const string RootDir = "Assets/BorrowedBody";
        private const string TestScenesDir = RootDir + "/Scenes/TestScenes";
        private const string MaterialsDir = RootDir + "/Art/Materials";
        private const string PrefabsPlayerDir = RootDir + "/Prefabs/Player";
        private const string PrefabsPossessDir = RootDir + "/Prefabs/PossessableObjects";
        private const string ObjProfilesDir = RootDir + "/ScriptableObjects/ObjectProfiles";
        private const string CamProfilesDir = RootDir + "/ScriptableObjects/CameraProfiles";
        private const string SettingsDir = RootDir + "/ScriptableObjects/GameSettings";
        private const string EventChannelsDir = RootDir + "/ScriptableObjects/EventChannels";

        public const string MagnetPrefabPath = PrefabsPossessDir + "/Electromagnet.prefab";
        public const string TrolleyPrefabPath = PrefabsPossessDir + "/UtilityTrolley.prefab";
        public const string ProtoP2Path = TestScenesDir + "/Proto_P2_MagnetAndRails.unity";
        public const string ProtoP3Path = TestScenesDir + "/Proto_P3_TrolleyCargo.unity";
        public const string ProtoP4Path = TestScenesDir + "/Proto_P4_LightBounceAndMirror.unity";

        [MenuItem("BorrowedBody/Build Milestone C0 Prototype Gates")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(TestScenesDir);
            Directory.CreateDirectory(ObjProfilesDir);
            Directory.CreateDirectory(CamProfilesDir);
            Directory.CreateDirectory(PrefabsPossessDir);
            PhysicsLayers.ApplyCollisionMatrixDefaults();

            var textures = ArchiveTextureGenerator.EnsureAllTextures();
            var m = MaintenancePrefabLibrary.EnsureMaterials(textures);
            var lm = LobbyPrefabLibrary.EnsureMaterials(textures);
            var soundBus = AssetDatabase.LoadAssetAtPath<SoundBus>(EventChannelsDir + "/GlobalSoundBus.asset");
            var accessibility = AssetDatabase.LoadAssetAtPath<AccessibilitySettings>(SettingsDir + "/DefaultAccessibilitySettings.asset");
            var spiritCamProfile = AssetDatabase.LoadAssetAtPath<CameraProfile>(CamProfilesDir + "/SpiritCameraProfile.asset");
            var volumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(MaterialsDir + "/Phase1VolumeProfile.asset");
            var panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(SettingsDir + "/HUD_PanelSettings.asset");
            var spiritPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPlayerDir + "/Spirit.prefab");
            var chairPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPossessDir + "/OfficeChair.prefab");

            var magnetPrefab = EnsureMagnetPrefab(m, lm);
            var trolleyPrefab = EnsureTrolleyPrefab(m);

            BuildProtoP2(soundBus, accessibility, spiritCamProfile, volumeProfile, panelSettings, spiritPrefab, chairPrefab, magnetPrefab, m, lm);
            BuildProtoP3(soundBus, accessibility, spiritCamProfile, volumeProfile, panelSettings, spiritPrefab, trolleyPrefab, m);
            BuildProtoP4(soundBus, accessibility, spiritCamProfile, volumeProfile, panelSettings, spiritPrefab, magnetPrefab, trolleyPrefab, m, lm);

            LobbySceneBuilder.UpdateBootstrapAndBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MilestoneC0PrototypesBuilder] Built Magnet/Trolley prefabs + Proto P2, P3, P4 successfully.");
        }

        public static GameObject EnsureMagnetPrefab(MaintenanceMaterialSet m, LobbyMaterialSet lm)
        {
            var cfg = AssetDatabase.LoadAssetAtPath<MagnetConfig>(ObjProfilesDir + "/MagnetConfig.asset");
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<MagnetConfig>();
                AssetDatabase.CreateAsset(cfg, ObjProfilesDir + "/MagnetConfig.asset");
            }

            var camProfile = EnsureCamProfile(CamProfilesDir + "/MagnetCameraProfile.asset", 4.6f, new Vector3(0f, 0.9f, 0f));
            var profile = EnsurePossessProfile(ObjProfilesDir + "/MagnetProfile.asset", "Electromagnet", camProfile, 4.0f);

            var root = new GameObject("Electromagnet");
            root.layer = PhysicsLayers.Possessable;
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.48f, 0f);
            col.size = new Vector3(0.86f, 0.96f, 0.86f);
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = cfg.mass;

            var origin = new GameObject("FieldOrigin").transform;
            origin.SetParent(root.transform, false);
            origin.localPosition = new Vector3(0f, 0.56f, 0.42f);

            var visuals = new GameObject("Visuals").transform;
            visuals.SetParent(root.transform, false);
            AddDecorBox("Base", visuals, new Vector3(0f, 0.14f, 0f), new Vector3(0.82f, 0.24f, 0.82f), m.Iron);
            AddDecorBox("Arch_L", visuals, new Vector3(-0.26f, 0.54f, 0f), new Vector3(0.22f, 0.68f, 0.34f), m.RedTool);
            AddDecorBox("Arch_R", visuals, new Vector3(0.26f, 0.54f, 0f), new Vector3(0.22f, 0.68f, 0.34f), m.Blueprint);
            AddDecorBox("Arch_Top", visuals, new Vector3(0f, 0.84f, 0f), new Vector3(0.74f, 0.20f, 0.34f), m.Iron);
            var led = AddDecorBox("PolarityLED", visuals, new Vector3(0f, 0.98f, 0f), new Vector3(0.28f, 0.10f, 0.18f), lm.SkylightGlass);

            var anchor = new GameObject("CameraAnchor").transform;
            anchor.SetParent(root.transform, false);
            anchor.localPosition = new Vector3(0f, 0.85f, 0f);

            var ctrl = root.AddComponent<MagnetController>();
            ctrl.Configure(cfg, origin, led.GetComponent<Renderer>());
            var pObj = root.AddComponent<PossessableObject>();
            pObj.Configure(profile, ctrl, anchor);
            root.AddComponent<ResettableProp>().Configure("electromagnet", false, -5f);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, MagnetPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        public static GameObject EnsureTrolleyPrefab(MaintenanceMaterialSet m)
        {
            var cfg = AssetDatabase.LoadAssetAtPath<TrolleyConfig>(ObjProfilesDir + "/TrolleyConfig.asset");
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<TrolleyConfig>();
                AssetDatabase.CreateAsset(cfg, ObjProfilesDir + "/TrolleyConfig.asset");
            }

            var camProfile = EnsureCamProfile(CamProfilesDir + "/TrolleyCameraProfile.asset", 5.8f, new Vector3(0f, 1.1f, 0f));
            var profile = EnsurePossessProfile(ObjProfilesDir + "/TrolleyProfile.asset", "Utility Trolley", camProfile, 4.2f);

            var root = new GameObject("UtilityTrolley");
            root.layer = PhysicsLayers.Possessable;
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = cfg.mass;

            // Main chassis floor collider + 0.18m lip colliders preventing cargo ejection over ramps/seams
            var baseCol = root.AddComponent<BoxCollider>();
            baseCol.center = new Vector3(0f, 0.24f, 0f);
            baseCol.size = new Vector3(1.56f, 0.26f, 1.96f);

            var lipL = root.AddComponent<BoxCollider>(); lipL.center = new Vector3(-0.74f, 0.48f, 0f); lipL.size = new Vector3(0.08f, 0.24f, 1.96f);
            var lipR = root.AddComponent<BoxCollider>(); lipR.center = new Vector3(0.74f, 0.48f, 0f); lipR.size = new Vector3(0.08f, 0.24f, 1.96f);
            var lipF = root.AddComponent<BoxCollider>(); lipF.center = new Vector3(0f, 0.48f, 0.94f); lipF.size = new Vector3(1.56f, 0.24f, 0.08f);
            var lipB = root.AddComponent<BoxCollider>(); lipB.center = new Vector3(0f, 0.48f, -0.94f); lipB.size = new Vector3(1.56f, 0.24f, 0.08f);

            var trayPivot = new GameObject("TrayPivot").transform;
            trayPivot.SetParent(root.transform, false);
            trayPivot.localPosition = new Vector3(0f, 0.36f, -0.7f);
            AddDecorBox("TrayBed", trayPivot, new Vector3(0f, 0f, 0.7f), new Vector3(1.54f, 0.08f, 1.94f), m.Steel);
            AddDecorBox("Lip_L", trayPivot, new Vector3(-0.74f, 0.12f, 0.7f), new Vector3(0.07f, 0.22f, 1.94f), m.HazardAmber);
            AddDecorBox("Lip_R", trayPivot, new Vector3(0.74f, 0.12f, 0.7f), new Vector3(0.07f, 0.22f, 1.94f), m.HazardAmber);
            AddDecorBox("Lip_F", trayPivot, new Vector3(0f, 0.12f, 1.64f), new Vector3(1.54f, 0.22f, 0.07f), m.HazardAmber);
            AddDecorBox("Handle_PostL", trayPivot, new Vector3(-0.68f, 0.48f, 1.62f), new Vector3(0.07f, 0.76f, 0.07f), m.Iron);
            AddDecorBox("Handle_PostR", trayPivot, new Vector3(0.68f, 0.48f, 1.62f), new Vector3(0.07f, 0.76f, 0.07f), m.Iron);
            AddDecorBox("Handle_Bar", trayPivot, new Vector3(0f, 0.84f, 1.62f), new Vector3(1.44f, 0.07f, 0.07f), m.Brass);

            var visuals = new GameObject("Visuals").transform;
            visuals.SetParent(root.transform, false);
            float[] wx = { -0.62f, 0.62f };
            float[] wz = { -0.76f, 0.76f };
            foreach (float x in wx)
                foreach (float z in wz)
                    AddDecorBox($"Wheel_{x}_{z}", visuals, new Vector3(x, 0.12f, z), new Vector3(0.18f, 0.24f, 0.24f), m.Iron);

            var zoneGo = new GameObject("CargoZone");
            zoneGo.transform.SetParent(root.transform, false);
            zoneGo.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            var zoneCol = zoneGo.AddComponent<BoxCollider>();
            zoneCol.isTrigger = true;
            zoneCol.size = new Vector3(1.38f, 0.65f, 1.76f);

            var anchor = new GameObject("CameraAnchor").transform;
            anchor.SetParent(root.transform, false);
            anchor.localPosition = new Vector3(0f, 1.15f, 0f);

            var ctrl = root.AddComponent<TrolleyController>();
            ctrl.Configure(cfg, trayPivot, zoneCol);
            var pObj = root.AddComponent<PossessableObject>();
            pObj.Configure(profile, ctrl, anchor);
            root.AddComponent<ResettableProp>().Configure("utility_trolley", false, -5f);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, TrolleyPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void BuildProtoP2(SoundBus bus, AccessibilitySettings acc, CameraProfile spCam, VolumeProfile vol, PanelSettings ps,
            GameObject spiritPrefab, GameObject chairPrefab, GameObject magnetPrefab, MaintenanceMaterialSet m, LobbyMaterialSet lm)
        {
            Scene scene = CreateScene(bus, vol, out InputRouter router, out Transform arch, out Transform puzzles);
            AddSolidBox("Floor", arch, new Vector3(0f, -0.5f, 0f), new Vector3(18f, 1f, 14f), m.Floor, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_N", arch, new Vector3(0f, 2f, 7f), new Vector3(18f, 4f, 0.4f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);

            // Clear mullioned glass partition (blocks Spirit & Magnet body, transparent to Magnet dipole!)
            var glass = AddSolidBox("GlassPartition", arch, new Vector3(0f, 1.6f, 0f), new Vector3(7.0f, 3.2f, 0.14f), lm.SkylightGlass, PhysicsLayers.Walkable, SurfaceType.Tile);
            var magnet = (GameObject)PrefabUtility.InstantiatePrefab(magnetPrefab);
            magnet.name = "Electromagnet_ProtoP2";
            magnet.transform.position = new Vector3(0f, 0.05f, -2.6f);

            // Constrained Steel Deadbolt & Wheeled Filing Cabinet behind glass
            var bolt = AddSolidBox("ProtoP2_Deadbolt", puzzles, new Vector3(-1.4f, 1.1f, 1.2f), new Vector3(0.9f, 0.24f, 0.24f), m.Brass, PhysicsLayers.Default, SurfaceType.Metal);
            bolt.AddComponent<Rigidbody>().isKinematic = true;
            bolt.AddComponent<MagneticRailBody>().Configure(Vector3.right, 0f, 1.2f, 0f, 8f, 5f, 1.8f, 1.4f, false);

            var cab = AddSolidBox("ProtoP2_FilingCabinet", puzzles, new Vector3(1.6f, 0.7f, 1.8f), new Vector3(0.9f, 1.4f, 0.8f), m.Olive, PhysicsLayers.Default, SurfaceType.Metal);
            cab.AddComponent<Rigidbody>().isKinematic = true;
            cab.AddComponent<MagneticRailBody>().Configure(Vector3.forward, 0f, 2.8f, 0f, 25f, 5.5f, 1.6f, 1.3f, true);

            // Heavy steel bookcase with Chair obstruction check
            var bookcase = AddSolidBox("ProtoP2_Bookcase", puzzles, new Vector3(5.6f, 1.1f, 0f), new Vector3(1.2f, 2.2f, 2.4f), m.Steel, PhysicsLayers.Default, SurfaceType.Metal);
            bookcase.AddComponent<Rigidbody>().isKinematic = true;
            bookcase.AddComponent<MagneticRailBody>().Configure(Vector3.forward, 0f, 3.5f, 0f, 30f, 5f, 1.4f, 1.4f, true);

            var chair = (GameObject)PrefabUtility.InstantiatePrefab(chairPrefab);
            chair.name = "OfficeChair_Obstruction";
            chair.transform.position = new Vector3(5.6f, 0.05f, 2.1f);

            AddPointLight("Light", arch, new Vector3(0f, 4.2f, 0f), BorrowedBodyPalette.PendantWarm, 24f, 20f);
            AttachRig(router, acc, spCam, ps, spiritPrefab, new Vector3(-3.5f, 1.35f, -3.5f), new Bounds(Vector3.zero, new Vector3(18f, 10f, 14f)));
            EditorSceneManager.SaveScene(scene, ProtoP2Path);
        }

        private static void BuildProtoP3(SoundBus bus, AccessibilitySettings acc, CameraProfile spCam, VolumeProfile vol, PanelSettings ps,
            GameObject spiritPrefab, GameObject trolleyPrefab, MaintenanceMaterialSet m)
        {
            Scene scene = CreateScene(bus, vol, out InputRouter router, out Transform arch, out Transform puzzles);
            AddSolidBox("Floor_Lower", arch, new Vector3(0f, -0.5f, -4.0f), new Vector3(16f, 1f, 10f), m.Floor, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Floor_UpperDock", arch, new Vector3(0f, 0.25f, 5.2f), new Vector3(16f, 1f, 5.0f), m.Steel, PhysicsLayers.Walkable, SurfaceType.Metal);

            // Smooth 10° ramp bridging lower y=0 -> upper dock y=0.75 with 0.03m seam lip
            var ramp = AddSolidBox("Ramp_10Deg", arch, new Vector3(0f, 0.28f, 0.85f), new Vector3(3.6f, 0.20f, 4.5f), m.Timber, PhysicsLayers.Walkable, SurfaceType.Wood);
            ramp.transform.localRotation = Quaternion.Euler(-10f, 0f, 0f);
            AddSolidBox("Seam_3cm", arch, new Vector3(0f, 0.015f, -1.3f), new Vector3(3.6f, 0.03f, 0.14f), m.HazardAmber, PhysicsLayers.Walkable, SurfaceType.Metal);

            var trolley = (GameObject)PrefabUtility.InstantiatePrefab(trolleyPrefab);
            trolley.name = "UtilityTrolley_ProtoP3";
            trolley.transform.position = new Vector3(0f, 0.06f, -4.5f);

            // 3 x 18 kg cast-iron weights loaded onto tray
            for (int i = 0; i < 3; i++)
            {
                var w = AddSolidBox($"IronWeight_{i}", puzzles, new Vector3((i - 1) * 0.42f, 0.72f, -4.5f), new Vector3(0.36f, 0.36f, 0.36f), m.Iron, PhysicsLayers.DynamicProp, SurfaceType.Metal);
                var rb = w.AddComponent<Rigidbody>();
                rb.mass = 18f;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                w.AddComponent<ResettableProp>().Configure($"iron_weight_{i}", false, -2f);
            }

            // Elevated 45 kg Dumbwaiter Scale Plate
            var plateGo = new GameObject("ProtoP3_DumbwaiterScale");
            plateGo.transform.SetParent(puzzles, false);
            plateGo.transform.position = new Vector3(0f, 1.35f, 5.2f);
            var col = plateGo.AddComponent<BoxCollider>(); col.isTrigger = true; col.size = new Vector3(3.2f, 1.4f, 3.2f);
            plateGo.AddComponent<PressurePlate>().Configure(45f, 0.25f, null, null, latch: false, powerGated: false);

            AddPointLight("Light", arch, new Vector3(0f, 4.5f, 0f), BorrowedBodyPalette.PendantWarm, 24f, 20f);
            AttachRig(router, acc, spCam, ps, spiritPrefab, new Vector3(-3.5f, 1.35f, -4.5f), new Bounds(Vector3.zero, new Vector3(16f, 10f, 16f)));
            EditorSceneManager.SaveScene(scene, ProtoP3Path);
        }

        private static void BuildProtoP4(SoundBus bus, AccessibilitySettings acc, CameraProfile spCam, VolumeProfile vol, PanelSettings ps,
            GameObject spiritPrefab, GameObject magnetPrefab, GameObject trolleyPrefab, MaintenanceMaterialSet m, LobbyMaterialSet lm)
        {
            Scene scene = CreateScene(bus, vol, out InputRouter router, out Transform arch, out Transform puzzles);
            AddSolidBox("Floor", arch, new Vector3(0f, -0.5f, 0f), new Vector3(20f, 1f, 16f), lm.MarbleTile, PhysicsLayers.Walkable, SurfaceType.Tile);

            var louver = AddSolidBox("ProtoP4_SkylightLouver", puzzles, new Vector3(5.0f, 2.2f, 0f), new Vector3(0.4f, 2.0f, 2.0f), m.Iron, PhysicsLayers.Default, SurfaceType.Metal);
            louver.AddComponent<Rigidbody>().isKinematic = true;
            var louverRail = louver.AddComponent<MagneticRailBody>();
            louverRail.Configure(Vector3.back, 0f, 2.0f, 0f, 15f, 5f, 1.5f, 1.4f, false);

            var mirrorGo = AddSolidBox("ProtoP4_MirrorPedestal", puzzles, new Vector3(0f, 0.9f, 0f), new Vector3(1.4f, 1.8f, 0.35f), m.Brass, PhysicsLayers.DynamicProp, SurfaceType.Metal);
            var mirrorRb = mirrorGo.AddComponent<Rigidbody>();
            var mirrorFace = new GameObject("MirrorFace").transform;
            mirrorFace.SetParent(mirrorGo.transform, false);
            mirrorFace.localPosition = new Vector3(0f, 0.1f, 0.2f);
            mirrorFace.localRotation = Quaternion.Euler(22f, -35f, 0f);
            var mirror = mirrorGo.AddComponent<MirrorPedestal>();
            mirror.Configure(mirrorFace, 35f);

            var receptor = new GameObject("ProtoP4_Receptor").transform;
            receptor.SetParent(puzzles, false);
            receptor.position = new Vector3(-5.0f, 1.6f, 4.5f);
            var receptorLed = AddDecorBox("ReceptorLED", receptor, Vector3.zero, new Vector3(0.7f, 0.7f, 0.3f), m.HazardAmber);

            var skylightOrigin = new GameObject("SkylightOrigin").transform;
            skylightOrigin.SetParent(puzzles, false);
            skylightOrigin.position = new Vector3(2.0f, 6.2f, 0f);

            var primaryBeam = AddDecorPrim("PrimaryBeam", puzzles, PrimitiveType.Cylinder, m.HazardAmber);
            var reflectedBeam = AddDecorPrim("ReflectedBeam", puzzles, PrimitiveType.Cylinder, m.WarmBulb);
            primaryBeam.transform.localScale = new Vector3(0.28f, 1f, 0.28f);
            reflectedBeam.transform.localScale = new Vector3(0.24f, 1f, 0.24f);

            var reflector = new GameObject("ProtoP4_SunlightReflector").AddComponent<SunlightBeamReflector>();
            reflector.transform.SetParent(puzzles, false);
            reflector.Configure(new[] { louverRail }, skylightOrigin, (mirror.MirrorCenter - skylightOrigin.position).normalized,
                mirror, receptor, primaryBeam.transform, reflectedBeam.transform, receptorLed.GetComponent<Renderer>(), 0.5f);

            var magnet = (GameObject)PrefabUtility.InstantiatePrefab(magnetPrefab);
            magnet.name = "Electromagnet_ProtoP4";
            magnet.transform.position = new Vector3(5.0f, 0.05f, -3.2f);
            var trolley = (GameObject)PrefabUtility.InstantiatePrefab(trolleyPrefab);
            trolley.name = "UtilityTrolley_ProtoP4";
            trolley.transform.position = new Vector3(0f, 0.06f, -3.8f);

            AddPointLight("Light", arch, new Vector3(0f, 5.5f, 0f), BorrowedBodyPalette.WindowCool, 22f, 22f);
            AttachRig(router, acc, spCam, ps, spiritPrefab, new Vector3(-4.0f, 1.35f, -4.0f), new Bounds(Vector3.zero, new Vector3(20f, 12f, 16f)));
            EditorSceneManager.SaveScene(scene, ProtoP4Path);
        }

        private static Scene CreateScene(SoundBus bus, VolumeProfile vol, out InputRouter router, out Transform arch, out Transform puzzles)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sun = new GameObject("Directional Light").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 0.9f; sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(48f, -30f, 0f);
            ArchiveSceneryBuilder.ConfigureAtmosphereAndVolume(vol);
            var v = new GameObject("Global Volume").AddComponent<Volume>();
            v.isGlobal = true; v.sharedProfile = vol;
            router = new GameObject("InputRouter").AddComponent<InputRouter>();
            new GameObject("SurfaceFoleyRouter").AddComponent<SurfaceFoleyRouter>().Configure(bus);
            var env = new GameObject("Environment").transform;
            arch = new GameObject("Architecture").transform; arch.SetParent(env, false);
            puzzles = new GameObject("Puzzles").transform; puzzles.SetParent(env, false);
            return scene;
        }

        private static void AttachRig(InputRouter router, AccessibilitySettings acc, CameraProfile spCam, PanelSettings ps,
            GameObject spiritPrefab, Vector3 spawnPos, Bounds bounds)
        {
            var spirit = ((GameObject)PrefabUtility.InstantiatePrefab(spiritPrefab)).GetComponent<SpiritController>();
            spirit.transform.position = spawnPos;
            var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>(); cam.fieldOfView = 62f;
            camGo.AddComponent<AudioListener>(); camGo.AddComponent<CinemachineBrain>();
            camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            var proxy = new GameObject("CameraAnchorProxy").transform; proxy.position = spirit.CameraAnchor.position;
            var vcamGo = new GameObject("PlayerCinemachineCamera");
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            var orb = vcamGo.AddComponent<CinemachineOrbitalFollow>(); orb.Radius = spCam.orbitRadius;
            vcamGo.AddComponent<CinemachineRotationComposer>();
            vcamGo.AddComponent<CinemachineDeoccluder>().CollideAgainst = PhysicsLayers.CameraObstacleMask;
            vcamGo.AddComponent<CameraWallGuardExtension>().Configure(PhysicsLayers.CameraObstacleMask, 0.30f, 0.14f);
            var dir = new GameObject("CameraDirector").AddComponent<CameraDirector>();
            dir.ConfigureReferences(vcam, router, acc, proxy);
            var dirSo = new SerializedObject(dir);
            dirSo.FindProperty("initialTarget").objectReferenceValue = spirit.CameraAnchor;
            dirSo.FindProperty("initialProfile").objectReferenceValue = spCam;
            dirSo.ApplyModifiedPropertiesWithoutUndo();
            var spSo = new SerializedObject(spirit);
            spSo.FindProperty("inputRouter").objectReferenceValue = router;
            spSo.FindProperty("cameraReference").objectReferenceValue = cam.transform;
            spSo.ApplyModifiedPropertiesWithoutUndo();
            var possGo = new GameObject("PossessionSystem");
            var sel = possGo.AddComponent<TargetSelector>();
            var ex = possGo.AddComponent<SafeExitSolver>(); ex.SetPlayableBounds(bounds, true);
            var mgr = possGo.AddComponent<PossessionManager>();
            mgr.ConfigureReferences(spirit, dir, spCam, router, sel, ex);
            var reset = new GameObject("RoomResetController").AddComponent<RoomResetController>();
            reset.ConfigureReferences(mgr, router);
            var hud = new GameObject("HUD"); hud.AddComponent<UIDocument>().panelSettings = ps;
            var hSo = new SerializedObject(hud.AddComponent<PossessionHudController>());
            hSo.FindProperty("possessionManager").objectReferenceValue = mgr;
            hSo.FindProperty("inputRouter").objectReferenceValue = router;
            hSo.FindProperty("roomResetController").objectReferenceValue = reset;
            hSo.FindProperty("showObjectiveChecklist").boolValue = false;
            hSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static CameraProfile EnsureCamProfile(string path, float radius, Vector3 offset)
        {
            var p = AssetDatabase.LoadAssetAtPath<CameraProfile>(path);
            if (p != null) return p;
            p = ScriptableObject.CreateInstance<CameraProfile>();
            p.profileName = Path.GetFileNameWithoutExtension(path).Replace("CameraProfile", "");
            p.orbitRadius = radius; p.verticalOffset = offset.y;
            AssetDatabase.CreateAsset(p, path);
            return p;
        }

        private static PossessableProfile EnsurePossessProfile(string path, string displayName, CameraProfile cam, float range)
        {
            var p = AssetDatabase.LoadAssetAtPath<PossessableProfile>(path);
            if (p != null) return p;
            p = ScriptableObject.CreateInstance<PossessableProfile>();
            p.displayName = displayName; p.cameraProfile = cam; p.possessionRange = range;
            AssetDatabase.CreateAsset(p, path);
            return p;
        }

        private static GameObject AddSolidBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, int layer, SurfaceType surface)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            go.AddComponent<SurfaceTag>().SetSurface(surface);
            return go;
        }

        private static GameObject AddDecorBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static GameObject AddDecorPrim(string name, Transform parent, PrimitiveType type, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name; go.transform.SetParent(parent, false);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static void AddPointLight(string name, Transform parent, Vector3 pos, Color color, float intensity, float range)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(parent, false); l.transform.localPosition = pos;
            l.type = LightType.Point; l.color = color; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
        }
    }
}
