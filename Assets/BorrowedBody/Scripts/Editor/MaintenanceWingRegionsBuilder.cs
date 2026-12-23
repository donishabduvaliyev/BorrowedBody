using System.IO;
using BorrowedBody.Atmosphere;
using BorrowedBody.CameraRig;
using BorrowedBody.Core;
using BorrowedBody.Input;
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
    /// Builds all Milestone B1 Maintenance Wing & early optional scenes:
    /// M02_ServicePassage, M03_SumpPumpRoom (Echo #1 + Floor 1 Elevator unlock),
    /// O01_TestingBay, and O02_LostAndFoundVault.
    /// Zero premature Claire Mercer / murder spoilers in any Region 1 scene.
    /// </summary>
    public static class MaintenanceWingRegionsBuilder
    {
        private const string RootDir = "Assets/BorrowedBody";
        private const string RegionsDir = RootDir + "/Scenes/Regions";
        private const string MaterialsDir = RootDir + "/Art/Materials";
        private const string PrefabsPlayerDir = RootDir + "/Prefabs/Player";
        private const string PrefabsPossessDir = RootDir + "/Prefabs/PossessableObjects";
        private const string SettingsDir = RootDir + "/ScriptableObjects/GameSettings";
        private const string EventChannelsDir = RootDir + "/ScriptableObjects/EventChannels";
        private const string CameraProfilesDir = RootDir + "/ScriptableObjects/CameraProfiles";

        public const string M02Path = RegionsDir + "/M02_ServicePassage.unity";
        public const string M03Path = RegionsDir + "/M03_SumpPumpRoom.unity";
        public const string O01Path = RegionsDir + "/O01_TestingBay.unity";
        public const string O02Path = RegionsDir + "/O02_LostAndFoundVault.unity";

        private struct SharedAssets
        {
            public SoundBus SoundBus;
            public AccessibilitySettings Accessibility;
            public CameraProfile SpiritCamProfile;
            public VolumeProfile VolumeProfile;
            public PanelSettings PanelSettings;
            public GameObject SpiritPrefab;
            public GameObject ChairPrefab;
            public GameObject FanPrefab;
            public GameObject LampPrefab;
            public GameObject VacuumPrefab;
            public Material UVRevealMat;
            public MaintenanceMaterialSet MaintMat;
            public LobbyMaterialSet LobbyMat;
            public MaintenancePrefabSet MaintPrefabs;
            public LobbyPrefabSet LobbyPrefabs;
        }

        [MenuItem("BorrowedBody/Build Milestone B1 Maintenance Regions")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(RegionsDir);
            PhysicsLayers.ApplyCollisionMatrixDefaults();

            var textures = ArchiveTextureGenerator.EnsureAllTextures();
            var soundBus = AssetDatabase.LoadAssetAtPath<SoundBus>(EventChannelsDir + "/GlobalSoundBus.asset");
            var lobbyMat = LobbyPrefabLibrary.EnsureMaterials(textures);

            var assets = new SharedAssets
            {
                SoundBus = soundBus,
                Accessibility = AssetDatabase.LoadAssetAtPath<AccessibilitySettings>(SettingsDir + "/DefaultAccessibilitySettings.asset"),
                SpiritCamProfile = AssetDatabase.LoadAssetAtPath<CameraProfile>(CameraProfilesDir + "/SpiritCameraProfile.asset"),
                VolumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(MaterialsDir + "/Phase1VolumeProfile.asset"),
                PanelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(SettingsDir + "/HUD_PanelSettings.asset"),
                SpiritPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPlayerDir + "/Spirit.prefab"),
                ChairPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPossessDir + "/OfficeChair.prefab"),
                FanPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPossessDir + "/DeskFan.prefab"),
                LampPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPossessDir + "/UVLamp.prefab"),
                VacuumPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPossessDir + "/VacuumCleaner.prefab"),
                UVRevealMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/Mat_UVReveal_Clue.mat"),
                MaintMat = lobbyMat.Maint,
                LobbyMat = lobbyMat,
                MaintPrefabs = MaintenancePrefabLibrary.EnsureAllPrefabs(soundBus, lobbyMat.Maint),
                LobbyPrefabs = LobbyPrefabLibrary.EnsureAllPrefabs(soundBus, lobbyMat)
            };

            BuildM02ServicePassage(assets);
            BuildM03SumpPumpRoom(assets);
            BuildO01TestingBay(assets);
            BuildO02LostAndFoundVault(assets);

            LobbySceneBuilder.UpdateBootstrapAndBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MaintenanceWingRegionsBuilder] Built M02, M03, O01, and O02 successfully.");
        }

        // === M02: Sub-Level Service Passage & Laundry Chute (Full-Depth Optional Alt Route) ===
        private static void BuildM02ServicePassage(SharedAssets a)
        {
            var m = a.MaintMat;
            Scene scene = CreateBaseScene(a, BorrowedBodyPalette.KeyLightWarm, 0.9f, out InputRouter inputRouter, out Transform arch, out Transform decor, out Transform puzzles);

            // Floors & Trench (18m x 12m, ceiling y = 4.2m)
            AddSolidBox("Floor_SouthDeck", arch, new Vector3(0f, -0.5f, -3.5f), new Vector3(18.0f, 1.0f, 5.0f), m.Floor, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Floor_NorthDeck", arch, new Vector3(0f, -0.5f, 5.0f), new Vector3(18.0f, 1.0f, 3.0f), m.Floor, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Floor_TrenchBottom", arch, new Vector3(0f, -1.1f, 1.25f), new Vector3(18.0f, 1.0f, 4.5f), m.Iron, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddDecorBox("Water_ShallowTrench", decor, new Vector3(0f, -0.35f, 1.25f), new Vector3(17.6f, 0.06f, 4.4f), a.LobbyMat.SkylightGlass);
            AddSolidBox("Ceiling_M02", arch, new Vector3(0f, 4.4f, 0.25f), new Vector3(18.4f, 0.4f, 13.0f), m.Ceiling, PhysicsLayers.CameraBlocker, SurfaceType.Concrete);

            // 18° East recovery ramp
            var ramp = AddSolidBox("Trench_RecoveryRamp", arch, new Vector3(5.4f, -0.35f, -0.1f), new Vector3(2.4f, 0.25f, 2.6f), m.Steel, PhysicsLayers.Walkable, SurfaceType.Metal);
            ramp.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);

            // Outer walls
            AddSolidBox("Wall_S", arch, new Vector3(0f, 2.1f, -6.2f), new Vector3(18.6f, 4.2f, 0.4f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_N", arch, new Vector3(0f, 2.1f, 6.7f), new Vector3(18.6f, 4.2f, 0.4f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_W", arch, new Vector3(-9.2f, 2.1f, 0.25f), new Vector3(0.4f, 4.2f, 13.0f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_E", arch, new Vector3(9.2f, 2.1f, 0.25f), new Vector3(0.4f, 4.2f, 13.0f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);

            // Retractable Catwalk Bridge (lowered -0.66 -> raised -0.08 => flush y = 0.00!)
            var bridgeGo = AddSolidBox("RetractableCatwalkBridge", puzzles, new Vector3(0f, -0.66f, 1.25f), new Vector3(2.6f, 0.16f, 4.5f), m.Steel, PhysicsLayers.Walkable, SurfaceType.Metal);
            var bridgeRb = bridgeGo.AddComponent<Rigidbody>();
            bridgeRb.isKinematic = true;
            bridgeRb.interpolation = RigidbodyInterpolation.Interpolate;
            AddDecorBox("BridgeStripe_L", bridgeGo.transform, new Vector3(-0.46f, 0.55f, 0f), new Vector3(0.06f, 0.15f, 0.98f), m.HazardAmber);
            AddDecorBox("BridgeStripe_R", bridgeGo.transform, new Vector3(0.46f, 0.55f, 0f), new Vector3(0.06f, 0.15f, 0.98f), m.HazardAmber);

            // Painted Fan Mat + WindTurbineSwitch
            AddDecorBox("FanRubberMat", arch, new Vector3(2.2f, 0.015f, -2.2f), new Vector3(1.6f, 0.03f, 1.6f), m.HazardAmber);
            var turbine = BuildWindTurbine(puzzles, new Vector3(2.2f, 1.0f, 3.6f), bridgeGo.transform, new Vector3(0f, 0.58f, 0f), m);
            turbine.gameObject.name = "M02_WindTurbine";

            // Laundry Chute base hatch + stopper (opens permanent shortcut toward L03!)
            var chutePivot = new GameObject("M02_ChuteHatch").transform;
            chutePivot.SetParent(puzzles, false);
            chutePivot.localPosition = new Vector3(-1.2f, 0f, 5.8f);
            var chuteLeaf = AddSolidBox("ChuteHatch_Leaf", chutePivot, new Vector3(1.2f, 1.1f, 0f), new Vector3(2.4f, 2.2f, 0.20f), m.Steel, PhysicsLayers.Walkable, SurfaceType.Metal);
            AddDecorBox("ChuteFrame_L", decor, new Vector3(-1.3f, 1.3f, 6.2f), new Vector3(0.24f, 2.6f, 0.8f), m.Iron);
            AddDecorBox("ChuteFrame_R", decor, new Vector3(1.3f, 1.3f, 6.2f), new Vector3(0.24f, 2.6f, 0.8f), m.Iron);
            AddDecorBox("ChuteFrame_T", decor, new Vector3(0f, 2.5f, 6.2f), new Vector3(2.84f, 0.26f, 0.8f), m.Brass);

            var stopperGo = PlacePrefab(a.LobbyPrefabs.DoorStopper, "M02_ChuteStopper", puzzles, new Vector3(0f, 0.02f, 5.25f), 0f);
            var stopper = stopperGo.GetComponent<SimpleBreakableStopper>();
            stopper.Configure("m02_chute_stopper", chutePivot, new Vector3(0f, -92f, 0f), 0.65f, 8f, chuteLeaf.GetComponent<Collider>());
            new GameObject("M02_ProgressBridge").AddComponent<ProgressFlagBridge>()
                .ConfigureStopper(stopper, WorldProgressFlags.M02LaundryChuteOpened, WorldProgressFlags.ShortcutM02L03);

            // Environmental Storytelling (generic Oct 15 maintenance order note — zero Claire spoilers)
            PlacePrefab(a.MaintPrefabs.LockerBank, "M02_Lockers", decor, new Vector3(-8.4f, 0f, -3.4f), 90f);
            PlacePrefab(a.MaintPrefabs.StorageRack, "M02_Rack", decor, new Vector3(8.3f, 0f, -3.5f), -90f);
            PlacePrefab(a.MaintPrefabs.OilDrum, "M02_Drum_1", decor, new Vector3(-7.6f, 0f, 4.9f), 0f);
            PlacePrefab(a.MaintPrefabs.OilDrum, "M02_Drum_2", decor, new Vector3(-6.7f, 0f, 5.3f), 25f);
            AddDecorBox("M02_WorkOrderNote", decor, new Vector3(-1.8f, 0.02f, 4.9f), new Vector3(0.32f, 0.02f, 0.42f), m.Paper);
            AddDecorBox("M02_OverheadPipe", decor, new Vector3(2.2f, 3.85f, 0.25f), new Vector3(0.18f, 0.18f, 12.2f), m.Brass);

            // Possessables
            var fan = (GameObject)PrefabUtility.InstantiatePrefab(a.FanPrefab);
            fan.name = "DeskFan_M02";
            fan.transform.position = new Vector3(2.2f, 0.05f, -2.2f);
            var chair = (GameObject)PrefabUtility.InstantiatePrefab(a.ChairPrefab);
            chair.name = "OfficeChair_M02";
            chair.transform.position = new Vector3(0.0f, 0.05f, -2.5f);

            // Lights
            AddPointLight("M02_Light_S", decor, new Vector3(0f, 3.6f, -3.2f), BorrowedBodyPalette.PendantWarm, 18f, 14f);
            AddPointLight("M02_Light_N", decor, new Vector3(0f, 3.6f, 4.6f), BorrowedBodyPalette.WindowCool, 16f, 13f);

            // Spawn & Portals back to M01 + upward Laundry Chute shortcut to L03
            AddSpawnPoint("Spawn_FromM01", new Vector3(0f, 1.35f, -4.4f), 0f, isDefault: true);
            AddSpawnPoint("Spawn_FromL03", new Vector3(0f, 1.35f, 4.2f), 180f, isDefault: false);
            AddPortal(puzzles, "Portal_ToM01", new Vector3(0f, 1.5f, -5.6f), new Vector3(4.0f, 3.0f, 1.0f),
                "MaintenanceWing_VerticalSlice", "FromM02", null, null, 1.2f);
            AddPortal(puzzles, "Portal_ToL03_Chute", new Vector3(0f, 1.5f, 6.0f), new Vector3(2.8f, 2.8f, 1.2f),
                "L03_HousekeepingSuite", "FromM02Chute", null, stopper, 1.2f);

            AttachPlayerRig(a, inputRouter, new Vector3(0f, 1.35f, -4.4f), new Bounds(new Vector3(0f, 2f, 0.25f), new Vector3(18f, 10f, 12.5f)));
            EditorSceneManager.SaveScene(scene, M02Path);
        }

        // === M03: Sump Pump & Auxiliary Generator Room (Region 1 Climax — Zero UV, Echo #1!) ===
        private static void BuildM03SumpPumpRoom(SharedAssets a)
        {
            var m = a.MaintMat;
            Scene scene = CreateBaseScene(a, BorrowedBodyPalette.WindowCool, 0.78f, out InputRouter inputRouter, out Transform arch, out Transform decor, out Transform puzzles);

            // Perimeter catwalks (y = 0) around central sump pit (x in [-4.5,4.5], z in [-4.0,4.0], bottom y = -1.80)
            AddSolidBox("Deck_South", arch, new Vector3(0f, -0.5f, -6.5f), new Vector3(20.4f, 1.0f, 5.0f), m.Floor, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Deck_North", arch, new Vector3(0f, -0.5f, 6.5f), new Vector3(20.4f, 1.0f, 5.0f), m.Floor, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Deck_West", arch, new Vector3(-7.35f, -0.5f, 0f), new Vector3(5.7f, 1.0f, 8.0f), m.Floor, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Deck_East", arch, new Vector3(7.35f, -0.5f, 0f), new Vector3(5.7f, 1.0f, 8.0f), m.Floor, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("SumpPit_Floor", arch, new Vector3(0f, -2.3f, 0f), new Vector3(9.4f, 1.0f, 8.4f), m.Iron, PhysicsLayers.Walkable, SurfaceType.Concrete);
            // Pit walls
            AddSolidBox("PitWall_N", arch, new Vector3(0f, -0.9f, 4.1f), new Vector3(9.2f, 1.8f, 0.3f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("PitWall_S", arch, new Vector3(0f, -0.9f, -4.1f), new Vector3(9.2f, 1.8f, 0.3f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("PitWall_W", arch, new Vector3(-4.6f, -0.9f, 0f), new Vector3(0.3f, 1.8f, 8.2f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("PitWall_E", arch, new Vector3(4.6f, -0.9f, 0f), new Vector3(0.3f, 1.8f, 8.2f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            // Gentle 14° access ramp down into drained pit
            var pitRamp = AddSolidBox("SumpPit_AccessRamp", arch, new Vector3(-3.3f, -0.92f, -2.2f), new Vector3(2.0f, 0.22f, 7.2f), m.Steel, PhysicsLayers.Walkable, SurfaceType.Metal);
            pitRamp.transform.localRotation = Quaternion.Euler(14.5f, 0f, 0f);

            // Outer walls + ceiling (y = 6.0m)
            AddSolidBox("Wall_S", arch, new Vector3(0f, 3.0f, -9.2f), new Vector3(20.8f, 6.0f, 0.4f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_N", arch, new Vector3(0f, 3.0f, 9.2f), new Vector3(20.8f, 6.0f, 0.4f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_W", arch, new Vector3(-10.2f, 3.0f, 0f), new Vector3(0.4f, 6.0f, 18.8f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_E", arch, new Vector3(10.2f, 3.0f, 0f), new Vector3(0.4f, 6.0f, 18.8f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Ceiling_M03", arch, new Vector3(0f, 6.2f, 0f), new Vector3(21.0f, 0.4f, 19.0f), m.Ceiling, PhysicsLayers.CameraBlocker, SurfaceType.Concrete);

            // Central Sump Pump Housing
            PlacePrefab(a.MaintPrefabs.BoilerUnit, "M03_SumpPumpHousing", decor, new Vector3(0f, -1.8f, -1.4f), 0f);

            // Flooded Water Plane + Trigger Hazard (drains 1.80m!)
            var waterGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            waterGo.name = "M03_SumpWaterPlane";
            waterGo.transform.SetParent(puzzles, false);
            waterGo.transform.localPosition = new Vector3(0f, -0.15f, 0f);
            waterGo.transform.localScale = new Vector3(9.0f, 0.08f, 8.0f);
            waterGo.GetComponent<MeshRenderer>().sharedMaterial = a.LobbyMat.SkylightGlass;
            var waterHazard = waterGo.GetComponent<Collider>();
            waterHazard.isTrigger = true;

            // === PIPE 1 (RED — East Catwalk, Vacuum Clog Removal) ===
            AddDecorBox("Pipe_Red_Main", decor, new Vector3(4.9f, 0.45f, 0f), new Vector3(1.8f, 0.24f, 0.24f), m.RedTool);
            var clogLed = AddDecorBox("Pipe1_LED", decor, new Vector3(5.4f, 1.35f, 0f), new Vector3(0.32f, 0.32f, 0.32f), m.EmergencyRed);
            var clogSocketGo = new GameObject("M03_IntakeClogSocket");
            clogSocketGo.transform.SetParent(puzzles, false);
            clogSocketGo.transform.position = new Vector3(5.6f, 0.25f, 0f);
            var clogs = new ResettableProp[3];
            for (int i = 0; i < 3; i++)
            {
                var c = AddSolidBox($"M03_Clog_{i}", puzzles, new Vector3(5.6f + (i - 1) * 0.42f, 0.22f, (i - 1) * 0.28f),
                    new Vector3(0.34f, 0.34f, 0.34f), m.RedTool, PhysicsLayers.DynamicProp, SurfaceType.Metal);
                var rb = c.AddComponent<Rigidbody>();
                rb.mass = 0.85f;
                rb.linearDamping = 0.25f;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                clogs[i] = c.AddComponent<ResettableProp>();
                clogs[i].Configure($"m03_clog_{i}", false, -3.5f);
            }
            var clogSocket = clogSocketGo.AddComponent<ClogSocket>();
            clogSocket.Configure(clogs, 1.25f, clogLed.GetComponent<Renderer>());
            var vac = (GameObject)PrefabUtility.InstantiatePrefab(a.VacuumPrefab);
            vac.name = "VacuumCleaner_M03";
            vac.transform.position = new Vector3(7.8f, 0.05f, -1.8f);
            vac.transform.rotation = Quaternion.Euler(0f, -65f, 0f);

            // === PIPE 2 (YELLOW — North Condensate Trough, Fan Wind Flush at y = 0.72m!) ===
            AddSolidBox("Trough_Floor", arch, new Vector3(0.4f, 0.36f, 5.6f), new Vector3(6.4f, 0.72f, 0.96f), m.Steel, PhysicsLayers.Walkable, SurfaceType.Metal);
            AddSolidBox("Trough_Rail_N", arch, new Vector3(0.4f, 0.88f, 6.12f), new Vector3(6.4f, 0.35f, 0.10f), m.Brass, PhysicsLayers.Walkable, SurfaceType.Metal);
            AddSolidBox("Trough_Rail_S", arch, new Vector3(0.4f, 0.88f, 5.08f), new Vector3(6.4f, 0.35f, 0.10f), m.Brass, PhysicsLayers.Walkable, SurfaceType.Metal);
            var brassFloat = AddSolidBox("M03_BrassFloat", puzzles, new Vector3(-1.8f, 0.90f, 5.6f), new Vector3(0.36f, 0.36f, 0.36f), m.Brass, PhysicsLayers.DynamicProp, SurfaceType.Metal);
            var floatRb = brassFloat.AddComponent<Rigidbody>();
            floatRb.mass = 0.85f;
            floatRb.linearDamping = 0.12f;
            floatRb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            brassFloat.AddComponent<ResettableProp>().Configure("brass_float", false, -3.5f);

            var leverVisual = AddDecorBox("Pipe2_Lever", decor, new Vector3(3.15f, 1.15f, 5.6f), new Vector3(0.12f, 0.75f, 0.12f), m.HazardAmber).transform;
            var pipe2Led = AddDecorBox("Pipe2_LED", decor, new Vector3(3.4f, 1.85f, 5.6f), new Vector3(0.32f, 0.32f, 0.32f), m.HazardAmber);
            var troughTrigGo = new GameObject("M03_PipeTroughSwitch");
            troughTrigGo.transform.SetParent(puzzles, false);
            troughTrigGo.transform.position = new Vector3(2.9f, 1.05f, 5.6f);
            var troughCol = troughTrigGo.AddComponent<BoxCollider>();
            troughCol.isTrigger = true;
            troughCol.size = new Vector3(1.1f, 0.9f, 1.1f);
            var troughSwitch = troughTrigGo.AddComponent<PipeTroughSwitch>();
            troughSwitch.Configure("brass_float", leverVisual, new Vector3(0f, 0f, -45f), pipe2Led.GetComponent<Renderer>());

            var fan = (GameObject)PrefabUtility.InstantiatePrefab(a.FanPrefab);
            fan.name = "DeskFan_M03";
            fan.transform.position = new Vector3(-4.8f, 0.05f, 5.6f);
            fan.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

            // === PIPE 3 (BLUE — West Deck Prime Treadle, Office Chair Weight) ===
            var treadleFrame = AddSolidBox("Treadle_Frame", puzzles, new Vector3(-7.0f, 0.03f, 1.4f), new Vector3(2.6f, 0.06f, 2.6f), m.Iron, PhysicsLayers.Walkable, SurfaceType.Metal);
            var treadlePad = AddDecorBox("Treadle_Pad", treadleFrame.transform, new Vector3(0f, 1.0f, 0f), new Vector3(0.86f, 0.8f, 0.86f), m.Blueprint);
            var treadleTrigGo = new GameObject("M03_PumpPrimeTreadle");
            treadleTrigGo.transform.SetParent(puzzles, false);
            treadleTrigGo.transform.position = new Vector3(-7.0f, 0.6f, 1.4f);
            var treadleCol = treadleTrigGo.AddComponent<BoxCollider>();
            treadleCol.isTrigger = true;
            treadleCol.size = new Vector3(2.4f, 1.2f, 2.4f);
            var primeTreadle = treadleTrigGo.AddComponent<PressurePlate>();
            primeTreadle.Configure(10f, 0.20f, treadlePad.transform, treadlePad.GetComponent<Renderer>(), latch: true, powerGated: false);

            var chair = (GameObject)PrefabUtility.InstantiatePrefab(a.ChairPrefab);
            chair.name = "OfficeChair_M03";
            chair.transform.position = new Vector3(-7.0f, 0.05f, -2.8f);
            chair.transform.rotation = Quaternion.Euler(0f, 0f, 0f);

            // Drainable Water Controller + Progress Bridge (unlocks Floor 1 Elevator in R00!)
            var drainCtrl = new GameObject("M03_DrainController").AddComponent<DrainableWaterController>();
            drainCtrl.transform.SetParent(puzzles, false);
            drainCtrl.Configure(clogSocket, troughSwitch, primeTreadle, waterGo.transform, waterHazard, 1.80f, 3.0f, WorldProgressFlags.M03SumpDrained);
            new GameObject("M03_ProgressBridge").AddComponent<ProgressFlagBridge>()
                .ConfigureDrain(drainCtrl, WorldProgressFlags.M03SumpDrained, WorldProgressFlags.ElevatorFloor1Powered);

            // === ECHO #1 ANCHOR (Submerged SURVEYOR #2 Tripod + Chief's Clipboard) ===
            var tripod = CreateGroup("M03_SurveyorTripod", decor);
            tripod.position = new Vector3(0.4f, -1.8f, 1.2f);
            AddDecorBox("TripodLeg1", tripod, new Vector3(-0.2f, 0.55f, 0f), new Vector3(0.06f, 1.15f, 0.06f), m.Iron).transform.localRotation = Quaternion.Euler(0f, 0f, -14f);
            AddDecorBox("TripodLeg2", tripod, new Vector3(0.2f, 0.55f, 0f), new Vector3(0.06f, 1.15f, 0.06f), m.Iron).transform.localRotation = Quaternion.Euler(0f, 0f, 14f);
            AddDecorBox("TripodHead", tripod, new Vector3(0f, 1.12f, 0f), new Vector3(0.24f, 0.14f, 0.24f), m.HazardAmber);
            var echoGlow = AddDecorBox("Echo1_Shimmer", tripod, new Vector3(0f, 1.45f, 0f), new Vector3(0.22f, 0.22f, 0.22f), a.LobbyMat.SkylightGlass);
            var echoLight = AddPointLight("Echo1_Light", tripod, new Vector3(0f, 1.55f, 0f), BorrowedBodyPalette.AccentAmber, 4f, 7f);

            var echoGo = new GameObject("M03_Echo1_Sump");
            echoGo.transform.SetParent(puzzles, false);
            echoGo.transform.position = new Vector3(0.4f, -0.7f, 1.2f);
            var echoCol = echoGo.AddComponent<BoxCollider>();
            echoCol.isTrigger = true;
            echoCol.size = new Vector3(2.8f, 2.2f, 2.8f);
            echoGo.AddComponent<MemoryEchoTrigger>().Configure(
                WorldProgressFlags.Echo1Sump, "Echo #1 — Submerged Tripod", 3.5f, true, drainCtrl, echoLight, echoGlow.GetComponent<Renderer>(), null);

            // Lights & Decor
            AddPointLight("M03_Light_S", decor, new Vector3(0f, 4.4f, -6.4f), BorrowedBodyPalette.PendantWarm, 18f, 15f);
            AddPointLight("M03_Light_N", decor, new Vector3(0f, 4.4f, 6.2f), BorrowedBodyPalette.WindowCool, 18f, 15f);
            AddPointLight("M03_Light_Pit", decor, new Vector3(0f, 3.2f, 0f), BorrowedBodyPalette.PendantWarm, 14f, 14f);
            PlacePrefab(a.MaintPrefabs.StorageRack, "M03_Rack_E", decor, new Vector3(9.4f, 0f, 3.2f), -90f);
            PlacePrefab(a.MaintPrefabs.ToolCabinet, "M03_Cabinet_W", decor, new Vector3(-9.4f, 0f, 4.2f), 90f);

            // Spawns & Portals
            AddSpawnPoint("Spawn_FromM01", new Vector3(0f, 1.35f, -6.8f), 0f, isDefault: true);
            AddPortal(puzzles, "Portal_ToM01", new Vector3(0f, 1.5f, -8.5f), new Vector3(4.2f, 3.0f, 1.0f),
                "MaintenanceWing_VerticalSlice", "FromM03", null, null, 1.2f);
            AddPortal(puzzles, "Portal_ToLobby_AuxLift", new Vector3(0f, 1.5f, 8.4f), new Vector3(4.2f, 3.0f, 1.0f),
                "R00_GrandLobby", "FromMaintenance", null, null, 1.2f, incrementRevisit: true, revisitFlag: WorldProgressFlags.M03SumpDrained);

            AttachPlayerRig(a, inputRouter, new Vector3(0f, 1.35f, -6.8f), new Bounds(new Vector3(0f, 2f, 0f), new Vector3(20f, 12f, 18f)));
            EditorSceneManager.SaveScene(scene, M03Path);
        }

        // === O01: Sub-Basement Testing Bay (Optional Physics Stunt Sandbox) ===
        private static void BuildO01TestingBay(SharedAssets a)
        {
            var m = a.MaintMat;
            Scene scene = CreateBaseScene(a, BorrowedBodyPalette.KeyLightWarm, 1.05f, out InputRouter inputRouter, out Transform arch, out Transform decor, out Transform puzzles);

            AddSolidBox("Floor_O01", arch, new Vector3(0f, -0.5f, 0f), new Vector3(18.0f, 1.0f, 14.0f), m.Floor, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Ceiling_O01", arch, new Vector3(0f, 5.2f, 0f), new Vector3(18.4f, 0.4f, 14.4f), m.Ceiling, PhysicsLayers.CameraBlocker, SurfaceType.Concrete);
            AddSolidBox("Wall_S", arch, new Vector3(0f, 2.5f, -7.2f), new Vector3(18.6f, 5.0f, 0.4f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_N", arch, new Vector3(0f, 2.5f, 7.2f), new Vector3(18.6f, 5.0f, 0.4f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_W", arch, new Vector3(-9.2f, 2.5f, 0f), new Vector3(0.4f, 5.0f, 14.6f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_E", arch, new Vector3(9.2f, 2.5f, 0f), new Vector3(0.4f, 5.0f, 14.6f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);

            // Stunt ramp + stacked paint-can pyramid + overhead workshop bell
            var ramp = AddSolidBox("O01_StuntRamp", arch, new Vector3(0f, 0.38f, -1.2f), new Vector3(2.8f, 0.22f, 4.4f), m.Timber, PhysicsLayers.Walkable, SurfaceType.Wood);
            ramp.transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);

            for (int row = 0; row < 3; row++)
            {
                int count = 3 - row;
                for (int i = 0; i < count; i++)
                {
                    float x = (i - (count - 1) * 0.5f) * 0.48f;
                    float y = 0.24f + row * 0.46f;
                    var can = AddSolidBox($"PaintCan_{row}_{i}", puzzles, new Vector3(x, y, 2.8f), new Vector3(0.36f, 0.44f, 0.36f), m.RedTool, PhysicsLayers.DynamicProp, SurfaceType.Metal);
                    can.AddComponent<Rigidbody>().mass = 0.6f;
                    can.AddComponent<ResettableProp>().Configure($"paint_can_{row}_{i}", false, -1f);
                }
            }

            var bellRoot = AddSolidBox("O01_WorkshopBell", puzzles, new Vector3(0f, 2.2f, 4.8f), new Vector3(1.1f, 0.9f, 1.1f), m.Brass, PhysicsLayers.Default, SurfaceType.Metal);
            var bellLed = AddDecorBox("Bell_LED", decor, new Vector3(0f, 3.6f, 6.8f), new Vector3(0.6f, 0.3f, 0.14f), m.HazardAmber);
            bellRoot.AddComponent<PhysicsImpactBell>().Configure(3.0f, WorldProgressFlags.O01BellRung, bellLed.GetComponent<Renderer>(), bellRoot.transform);
            AddDecorBox("Bell_Chain", decor, new Vector3(0f, 3.8f, 4.8f), new Vector3(0.10f, 2.4f, 0.10f), m.Iron);

            var chair = (GameObject)PrefabUtility.InstantiatePrefab(a.ChairPrefab);
            chair.name = "OfficeChair_O01";
            chair.transform.position = new Vector3(0f, 0.05f, -4.6f);
            var fan = (GameObject)PrefabUtility.InstantiatePrefab(a.FanPrefab);
            fan.name = "DeskFan_O01";
            fan.transform.position = new Vector3(2.8f, 0.05f, -3.8f);

            PlacePrefab(a.MaintPrefabs.Noticeboard, "O01_BreakroomBoard", decor, new Vector3(8.92f, 2.1f, 0f), 90f);
            PlacePrefab(a.MaintPrefabs.Workbench, "O01_Bench", decor, new Vector3(-8.2f, 0f, 3.2f), 90f);
            AddPointLight("O01_Light_Main", decor, new Vector3(0f, 4.1f, 0f), BorrowedBodyPalette.PendantWarm, 24f, 18f);

            AddSpawnPoint("Spawn_FromM01", new Vector3(-4.5f, 1.35f, -4.5f), 25f, isDefault: true);
            AddPortal(puzzles, "Portal_ToM01", new Vector3(-6.2f, 1.5f, -6.2f), new Vector3(3.6f, 3.0f, 1.0f),
                "MaintenanceWing_VerticalSlice", "FromO01", null, null, 1.2f);

            AttachPlayerRig(a, inputRouter, new Vector3(-4.5f, 1.35f, -4.5f), new Bounds(new Vector3(0f, 2.5f, 0f), new Vector3(18f, 10f, 14f)));
            EditorSceneManager.SaveScene(scene, O01Path);
        }

        // === O02: Lobby Lost & Found Vault (Optional UV + Vacuum Curio Sorting) ===
        private static void BuildO02LostAndFoundVault(SharedAssets a)
        {
            var m = a.MaintMat;
            Scene scene = CreateBaseScene(a, BorrowedBodyPalette.PendantWarm, 0.85f, out InputRouter inputRouter, out Transform arch, out Transform decor, out Transform puzzles);

            AddSolidBox("Floor_O02", arch, new Vector3(0f, -0.5f, 0f), new Vector3(14.0f, 1.0f, 12.0f), m.TimberDark, PhysicsLayers.Walkable, SurfaceType.Wood);
            AddSolidBox("Ceiling_O02", arch, new Vector3(0f, 4.4f, 0f), new Vector3(14.4f, 0.4f, 12.4f), m.Ceiling, PhysicsLayers.CameraBlocker, SurfaceType.Concrete);
            AddSolidBox("Wall_S", arch, new Vector3(0f, 2.1f, -6.2f), new Vector3(14.6f, 4.2f, 0.4f), a.LobbyMat.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_N", arch, new Vector3(0f, 2.1f, 6.2f), new Vector3(14.6f, 4.2f, 0.4f), a.LobbyMat.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_W", arch, new Vector3(-7.2f, 2.1f, 0f), new Vector3(0.4f, 4.2f, 12.6f), a.LobbyMat.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_E", arch, new Vector3(7.2f, 2.1f, 0f), new Vector3(0.4f, 4.2f, 12.6f), a.LobbyMat.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);

            string[] ids = { "keepsake_102", "keepsake_204", "keepsake_308" };
            var sockets = new KeySocket[3];
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 3.2f;
                var cubby = AddSolidBox($"CubbyPedestal_{ids[i]}", decor, new Vector3(x, 0.55f, 4.9f), new Vector3(1.5f, 1.1f, 1.1f), m.Timber, PhysicsLayers.Walkable, SurfaceType.Wood);
                var led = AddDecorBox($"CubbyLED_{ids[i]}", decor, new Vector3(x, 2.15f, 5.85f), new Vector3(0.5f, 0.25f, 0.12f), m.HazardAmber);
                var mount = new GameObject($"Mount_{ids[i]}").transform;
                mount.SetParent(cubby.transform, false);
                mount.localPosition = new Vector3(0f, 0.65f, 0f);

                var trig = new GameObject($"Cubby_{ids[i].Substring(9)}");
                trig.transform.SetParent(puzzles, false);
                trig.transform.position = new Vector3(x, 1.0f, 4.6f);
                var col = trig.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.size = new Vector3(1.9f, 1.9f, 1.9f);
                sockets[i] = trig.AddComponent<KeySocket>();
                sockets[i].Configure(ids[i], mount, led.GetComponent<Renderer>());

                // Subtle UV-reactive plaque above each cubby
                var plaque = GameObject.CreatePrimitive(PrimitiveType.Quad);
                plaque.name = $"UVPlaque_{ids[i]}";
                plaque.transform.SetParent(decor, false);
                plaque.transform.position = new Vector3(x, 2.85f, 5.95f);
                plaque.transform.localScale = new Vector3(1.1f, 0.7f, 1f);
                plaque.GetComponent<MeshRenderer>().sharedMaterial = a.UVRevealMat;
                Object.DestroyImmediate(plaque.GetComponent<Collider>());

                // Keepsake box prop on center floor (<= 1.2 kg for Vacuum!)
                var box = AddSolidBox($"O02_Keepsake_{ids[i].Substring(9)}", puzzles, new Vector3((1 - i) * 2.1f, 0.22f, -0.4f), new Vector3(0.42f, 0.42f, 0.42f), m.Cardboard, PhysicsLayers.DynamicProp, SurfaceType.Wood);
                var rb = box.AddComponent<Rigidbody>();
                rb.mass = 1.2f;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                box.AddComponent<ResettableProp>().Configure(ids[i], true, -1f);
            }

            var completeLed = AddDecorBox("O02_CompletionLED", decor, new Vector3(0f, 3.65f, 5.9f), new Vector3(1.6f, 0.28f, 0.14f), m.HazardAmber);
            new GameObject("O02_ProgressBridge").AddComponent<ProgressFlagBridge>()
                .ConfigureSockets(sockets, WorldProgressFlags.O02KeepsakesSorted, completeLed.GetComponent<Renderer>());

            var lamp = (GameObject)PrefabUtility.InstantiatePrefab(a.LampPrefab);
            lamp.name = "UVLamp_O02";
            lamp.transform.position = new Vector3(-3.8f, 0.05f, -2.2f);
            var vac = (GameObject)PrefabUtility.InstantiatePrefab(a.VacuumPrefab);
            vac.name = "VacuumCleaner_O02";
            vac.transform.position = new Vector3(3.8f, 0.05f, -2.2f);

            PlacePrefab(a.LobbyPrefabs.MailCubbies, "O02_MailWall_W", decor, new Vector3(-6.7f, 0f, 0f), 90f);
            PlacePrefab(a.LobbyPrefabs.MovingStack, "O02_Boxes_E", decor, new Vector3(6.0f, 0f, -0.5f), -35f);
            AddPointLight("O02_Light_Center", decor, new Vector3(0f, 3.6f, 0.5f), BorrowedBodyPalette.PendantWarm, 18f, 15f);

            AddSpawnPoint("Spawn_FromLobby", new Vector3(0f, 1.35f, -4.2f), 0f, isDefault: true);
            AddPortal(puzzles, "Portal_ToLobby", new Vector3(0f, 1.5f, -5.5f), new Vector3(3.8f, 3.0f, 1.0f),
                "R00_GrandLobby", "FromO02", null, null, 1.2f);

            AttachPlayerRig(a, inputRouter, new Vector3(0f, 1.35f, -4.2f), new Bounds(new Vector3(0f, 2.2f, 0f), new Vector3(14f, 9f, 12f)));
            EditorSceneManager.SaveScene(scene, O02Path);
        }

        // === Shared Helpers ===
        private static Scene CreateBaseScene(SharedAssets a, Color keyColor, float keyIntensity, out InputRouter inputRouter, out Transform arch, out Transform decor, out Transform puzzles)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sunGo = new GameObject("Directional Light");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = keyColor;
            sun.intensity = keyIntensity;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(46f, -32f, 0f);

            ArchiveSceneryBuilder.ConfigureAtmosphereAndVolume(a.VolumeProfile);
            var volGo = new GameObject("Global Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = a.VolumeProfile;

            inputRouter = new GameObject("InputRouter").AddComponent<InputRouter>();
            new GameObject("SurfaceFoleyRouter").AddComponent<SurfaceFoleyRouter>().Configure(a.SoundBus);

            var env = new GameObject("Environment").transform;
            arch = CreateGroup("Architecture", env);
            decor = CreateGroup("Decor", env);
            puzzles = CreateGroup("Puzzles", env);
            return scene;
        }

        private static WindTurbineSwitch BuildWindTurbine(Transform parent, Vector3 pos, Transform bridge, Vector3 raiseOffset, MaintenanceMaterialSet m)
        {
            var root = new GameObject("WindTurbine");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.AddComponent<BoxCollider>().size = new Vector3(1.8f, 1.8f, 0.6f);
            AddDecorBox("Housing", root.transform, Vector3.zero, new Vector3(1.75f, 1.75f, 0.35f), m.Iron);
            var rotor = new GameObject("RotorPivot").transform;
            rotor.SetParent(root.transform, false);
            rotor.localPosition = new Vector3(0f, 0f, -0.24f);
            for (int i = 0; i < 4; i++)
                AddDecorBox($"Blade_{i}", rotor, Vector3.zero, new Vector3(0.22f, 1.45f, 0.05f), m.Brass).transform.localRotation = Quaternion.Euler(0f, 0f, i * 45f);
            var needle = new GameObject("GaugeNeedle").transform;
            needle.SetParent(root.transform, false);
            needle.localPosition = new Vector3(0f, 1.15f, -0.22f);
            AddDecorBox("NeedleBar", needle, new Vector3(0f, 0.16f, 0f), new Vector3(0.06f, 0.32f, 0.05f), m.Paper);
            var led = AddDecorBox("TurbineLED", root.transform, new Vector3(0f, 1.55f, -0.20f), new Vector3(0.45f, 0.22f, 0.10f), m.HazardAmber);
            var t = root.AddComponent<WindTurbineSwitch>();
            t.Configure(2.2f, 12.0f, rotor, needle, bridge, raiseOffset, 2.4f, led.GetComponent<Renderer>(), false, root.transform);
            return t;
        }

        private static void AttachPlayerRig(SharedAssets a, InputRouter inputRouter, Vector3 spawnPos, Bounds playableBounds)
        {
            var spiritGo = (GameObject)PrefabUtility.InstantiatePrefab(a.SpiritPrefab);
            spiritGo.transform.position = spawnPos;
            var spirit = spiritGo.GetComponent<SpiritController>();

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 62f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 200f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CinemachineBrain>();
            camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            camGo.transform.position = spawnPos + new Vector3(0f, 1.8f, -3.2f);

            var proxyGo = new GameObject("CameraAnchorProxy");
            proxyGo.transform.position = spirit.CameraAnchor.position;

            var vcamGo = new GameObject("PlayerCinemachineCamera");
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            var orbital = vcamGo.AddComponent<CinemachineOrbitalFollow>();
            vcamGo.AddComponent<CinemachineRotationComposer>();
            var deoccluder = vcamGo.AddComponent<CinemachineDeoccluder>();
            vcamGo.AddComponent<CameraWallGuardExtension>().Configure(PhysicsLayers.CameraObstacleMask, 0.30f, 0.14f);

            orbital.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
            orbital.Radius = a.SpiritCamProfile.orbitRadius;
            var tracker = orbital.TrackerSettings;
            tracker.BindingMode = Unity.Cinemachine.TargetTracking.BindingMode.WorldSpace;
            tracker.PositionDamping = a.SpiritCamProfile.positionDamping;
            orbital.TrackerSettings = tracker;

            deoccluder.CollideAgainst = PhysicsLayers.CameraObstacleMask;
            deoccluder.TransparentLayers = 1 << PhysicsLayers.SpiritTransparent;

            var director = new GameObject("CameraDirector").AddComponent<CameraDirector>();
            director.ConfigureReferences(vcam, inputRouter, a.Accessibility, proxyGo.transform);
            var dirSo = new SerializedObject(director);
            dirSo.FindProperty("initialTarget").objectReferenceValue = spirit.CameraAnchor;
            dirSo.FindProperty("initialProfile").objectReferenceValue = a.SpiritCamProfile;
            dirSo.ApplyModifiedPropertiesWithoutUndo();

            var spSo = new SerializedObject(spirit);
            spSo.FindProperty("inputRouter").objectReferenceValue = inputRouter;
            spSo.FindProperty("cameraReference").objectReferenceValue = cam.transform;
            spSo.ApplyModifiedPropertiesWithoutUndo();

            var possGo = new GameObject("PossessionSystem");
            var selector = possGo.AddComponent<TargetSelector>();
            var exitSolver = possGo.AddComponent<SafeExitSolver>();
            exitSolver.SetPlayableBounds(playableBounds, true);
            var manager = possGo.AddComponent<PossessionManager>();
            manager.ConfigureReferences(spirit, director, a.SpiritCamProfile, inputRouter, selector, exitSolver);

            var resetCtrl = new GameObject("RoomResetController").AddComponent<RoomResetController>();
            resetCtrl.ConfigureReferences(manager, inputRouter);

            new GameObject("SceneEntrySpawnApplier").AddComponent<SceneEntrySpawnApplier>().Configure(spirit, proxyGo.transform);

            var hudGo = new GameObject("HUD");
            hudGo.AddComponent<UIDocument>().panelSettings = a.PanelSettings;
            var hudSo = new SerializedObject(hudGo.AddComponent<PossessionHudController>());
            hudSo.FindProperty("possessionManager").objectReferenceValue = manager;
            hudSo.FindProperty("inputRouter").objectReferenceValue = inputRouter;
            hudSo.FindProperty("roomResetController").objectReferenceValue = resetCtrl;
            hudSo.FindProperty("showObjectiveChecklist").boolValue = false;
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            var dbgGo = new GameObject("DebugOverlay");
            dbgGo.transform.SetParent(hudGo.transform, false);
            var dbgDoc = dbgGo.AddComponent<UIDocument>();
            dbgDoc.panelSettings = a.PanelSettings;
            dbgDoc.sortingOrder = 10;
            var dbgSo = new SerializedObject(dbgGo.AddComponent<RuntimeDebugPanel>());
            dbgSo.FindProperty("possessionManager").objectReferenceValue = manager;
            dbgSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddSpawnPoint(string name, Vector3 pos, float yaw, bool isDefault)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.AddComponent<SceneSpawnPoint>().Configure(name.Replace("Spawn_", ""), isDefault);
        }

        private static void AddPortal(Transform parent, string name, Vector3 pos, Vector3 size, string targetScene, string targetSpawn,
            PuzzleDoor door, SimpleBreakableStopper stopper, float grace, bool incrementRevisit = false, string revisitFlag = "")
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = size;
            go.AddComponent<ScenePortalTrigger>().Configure(targetScene, targetSpawn, door, stopper, grace, true, incrementRevisit, revisitFlag);
        }

        private static Transform CreateGroup(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        private static GameObject PlacePrefab(GameObject prefab, string name, Transform parent, Vector3 pos, float yaw)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return go;
        }

        private static GameObject AddSolidBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, int layer, SurfaceType surface)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            go.AddComponent<SurfaceTag>().SetSurface(surface);
            return go;
        }

        private static GameObject AddDecorBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static Light AddPointLight(string name, Transform parent, Vector3 localPos, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            return l;
        }
    }
}
