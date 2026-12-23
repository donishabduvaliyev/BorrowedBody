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
    /// Builds R00_GrandLobby.unity — Alder House's central hub, Spirit awakening space,
    /// inaccessible chained front entrance, and Reception Booth Office Chair puzzle opening
    /// the Basement Service Stairwell portal to MaintenanceWing_VerticalSlice.
    /// </summary>
    public static class LobbySceneBuilder
    {
        public const string RootDir = "Assets/BorrowedBody";
        public const string HubDir = RootDir + "/Scenes/Hub";
        public const string LobbyScenePath = HubDir + "/R00_GrandLobby.unity";
        public const string MaintScenePath = RootDir + "/Scenes/Regions/MaintenanceWing_VerticalSlice.unity";
        public const string BootstrapScenePath = RootDir + "/Scenes/Bootstrap/Bootstrap.unity";
        private const string MaterialsDir = RootDir + "/Art/Materials";
        private const string PrefabsPlayerDir = RootDir + "/Prefabs/Player";
        private const string PrefabsPossessDir = RootDir + "/Prefabs/PossessableObjects";
        private const string SettingsDir = RootDir + "/ScriptableObjects/GameSettings";
        private const string EventChannelsDir = RootDir + "/ScriptableObjects/EventChannels";
        private const string CameraProfilesDir = RootDir + "/ScriptableObjects/CameraProfiles";
        private const string Phase4ScenePath = RootDir + "/Scenes/TestScenes/Phase4_PuzzleRoom_Archive.unity";
        private const string Phase3ScenePath = RootDir + "/Scenes/TestScenes/Phase3_ObjectsTest.unity";
        private const string Phase2ScenePath = RootDir + "/Scenes/TestScenes/Phase2_PossessionTest.unity";
        private const string Phase1ScenePath = RootDir + "/Scenes/TestScenes/Phase1_TestRoom.unity";

        [MenuItem("BorrowedBody/Build R00 Grand Lobby")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(HubDir);
            EnsureLayerExists(PhysicsLayers.DynamicProp, "DynamicProp");
            PhysicsLayers.ApplyCollisionMatrixDefaults();

            var soundBus = AssetDatabase.LoadAssetAtPath<SoundBus>(EventChannelsDir + "/GlobalSoundBus.asset");
            if (soundBus == null)
            {
                soundBus = ScriptableObject.CreateInstance<SoundBus>();
                AssetDatabase.CreateAsset(soundBus, EventChannelsDir + "/GlobalSoundBus.asset");
            }

            var textures = ArchiveTextureGenerator.EnsureAllTextures();
            var lm = LobbyPrefabLibrary.EnsureMaterials(textures);
            var lp = LobbyPrefabLibrary.EnsureAllPrefabs(soundBus, lm);
            var mp = MaintenancePrefabLibrary.EnsureAllPrefabs(soundBus, lm.Maint);

            var accessibility = AssetDatabase.LoadAssetAtPath<AccessibilitySettings>(SettingsDir + "/DefaultAccessibilitySettings.asset");
            var spiritCamProfile = AssetDatabase.LoadAssetAtPath<CameraProfile>(CameraProfilesDir + "/SpiritCameraProfile.asset");
            var volumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(MaterialsDir + "/Phase1VolumeProfile.asset");
            var panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(SettingsDir + "/HUD_PanelSettings.asset");
            var spiritPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPlayerDir + "/Spirit.prefab");
            var chairPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPossessDir + "/OfficeChair.prefab");

            BuildLobbyScene(soundBus, accessibility, spiritCamProfile, volumeProfile, panelSettings, spiritPrefab, chairPrefab, lm, lp, mp);

            UpdateBootstrapAndBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[LobbySceneBuilder] Built R00_GrandLobby.unity successfully.");
        }

        private static void BuildLobbyScene(
            SoundBus soundBus,
            AccessibilitySettings accessibility,
            CameraProfile spiritCamProfile,
            VolumeProfile volumeProfile,
            PanelSettings panelSettings,
            GameObject spiritPrefab,
            GameObject chairPrefab,
            LobbyMaterialSet lm,
            LobbyPrefabSet lp,
            MaintenancePrefabSet mp)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var m = lm.Maint;

            // Single soft-shadowed directional key light + URP volume (Apple M1 60 FPS safe)
            var sunGo = new GameObject("Directional Light");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = BorrowedBodyPalette.WindowCool;
            sun.intensity = 0.85f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(52f, -24f, 0f);

            ArchiveSceneryBuilder.ConfigureAtmosphereAndVolume(volumeProfile);
            var volGo = new GameObject("Global Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = volumeProfile;

            var inputRouter = new GameObject("InputRouter").AddComponent<InputRouter>();
            new GameObject("SurfaceFoleyRouter").AddComponent<SurfaceFoleyRouter>().Configure(soundBus);

            var env = new GameObject("Environment").transform;
            var arch = CreateGroup("Architecture", env);
            var decor = CreateGroup("Decor", env);
            var puzzles = CreateGroup("Puzzles", env);

            // === FLOORS (22m x 20m main atrium + basement stairwell alcove) ===
            AddSolidBox("Floor_Atrium", arch, new Vector3(0f, -0.5f, 0f), new Vector3(22.4f, 1f, 20.4f), lm.MarbleTile, PhysicsLayers.Walkable, SurfaceType.Tile);
            AddSolidBox("Floor_ReceptionTimber", arch, new Vector3(-7.75f, -0.495f, -0.5f), new Vector3(6.5f, 1f, 10.0f), m.TimberDark, PhysicsLayers.Walkable, SurfaceType.Wood);
            AddDecorBox("Carpet_CentralRunner", decor, new Vector3(0f, 0.012f, 0f), new Vector3(3.4f, 0.02f, 18.6f), lm.ArchiveCloth);
            AddDecorBox("Carpet_TrimL", decor, new Vector3(-1.72f, 0.014f, 0f), new Vector3(0.08f, 0.022f, 18.6f), m.Brass);
            AddDecorBox("Carpet_TrimR", decor, new Vector3(1.72f, 0.014f, 0f), new Vector3(0.08f, 0.022f, 18.6f), m.Brass);

            // === OUTER SHELL WALLS (0.5m thick, ceiling height y = 8.6m) ===
            AddSolidBox("Wall_North", arch, new Vector3(0f, 4.3f, 10.2f), new Vector3(22.8f, 8.6f, 0.5f), lm.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_South", arch, new Vector3(0f, 4.3f, -10.2f), new Vector3(22.8f, 8.6f, 0.5f), lm.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_West", arch, new Vector3(-11.2f, 4.3f, 0f), new Vector3(0.5f, 8.6f, 20.8f), lm.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_East", arch, new Vector3(11.2f, 4.3f, 0f), new Vector3(0.5f, 8.6f, 20.8f), lm.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);

            // Wainscoting + Brass picture rail around main hall
            AddDecorBox("Wainscot_E", decor, new Vector3(10.92f, 0.72f, 0f), new Vector3(0.06f, 1.44f, 20.0f), m.TimberDark);
            AddDecorBox("Rail_E", decor, new Vector3(10.88f, 1.46f, 0f), new Vector3(0.10f, 0.08f, 20.0f), m.Brass);
            AddDecorBox("Wainscot_W", decor, new Vector3(-10.92f, 0.72f, 0f), new Vector3(0.06f, 1.44f, 20.0f), m.TimberDark);

            // Structural marble columns framing the skylight atrium
            float[] colX = { -4.4f, 4.4f };
            float[] colZ = { -5.4f, 4.6f };
            for (int ix = 0; ix < colX.Length; ix++)
            {
                for (int iz = 0; iz < colZ.Length; iz++)
                {
                    Vector3 cPos = new Vector3(colX[ix], 4.3f, colZ[iz]);
                    AddSolidBox($"Column_{ix}_{iz}", arch, cPos, new Vector3(0.68f, 8.6f, 0.68f), lm.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);
                    AddDecorBox($"ColBase_{ix}_{iz}", decor, new Vector3(colX[ix], 0.25f, colZ[iz]), new Vector3(0.86f, 0.50f, 0.86f), m.Iron);
                    AddDecorBox($"ColCap_{ix}_{iz}", decor, new Vector3(colX[ix], 8.20f, colZ[iz]), new Vector3(0.92f, 0.36f, 0.92f), m.Brass);
                }
            }

            // === CEILING WITH RECESSED 6m x 6m GLASS SKYLIGHT DOME (solid CameraBlocker colliders) ===
            AddSolidBox("Ceiling_N", arch, new Vector3(0f, 8.80f, 6.6f), new Vector3(23.0f, 0.4f, 7.6f), m.Ceiling, PhysicsLayers.CameraBlocker, SurfaceType.Concrete);
            AddSolidBox("Ceiling_S", arch, new Vector3(0f, 8.80f, -6.6f), new Vector3(23.0f, 0.4f, 7.6f), m.Ceiling, PhysicsLayers.CameraBlocker, SurfaceType.Concrete);
            AddSolidBox("Ceiling_W", arch, new Vector3(-7.2f, 8.80f, 0f), new Vector3(8.6f, 0.4f, 6.2f), m.Ceiling, PhysicsLayers.CameraBlocker, SurfaceType.Concrete);
            AddSolidBox("Ceiling_E", arch, new Vector3(7.2f, 8.80f, 0f), new Vector3(8.6f, 0.4f, 6.2f), m.Ceiling, PhysicsLayers.CameraBlocker, SurfaceType.Concrete);
            AddSolidBox("Skylight_Pane", arch, new Vector3(0f, 9.05f, 0f), new Vector3(6.4f, 0.14f, 6.4f), lm.SkylightGlass, PhysicsLayers.CameraBlocker, SurfaceType.Tile);
            for (int r = -1; r <= 1; r++)
            {
                AddDecorBox($"SkylightRib_X_{r}", decor, new Vector3(r * 2.0f, 8.88f, 0f), new Vector3(0.14f, 0.24f, 6.2f), m.Iron);
                AddDecorBox($"SkylightRib_Z_{r}", decor, new Vector3(0f, 8.88f, r * 2.0f), new Vector3(6.2f, 0.24f, 0.14f), m.Iron);
            }

            // === SOUTH WALL: INACCESSIBLE CHAINED FRONT ENTRANCE ===
            var frontDoors = AddSolidBox("FrontEntrance_ChainedDoors", arch, new Vector3(0f, 2.0f, -9.85f), new Vector3(4.8f, 4.0f, 0.34f), m.TimberDark, PhysicsLayers.Walkable, SurfaceType.Wood);
            AddDecorBox("FrontGlass_L", decor, new Vector3(-1.12f, 2.15f, -9.66f), new Vector3(1.65f, 2.55f, 0.06f), lm.SkylightGlass);
            AddDecorBox("FrontGlass_R", decor, new Vector3(1.12f, 2.15f, -9.66f), new Vector3(1.65f, 2.55f, 0.06f), lm.SkylightGlass);
            AddDecorBox("FrontFrame_T", decor, new Vector3(0f, 4.08f, -9.68f), new Vector3(5.3f, 0.28f, 0.42f), m.Brass);
            AddDecorBox("FrontFrame_L", decor, new Vector3(-2.52f, 2.04f, -9.68f), new Vector3(0.28f, 4.10f, 0.42f), m.Brass);
            AddDecorBox("FrontFrame_R", decor, new Vector3(2.52f, 2.04f, -9.68f), new Vector3(0.28f, 4.10f, 0.42f), m.Brass);
            // Crossed heavy iron bars + chain padlock (impassable until Ending Tether-Break)
            AddDecorBox("FrontBar_H1", decor, new Vector3(0f, 1.50f, -9.52f), new Vector3(4.4f, 0.14f, 0.12f), m.Iron);
            AddDecorBox("FrontBar_H2", decor, new Vector3(0f, 2.15f, -9.52f), new Vector3(4.4f, 0.10f, 0.10f), m.Iron);
            AddDecorBox("FrontChain_Diag1", decor, new Vector3(0f, 1.78f, -9.45f), new Vector3(1.6f, 0.09f, 0.09f), m.Iron)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 24f);
            AddDecorBox("FrontChain_Diag2", decor, new Vector3(0f, 1.78f, -9.45f), new Vector3(1.6f, 0.09f, 0.09f), m.Iron)
                .transform.localRotation = Quaternion.Euler(0f, 0f, -24f);
            AddDecorBox("FrontPadlock", decor, new Vector3(0f, 1.50f, -9.38f), new Vector3(0.26f, 0.30f, 0.12f), m.Brass);

            // === NORTH WALL: HUB SPINE (Elevator + Locked Floor 1 Stairs + Locked L04 Shortcut) ===
            var elevator = PlacePrefab(lp.ElevatorFacade, "Lobby_Elevator", decor, new Vector3(0f, 0f, 9.75f), 0f);
            Transform floorBLedT = elevator.transform.Find("Visuals/LED_FloorB");
            Renderer floorBLedR = floorBLedT != null ? floorBLedT.GetComponent<Renderer>() : null;
            Transform floor1LedT = elevator.transform.Find("Visuals/LED_Floor1");
            Renderer floor1LedR = floor1LedT != null ? floor1LedT.GetComponent<Renderer>() : null;
            var elevLight = AddPointLight("Elevator_FloorBLight", decor, new Vector3(-0.63f, 3.48f, 9.0f), new Color(1f, 0.3f, 0.22f), 1.6f, 4.5f);

            // North-West Locked Floor 1 Stairwell Gate (future L01)
            AddSolidBox("LockedGate_Floor1", arch, new Vector3(-7.0f, 1.8f, 9.85f), new Vector3(2.8f, 3.6f, 0.28f), m.Iron, PhysicsLayers.Walkable, SurfaceType.Metal);
            AddDecorBox("GateFrame_F1_T", decor, new Vector3(-7.0f, 3.72f, 9.78f), new Vector3(3.2f, 0.26f, 0.36f), m.Brass);
            AddDecorBox("GateLock_F1", decor, new Vector3(-7.0f, 1.50f, 9.64f), new Vector3(0.24f, 0.28f, 0.12f), lm.IndicatorRed);

            // North-East Locked Conservatory Fire-Exit Return Door (future L04 shortcut)
            AddSolidBox("LockedDoor_Conservatory", arch, new Vector3(7.0f, 1.8f, 9.85f), new Vector3(2.6f, 3.6f, 0.28f), m.TimberDark, PhysicsLayers.Walkable, SurfaceType.Wood);
            AddDecorBox("DoorFrame_NE_T", decor, new Vector3(7.0f, 3.72f, 9.78f), new Vector3(3.0f, 0.26f, 0.36f), m.Iron);
            AddDecorBox("DoorBar_NE", decor, new Vector3(7.0f, 1.45f, 9.64f), new Vector3(2.2f, 0.12f, 0.10f), m.Brass);

            // === WEST WING: RECEPTION BOOTH + BRASS GRILLE (ThinBarrier) + CHAIR RAMP PUZZLE ===
            // North wall of booth (z = 4.6, x in [-11.0, -4.4])
            AddSolidBox("Booth_Wall_N", arch, new Vector3(-7.7f, 2.2f, 4.6f), new Vector3(6.6f, 4.4f, 0.36f), lm.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);
            // East face of booth: low oak counter (blocks Chair) + vertical Brass Grille (ThinBarrier: Spirit glides straight through!)
            AddSolidBox("Booth_Counter_Low", arch, new Vector3(-4.4f, 0.56f, -0.4f), new Vector3(0.42f, 1.12f, 9.2f), m.TimberDark, PhysicsLayers.Walkable, SurfaceType.Wood);
            var boothGrille = AddSolidBox("Booth_BrassGrille_ThinBarrier", arch, new Vector3(-4.4f, 2.35f, -0.4f), new Vector3(0.16f, 2.46f, 9.2f), m.Brass, PhysicsLayers.ThinBarrier, SurfaceType.Metal);
            boothGrille.GetComponent<MeshRenderer>().enabled = false;
            AddDecorBox("Grille_Rail_Bot", decor, new Vector3(-4.4f, 1.15f, -0.4f), new Vector3(0.16f, 0.10f, 9.2f), m.Brass);
            AddDecorBox("Grille_Rail_Top", decor, new Vector3(-4.4f, 3.60f, -0.4f), new Vector3(0.16f, 0.12f, 9.2f), m.Brass);
            for (int i = 0; i < 19; i++)
                AddDecorBox($"GrilleBar_{i}", decor, new Vector3(-4.4f, 2.38f, -4.9f + i * 0.50f), new Vector3(0.05f, 2.40f, 0.05f), m.Brass);
            AddSolidBox("Booth_Header_E", arch, new Vector3(-4.4f, 4.02f, -0.4f), new Vector3(0.38f, 0.80f, 9.2f), lm.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);

            // Booth South wall at z = -5.4 with open Basement Service Doorway at x in [-10.0, -7.6]
            AddSolidBox("Booth_Wall_S_East", arch, new Vector3(-6.0f, 2.2f, -5.4f), new Vector3(3.2f, 4.4f, 0.36f), lm.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Booth_Wall_S_West", arch, new Vector3(-10.5f, 2.2f, -5.4f), new Vector3(1.0f, 4.4f, 0.36f), lm.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Booth_Wall_S_Lintel", arch, new Vector3(-8.8f, 3.80f, -5.4f), new Vector3(2.4f, 1.20f, 0.36f), lm.PlasterCream, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddDecorBox("BasementFrame_L", decor, new Vector3(-10.0f, 1.6f, -5.4f), new Vector3(0.18f, 3.2f, 0.48f), m.Iron);
            AddDecorBox("BasementFrame_R", decor, new Vector3(-7.6f, 1.6f, -5.4f), new Vector3(0.18f, 3.2f, 0.48f), m.Iron);
            AddDecorBox("BasementFrame_T", decor, new Vector3(-8.8f, 3.28f, -5.4f), new Vector3(2.76f, 0.24f, 0.50f), m.HazardAmber);

            // Hinged Basement Service Door (pivot on West jamb x = -10.0, swings South into stairwell alcove)
            var doorPivot = new GameObject("R00_BasementServiceDoor").transform;
            doorPivot.SetParent(puzzles, false);
            doorPivot.localPosition = new Vector3(-10.0f, 0f, -5.4f);
            var doorLeaf = AddSolidBox("BasementDoor_Leaf", doorPivot, new Vector3(1.2f, 1.6f, 0f), new Vector3(2.36f, 3.16f, 0.18f), m.TimberDark, PhysicsLayers.Walkable, SurfaceType.Wood);
            AddDecorBox("BasementDoor_Kickplate", doorLeaf.transform, new Vector3(0f, -0.35f, 0.52f), new Vector3(0.92f, 0.24f, 0.08f), m.Brass);
            AddDecorBox("BasementDoor_Handle", doorLeaf.transform, new Vector3(0.38f, -0.04f, 0.72f), new Vector3(0.08f, 0.06f, 0.35f), m.Brass);

            // Stairwell Alcove Walls (x in [-11.0, -4.4], z in [-10.0, -5.4])
            AddSolidBox("Stairwell_WalkStep1", decor, new Vector3(-8.8f, 0.01f, -7.8f), new Vector3(3.0f, 0.02f, 4.2f), m.Iron, PhysicsLayers.Default, SurfaceType.Metal);
            AddDecorBox("Stairwell_WarningStripe", decor, new Vector3(-8.8f, 0.03f, -6.9f), new Vector3(2.8f, 0.02f, 0.18f), m.HazardAmber);

            // Reception Booth Interior Furniture & Opening Puzzle (wide 2.4m+ aisles for clean camera)
            PlacePrefab(lp.ReceptionDesk, "Lobby_ReceptionDesk", decor, new Vector3(-7.0f, 0f, 2.3f), 90f);
            PlacePrefab(lp.MailCubbies, "Lobby_MailCubbies", decor, new Vector3(-10.65f, 0f, 1.8f), 90f);

            // Smooth 10° Luggage Ramp aligned directly with Office Chair & Basement Doorstop
            var ramp = AddSolidBox("Booth_LuggageRamp", arch, new Vector3(-8.8f, 0.16f, -1.8f), new Vector3(2.1f, 0.18f, 3.6f), m.Timber, PhysicsLayers.Walkable, SurfaceType.Wood);
            ramp.transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
            AddDecorBox("Ramp_SideRailL", ramp.transform, new Vector3(-0.48f, 0.65f, 0f), new Vector3(0.05f, 0.8f, 1.0f), m.Brass);
            AddDecorBox("Ramp_SideRailR", ramp.transform, new Vector3(0.48f, 0.65f, 0f), new Vector3(0.05f, 0.8f, 1.0f), m.Brass);

            // Door Stopper wedging Basement Service Door from inside booth
            var stopperGo = PlacePrefab(lp.DoorStopper, "R00_BasementDoorStopper", puzzles, new Vector3(-8.8f, 0.02f, -4.92f), 0f);
            var stopper = stopperGo.GetComponent<SimpleBreakableStopper>();
            stopper.Configure("r00_basement_stopper", doorPivot, new Vector3(0f, 92f, 0f), distanceThreshold: 0.65f, impulseThreshold: 10f,
                blockingCollider: doorLeaf.GetComponent<Collider>());

            // Office Chair perched on top side of Reception Ramp ready to possess & boost South!
            var chairGo = (GameObject)PrefabUtility.InstantiatePrefab(chairPrefab);
            chairGo.name = "OfficeChair_Lobby";
            chairGo.transform.position = new Vector3(-8.8f, 0.56f, -0.35f);
            chairGo.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            // Portal to Maintenance Wing inside warm-lit Stairwell Alcove
            var portalGo = new GameObject("Portal_ToMaintenance");
            portalGo.transform.SetParent(puzzles, false);
            portalGo.transform.position = new Vector3(-8.8f, 1.4f, -8.6f);
            var portalCol = portalGo.AddComponent<BoxCollider>();
            portalCol.isTrigger = true;
            portalCol.size = new Vector3(3.4f, 2.8f, 1.8f);
            portalGo.AddComponent<ScenePortalTrigger>().Configure(
                sceneName: "MaintenanceWing_VerticalSlice",
                spawnId: "FromLobby",
                door: null,
                stopper: stopper,
                graceSeconds: 1.2f,
                saveOnTransition: true);

            // === EAST WING: BELIEVABLE EVACUATED LOBBY FURNISHINGS ===
            PlacePrefab(lp.Bench, "Lobby_Bench_1", decor, new Vector3(8.4f, 0f, -2.5f), -90f);
            PlacePrefab(lp.Bench, "Lobby_Bench_2", decor, new Vector3(8.4f, 0f, 3.2f), -90f);
            PlacePrefab(lp.MovingStack, "Lobby_MovingStack_1", decor, new Vector3(6.8f, 0f, -7.8f), 18f);
            PlacePrefab(lp.MovingStack, "Lobby_MovingStack_2", decor, new Vector3(8.9f, 0f, 7.6f), -22f);
            PlacePrefab(lp.ParlorPalm, "Lobby_Palm_1", decor, new Vector3(-3.3f, 0f, 8.6f), 0f);
            PlacePrefab(lp.ParlorPalm, "Lobby_Palm_2", decor, new Vector3(3.3f, 0f, 8.6f), 45f);
            PlacePrefab(lp.ParlorPalm, "Lobby_Palm_3", decor, new Vector3(3.4f, 0f, -8.6f), 110f);
            PlacePrefab(mp.Noticeboard, "Lobby_MunicipalNotices", decor, new Vector3(10.88f, 2.15f, 0.3f), 90f);
            PlacePrefab(mp.WallClock, "Lobby_WallClock", decor, new Vector3(10.88f, 4.10f, 0.3f), 90f);

            // === LIGHTING & SUBTLE DUST MOTES ===
            AddPointLight("Skylight_MoonFill", decor, new Vector3(0f, 7.2f, 0f), BorrowedBodyPalette.WindowCool, 16f, 22f);
            AddPointLight("Reception_BankerWarm", decor, new Vector3(-7.0f, 2.1f, 2.2f), BorrowedBodyPalette.PendantWarm, 13f, 11f);
            AddPointLight("Booth_TaskWarm", decor, new Vector3(-8.8f, 3.1f, -1.6f), BorrowedBodyPalette.PendantWarm, 10f, 10f);
            AddPointLight("Stairwell_AmberSpill", decor, new Vector3(-8.8f, 2.8f, -7.8f), BorrowedBodyPalette.AccentAmber, 16f, 10f);
            AddPointLight("East_Sconce_1", decor, new Vector3(9.4f, 3.2f, -2.5f), BorrowedBodyPalette.PendantWarm, 10f, 11f);
            AddPointLight("East_Sconce_2", decor, new Vector3(9.4f, 3.2f, 3.2f), BorrowedBodyPalette.PendantWarm, 10f, 11f);
            BuildDustMotes(decor);

            // === NAMED SPAWN POINTS ===
            var spawnAwake = new GameObject("Spawn_Lobby_Awakening");
            spawnAwake.transform.position = new Vector3(0f, 1.35f, -1.5f);
            spawnAwake.transform.rotation = Quaternion.Euler(0f, -32f, 0f);
            spawnAwake.AddComponent<SceneSpawnPoint>().Configure("Lobby_Awakening", defaultSpawn: true);

            var spawnFromMaint = new GameObject("Spawn_FromMaintenance");
            spawnFromMaint.transform.position = new Vector3(-8.8f, 1.35f, -6.3f);
            spawnFromMaint.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            spawnFromMaint.AddComponent<SceneSpawnPoint>().Configure("FromMaintenance", defaultSpawn: false);

            var spawnFromO02 = new GameObject("Spawn_FromO02");
            spawnFromO02.transform.position = new Vector3(-8.8f, 1.35f, 3.4f);
            spawnFromO02.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            spawnFromO02.AddComponent<SceneSpawnPoint>().Configure("FromO02", defaultSpawn: false);

            var portalToO02 = new GameObject("Portal_ToO02");
            portalToO02.transform.SetParent(puzzles, false);
            portalToO02.transform.position = new Vector3(-10.5f, 1.5f, 3.6f);
            var o02Col = portalToO02.AddComponent<BoxCollider>();
            o02Col.isTrigger = true;
            o02Col.size = new Vector3(1.1f, 3.0f, 1.8f);
            portalToO02.AddComponent<ScenePortalTrigger>().Configure("O02_LostAndFoundVault", "FromLobby", null, null, 1.2f, true);

            // === PLAYER, CAMERA RIG, POSSESSION, SPAWN, PROGRESS, RESET & HUD ===
            var spiritGo = (GameObject)PrefabUtility.InstantiatePrefab(spiritPrefab);
            spiritGo.transform.SetPositionAndRotation(spawnAwake.transform.position, spawnAwake.transform.rotation);
            var spiritController = spiritGo.GetComponent<SpiritController>();

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 200f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CinemachineBrain>();
            camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            camGo.transform.position = new Vector3(2.2f, 3.2f, -4.8f);

            var proxyGo = new GameObject("CameraAnchorProxy");
            proxyGo.transform.position = spiritController.CameraAnchor.position;

            var vcamGo = new GameObject("PlayerCinemachineCamera");
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            var orbital = vcamGo.AddComponent<CinemachineOrbitalFollow>();
            vcamGo.AddComponent<CinemachineRotationComposer>();
            var deoccluder = vcamGo.AddComponent<CinemachineDeoccluder>();
            vcamGo.AddComponent<CameraWallGuardExtension>().Configure(PhysicsLayers.CameraObstacleMask, 0.30f, 0.14f);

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

            var director = new GameObject("CameraDirector").AddComponent<CameraDirector>();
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
            exitSolver.SetPlayableBounds(new Bounds(new Vector3(0f, 4f, 0f), new Vector3(22f, 12f, 20f)), true);
            var manager = possGo.AddComponent<PossessionManager>();
            manager.ConfigureReferences(spiritController, director, spiritCamProfile, inputRouter, selector, exitSolver);

            var resetController = new GameObject("RoomResetController").AddComponent<RoomResetController>();
            resetController.ConfigureReferences(manager, inputRouter);

            new GameObject("SceneEntrySpawnApplier").AddComponent<SceneEntrySpawnApplier>()
                .Configure(spiritController, proxyGo.transform);

            var dawnNoteHighlight = AddDecorBox("Hollis_DawnNoteHighlight", decor, new Vector3(-6.7f, 1.15f, 2.3f), new Vector3(0.45f, 0.08f, 0.55f), m.WarmBulb);
            dawnNoteHighlight.SetActive(false);

            new GameObject("LobbyProgressPresenter").AddComponent<LobbyProgressPresenter>()
                .Configure(stopper, floorBLedR, elevLight, null, floor1LedR, frontDoors, dawnNoteHighlight);

            var spawnFromDive = new GameObject("Spawn_FromAtticDive");
            spawnFromDive.transform.position = new Vector3(0f, 4.2f, 0f);
            spawnFromDive.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            spawnFromDive.AddComponent<SceneSpawnPoint>().Configure("FromAtticDive", false);

            var endingExit = new GameObject("R00_EndingStreetExit");
            endingExit.transform.SetParent(puzzles, false);
            endingExit.transform.position = new Vector3(0f, 1.6f, -9.45f);
            var endCol = endingExit.AddComponent<BoxCollider>(); endCol.isTrigger = true; endCol.size = new Vector3(4.8f, 3.4f, 1.2f);
            endingExit.AddComponent<EndingStreetExitTrigger>();

            var dispTracker = new GameObject("ObjectDisplacementTracker").AddComponent<ObjectDisplacementTracker>();
            new GameObject("AtmosphereDirector").AddComponent<AtmosphereDirector>().Configure(dispTracker, 14f);

            var spawnFromLQ = new GameObject("Spawn_FromLivingQuarters");
            spawnFromLQ.transform.position = new Vector3(0f, 1.35f, 7.2f);
            spawnFromLQ.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            spawnFromLQ.AddComponent<SceneSpawnPoint>().Configure("FromLivingQuarters", false);

            var portalToLQ = new GameObject("Portal_ToLivingQuarters");
            portalToLQ.transform.SetParent(puzzles, false);
            portalToLQ.transform.position = new Vector3(0f, 1.5f, 9.0f);
            var lqCol = portalToLQ.AddComponent<BoxCollider>(); lqCol.isTrigger = true; lqCol.size = new Vector3(3.4f, 3.0f, 1.4f);
            portalToLQ.AddComponent<ScenePortalTrigger>().Configure("L01_ResidentialHallway", "FromLobby", null, null, 1.2f, true, false, "", WorldProgressFlags.ElevatorFloor1Powered);

            var spawnFromCons = new GameObject("Spawn_FromConservatory");
            spawnFromCons.transform.position = new Vector3(7.0f, 1.35f, 7.2f);
            spawnFromCons.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            spawnFromCons.AddComponent<SceneSpawnPoint>().Configure("FromConservatory", false);

            var portalToCons = new GameObject("Portal_ToConservatory_Shortcut");
            portalToCons.transform.SetParent(puzzles, false);
            portalToCons.transform.position = new Vector3(7.0f, 1.5f, 9.0f);
            var cCol = portalToCons.AddComponent<BoxCollider>(); cCol.isTrigger = true; cCol.size = new Vector3(2.8f, 3.0f, 1.4f);
            portalToCons.AddComponent<ScenePortalTrigger>().Configure("L04_Conservatory", "FromLobbyShortcut", null, null, 1.2f, true, false, "", WorldProgressFlags.ShortcutL04R00);

            var oobGo = new GameObject("PropOOBRecoveryVolume");
            oobGo.transform.position = new Vector3(0f, -6f, 0f);
            var oobCol = oobGo.AddComponent<BoxCollider>();
            oobCol.isTrigger = true;
            oobCol.size = new Vector3(80f, 2f, 80f);
            var oobSo = new SerializedObject(oobGo.AddComponent<PropOOBRecoveryVolume>());
            oobSo.FindProperty("possessionManager").objectReferenceValue = manager;
            oobSo.ApplyModifiedPropertiesWithoutUndo();

            var r00Obj = new GameObject("R00_ObjectiveSource").AddComponent<R00RoomObjectiveSource>();
            r00Obj.Configure(stopper);

            var uiRootGo = new GameObject("UIRoot");
            var uiDoc = uiRootGo.AddComponent<UIDocument>();
            uiDoc.panelSettings = panelSettings;
            uiDoc.sortingOrder = 5;
            var uiDocSo = new SerializedObject(uiDoc);
            uiDocSo.FindProperty("m_PanelSettings").objectReferenceValue = panelSettings;
            uiDocSo.ApplyModifiedPropertiesWithoutUndo();
            var uiMgr = uiRootGo.AddComponent<UIManager>();
            uiMgr.ConfigureReferences(manager, inputRouter, director, resetController, r00Obj);
            var pauseFacade = uiRootGo.AddComponent<PauseMenuController>();
            pauseFacade.ConfigureReferences(inputRouter, director, resetController, accessibility);

            var hudGo = new GameObject("HUD");
            var hudDoc = hudGo.AddComponent<UIDocument>();
            var hudDocSo = new SerializedObject(hudDoc);
            hudDocSo.FindProperty("m_PanelSettings").objectReferenceValue = panelSettings;
            hudDocSo.ApplyModifiedPropertiesWithoutUndo();
            var hud = hudGo.AddComponent<PossessionHudController>();
            var hudSo = new SerializedObject(hud);
            hudSo.FindProperty("possessionManager").objectReferenceValue = manager;
            hudSo.FindProperty("inputRouter").objectReferenceValue = inputRouter;
            hudSo.FindProperty("roomResetController").objectReferenceValue = resetController;
            hudSo.FindProperty("showObjectiveChecklist").boolValue = false;
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            var dbgGo = new GameObject("DebugOverlay");
            dbgGo.transform.SetParent(hudGo.transform, false);
            var dbgDoc = dbgGo.AddComponent<UIDocument>();
            var dbgDocSo = new SerializedObject(dbgDoc);
            dbgDocSo.FindProperty("m_PanelSettings").objectReferenceValue = panelSettings;
            dbgDocSo.ApplyModifiedPropertiesWithoutUndo();
            dbgDoc.sortingOrder = 10;
            var dbgSo = new SerializedObject(dbgGo.AddComponent<RuntimeDebugPanel>());
            dbgSo.FindProperty("possessionManager").objectReferenceValue = manager;
            dbgSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, LobbyScenePath);
        }

        private static void BuildDustMotes(Transform parent)
        {
            var go = new GameObject("LobbyDustMotes");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(0f, 4.2f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true; main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(9f, 14f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.03f, 0.09f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.085f);
            main.startColor = BorrowedBodyPalette.DustMoteTint;
            main.maxParticles = 38;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.enabled = true; em.rateOverTime = 3.2f;
            var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(8f, 6f, 8f);
            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/Mat_DustMote_Particle.mat");
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;
        }

        public static void UpdateBootstrapAndBuildSettings()
        {
            Scene bootstrap = EditorSceneManager.OpenScene(BootstrapScenePath, OpenSceneMode.Single);
            var boot = Object.FindAnyObjectByType<GameBootstrapper>();
            if (boot != null)
            {
                var so = new SerializedObject(boot);
                so.FindProperty("initialWorldSceneName").stringValue = "R00_GrandLobby";
                so.FindProperty("initialSpawnId").stringValue = "Lobby_Awakening";
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(boot);
                EditorSceneManager.SaveScene(bootstrap);
            }

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(BootstrapScenePath, true),
                new EditorBuildSettingsScene(LobbyScenePath, true),
                new EditorBuildSettingsScene(MaintScenePath, true),
                new EditorBuildSettingsScene(MaintenanceWingRegionsBuilder.M02Path, true),
                new EditorBuildSettingsScene(MaintenanceWingRegionsBuilder.M03Path, true),
                new EditorBuildSettingsScene(MaintenanceWingRegionsBuilder.O01Path, true),
                new EditorBuildSettingsScene(MaintenanceWingRegionsBuilder.O02Path, true),
                new EditorBuildSettingsScene(LivingQuartersBuilder.L01Path, true),
                new EditorBuildSettingsScene(LivingQuartersBuilder.L02Path, true),
                new EditorBuildSettingsScene(LivingQuartersBuilder.L03Path, true),
                new EditorBuildSettingsScene(LivingQuartersBuilder.L04Path, true),
                new EditorBuildSettingsScene(ArchiveRegionBuilder.A01Path, true),
                new EditorBuildSettingsScene(ArchiveRegionBuilder.A02Path, true),
                new EditorBuildSettingsScene(ArchiveRegionBuilder.A03Path, true),
                new EditorBuildSettingsScene(ArchiveRegionBuilder.O03Path, true),
                new EditorBuildSettingsScene(ProtoP1WindTurbineBuilder.ScenePath, true),
                new EditorBuildSettingsScene(MilestoneC0PrototypesBuilder.ProtoP2Path, true),
                new EditorBuildSettingsScene(MilestoneC0PrototypesBuilder.ProtoP3Path, true),
                new EditorBuildSettingsScene(MilestoneC0PrototypesBuilder.ProtoP4Path, true),
                new EditorBuildSettingsScene(Phase4ScenePath, true),
                new EditorBuildSettingsScene(Phase3ScenePath, true),
                new EditorBuildSettingsScene(Phase2ScenePath, true),
                new EditorBuildSettingsScene(Phase1ScenePath, true)
            };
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
    }
}
