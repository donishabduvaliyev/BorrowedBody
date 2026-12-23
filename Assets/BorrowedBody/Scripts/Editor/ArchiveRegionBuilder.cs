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
    /// Builds all 4 Milestone E Archive, Finale & Optional Loft scenes:
    /// A01_CatalogHall (Box 68-14, 4 rail bookcases, UV sightline, Trolley Step-Cart bridge),
    /// A02_RestrictedVault (2-level 5-body pneumatic relay + CLAIRE MERCER lanyard/bezel),
    /// A03_AtticOffice (Echo #4, UV->Magnet->Vacuum false-wall body reveal, Tether-Break skylight dive),
    /// and O03_FreightSortingLoft (fragile urn multi-solution sandbox).
    /// </summary>
    public static class ArchiveRegionBuilder
    {
        private const string RootDir = "Assets/BorrowedBody";
        private const string RegionsDir = RootDir + "/Scenes/Regions";
        private const string MaterialsDir = RootDir + "/Art/Materials";
        private const string PrefabsPlayerDir = RootDir + "/Prefabs/Player";
        private const string PrefabsPossessDir = RootDir + "/Prefabs/PossessableObjects";
        private const string SettingsDir = RootDir + "/ScriptableObjects/GameSettings";
        private const string EventChannelsDir = RootDir + "/ScriptableObjects/EventChannels";
        private const string CameraProfilesDir = RootDir + "/ScriptableObjects/CameraProfiles";

        public const string A01Path = RegionsDir + "/A01_CatalogHall.unity";
        public const string A02Path = RegionsDir + "/A02_RestrictedVault.unity";
        public const string A03Path = RegionsDir + "/A03_AtticOffice.unity";
        public const string O03Path = RegionsDir + "/O03_FreightSortingLoft.unity";

        private struct Assets
        {
            public SoundBus SoundBus;
            public AccessibilitySettings Acc;
            public CameraProfile SpiritCam;
            public VolumeProfile Vol;
            public PanelSettings Panel;
            public GameObject Spirit;
            public GameObject Chair;
            public GameObject Fan;
            public GameObject Vacuum;
            public GameObject Lamp;
            public GameObject Magnet;
            public GameObject Trolley;
            public MaintenanceMaterialSet Maint;
            public LobbyMaterialSet Lobby;
            public MaintenancePrefabSet MaintPrefabs;
        }

        [MenuItem("BorrowedBody/Build Milestone E Archive and Finale")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(RegionsDir);
            var textures = ArchiveTextureGenerator.EnsureAllTextures();
            var soundBus = AssetDatabase.LoadAssetAtPath<SoundBus>(EventChannelsDir + "/GlobalSoundBus.asset");
            var lobbyMat = LobbyPrefabLibrary.EnsureMaterials(textures);

            var a = new Assets
            {
                SoundBus = soundBus,
                Acc = AssetDatabase.LoadAssetAtPath<AccessibilitySettings>(SettingsDir + "/DefaultAccessibilitySettings.asset"),
                SpiritCam = AssetDatabase.LoadAssetAtPath<CameraProfile>(CameraProfilesDir + "/SpiritCameraProfile.asset"),
                Vol = AssetDatabase.LoadAssetAtPath<VolumeProfile>(MaterialsDir + "/Phase1VolumeProfile.asset"),
                Panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(SettingsDir + "/HUD_PanelSettings.asset"),
                Spirit = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPlayerDir + "/Spirit.prefab"),
                Chair = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPossessDir + "/OfficeChair.prefab"),
                Fan = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPossessDir + "/DeskFan.prefab"),
                Vacuum = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPossessDir + "/VacuumCleaner.prefab"),
                Lamp = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPossessDir + "/UVLamp.prefab"),
                Magnet = MilestoneC0PrototypesBuilder.EnsureMagnetPrefab(lobbyMat.Maint, lobbyMat),
                Trolley = MilestoneC0PrototypesBuilder.EnsureTrolleyPrefab(lobbyMat.Maint),
                Maint = lobbyMat.Maint,
                Lobby = lobbyMat,
                MaintPrefabs = MaintenancePrefabLibrary.EnsureAllPrefabs(soundBus, lobbyMat.Maint)
            };

            BuildA01(a);
            BuildA02(a);
            BuildA03(a);
            BuildO03(a);

            LobbySceneBuilder.UpdateBootstrapAndBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ArchiveRegionBuilder] Built A01, A02, A03, and O03 successfully.");
        }

        // === A01: Catalog Hall & Microfiche Room ===
        private static void BuildA01(Assets a)
        {
            var m = a.Maint;
            Scene scene = CreateScene(a, BorrowedBodyPalette.WindowCool, 0.72f, out InputRouter router, out Transform arch, out Transform decor, out Transform puzzles);

            AddSolidBox("Floor_A01", arch, new Vector3(0f, -0.5f, 0f), new Vector3(24.4f, 1f, 16.4f), m.TimberDark, PhysicsLayers.Walkable, SurfaceType.Wood);
            AddSolidBox("Ceiling_A01", arch, new Vector3(0f, 5.4f, 0f), new Vector3(24.6f, 0.4f, 16.6f), m.Ceiling, PhysicsLayers.CameraBlocker, SurfaceType.Concrete);
            AddSolidBox("Wall_S", arch, new Vector3(0f, 2.6f, -8.2f), new Vector3(24.8f, 5.2f, 0.4f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_N", arch, new Vector3(0f, 2.6f, 8.2f), new Vector3(24.8f, 5.2f, 0.4f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_W", arch, new Vector3(-12.2f, 2.6f, 0f), new Vector3(0.4f, 5.2f, 16.8f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_E", arch, new Vector3(12.2f, 2.6f, 0f), new Vector3(0.4f, 5.2f, 16.8f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);

            // 4 Rail-Mounted Steel Bookcases
            for (int i = 0; i < 4; i++)
            {
                float x = -5.5f + i * 3.4f;
                var bc = AddSolidBox($"A01_Bookcase_{i + 1}", puzzles, new Vector3(x, 1.35f, -1.2f), new Vector3(1.1f, 2.7f, 4.2f), m.Iron, PhysicsLayers.Default, SurfaceType.Metal);
                bc.AddComponent<Rigidbody>().isKinematic = true;
                bc.AddComponent<MagneticRailBody>().Configure(Vector3.forward, 0f, 4.2f, 0f, 22f, 5.0f, 1.6f, 1.4f, true);
                AddDecorBox($"RailLine_{i + 1}", decor, new Vector3(x, 0.015f, 0.9f), new Vector3(0.24f, 0.03f, 8.8f), m.Brass);
            }
            // Box 68-14 (1968 Cedar Point soil-fraud dossier tucked behind Bookcase #3!)
            AddDecorBox("A01_Box68_14", decor, new Vector3(1.3f, 0.18f, -1.2f), new Vector3(0.56f, 0.34f, 0.44f), m.RedTool);

            // Two Ground-Level Microfiche Optical Readers (UVLamp)
            var r1 = AddSolidBox("A01_Reader_1", puzzles, new Vector3(-3.8f, 1.5f, 7.6f), new Vector3(0.75f, 0.75f, 0.35f), m.EmergencyRed, PhysicsLayers.Default, SurfaceType.Metal).AddComponent<UVLightSensor>();
            var r2 = AddSolidBox("A01_Reader_2", puzzles, new Vector3(3.8f, 1.5f, 7.6f), new Vector3(0.75f, 0.75f, 0.35f), m.EmergencyRed, PhysicsLayers.Default, SurfaceType.Metal).AddComponent<UVLightSensor>();

            var gateRoot = new GameObject("A01_StepCartGate").transform;
            gateRoot.SetParent(puzzles, false); gateRoot.localPosition = new Vector3(8.5f, 0f, 1.8f);
            var gateLeaf = AddSolidBox("GateLeaf", gateRoot, new Vector3(0f, 1.2f, 0f), new Vector3(3.4f, 2.4f, 0.25f), m.Steel, PhysicsLayers.Walkable, SurfaceType.Metal);
            gateRoot.gameObject.AddComponent<PuzzleDoor>().Configure(null, null, new[] { r1, r2 }, gateLeaf.transform, null, new Vector3(0f, 2.6f, 0f));

            // 30 kg Step-Cart moved by UtilityTrolley into collapsed catwalk recess
            var stepCart = AddSolidBox("A01_StepCart", puzzles, new Vector3(8.5f, 0.45f, -1.5f), new Vector3(1.8f, 0.9f, 1.8f), m.Brass, PhysicsLayers.DynamicProp, SurfaceType.Metal);
            var scRb = stepCart.AddComponent<Rigidbody>(); scRb.mass = 30f; scRb.linearDamping = 2.0f;
            stepCart.AddComponent<ResettableProp>().Configure("a01_step_cart", false, -3f);

            var catwalkPad = AddDecorBox("CatwalkPlate_Visual", decor, new Vector3(8.5f, 0.04f, 5.2f), new Vector3(2.8f, 0.08f, 2.8f), m.Brass);
            var catwalkLed = AddDecorBox("CatwalkPlate_LED", decor, new Vector3(8.5f, 2.2f, 7.9f), new Vector3(0.8f, 0.36f, 0.16f), m.HazardAmber);
            AddDecorBox("DoorFrame_A01_ToA02_L", decor, new Vector3(7.05f, 1.5f, 7.95f), new Vector3(0.24f, 3.0f, 0.28f), m.Steel);
            AddDecorBox("DoorFrame_A01_ToA02_R", decor, new Vector3(9.95f, 1.5f, 7.95f), new Vector3(0.24f, 3.0f, 0.28f), m.Steel);
            AddDecorBox("DoorFrame_A01_ToA02_Header", decor, new Vector3(8.5f, 3.0f, 7.95f), new Vector3(3.14f, 0.24f, 0.30f), m.Brass);

            var bridgePlateGo = new GameObject("A01_CatwalkBridgePlate");
            bridgePlateGo.transform.SetParent(puzzles, false); bridgePlateGo.transform.position = new Vector3(8.5f, 0.65f, 5.2f);
            var bpCol = bridgePlateGo.AddComponent<BoxCollider>(); bpCol.isTrigger = true; bpCol.size = new Vector3(3.0f, 1.4f, 3.0f);
            var bridgePlate = bridgePlateGo.AddComponent<PressurePlate>();
            bridgePlate.Configure(25f, 0.25f, catwalkPad.transform, catwalkLed.GetComponent<Renderer>(), latch: true, powerGated: false);
            new GameObject("A01_ProgressBridge").AddComponent<ProgressFlagBridge>()
                .ConfigurePlate(bridgePlate, WorldProgressFlags.A01CatwalkBridged);

            var lamp = (GameObject)PrefabUtility.InstantiatePrefab(a.Lamp); lamp.name = "UVLamp_A01"; lamp.transform.position = new Vector3(-9.5f, 0.05f, -3.5f);
            var mag = (GameObject)PrefabUtility.InstantiatePrefab(a.Magnet); mag.name = "Electromagnet_A01"; mag.transform.position = new Vector3(-1.5f, 0.05f, -5.8f);
            var trol = (GameObject)PrefabUtility.InstantiatePrefab(a.Trolley); trol.name = "UtilityTrolley_A01"; trol.transform.position = new Vector3(8.5f, 0.06f, -4.8f);

            AddPointLight("A01_Light_W", decor, new Vector3(-6f, 4.4f, 0f), BorrowedBodyPalette.WindowCool, 18f, 18f);
            AddPointLight("A01_Light_E", decor, new Vector3(6f, 4.4f, 0f), BorrowedBodyPalette.PendantWarm, 18f, 18f);

            AddSpawn("Spawn_FromL04", new Vector3(-8.5f, 1.35f, -6.2f), 0f, true);
            AddSpawn("Spawn_FromA02", new Vector3(8.5f, 1.35f, 3.5f), 180f, false);
            AddSpawn("Spawn_FromO03", new Vector3(9.8f, 1.35f, -6.2f), -90f, false);

            AddPortal(puzzles, "Portal_ToL04", new Vector3(-10.2f, 1.5f, -6.8f), new Vector3(2.4f, 3.0f, 1.6f), "L04_Conservatory", "FromA01");
            AddPortal(puzzles, "Portal_ToA02", new Vector3(8.5f, 1.5f, 7.2f), new Vector3(3.0f, 3.0f, 1.4f), "A02_RestrictedVault", "FromA01", plate: bridgePlate);
            AddPortal(puzzles, "Portal_ToO03", new Vector3(11.2f, 1.5f, -6.5f), new Vector3(1.6f, 3.0f, 2.4f), "O03_FreightSortingLoft", "FromA01");

            AttachRig(a, router, new Vector3(-8.5f, 1.35f, -6.2f), new Bounds(Vector3.zero, new Vector3(24f, 10f, 16f)));
            EditorSceneManager.SaveScene(scene, A01Path);
        }

        // === A02: Restricted Records Vault & Sorting Bay (2-Level 5-Body Relay + CLAIRE MERCER Lanyard!) ===
        private static void BuildA02(Assets a)
        {
            var m = a.Maint;
            Scene scene = CreateScene(a, BorrowedBodyPalette.WindowCool, 0.72f, out InputRouter router, out Transform arch, out Transform decor, out Transform puzzles);

            // Ground Floor (0.0m) & Mezzanine (+3.2m) framing central open atrium + walkable Mezzanine Ramp
            AddSolidBox("Floor_Ground", arch, new Vector3(0f, -0.5f, 0f), new Vector3(18.4f, 1f, 16.4f), m.Floor, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Floor_Mezzanine_W", arch, new Vector3(-6.0f, 3.1f, 0f), new Vector3(6.2f, 0.25f, 16.0f), m.Steel, PhysicsLayers.Walkable, SurfaceType.Metal);
            var mezzRamp = AddSolidBox("A02_MezzanineRamp", arch, new Vector3(-2.2f, 1.55f, -1.5f), new Vector3(1.4f, 0.22f, 8.6f), m.Steel, PhysicsLayers.Walkable, SurfaceType.Metal);
            mezzRamp.transform.localRotation = Quaternion.Euler(-21f, 0f, 0f);
            AddSolidBox("Wall_S", arch, new Vector3(0f, 3.6f, -8.2f), new Vector3(18.8f, 7.2f, 0.4f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_N", arch, new Vector3(0f, 3.6f, 8.2f), new Vector3(18.8f, 7.2f, 0.4f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_W", arch, new Vector3(-9.2f, 3.6f, 0f), new Vector3(0.4f, 7.2f, 16.8f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_E", arch, new Vector3(9.2f, 3.6f, 0f), new Vector3(0.4f, 7.2f, 16.8f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Ceiling_A02", arch, new Vector3(0f, 7.4f, 0f), new Vector3(19.0f, 0.4f, 17.0f), m.Ceiling, PhysicsLayers.CameraBlocker, SurfaceType.Concrete);

            // Mezzanine (Chair + Fan + Sorting Slug)
            var chair = (GameObject)PrefabUtility.InstantiatePrefab(a.Chair); chair.name = "OfficeChair_A02"; chair.transform.position = new Vector3(-6.0f, 3.3f, -4.5f);
            var fan = (GameObject)PrefabUtility.InstantiatePrefab(a.Fan); fan.name = "DeskFan_A02"; fan.transform.position = new Vector3(-6.0f, 3.3f, 2.0f);
            var slug = AddSolidBox("A02_PneumaticSlug", puzzles, new Vector3(-4.0f, 3.55f, 2.0f), new Vector3(0.38f, 0.38f, 0.56f), m.Brass, PhysicsLayers.DynamicProp, SurfaceType.Metal);
            slug.AddComponent<Rigidbody>().mass = 1.1f;
            slug.AddComponent<ResettableProp>().Configure("pneumatic_slug", true, -3f);

            // Lower Sorting Cage: torn CLAIRE MERCER red lanyard & outer brass watch bezel (first full-name reveal!)
            AddDecorBox("A02_ClaireLanyard", decor, new Vector3(0.6f, 0.04f, 2.2f), new Vector3(0.32f, 0.04f, 0.55f), m.RedTool);
            AddDecorBox("A02_OuterWatchBezel", decor, new Vector3(0.9f, 0.04f, 2.6f), new Vector3(0.18f, 0.04f, 0.18f), m.Brass);

            // Ground Floor: Vacuum + Intake Socket + Magnet Vault Gate + Trolley + Twin Ballast Weights
            var vac = (GameObject)PrefabUtility.InstantiatePrefab(a.Vacuum); vac.name = "VacuumCleaner_A02"; vac.transform.position = new Vector3(0.8f, 0.05f, -1.5f);
            AddDecorBox("IntakeFunnel_Visual", decor, new Vector3(3.8f, 0.55f, 5.2f), new Vector3(0.95f, 1.1f, 0.95f), m.Brass);
            var intakeLed = AddDecorBox("Intake_LED", decor, new Vector3(3.8f, 1.85f, 5.2f), new Vector3(0.45f, 0.30f, 0.45f), m.HazardAmber);
            var intakeGo = new GameObject("A02_PneumaticIntake"); intakeGo.transform.SetParent(puzzles, false); intakeGo.transform.position = new Vector3(3.8f, 0.9f, 5.2f);
            var inCol = intakeGo.AddComponent<BoxCollider>(); inCol.isTrigger = true; inCol.size = new Vector3(2.4f, 2.0f, 2.4f);
            var intakeSocket = intakeGo.AddComponent<KeySocket>();
            intakeSocket.Configure("pneumatic_slug", intakeGo.transform, intakeLed.GetComponent<Renderer>());

            var vaultGate = AddSolidBox("A02_VaultGateRail", puzzles, new Vector3(3.2f, 1.4f, 0.5f), new Vector3(0.35f, 2.8f, 3.6f), m.Iron, PhysicsLayers.Default, SurfaceType.Metal);
            vaultGate.AddComponent<Rigidbody>().isKinematic = true;
            vaultGate.AddComponent<MagneticRailBody>().Configure(Vector3.back, 0f, 3.2f, 0f, 18f, 5.0f, 1.6f, 1.4f, false);

            var mag = (GameObject)PrefabUtility.InstantiatePrefab(a.Magnet); mag.name = "Electromagnet_A02"; mag.transform.position = new Vector3(1.2f, 0.05f, -4.8f);
            var trol = (GameObject)PrefabUtility.InstantiatePrefab(a.Trolley); trol.name = "UtilityTrolley_A02"; trol.transform.position = new Vector3(6.2f, 0.06f, -4.2f);

            // Seat both 22 kg ballast weights inside UtilityTrolley_A02's cargo tray.
            for (int i = 0; i < 2; i++)
            {
                var bw = AddSolidBox($"A02_Ballast_{i}", puzzles, new Vector3(6.2f + (i == 0 ? -0.35f : 0.35f), 0.72f, -4.2f), new Vector3(0.38f, 0.38f, 0.38f), m.Brass, PhysicsLayers.DynamicProp, SurfaceType.Metal);
                bw.AddComponent<Rigidbody>().mass = 22f;
                bw.AddComponent<ResettableProp>().Configure($"a02_ballast_{i}", false, -3f);
            }

            var ballastPad = AddDecorBox("BallastPlate_Visual", decor, new Vector3(6.2f, 0.04f, 5.2f), new Vector3(2.8f, 0.08f, 2.8f), m.Brass);
            var ballastLed = AddDecorBox("BallastPlate_LED", decor, new Vector3(6.2f, 2.0f, 7.9f), new Vector3(0.8f, 0.36f, 0.16f), m.HazardAmber);
            AddDecorBox("DoorFrame_A02_ToA03_L", decor, new Vector3(-7.35f, 4.6f, 7.95f), new Vector3(0.24f, 3.0f, 0.28f), m.Steel);
            AddDecorBox("DoorFrame_A02_ToA03_R", decor, new Vector3(-4.65f, 4.6f, 7.95f), new Vector3(0.24f, 3.0f, 0.28f), m.Steel);
            AddDecorBox("DoorFrame_A02_ToA03_Header", decor, new Vector3(-6.0f, 6.1f, 7.95f), new Vector3(2.94f, 0.24f, 0.30f), m.Brass);

            var plateGo = new GameObject("A02_BallastPlate"); plateGo.transform.SetParent(puzzles, false); plateGo.transform.position = new Vector3(6.2f, 0.65f, 5.2f);
            var bpCol = plateGo.AddComponent<BoxCollider>(); bpCol.isTrigger = true; bpCol.size = new Vector3(3.2f, 1.4f, 3.2f);
            var ballastPlate = plateGo.AddComponent<PressurePlate>();
            ballastPlate.Configure(40f, 0.25f, ballastPad.transform, ballastLed.GetComponent<Renderer>(), latch: true, powerGated: false);

            // Pneumatic Tube + Unfolding Attic Stairs
            var tubeSlugVis = AddDecorBox("Tube_SlugVisual", decor, new Vector3(3.8f, 1.4f, 5.6f), new Vector3(0.32f, 0.5f, 0.32f), m.Brass).transform;
            var stairs = AddSolidBox("A02_AtticStairs", arch, new Vector3(-2.5f, 6.2f, 6.2f), new Vector3(2.4f, 0.25f, 5.6f), m.Timber, PhysicsLayers.Walkable, SurfaceType.Wood).transform;
            var launcher = new GameObject("A02_PneumaticLauncher").AddComponent<PneumaticTubeLauncher>();
            launcher.transform.SetParent(puzzles, false);
            launcher.Configure(intakeSocket, ballastPlate, tubeSlugVis, new Vector3(3.8f, 6.4f, 5.6f),
                stairs, new Vector3(-2.5f, 4.4f, 6.2f), new Vector3(-28f, 0f, 0f), WorldProgressFlags.A02AtticStairsUnfolded, 0.35f);

            AddPointLight("A02_AtriumLight", decor, new Vector3(0f, 6.2f, 0f), BorrowedBodyPalette.WindowCool, 24f, 22f);

            AddSpawn("Spawn_FromA01", new Vector3(0f, 1.35f, -6.4f), 0f, true);
            AddSpawn("Spawn_FromA03", new Vector3(-6.0f, 4.5f, 5.8f), 180f, false);
            AddPortal(puzzles, "Portal_ToA01", new Vector3(0f, 1.5f, -7.6f), new Vector3(3.2f, 3.0f, 1.2f), "A01_CatalogHall", "FromA02");
            AddPortal(puzzles, "Portal_ToA03", new Vector3(-6.0f, 4.6f, 7.2f), new Vector3(2.6f, 3.0f, 1.4f), "A03_AtticOffice", "FromA02",
                requiredFlag: WorldProgressFlags.A02AtticStairsUnfolded);

            AttachRig(a, router, new Vector3(0f, 1.35f, -6.4f), new Bounds(new Vector3(0f, 3.5f, 0f), new Vector3(18f, 10f, 16f)));
            EditorSceneManager.SaveScene(scene, A02Path);
        }

        // === A03: Attic Observation Office (Echo #4, UV->Magnet->Vacuum Body Reveal & Tether-Break Dive) ===
        private static void BuildA03(Assets a)
        {
            var m = a.Maint;
            Scene scene = CreateScene(a, BorrowedBodyPalette.WindowCool, 0.52f, out InputRouter router, out Transform arch, out Transform decor, out Transform puzzles);

            AddSolidBox("Floor_A03", arch, new Vector3(0f, -0.5f, 0f), new Vector3(14.4f, 1f, 14.4f), m.TimberDark, PhysicsLayers.Walkable, SurfaceType.Wood);
            AddSolidBox("Wall_S", arch, new Vector3(0f, 2.25f, -7.2f), new Vector3(14.8f, 4.5f, 0.4f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_N", arch, new Vector3(0f, 2.25f, 7.2f), new Vector3(14.8f, 4.5f, 0.4f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_W", arch, new Vector3(-7.2f, 2.25f, 0f), new Vector3(0.4f, 4.5f, 14.8f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_E", arch, new Vector3(7.2f, 2.25f, 0f), new Vector3(0.4f, 4.5f, 14.8f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);

            // Central Glass Skylight (starts Walkable -> flips to ThinBarrier on Tether-Break!) + enclosed roof slabs
            var skylight = AddSolidBox("A03_SkylightGlass", arch, new Vector3(0f, 4.6f, 0f), new Vector3(5.2f, 0.25f, 5.2f), a.Lobby.SkylightGlass, PhysicsLayers.Walkable, SurfaceType.Tile);
            AddSolidBox("Ceiling_A03_N", arch, new Vector3(0f, 4.6f, 4.9f), new Vector3(14.8f, 0.4f, 4.6f), m.Ceiling, PhysicsLayers.CameraBlocker, SurfaceType.Concrete);
            AddSolidBox("Ceiling_A03_S", arch, new Vector3(0f, 4.6f, -4.9f), new Vector3(14.8f, 0.4f, 4.6f), m.Ceiling, PhysicsLayers.CameraBlocker, SurfaceType.Concrete);
            AddSolidBox("Ceiling_A03_W", arch, new Vector3(-4.9f, 4.6f, 0f), new Vector3(4.6f, 0.4f, 5.2f), m.Ceiling, PhysicsLayers.CameraBlocker, SurfaceType.Concrete);
            AddSolidBox("Ceiling_A03_E", arch, new Vector3(4.9f, 4.6f, 0f), new Vector3(4.6f, 0.4f, 5.2f), m.Ceiling, PhysicsLayers.CameraBlocker, SurfaceType.Concrete);
            var skylightCol = skylight.GetComponent<Collider>();

            // Drafting Table + Echo #4 Shattered 11:42 Watch
            PlacePrefab(a.MaintPrefabs.Workbench, "A03_DraftingTable", decor, new Vector3(-3.8f, 0f, -1.2f), 90f);
            var watchGlow = AddDecorBox("Echo4_Watch_1142", decor, new Vector3(-3.2f, 0.08f, -0.4f), new Vector3(0.22f, 0.08f, 0.22f), m.Brass);
            var echoLight = AddPointLight("Echo4_Light", decor, new Vector3(-3.2f, 0.9f, -0.4f), BorrowedBodyPalette.AccentAmber, 3f, 6f);
            var echoGo = new GameObject("A03_Echo4_Watch"); echoGo.transform.SetParent(puzzles, false); echoGo.transform.position = new Vector3(-3.2f, 0.9f, -0.4f);
            var ec = echoGo.AddComponent<BoxCollider>(); ec.isTrigger = true; ec.size = new Vector3(2.4f, 2.0f, 2.4f);
            echoGo.AddComponent<MemoryEchoTrigger>().Configure(WorldProgressFlags.Echo4Attic, "Echo #4 — Watch 11:42", 3.5f, true, null, echoLight, watchGlow.GetComponent<Renderer>(), null);

            // False Wall Reveal Sequence: UV drag marks -> Magnet 3 framing pins -> Vacuum latch ring
            var dragVisual = AddDecorBox("A03_DragMarksVisual", decor, new Vector3(2.8f, 0.02f, 2.4f), new Vector3(0.8f, 0.02f, 5.2f), m.RedTool);
            var uvSensor = AddSolidBox("A03_FloorDragSensor", puzzles, new Vector3(2.8f, 0.15f, 1.5f), new Vector3(1.2f, 0.3f, 1.2f), m.EmergencyRed, PhysicsLayers.Default, SurfaceType.Metal).AddComponent<UVLightSensor>();

            var pins = new MagneticRailBody[3];
            for (int i = 0; i < 3; i++)
            {
                var p = AddSolidBox($"A03_Pin_{i + 1}", puzzles, new Vector3(1.8f + i * 1.0f, 1.1f, 5.2f), new Vector3(0.18f, 0.18f, 0.45f), m.Brass, PhysicsLayers.Default, SurfaceType.Metal);
                p.AddComponent<Rigidbody>().isKinematic = true;
                pins[i] = p.AddComponent<MagneticRailBody>();
                pins[i].Configure(Vector3.back, 0f, 0.65f, 0f, 6f, 4f, 1.6f, 1.5f, false);
            }

            var latchRing = AddSolidBox("A03_LatchRing", puzzles, new Vector3(4.6f, 0.25f, 2.8f), new Vector3(0.32f, 0.32f, 0.32f), m.Brass, PhysicsLayers.DynamicProp, SurfaceType.Metal);
            latchRing.AddComponent<Rigidbody>().mass = 0.9f;
            latchRing.AddComponent<ResettableProp>().Configure("a03_latch_ring", true, -2f);
            var latchSockGo = new GameObject("A03_LatchSocket"); latchSockGo.transform.SetParent(puzzles, false); latchSockGo.transform.position = new Vector3(2.8f, 0.9f, 4.9f);
            var lsCol = latchSockGo.AddComponent<BoxCollider>(); lsCol.isTrigger = true; lsCol.size = new Vector3(2.0f, 1.8f, 2.0f);
            var latchSocket = latchSockGo.AddComponent<KeySocket>();
            latchSocket.Configure("a03_latch_ring", latchSockGo.transform, null);

            var wallPivot = new GameObject("A03_FalseWallPanel").transform;
            wallPivot.SetParent(puzzles, false); wallPivot.localPosition = new Vector3(2.8f, 0f, 5.4f);
            var wallLeaf = AddSolidBox("FalseWall_Leaf", wallPivot, new Vector3(0f, 1.4f, 0f), new Vector3(3.2f, 2.8f, 0.24f), a.Lobby.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);

            // Restrained Stylized Body Silhouette inside crawlspace (Tan coat, zero gore!) + Six-Building Schedule
            var alcove = new GameObject("A03_CrawlspaceBodyAlcove").transform; alcove.SetParent(decor, false); alcove.position = new Vector3(2.8f, 0f, 6.2f);
            AddDecorBox("Claire_Silhouette_Coat", alcove, new Vector3(0f, 0.55f, 0f), new Vector3(0.62f, 1.05f, 0.42f), m.Cardboard);
            AddDecorBox("Claire_Silhouette_Head", alcove, new Vector3(0f, 1.22f, 0.04f), new Vector3(0.28f, 0.30f, 0.28f), m.Iron);
            AddDecorBox("MV_BrassSurveyLevel", alcove, new Vector3(-0.55f, 0.06f, -0.15f), new Vector3(0.65f, 0.08f, 0.09f), m.Brass);
            AddDecorBox("SixBuilding_Schedule_Torn6", alcove, new Vector3(0.45f, 0.03f, -0.25f), new Vector3(0.28f, 0.02f, 0.38f), m.Paper);
            AddPointLight("Alcove_Moonlight", alcove, new Vector3(0f, 2.4f, -0.4f), BorrowedBodyPalette.WindowCool, 10f, 7f);

            var tracker = new GameObject("ObjectDisplacementTracker").AddComponent<ObjectDisplacementTracker>();
            var atmo = new GameObject("AtmosphereDirector").AddComponent<AtmosphereDirector>();
            atmo.Configure(tracker, 18f);

            var seq = new GameObject("A03_FalseWallSequence").AddComponent<AtticFalseWallSequence>();
            seq.transform.SetParent(puzzles, false);
            seq.Configure(uvSensor, pins, latchSocket, wallPivot, wallLeaf.GetComponent<Collider>(), dragVisual, atmo);

            // Tether-Break Trigger & Skylight Dive Portal
            var diveGo = new GameObject("A03_EndingDiveDirector"); diveGo.transform.SetParent(puzzles, false); diveGo.transform.position = new Vector3(2.8f, 1.2f, 4.6f);
            var diveCol = diveGo.AddComponent<BoxCollider>(); diveCol.isTrigger = true; diveCol.size = new Vector3(3.6f, 2.4f, 3.6f);
            diveGo.AddComponent<EndingDiveDirector>().Configure(seq, 2.0f, skylightCol);

            var lamp = (GameObject)PrefabUtility.InstantiatePrefab(a.Lamp); lamp.name = "UVLamp_A03"; lamp.transform.position = new Vector3(-4.2f, 0.05f, 2.5f);
            var mag = (GameObject)PrefabUtility.InstantiatePrefab(a.Magnet); mag.name = "Electromagnet_A03"; mag.transform.position = new Vector3(0.2f, 0.05f, 2.5f);
            var vac = (GameObject)PrefabUtility.InstantiatePrefab(a.Vacuum); vac.name = "VacuumCleaner_A03"; vac.transform.position = new Vector3(4.8f, 0.05f, 0.2f);

            AddSpawn("Spawn_FromA02", new Vector3(-3.2f, 1.35f, -3.6f), 32f, true);
            AddPortal(puzzles, "Portal_ToA02", new Vector3(-6.2f, 1.5f, -6.4f), new Vector3(1.6f, 3.0f, 1.2f), "A02_RestrictedVault", "FromA03");
            AddPortal(puzzles, "Portal_SkylightDive_ToLobby", new Vector3(0f, 2.0f, 0f), new Vector3(4.2f, 3.2f, 4.2f),
                "R00_GrandLobby", "FromAtticDive", requiredFlag: WorldProgressFlags.A03TetherBroken);

            AttachRig(a, router, new Vector3(-3.2f, 1.35f, -3.6f), new Bounds(Vector3.zero, new Vector3(14f, 9f, 14f)));
            EditorSceneManager.SaveScene(scene, A03Path);
        }

        // === O03: Freight Sorting Loft (Optional Multi-Solution Fragile Urn Sandbox) ===
        private static void BuildO03(Assets a)
        {
            var m = a.Maint;
            Scene scene = CreateScene(a, BorrowedBodyPalette.PendantWarm, 0.85f, out InputRouter router, out Transform arch, out Transform decor, out Transform puzzles);

            AddSolidBox("Floor_O03", arch, new Vector3(0f, -0.5f, 0f), new Vector3(18.4f, 1f, 12.4f), m.Timber, PhysicsLayers.Walkable, SurfaceType.Wood);
            AddSolidBox("Ceiling_O03", arch, new Vector3(0f, 5.6f, 0f), new Vector3(18.6f, 0.4f, 12.6f), m.Ceiling, PhysicsLayers.CameraBlocker, SurfaceType.Concrete);
            AddSolidBox("Wall_S", arch, new Vector3(0f, 2.7f, -6.2f), new Vector3(18.8f, 5.4f, 0.4f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_N", arch, new Vector3(0f, 2.7f, 6.2f), new Vector3(18.8f, 5.4f, 0.4f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_W", arch, new Vector3(-9.2f, 2.7f, 0f), new Vector3(0.4f, 5.4f, 12.8f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_E", arch, new Vector3(9.2f, 2.7f, 0f), new Vector3(0.4f, 5.4f, 12.8f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);

            var urn = AddSolidBox("O03_FragileUrn", puzzles, new Vector3(-6.2f, 0.35f, 0f), new Vector3(0.5f, 0.65f, 0.5f), a.Lobby.Terracotta, PhysicsLayers.DynamicProp, SurfaceType.Tile);
            urn.AddComponent<Rigidbody>().mass = 3.5f;
            urn.AddComponent<ResettableProp>().Configure("fragile_urn", true, -2f);
            urn.AddComponent<FragileUrnProp>().Configure(7.0f, 3.5f);

            var goalGo = new GameObject("O03_UrnGoalSocket"); goalGo.transform.SetParent(puzzles, false); goalGo.transform.position = new Vector3(6.8f, 0.9f, 0f);
            var gc = goalGo.AddComponent<BoxCollider>(); gc.isTrigger = true; gc.size = new Vector3(2.4f, 2.0f, 2.4f);
            var goalSocket = goalGo.AddComponent<KeySocket>();
            goalSocket.Configure("fragile_urn", goalGo.transform, null);
            new GameObject("O03_ProgressBridge").AddComponent<ProgressFlagBridge>()
                .ConfigureSockets(new[] { goalSocket }, WorldProgressFlags.O03UrnDelivered);

            var bridge = AddSolidBox("O03_RailBridge", puzzles, new Vector3(0f, 0.1f, -2.5f), new Vector3(3.2f, 0.2f, 2.2f), m.Steel, PhysicsLayers.Default, SurfaceType.Metal);
            bridge.AddComponent<Rigidbody>().isKinematic = true;
            bridge.AddComponent<MagneticRailBody>().Configure(Vector3.forward, 0f, 2.5f, 0f, 15f, 5f, 1.5f, 1.4f, false);

            AddDecorBox("O03_ArchitectCrate_Order44B", decor, new Vector3(7.4f, 0.45f, 4.2f), new Vector3(1.1f, 0.9f, 1.1f), m.Cardboard);

            ((GameObject)PrefabUtility.InstantiatePrefab(a.Fan)).transform.position = new Vector3(-4.0f, 0.05f, -3.5f);
            ((GameObject)PrefabUtility.InstantiatePrefab(a.Vacuum)).transform.position = new Vector3(-4.0f, 0.05f, 3.5f);
            ((GameObject)PrefabUtility.InstantiatePrefab(a.Magnet)).transform.position = new Vector3(1.5f, 0.05f, -4.2f);
            ((GameObject)PrefabUtility.InstantiatePrefab(a.Trolley)).transform.position = new Vector3(-6.2f, 0.06f, -3.2f);

            AddPointLight("O03_Light", decor, new Vector3(0f, 4.5f, 0f), BorrowedBodyPalette.PendantWarm, 22f, 20f);
            AddSpawn("Spawn_FromA01", new Vector3(-7.4f, 1.35f, 4.0f), 135f, true);
            AddPortal(puzzles, "Portal_ToA01", new Vector3(-8.4f, 1.5f, 5.2f), new Vector3(2.2f, 3.0f, 1.4f), "A01_CatalogHall", "FromO03");

            AttachRig(a, router, new Vector3(-7.4f, 1.35f, 4.0f), new Bounds(Vector3.zero, new Vector3(18f, 10f, 12f)));
            EditorSceneManager.SaveScene(scene, O03Path);
        }

        private static Scene CreateScene(Assets a, Color keyColor, float keyIntensity, out InputRouter router, out Transform arch, out Transform decor, out Transform puzzles)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sun = new GameObject("Directional Light").AddComponent<Light>();
            sun.type = LightType.Directional; sun.color = keyColor; sun.intensity = keyIntensity; sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(46f, -30f, 0f);
            ArchiveSceneryBuilder.ConfigureAtmosphereAndVolume(a.Vol);
            var v = new GameObject("Global Volume").AddComponent<Volume>(); v.isGlobal = true; v.sharedProfile = a.Vol;
            router = new GameObject("InputRouter").AddComponent<InputRouter>();
            new GameObject("SurfaceFoleyRouter").AddComponent<SurfaceFoleyRouter>().Configure(a.SoundBus);
            var env = new GameObject("Environment").transform;
            arch = new GameObject("Architecture").transform; arch.SetParent(env, false);
            decor = new GameObject("Decor").transform; decor.SetParent(env, false);
            puzzles = new GameObject("Puzzles").transform; puzzles.SetParent(env, false);
            return scene;
        }

        private static void AttachRig(Assets a, InputRouter router, Vector3 spawnPos, Bounds bounds)
        {
            var spirit = ((GameObject)PrefabUtility.InstantiatePrefab(a.Spirit)).GetComponent<SpiritController>();
            spirit.transform.position = spawnPos;
            var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>(); cam.fieldOfView = 62f;
            camGo.AddComponent<AudioListener>(); camGo.AddComponent<CinemachineBrain>();
            camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            var proxy = new GameObject("CameraAnchorProxy").transform; proxy.position = spirit.CameraAnchor.position;
            var vcamGo = new GameObject("PlayerCinemachineCamera");
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            vcamGo.AddComponent<CinemachineOrbitalFollow>().Radius = a.SpiritCam.orbitRadius;
            vcamGo.AddComponent<CinemachineRotationComposer>();
            vcamGo.AddComponent<CinemachineDeoccluder>().CollideAgainst = PhysicsLayers.CameraObstacleMask;
            vcamGo.AddComponent<CameraWallGuardExtension>().Configure(PhysicsLayers.CameraObstacleMask, 0.30f, 0.14f);
            var dir = new GameObject("CameraDirector").AddComponent<CameraDirector>();
            dir.ConfigureReferences(vcam, router, a.Acc, proxy);
            var dirSo = new SerializedObject(dir);
            dirSo.FindProperty("initialTarget").objectReferenceValue = spirit.CameraAnchor;
            dirSo.FindProperty("initialProfile").objectReferenceValue = a.SpiritCam;
            dirSo.ApplyModifiedPropertiesWithoutUndo();
            var spSo = new SerializedObject(spirit);
            spSo.FindProperty("inputRouter").objectReferenceValue = router;
            spSo.FindProperty("cameraReference").objectReferenceValue = cam.transform;
            spSo.ApplyModifiedPropertiesWithoutUndo();
            var possGo = new GameObject("PossessionSystem");
            var sel = possGo.AddComponent<TargetSelector>();
            var ex = possGo.AddComponent<SafeExitSolver>(); ex.SetPlayableBounds(bounds, true);
            var mgr = possGo.AddComponent<PossessionManager>();
            mgr.ConfigureReferences(spirit, dir, a.SpiritCam, router, sel, ex);
            var reset = new GameObject("RoomResetController").AddComponent<RoomResetController>();
            reset.ConfigureReferences(mgr, router);
            new GameObject("SceneEntrySpawnApplier").AddComponent<SceneEntrySpawnApplier>().Configure(spirit, proxy);
            var hud = new GameObject("HUD"); hud.AddComponent<UIDocument>().panelSettings = a.Panel;
            var hSo = new SerializedObject(hud.AddComponent<PossessionHudController>());
            hSo.FindProperty("possessionManager").objectReferenceValue = mgr;
            hSo.FindProperty("inputRouter").objectReferenceValue = router;
            hSo.FindProperty("roomResetController").objectReferenceValue = reset;
            hSo.FindProperty("showObjectiveChecklist").boolValue = false;
            hSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddSpawn(string name, Vector3 pos, float yaw, bool isDefault)
        {
            var go = new GameObject(name);
            go.transform.position = pos; go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.AddComponent<SceneSpawnPoint>().Configure(name.Replace("Spawn_", ""), isDefault);
        }

        private static void AddPortal(Transform parent, string name, Vector3 pos, Vector3 size, string targetScene, string targetSpawn,
            string requiredFlag = "", PressurePlate plate = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false); go.transform.position = pos;
            var col = go.AddComponent<BoxCollider>(); col.isTrigger = true; col.size = size;
            go.AddComponent<ScenePortalTrigger>().Configure(targetScene, targetSpawn, null, null, 1.2f, true, false, "", requiredFlag, plate);
        }

        private static GameObject PlacePrefab(GameObject prefab, string name, Transform parent, Vector3 pos, float yaw)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name; go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return go;
        }

        private static GameObject AddSolidBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, int layer, SurfaceType surface)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; go.layer = layer;
            go.transform.SetParent(parent, false); go.transform.localPosition = pos; go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            go.AddComponent<SurfaceTag>().SetSurface(surface);
            return go;
        }

        private static GameObject AddDecorBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; go.transform.SetParent(parent, false); go.transform.localPosition = pos; go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static Light AddPointLight(string name, Transform parent, Vector3 pos, Color color, float intensity, float range)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(parent, false); l.transform.localPosition = pos;
            l.type = LightType.Point; l.color = color; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
            return l;
        }
    }
}
