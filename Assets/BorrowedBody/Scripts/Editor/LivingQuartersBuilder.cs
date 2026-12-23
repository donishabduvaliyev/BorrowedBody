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
    /// Builds all 4 Milestone D Living Quarters scenes:
    /// L01_ResidentialHallway, L02_Apartment204 (Echo #2, exact Continuity Correction #4),
    /// L03_HousekeepingSuite (45 kg Trolley dumbwaiter alt route), and
    /// L04_Conservatory (Echo #3, louver + daylight mirror climax + R00 shortcut + Floor 3 unlock).
    /// Zero premature "Claire" text anywhere in L01-L04.
    /// </summary>
    public static class LivingQuartersBuilder
    {
        private const string RootDir = "Assets/BorrowedBody";
        private const string RegionsDir = RootDir + "/Scenes/Regions";
        private const string MaterialsDir = RootDir + "/Art/Materials";
        private const string PrefabsPlayerDir = RootDir + "/Prefabs/Player";
        private const string PrefabsPossessDir = RootDir + "/Prefabs/PossessableObjects";
        private const string SettingsDir = RootDir + "/ScriptableObjects/GameSettings";
        private const string EventChannelsDir = RootDir + "/ScriptableObjects/EventChannels";
        private const string CameraProfilesDir = RootDir + "/ScriptableObjects/CameraProfiles";

        public const string L01Path = RegionsDir + "/L01_ResidentialHallway.unity";
        public const string L02Path = RegionsDir + "/L02_Apartment204.unity";
        public const string L03Path = RegionsDir + "/L03_HousekeepingSuite.unity";
        public const string L04Path = RegionsDir + "/L04_Conservatory.unity";

        private struct Assets
        {
            public SoundBus SoundBus;
            public AccessibilitySettings Acc;
            public CameraProfile SpiritCam;
            public VolumeProfile Vol;
            public PanelSettings Panel;
            public GameObject Spirit;
            public GameObject Chair;
            public GameObject Vacuum;
            public GameObject Lamp;
            public GameObject Magnet;
            public GameObject Trolley;
            public MaintenanceMaterialSet Maint;
            public LobbyMaterialSet Lobby;
            public LobbyPrefabSet LobbyPrefabs;
            public MaintenancePrefabSet MaintPrefabs;
        }

        [MenuItem("BorrowedBody/Build Milestone D Living Quarters")]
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
                Vacuum = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPossessDir + "/VacuumCleaner.prefab"),
                Lamp = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPossessDir + "/UVLamp.prefab"),
                Magnet = MilestoneC0PrototypesBuilder.EnsureMagnetPrefab(lobbyMat.Maint, lobbyMat),
                Trolley = MilestoneC0PrototypesBuilder.EnsureTrolleyPrefab(lobbyMat.Maint),
                Maint = lobbyMat.Maint,
                Lobby = lobbyMat,
                LobbyPrefabs = LobbyPrefabLibrary.EnsureAllPrefabs(soundBus, lobbyMat),
                MaintPrefabs = MaintenancePrefabLibrary.EnsureAllPrefabs(soundBus, lobbyMat.Maint)
            };

            BuildL01(a);
            BuildL02(a);
            BuildL03(a);
            BuildL04(a);

            LobbySceneBuilder.UpdateBootstrapAndBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[LivingQuartersBuilder] Built L01, L02, L03, and L04 successfully.");
        }

        // === L01: Residential Hallway & Mail Alcove ===
        private static void BuildL01(Assets a)
        {
            var m = a.Maint;
            Scene scene = CreateScene(a, BorrowedBodyPalette.PendantWarm, 0.85f, out InputRouter router, out Transform arch, out Transform decor, out Transform puzzles);

            AddSolidBox("Floor_L01", arch, new Vector3(0f, -0.5f, 0f), new Vector3(22.4f, 1f, 10.4f), m.TimberDark, PhysicsLayers.Walkable, SurfaceType.Wood);
            AddDecorBox("Carpet_Runner", decor, new Vector3(0f, 0.015f, 0f), new Vector3(20.6f, 0.02f, 2.8f), a.Lobby.ArchiveCloth);
            AddSolidBox("Ceiling_L01", arch, new Vector3(0f, 4.0f, 0f), new Vector3(22.6f, 0.4f, 10.6f), m.Ceiling, PhysicsLayers.CameraBlocker, SurfaceType.Concrete);
            AddSolidBox("Wall_S", arch, new Vector3(0f, 1.9f, -5.2f), new Vector3(22.8f, 3.8f, 0.4f), a.Lobby.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_N", arch, new Vector3(0f, 1.9f, 5.2f), new Vector3(22.8f, 3.8f, 0.4f), a.Lobby.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_W", arch, new Vector3(-11.2f, 1.9f, 0f), new Vector3(0.4f, 3.8f, 10.8f), a.Lobby.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_E", arch, new Vector3(11.2f, 1.9f, 0f), new Vector3(0.4f, 3.8f, 10.8f), a.Lobby.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);

            // Apt 204 door visual + Hollis tag + Spirit Transom (ThinBarrier)
            AddDecorBox("Door_202", decor, new Vector3(-6.0f, 1.35f, 4.95f), new Vector3(1.5f, 2.7f, 0.14f), m.Timber);
            AddDecorBox("Door_204", decor, new Vector3(-1.5f, 1.35f, 4.95f), new Vector3(1.6f, 2.7f, 0.14f), m.TimberDark);
            AddDecorBox("Tag_204_Surveyor", decor, new Vector3(-1.5f, 1.95f, 4.86f), new Vector3(0.42f, 0.14f, 0.02f), m.Paper);
            AddSolidBox("Transom_204_ThinBarrier", arch, new Vector3(-1.5f, 3.1f, 4.95f), new Vector3(1.6f, 0.65f, 0.12f), a.Lobby.SkylightGlass, PhysicsLayers.ThinBarrier, SurfaceType.Metal).GetComponent<MeshRenderer>().enabled = false;
            AddDecorBox("Door_L03_Housekeeping", decor, new Vector3(4.2f, 1.35f, -4.95f), new Vector3(1.6f, 2.7f, 0.14f), m.Olive);
            AddDecorBox("Door_L04_Stairs", decor, new Vector3(10.9f, 1.5f, 0f), new Vector3(0.16f, 3.0f, 2.2f), m.Iron);

            PlacePrefab(a.LobbyPrefabs.MailCubbies, "L01_MailAlcove", decor, new Vector3(-6.2f, 0f, -4.7f), 0f);
            PlacePrefab(a.LobbyPrefabs.Bench, "L01_Bench", decor, new Vector3(0.2f, 0f, -4.5f), 0f);
            PlacePrefab(a.LobbyPrefabs.MovingStack, "L01_Boxes", decor, new Vector3(6.8f, 0f, 3.8f), -18f);
            var chair = (GameObject)PrefabUtility.InstantiatePrefab(a.Chair);
            chair.name = "OfficeChair_L01";
            chair.transform.position = new Vector3(-3.8f, 0.05f, -1.8f);

            AddPointLight("L01_Light_W", decor, new Vector3(-6.0f, 3.2f, 0f), BorrowedBodyPalette.PendantWarm, 14f, 13f);
            AddPointLight("L01_Light_E", decor, new Vector3(5.0f, 3.2f, 0f), BorrowedBodyPalette.WindowCool, 14f, 13f);

            AddSpawn("Spawn_FromLobby", new Vector3(-8.5f, 1.35f, 0f), 90f, true);
            AddSpawn("Spawn_FromL02", new Vector3(-1.5f, 1.35f, 2.4f), 180f, false);
            AddSpawn("Spawn_FromL03", new Vector3(4.2f, 1.35f, -2.4f), 0f, false);
            AddSpawn("Spawn_FromL04", new Vector3(8.0f, 1.35f, 0f), -90f, false);

            AddPortal(puzzles, "Portal_ToLobby", new Vector3(-10.3f, 1.5f, 0f), new Vector3(1.2f, 3.0f, 3.4f), "R00_GrandLobby", "FromLivingQuarters");
            AddPortal(puzzles, "Portal_ToL02", new Vector3(-1.5f, 1.5f, 4.3f), new Vector3(2.4f, 3.0f, 1.0f), "L02_Apartment204", "FromL01");
            AddPortal(puzzles, "Portal_ToL03", new Vector3(4.2f, 1.5f, -4.3f), new Vector3(2.4f, 3.0f, 1.0f), "L03_HousekeepingSuite", "FromL01");
            AddPortal(puzzles, "Portal_ToL04_Stairs", new Vector3(10.0f, 1.5f, 0f), new Vector3(1.2f, 3.0f, 2.8f), "L04_Conservatory", "FromL01Stairs",
                requiredFlag: WorldProgressFlags.Floor2StairsUnlocked);

            AttachRigAndAtmosphere(a, router, new Vector3(-8.5f, 1.35f, 0f), new Bounds(Vector3.zero, new Vector3(22f, 8f, 10f)));
            EditorSceneManager.SaveScene(scene, L01Path);
        }

        // === L02: Apartment 204 (Exact Continuity Correction #4 — Through-Glass Magnet Rails + Echo #2) ===
        private static void BuildL02(Assets a)
        {
            var m = a.Maint;
            Scene scene = CreateScene(a, BorrowedBodyPalette.PendantWarm, 0.80f, out InputRouter router, out Transform arch, out Transform decor, out Transform puzzles);

            AddSolidBox("Floor_L02", arch, new Vector3(0f, -0.5f, 0f), new Vector3(15.4f, 1f, 13.4f), m.Timber, PhysicsLayers.Walkable, SurfaceType.Wood);
            AddSolidBox("Ceiling_L02", arch, new Vector3(0f, 3.8f, 0f), new Vector3(15.6f, 0.4f, 13.6f), m.Ceiling, PhysicsLayers.CameraBlocker, SurfaceType.Concrete);
            AddSolidBox("Wall_S", arch, new Vector3(0f, 1.8f, -6.7f), new Vector3(15.8f, 3.6f, 0.4f), a.Lobby.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_N", arch, new Vector3(0f, 1.8f, 6.7f), new Vector3(15.8f, 3.6f, 0.4f), a.Lobby.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_W", arch, new Vector3(-7.7f, 1.8f, 0f), new Vector3(0.4f, 3.6f, 13.8f), a.Lobby.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_E", arch, new Vector3(7.7f, 1.8f, 0f), new Vector3(0.4f, 3.6f, 13.8f), a.Lobby.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);

            // Partition at x = 0: South-center doorway z in [-3.1, -1.3], Clear Mullioned Glass z in [-0.8, 3.2] (transparent to Magnet dipole!)
            AddSolidBox("Part_S", arch, new Vector3(0f, 1.8f, -4.9f), new Vector3(0.26f, 3.6f, 3.6f), a.Lobby.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Part_N", arch, new Vector3(0f, 1.8f, 4.95f), new Vector3(0.26f, 3.6f, 3.5f), a.Lobby.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Part_Lintel", arch, new Vector3(0f, 3.15f, -2.2f), new Vector3(0.26f, 0.9f, 1.8f), a.Lobby.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Part_GlassWall", arch, new Vector3(0f, 1.8f, 1.2f), new Vector3(0.14f, 3.6f, 4.0f), a.Lobby.SkylightGlass, PhysicsLayers.Walkable, SurfaceType.Tile);
            for (int i = 0; i < 4; i++)
                AddDecorBox($"GlassMullion_{i}", decor, new Vector3(0f, 1.8f, -0.3f + i * 1.0f), new Vector3(0.18f, 3.6f, 0.08f), m.TimberDark);

            // Study Door (swings inward WEST into Study)
            var doorPivot = new GameObject("L02_StudyDoor").transform;
            doorPivot.SetParent(puzzles, false);
            doorPivot.localPosition = new Vector3(0f, 0f, -3.1f);
            var doorLeaf = AddSolidBox("StudyDoor_Leaf", doorPivot, new Vector3(0f, 1.35f, 0.9f), new Vector3(0.16f, 2.7f, 1.78f), m.TimberDark, PhysicsLayers.Walkable, SurfaceType.Wood);

            // MagneticRailBody #1: Inner Steel Deadbolt on West jamb
            var boltGo = AddSolidBox("L02_DeadboltRail", puzzles, new Vector3(-0.32f, 1.25f, -1.6f), new Vector3(0.18f, 0.22f, 0.72f), m.Brass, PhysicsLayers.Default, SurfaceType.Metal);
            boltGo.AddComponent<Rigidbody>().isKinematic = true;
            var boltRail = boltGo.AddComponent<MagneticRailBody>();
            boltRail.Configure(Vector3.forward, 0f, 0.9f, 0f, 8f, 4.5f, 1.6f, 1.4f, false);

            // MagneticRailBody #2: Wheeled Steel Filing Cabinet blocking inward door arc
            var cabGo = AddSolidBox("L02_FilingCabinetRail", puzzles, new Vector3(-1.25f, 0.75f, -2.2f), new Vector3(0.85f, 1.5f, 0.92f), m.Olive, PhysicsLayers.Default, SurfaceType.Metal);
            cabGo.AddComponent<Rigidbody>().isKinematic = true;
            var cabRail = cabGo.AddComponent<MagneticRailBody>();
            cabRail.Configure(Vector3.forward, 0f, 2.4f, 0f, 16f, 4.5f, 1.6f, 1.4f, false);

            var studyDoorCtrl = new GameObject("L02_StudyDoorController").AddComponent<DualRailDoorController>();
            studyDoorCtrl.transform.SetParent(puzzles, false);
            studyDoorCtrl.Configure(new[] { boltRail, cabRail }, doorPivot, new Vector3(0f, -92f, 0f), doorLeaf.GetComponent<Collider>(),
                WorldProgressFlags.L02StudyUnbarred, WorldProgressFlags.Floor2StairsUnlocked);

            // NW Corner: Padlocked Rear Fire-Service Exit (exact Continuity Correction #4)
            AddSolidBox("L02_RearFireExit", arch, new Vector3(-7.35f, 1.35f, 4.8f), new Vector3(0.24f, 2.7f, 1.5f), m.Iron, PhysicsLayers.Walkable, SurfaceType.Metal);
            AddDecorBox("RearExit_Padlock", decor, new Vector3(-7.18f, 1.25f, 4.8f), new Vector3(0.14f, 0.24f, 0.18f), m.Brass);

            // Study storytelling props (NO Claire name, unlabeled seaside house watercolor, empty coat peg + scarf!)
            PlacePrefab(a.MaintPrefabs.Workbench, "L02_DraftingDesk", decor, new Vector3(-4.8f, 0f, 2.2f), 90f);
            AddDecorBox("L02_UnpackedSuitcase", decor, new Vector3(-5.2f, 0.22f, -2.4f), new Vector3(0.82f, 0.36f, 0.54f), a.Lobby.ArchiveCloth);
            AddDecorBox("L02_SeasidePhotoFrame", decor, new Vector3(-7.42f, 1.8f, 1.2f), new Vector3(0.06f, 0.72f, 0.96f), a.Lobby.SkylightGlass);
            AddDecorBox("L02_EmptyCoatPeg", decor, new Vector3(-3.6f, 1.65f, -6.4f), new Vector3(0.9f, 0.12f, 0.10f), m.TimberDark);
            AddDecorBox("L02_Scarf", decor, new Vector3(-3.4f, 1.35f, -6.34f), new Vector3(0.18f, 0.58f, 0.08f), m.HazardAmber);

            // Echo #2 (Answering machine cassette — gated by Study door unbarring!)
            var echoGlow = AddDecorBox("Echo2_Shimmer", decor, new Vector3(-4.8f, 1.22f, 2.2f), new Vector3(0.22f, 0.14f, 0.22f), a.Lobby.SkylightGlass);
            var echoLight = AddPointLight("Echo2_Light", decor, new Vector3(-4.8f, 1.55f, 2.2f), BorrowedBodyPalette.AccentAmber, 4f, 7f);
            var echoGo = new GameObject("L02_Echo2_Apt204");
            echoGo.transform.SetParent(puzzles, false);
            echoGo.transform.position = new Vector3(-4.4f, 1.0f, 2.0f);
            var echoCol = echoGo.AddComponent<BoxCollider>(); echoCol.isTrigger = true; echoCol.size = new Vector3(2.8f, 2.2f, 2.8f);
            var echo2 = echoGo.AddComponent<MemoryEchoTrigger>();
            echo2.Configure(WorldProgressFlags.Echo2Apt204, "Echo #2 — Answering Machine", 3.5f, true, null, echoLight, echoGlow.GetComponent<Renderer>(), null);
            echo2.SetPrerequisiteGates(studyDoorCtrl, null);

            // East Living Room: Electromagnet + magnetic nails bench + moving stacks
            var magnet = (GameObject)PrefabUtility.InstantiatePrefab(a.Magnet);
            magnet.name = "Electromagnet_L02";
            magnet.transform.position = new Vector3(2.2f, 0.05f, -0.8f);
            PlacePrefab(a.LobbyPrefabs.MovingStack, "L02_LivingBoxes", decor, new Vector3(5.6f, 0f, 3.8f), 14f);

            AddPointLight("L02_Light_Living", decor, new Vector3(3.6f, 3.0f, 0f), BorrowedBodyPalette.PendantWarm, 15f, 12f);
            AddPointLight("L02_Light_Study", decor, new Vector3(-4.2f, 3.0f, 0f), BorrowedBodyPalette.WindowCool, 14f, 12f);

            AddSpawn("Spawn_FromL01", new Vector3(5.4f, 1.35f, -4.2f), -90f, true);
            AddPortal(puzzles, "Portal_ToL01", new Vector3(6.8f, 1.5f, -5.6f), new Vector3(2.2f, 3.0f, 1.4f), "L01_ResidentialHallway", "FromL02");

            AttachRigAndAtmosphere(a, router, new Vector3(5.4f, 1.35f, -4.2f), new Bounds(Vector3.zero, new Vector3(15f, 8f, 13f)));
            EditorSceneManager.SaveScene(scene, L02Path);
        }

        // === L03: Housekeeping & Linen Suite (Full-Depth Optional Alt Route — Trolley 45 kg Dumbwaiter) ===
        private static void BuildL03(Assets a)
        {
            var m = a.Maint;
            Scene scene = CreateScene(a, BorrowedBodyPalette.KeyLightWarm, 0.90f, out InputRouter router, out Transform arch, out Transform decor, out Transform puzzles);

            AddSolidBox("Floor_Lower", arch, new Vector3(0f, -0.5f, -1.5f), new Vector3(16.4f, 1f, 11.4f), m.Floor, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Floor_Dock", arch, new Vector3(0f, 0.25f, 5.2f), new Vector3(16.4f, 1f, 4.4f), m.Steel, PhysicsLayers.Walkable, SurfaceType.Metal);
            var ramp = AddSolidBox("L03_LoadingRamp", arch, new Vector3(0f, 0.275f, 0.85f), new Vector3(3.6f, 0.20f, 4.6f), m.Timber, PhysicsLayers.Walkable, SurfaceType.Wood);
            ramp.transform.localRotation = Quaternion.Euler(-10f, 0f, 0f);
            AddSolidBox("Ceiling_L03", arch, new Vector3(0f, 4.2f, 0f), new Vector3(16.6f, 0.4f, 14.6f), m.Ceiling, PhysicsLayers.CameraBlocker, SurfaceType.Concrete);
            AddSolidBox("Wall_S", arch, new Vector3(0f, 2.0f, -7.2f), new Vector3(16.8f, 4.0f, 0.4f), a.Lobby.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_N", arch, new Vector3(0f, 2.0f, 7.2f), new Vector3(16.8f, 4.0f, 0.4f), a.Lobby.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_W", arch, new Vector3(-8.2f, 2.0f, 0f), new Vector3(0.4f, 4.0f, 14.8f), a.Lobby.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_E", arch, new Vector3(8.2f, 2.0f, 0f), new Vector3(0.4f, 4.0f, 14.8f), a.Lobby.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);

            var trolley = (GameObject)PrefabUtility.InstantiatePrefab(a.Trolley);
            trolley.name = "UtilityTrolley_L03";
            trolley.transform.position = new Vector3(0f, 0.06f, -3.0f);
            var vac = (GameObject)PrefabUtility.InstantiatePrefab(a.Vacuum);
            vac.name = "VacuumCleaner_L03";
            vac.transform.position = new Vector3(4.6f, 0.05f, -0.5f);

            // Seat all 3 x 18 kg cast-iron weights inside UtilityTrolley_L03's cargo tray (matches Proto_P3_TrolleyCargo).
            for (int i = 0; i < 3; i++)
            {
                var w = AddSolidBox($"L03_IronWeight_{i}", puzzles, new Vector3((i - 1) * 0.42f, 0.72f, -3.0f), new Vector3(0.36f, 0.36f, 0.36f), m.Iron, PhysicsLayers.DynamicProp, SurfaceType.Metal);
                var rb = w.AddComponent<Rigidbody>();
                rb.mass = 18f;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                w.AddComponent<ResettableProp>().Configure($"l03_weight_{i}", false, -2f);
            }

            // Red-stained linen rag visual prop (innocent surface reading until A03)
            AddDecorBox("L03_LaundryBasket", decor, new Vector3(-6.2f, 0.35f, 0.8f), new Vector3(0.95f, 0.7f, 0.72f), m.Timber);
            AddDecorBox("L03_StainedRag", decor, new Vector3(-6.2f, 0.72f, 0.8f), new Vector3(0.42f, 0.05f, 0.36f), m.RedTool);

            // 45 kg Dumbwaiter Scale Platform (visible pad + indicator beacon)
            var scalePad = AddDecorBox("ScalePad_Visual", decor, new Vector3(0f, 0.78f, 5.2f), new Vector3(3.2f, 0.08f, 3.2f), m.Brass);
            var scaleLed = AddDecorBox("Scale_LED", decor, new Vector3(0f, 2.0f, 6.85f), new Vector3(0.8f, 0.36f, 0.16f), m.HazardAmber);
            var scaleGo = new GameObject("L03_DumbwaiterScale");
            scaleGo.transform.SetParent(puzzles, false);
            scaleGo.transform.position = new Vector3(0f, 1.35f, 5.2f);
            var sc = scaleGo.AddComponent<BoxCollider>(); sc.isTrigger = true; sc.size = new Vector3(3.4f, 1.4f, 3.4f);
            var dumbwaiterPlate = scaleGo.AddComponent<PressurePlate>();
            dumbwaiterPlate.Configure(45f, 0.25f, scalePad.transform, scaleLed.GetComponent<Renderer>(), latch: true, powerGated: false);
            new GameObject("L03_ProgressBridge").AddComponent<ProgressFlagBridge>()
                .ConfigurePlate(dumbwaiterPlate, WorldProgressFlags.L03DumbwaiterActivated, WorldProgressFlags.ShortcutL03L04);

            // Visible architectural frames/doors for all 3 L03 exits
            AddDecorBox("DumbwaiterFrame_L", decor, new Vector3(-5.35f, 1.95f, 6.95f), new Vector3(0.24f, 2.5f, 0.28f), m.Steel);
            AddDecorBox("DumbwaiterFrame_R", decor, new Vector3(-3.05f, 1.95f, 6.95f), new Vector3(0.24f, 2.5f, 0.28f), m.Steel);
            AddDecorBox("DumbwaiterFrame_Header", decor, new Vector3(-4.2f, 3.2f, 6.95f), new Vector3(2.54f, 0.24f, 0.30f), m.Brass);
            AddDecorBox("Door_L03_ToL01", decor, new Vector3(6.6f, 1.35f, -6.95f), new Vector3(1.8f, 2.7f, 0.18f), m.Olive);
            AddDecorBox("ChuteFrame_L03_L", decor, new Vector3(-7.75f, 1.35f, -6.95f), new Vector3(0.24f, 2.7f, 0.28f), m.Steel);
            AddDecorBox("ChuteFrame_L03_R", decor, new Vector3(-5.45f, 1.35f, -6.95f), new Vector3(0.24f, 2.7f, 0.28f), m.Steel);
            AddDecorBox("ChuteFrame_L03_Header", decor, new Vector3(-6.6f, 2.7f, -6.95f), new Vector3(2.54f, 0.24f, 0.30f), m.Brass);

            AddPointLight("L03_Light", decor, new Vector3(0f, 3.6f, 0f), BorrowedBodyPalette.PendantWarm, 20f, 18f);

            AddSpawn("Spawn_FromL01", new Vector3(5.2f, 1.35f, -5.0f), -45f, true);
            AddSpawn("Spawn_FromM02Chute", new Vector3(-5.2f, 1.35f, -4.6f), 45f, false);

            AddPortal(puzzles, "Portal_ToL01", new Vector3(6.6f, 1.5f, -6.2f), new Vector3(2.4f, 3.0f, 1.4f), "L01_ResidentialHallway", "FromL03");
            AddPortal(puzzles, "Portal_ToM02", new Vector3(-6.6f, 1.5f, -5.8f), new Vector3(2.4f, 3.0f, 1.4f), "M02_ServicePassage", "FromL03");
            AddPortal(puzzles, "Portal_ToL04_Dumbwaiter", new Vector3(-4.2f, 2.0f, 5.8f), new Vector3(2.4f, 3.0f, 1.4f),
                "L04_Conservatory", "FromL03Dumbwaiter", plate: dumbwaiterPlate);

            AttachRigAndAtmosphere(a, router, new Vector3(5.2f, 1.35f, -5.0f), new Bounds(Vector3.zero, new Vector3(16f, 9f, 14f)));
            EditorSceneManager.SaveScene(scene, L03Path);
        }

        // === L04: The Conservatory & Lounge (Region 2 Climax — Echo #3 + Daylight Mirror + R00 Shortcut) ===
        private static void BuildL04(Assets a)
        {
            var m = a.Maint;
            Scene scene = CreateScene(a, BorrowedBodyPalette.WindowCool, 0.90f, out InputRouter router, out Transform arch, out Transform decor, out Transform puzzles);

            AddSolidBox("Floor_L04", arch, new Vector3(0f, -0.5f, 0f), new Vector3(22.4f, 1f, 18.4f), a.Lobby.MarbleTile, PhysicsLayers.Walkable, SurfaceType.Tile);
            AddDecorBox("Compass_Ring", decor, new Vector3(0f, 0.015f, 0f), new Vector3(3.2f, 0.02f, 3.2f), m.Brass);
            AddSolidBox("Skylight_Dome", arch, new Vector3(0f, 7.6f, 0f), new Vector3(22.6f, 0.3f, 18.6f), a.Lobby.SkylightGlass, PhysicsLayers.CameraBlocker, SurfaceType.Tile);
            AddSolidBox("Wall_S", arch, new Vector3(0f, 3.8f, -9.2f), new Vector3(22.8f, 7.6f, 0.4f), a.Lobby.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_N", arch, new Vector3(0f, 3.8f, 9.2f), new Vector3(22.8f, 7.6f, 0.4f), a.Lobby.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_W", arch, new Vector3(-11.2f, 3.8f, 0f), new Vector3(0.4f, 7.6f, 18.8f), a.Lobby.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_E", arch, new Vector3(11.2f, 3.8f, 0f), new Vector3(0.4f, 7.6f, 18.8f), a.Lobby.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);

            // Stage 1: 2 vertical MagneticRailBody skylight louvers
            var louver1 = AddSolidBox("L04_Louver_1", puzzles, new Vector3(8.0f, 1.8f, -1.0f), new Vector3(0.45f, 1.8f, 1.4f), m.Iron, PhysicsLayers.Default, SurfaceType.Metal);
            louver1.AddComponent<Rigidbody>().isKinematic = true;
            var lr1 = louver1.AddComponent<MagneticRailBody>();
            lr1.Configure(Vector3.down, 0f, 1.4f, 0f, 12f, 4.5f, 1.6f, 1.4f, false);

            var louver2 = AddSolidBox("L04_Louver_2", puzzles, new Vector3(8.0f, 1.8f, 2.2f), new Vector3(0.45f, 1.8f, 1.4f), m.Iron, PhysicsLayers.Default, SurfaceType.Metal);
            louver2.AddComponent<Rigidbody>().isKinematic = true;
            var lr2 = louver2.AddComponent<MagneticRailBody>();
            lr2.Configure(Vector3.down, 0f, 1.4f, 0f, 12f, 4.5f, 1.6f, 1.4f, false);

            // Stage 2: Heavy Mirror Pedestal + Sunlight Beam Reflector
            var mirrorGo = AddSolidBox("L04_MirrorPedestal", puzzles, new Vector3(0f, 0.9f, 0f), new Vector3(1.5f, 1.8f, 0.36f), m.Brass, PhysicsLayers.DynamicProp, SurfaceType.Metal);
            mirrorGo.AddComponent<Rigidbody>();
            var mirrorFace = new GameObject("MirrorFace").transform;
            mirrorFace.SetParent(mirrorGo.transform, false);
            mirrorFace.localPosition = new Vector3(0f, 0.1f, 0.2f);
            var mirror = mirrorGo.AddComponent<MirrorPedestal>();
            mirror.Configure(mirrorFace, 35f);

            var skyOrigin = new GameObject("L04_SkylightOrigin").transform;
            skyOrigin.SetParent(puzzles, false);
            skyOrigin.position = new Vector3(2.5f, 6.8f, -1.2f);
            var receptor = new GameObject("L04_ThermalReceptor").transform;
            receptor.SetParent(puzzles, false);
            receptor.position = new Vector3(-4.2f, 1.4f, 6.8f);
            Vector3 idealNormal = ((skyOrigin.position - mirror.MirrorCenter).normalized + (receptor.position - mirror.MirrorCenter).normalized).normalized;
            mirrorFace.forward = Quaternion.Euler(0f, 28f, 0f) * idealNormal;
            var receptorLed = AddDecorBox("ReceptorLED", receptor, Vector3.zero, new Vector3(0.9f, 0.9f, 0.35f), m.HazardAmber);

            // Visible door frames for L04 exits
            AddDecorBox("Door_L04_ToL01", decor, new Vector3(0f, 1.5f, -8.95f), new Vector3(2.4f, 3.0f, 0.20f), m.Iron);
            AddDecorBox("Door_L04_ToL03", decor, new Vector3(-8.2f, 1.5f, -8.95f), new Vector3(2.0f, 3.0f, 0.20f), m.Olive);
            AddDecorBox("Door_L04_ToLobbyShortcut", decor, new Vector3(-10.95f, 1.5f, 4.8f), new Vector3(0.20f, 3.0f, 2.2f), m.Brass);

            var primaryBeam = AddDecorPrim("PrimaryBeam", puzzles, PrimitiveType.Cylinder, m.HazardAmber);
            var reflectedBeam = AddDecorPrim("ReflectedBeam", puzzles, PrimitiveType.Cylinder, m.WarmBulb);
            primaryBeam.transform.localScale = new Vector3(0.28f, 1f, 0.28f);
            reflectedBeam.transform.localScale = new Vector3(0.24f, 1f, 0.24f);

            var reflector = new GameObject("L04_SunlightReflector").AddComponent<SunlightBeamReflector>();
            reflector.transform.SetParent(puzzles, false);
            reflector.Configure(new[] { lr1, lr2 }, skyOrigin, (mirror.MirrorCenter - skyOrigin.position).normalized,
                mirror, receptor, primaryBeam.transform, reflectedBeam.transform, receptorLed.GetComponent<Renderer>(), 0.5f);
            new GameObject("L04_ProgressBridge").AddComponent<ProgressFlagBridge>()
                .ConfigureSunlight(reflector, WorldProgressFlags.L04ConservatoryAligned, WorldProgressFlags.ArchiveFloor3Unlocked, WorldProgressFlags.ShortcutL04R00);

            // Piano Bench + Hollis Dictaphone Echo #3
            AddDecorBox("L04_GrandPiano", decor, new Vector3(6.8f, 0.72f, 6.2f), new Vector3(2.4f, 1.44f, 1.8f), m.Iron);
            var echoGlow = AddDecorBox("Echo3_Shimmer", decor, new Vector3(5.6f, 1.15f, 5.2f), new Vector3(0.24f, 0.16f, 0.24f), a.Lobby.SkylightGlass);
            var echoLight = AddPointLight("Echo3_Light", decor, new Vector3(5.6f, 1.55f, 5.2f), BorrowedBodyPalette.AccentAmber, 4f, 7f);
            var echoGo = new GameObject("L04_Echo3_Conservatory");
            echoGo.transform.SetParent(puzzles, false);
            echoGo.transform.position = new Vector3(5.6f, 1.0f, 5.2f);
            var echoCol = echoGo.AddComponent<BoxCollider>(); echoCol.isTrigger = true; echoCol.size = new Vector3(2.8f, 2.2f, 2.8f);
            var echo3 = echoGo.AddComponent<MemoryEchoTrigger>();
            echo3.Configure(WorldProgressFlags.Echo3Conservatory, "Echo #3 — Hollis Dictaphone", 3.5f, true, null, echoLight, echoGlow.GetComponent<Renderer>(), null);
            echo3.SetPrerequisiteGates(null, reflector);

            // Freight Lift Facade (North center — opens in Milestone E)
            PlacePrefab(a.LobbyPrefabs.ElevatorFacade, "L04_ArchiveFreightLift", decor, new Vector3(0f, 0f, 8.75f), 0f);
            PlacePrefab(a.LobbyPrefabs.ParlorPalm, "L04_Palm_1", decor, new Vector3(-8.2f, 0f, 6.8f), 15f);
            PlacePrefab(a.LobbyPrefabs.ParlorPalm, "L04_Palm_2", decor, new Vector3(8.5f, 0f, -6.8f), 75f);

            var magnet = (GameObject)PrefabUtility.InstantiatePrefab(a.Magnet);
            magnet.name = "Electromagnet_L04";
            magnet.transform.position = new Vector3(6.8f, 0.05f, -2.5f);
            var trolley = (GameObject)PrefabUtility.InstantiatePrefab(a.Trolley);
            trolley.name = "UtilityTrolley_L04";
            trolley.transform.position = new Vector3(0f, 0.06f, -4.2f);
            var lamp = (GameObject)PrefabUtility.InstantiatePrefab(a.Lamp);
            lamp.name = "UVLamp_L04";
            lamp.transform.position = new Vector3(4.2f, 0.05f, 6.2f);

            AddPointLight("L04_DomeFill", decor, new Vector3(0f, 6.4f, 0f), BorrowedBodyPalette.WindowCool, 20f, 24f);

            AddSpawn("Spawn_FromL01Stairs", new Vector3(0f, 1.35f, -7.0f), 0f, true);
            AddSpawn("Spawn_FromL03Dumbwaiter", new Vector3(-6.5f, 1.35f, -6.5f), 45f, false);
            AddSpawn("Spawn_FromLobbyShortcut", new Vector3(-7.2f, 1.35f, 3.8f), 115f, false);
            AddSpawn("Spawn_FromA01", new Vector3(0f, 1.35f, 6.4f), 180f, false);

            AddPortal(puzzles, "Portal_ToL01", new Vector3(0f, 1.5f, -8.4f), new Vector3(3.4f, 3.0f, 1.2f), "L01_ResidentialHallway", "FromL04");
            AddPortal(puzzles, "Portal_ToL03", new Vector3(-8.2f, 1.5f, -7.8f), new Vector3(2.4f, 3.0f, 1.4f), "L03_HousekeepingSuite", "FromL01");
            AddPortal(puzzles, "Portal_ToLobby_Shortcut", new Vector3(-9.2f, 1.5f, 4.8f), new Vector3(2.0f, 3.0f, 2.2f),
                "R00_GrandLobby", "FromConservatory", incrementRevisit: true, revisitFlag: WorldProgressFlags.L04ConservatoryAligned,
                requiredFlag: WorldProgressFlags.ShortcutL04R00);
            AddPortal(puzzles, "Portal_ToA01_FreightLift", new Vector3(0f, 1.5f, 8.2f), new Vector3(3.4f, 3.0f, 1.4f),
                "A01_CatalogHall", "FromL04", requiredFlag: WorldProgressFlags.ArchiveFloor3Unlocked);

            AttachRigAndAtmosphere(a, router, new Vector3(0f, 1.35f, -7.0f), new Bounds(Vector3.zero, new Vector3(22f, 10f, 18f)));
            EditorSceneManager.SaveScene(scene, L04Path);
        }

        private static Scene CreateScene(Assets a, Color keyColor, float keyIntensity, out InputRouter router, out Transform arch, out Transform decor, out Transform puzzles)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sun = new GameObject("Directional Light").AddComponent<Light>();
            sun.type = LightType.Directional; sun.color = keyColor; sun.intensity = keyIntensity; sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(46f, -30f, 0f);
            ArchiveSceneryBuilder.ConfigureAtmosphereAndVolume(a.Vol);
            var v = new GameObject("Global Volume").AddComponent<Volume>();
            v.isGlobal = true; v.sharedProfile = a.Vol;
            router = new GameObject("InputRouter").AddComponent<InputRouter>();
            new GameObject("SurfaceFoleyRouter").AddComponent<SurfaceFoleyRouter>().Configure(a.SoundBus);
            var env = new GameObject("Environment").transform;
            arch = new GameObject("Architecture").transform; arch.SetParent(env, false);
            decor = new GameObject("Decor").transform; decor.SetParent(env, false);
            puzzles = new GameObject("Puzzles").transform; puzzles.SetParent(env, false);
            return scene;
        }

        private static void AttachRigAndAtmosphere(Assets a, InputRouter router, Vector3 spawnPos, Bounds bounds)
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

            var tracker = new GameObject("ObjectDisplacementTracker").AddComponent<ObjectDisplacementTracker>();
            new GameObject("AtmosphereDirector").AddComponent<AtmosphereDirector>().Configure(tracker, 14f);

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
            bool incrementRevisit = false, string revisitFlag = "", string requiredFlag = "", PressurePlate plate = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false); go.transform.position = pos;
            var col = go.AddComponent<BoxCollider>(); col.isTrigger = true; col.size = size;
            go.AddComponent<ScenePortalTrigger>().Configure(targetScene, targetSpawn, null, null, 1.2f, true, incrementRevisit, revisitFlag, requiredFlag, plate);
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

        private static GameObject AddDecorPrim(string name, Transform parent, PrimitiveType type, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name; go.transform.SetParent(parent, false);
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
