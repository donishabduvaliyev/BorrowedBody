using System.Collections.Generic;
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
    /// Builds the interconnected 5-zone Maintenance Wing + Utility Corridor vertical-slice scene:
    /// Utility Entry Corridor -> Main Maintenance Workshop -> Boiler & Ventilation Bay
    /// -> Locked Electrical Crib (HVAC Transfer Duct + Return Vent Slit) -> Lobby Transition Hall.
    /// </summary>
    public static class MaintenanceWingSceneBuilder
    {
        private const string RootDir = "Assets/BorrowedBody";
        private const string RegionsDir = RootDir + "/Scenes/Regions";
        private const string MaterialsDir = RootDir + "/Art/Materials";
        private const string PrefabsPlayerDir = RootDir + "/Prefabs/Player";
        private const string PrefabsPossessDir = RootDir + "/Prefabs/PossessableObjects";
        private const string SettingsDir = RootDir + "/ScriptableObjects/GameSettings";
        private const string EventChannelsDir = RootDir + "/ScriptableObjects/EventChannels";
        private const string CameraProfilesDir = RootDir + "/ScriptableObjects/CameraProfiles";
        private const string BootstrapScenePath = RootDir + "/Scenes/Bootstrap/Bootstrap.unity";
        private const string MaintScenePath = RegionsDir + "/MaintenanceWing_VerticalSlice.unity";
        private const string Phase4ScenePath = RootDir + "/Scenes/TestScenes/Phase4_PuzzleRoom_Archive.unity";
        private const string Phase3ScenePath = RootDir + "/Scenes/TestScenes/Phase3_ObjectsTest.unity";
        private const string Phase2ScenePath = RootDir + "/Scenes/TestScenes/Phase2_PossessionTest.unity";
        private const string Phase1ScenePath = RootDir + "/Scenes/TestScenes/Phase1_TestRoom.unity";

        [MenuItem("BorrowedBody/Build Maintenance Wing Vertical Slice")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(RegionsDir);
            EnsureLayerExists(PhysicsLayers.DynamicProp, "DynamicProp");
            PhysicsLayers.ApplyCollisionMatrixDefaults();

            var soundBus = AssetDatabase.LoadAssetAtPath<SoundBus>(EventChannelsDir + "/GlobalSoundBus.asset");
            if (soundBus == null)
            {
                soundBus = ScriptableObject.CreateInstance<SoundBus>();
                AssetDatabase.CreateAsset(soundBus, EventChannelsDir + "/GlobalSoundBus.asset");
            }

            var textures = ArchiveTextureGenerator.EnsureAllTextures();
            var mats = MaintenancePrefabLibrary.EnsureMaterials(textures);
            var prefabs = MaintenancePrefabLibrary.EnsureAllPrefabs(soundBus, mats);

            var accessibility = AssetDatabase.LoadAssetAtPath<AccessibilitySettings>(SettingsDir + "/DefaultAccessibilitySettings.asset");
            var spiritCamProfile = AssetDatabase.LoadAssetAtPath<CameraProfile>(CameraProfilesDir + "/SpiritCameraProfile.asset");
            var volumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(MaterialsDir + "/Phase1VolumeProfile.asset");
            var panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(SettingsDir + "/HUD_PanelSettings.asset");

            var spiritPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPlayerDir + "/Spirit.prefab");
            var chairPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPossessDir + "/OfficeChair.prefab");
            var fanPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPossessDir + "/DeskFan.prefab");
            var lampPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPossessDir + "/UVLamp.prefab");
            var vacuumPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPossessDir + "/VacuumCleaner.prefab");
            var uvRevealMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/Mat_UVReveal_Clue.mat");

            BuildScene(soundBus, accessibility, spiritCamProfile, volumeProfile, panelSettings,
                spiritPrefab, chairPrefab, fanPrefab, lampPrefab, vacuumPrefab, uvRevealMat, mats, prefabs);

            UpdateBootstrapInitialScene();
            UpdateBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MaintenanceWingSceneBuilder] Built MaintenanceWing_VerticalSlice.unity successfully.");
        }

        private static void BuildScene(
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
            Material uvRevealMat,
            MaintenanceMaterialSet m,
            MaintenancePrefabSet p)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Key light (warm dusk angle) + global Volume + skybox/fog/trilight ambient
            var sunGo = new GameObject("Directional Light");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = BorrowedBodyPalette.KeyLightWarm;
            sun.intensity = 1.05f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(44f, -38f, 0f);

            ArchiveSceneryBuilder.ConfigureAtmosphereAndVolume(volumeProfile);

            var volumeGo = new GameObject("Global Volume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = volumeProfile;

            var inputGo = new GameObject("InputRouter");
            var inputRouter = inputGo.AddComponent<InputRouter>();

            var foleyGo = new GameObject("SurfaceFoleyRouter");
            foleyGo.AddComponent<SurfaceFoleyRouter>().Configure(soundBus);

            var env = new GameObject("Environment").transform;
            var arch = CreateGroup("Architecture", env);
            var decor = CreateGroup("Decor", env);
            var puzzles = CreateGroup("Puzzles", env);

            // === FLOORS & FLUSH CEILINGS (bottom at y = 5.00m -> zero skybox seam leak) ===
            AddSolidBox("Floor_Corridor", arch, new Vector3(0f, -0.5f, -9.5f), new Vector3(7.0f, 1f, 8.6f), m.Floor, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Floor_MainWing", arch, new Vector3(0.2f, -0.5f, 3.35f), new Vector3(25.2f, 1f, 18.2f), m.Floor, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Floor_LobbyHall", arch, new Vector3(0f, -0.5f, 15.2f), new Vector3(8.0f, 1f, 6.2f), m.ExitTile, PhysicsLayers.Walkable, SurfaceType.Tile);

            AddSolidBox("Ceiling_Corridor", arch, new Vector3(0f, 5.20f, -9.5f), new Vector3(7.2f, 0.4f, 8.8f), m.Ceiling, PhysicsLayers.CameraBlocker, SurfaceType.Concrete);
            AddSolidBox("Ceiling_MainWing", arch, new Vector3(0.2f, 5.20f, 3.35f), new Vector3(25.4f, 0.4f, 18.4f), m.Ceiling, PhysicsLayers.CameraBlocker, SurfaceType.Concrete);
            AddSolidBox("Ceiling_LobbyHall", arch, new Vector3(0f, 5.20f, 15.2f), new Vector3(8.2f, 0.4f, 6.4f), m.Ceiling, PhysicsLayers.CameraBlocker, SurfaceType.Concrete);

            // === OUTER SHELL WALLS (0.5m thick) ===
            // Zone 1: Utility Entry Corridor (x in [-3.2, 3.2], z in [-13.5, -5.5])
            AddSolidBox("Wall_Corr_South", arch, new Vector3(0f, 2.5f, -13.5f), new Vector3(6.9f, 5f, 0.5f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_Corr_West", arch, new Vector3(-3.2f, 2.5f, -9.5f), new Vector3(0.5f, 5f, 8.5f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_Corr_East", arch, new Vector3(3.2f, 2.5f, -9.5f), new Vector3(0.5f, 5f, 8.5f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);

            // Corridor -> Workshop Archway wall (z = -5.5, open x in [-2.2, 2.2], y in [0, 3.6])
            AddSolidBox("Wall_Workshop_South_W", arch, new Vector3(-7.1f, 2.5f, -5.5f), new Vector3(9.8f, 5f, 0.5f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_Workshop_South_E", arch, new Vector3(7.3f, 2.5f, -5.5f), new Vector3(10.2f, 5f, 0.5f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_Corr_ArchLintel", arch, new Vector3(0f, 4.3f, -5.5f), new Vector3(4.4f, 1.4f, 0.5f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddArchFrame("Frame_CorrArch", arch, new Vector3(0f, 0f, -5.5f), 4.4f, 3.6f, 0f, m);

            // Zone 2/3/4 Outer West, East, and North Walls
            AddSolidBox("Wall_Main_West", arch, new Vector3(-12.0f, 2.5f, 3.35f), new Vector3(0.5f, 5f, 18.2f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_Main_East", arch, new Vector3(12.4f, 2.5f, 3.35f), new Vector3(0.5f, 5f, 18.2f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_Main_North_L", arch, new Vector3(-7.1f, 2.5f, 12.2f), new Vector3(9.8f, 5f, 0.5f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_Main_North_R", arch, new Vector3(7.3f, 2.5f, 12.2f), new Vector3(10.2f, 5f, 0.5f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_Main_North_Lintel", arch, new Vector3(0f, 4.3f, 12.2f), new Vector3(4.4f, 1.4f, 0.5f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddArchFrame("Frame_Bulkhead", arch, new Vector3(0f, 0f, 12.2f), 4.4f, 3.6f, 0f, m);

            // Zone 5: Lobby Transition Hall
            AddSolidBox("Wall_Lobby_W", arch, new Vector3(-3.6f, 2.5f, 15.2f), new Vector3(0.5f, 5f, 6.2f), m.ExitTile, PhysicsLayers.Walkable, SurfaceType.Tile);
            AddSolidBox("Wall_Lobby_E", arch, new Vector3(3.6f, 2.5f, 15.2f), new Vector3(0.5f, 5f, 6.2f), m.ExitTile, PhysicsLayers.Walkable, SurfaceType.Tile);
            AddSolidBox("Wall_Lobby_Back", arch, new Vector3(0f, 2.5f, 18.0f), new Vector3(7.8f, 5f, 0.5f), m.ExitTile, PhysicsLayers.Walkable, SurfaceType.Tile);

            // === INTERIOR PARTITIONS: BOILER BAY (Zone 3) & ELECTRICAL CRIB (Zone 4) ===
            // East partition at x = 4.8: South solid wall with Boiler Bay Gate (z in [-2.0, 1.6], y in [0, 3.2])
            AddSolidBox("Part_Boiler_South", arch, new Vector3(4.8f, 2.5f, -3.75f), new Vector3(0.4f, 5f, 3.5f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Part_Boiler_North", arch, new Vector3(4.8f, 2.5f, 2.8f), new Vector3(0.4f, 5f, 2.4f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Part_Boiler_Lintel", arch, new Vector3(4.8f, 4.1f, -0.2f), new Vector3(0.4f, 1.8f, 3.6f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddArchFrame("Frame_BoilerGate", arch, new Vector3(4.8f, 0f, -0.2f), 3.6f, 3.2f, 90f, m);

            // West wall of Electrical Crib (x = 4.8, z in [4.0, 12.2]): see-through iron cage + Return Vent Slit (z in [5.4, 8.4], y in [0, 0.75])
            var cribSlitStopL = AddSolidBox("Crib_Stop_S", arch, new Vector3(4.8f, 0.375f, 4.7f), new Vector3(0.32f, 0.75f, 1.4f), m.Iron, PhysicsLayers.Walkable, SurfaceType.Metal);
            var cribSlitStopR = AddSolidBox("Crib_Stop_N", arch, new Vector3(4.8f, 0.375f, 10.3f), new Vector3(0.32f, 0.75f, 3.8f), m.Iron, PhysicsLayers.Walkable, SurfaceType.Metal);
            AddDecorBox("SlitHazard_S", decor, new Vector3(4.62f, 0.37f, 4.7f), new Vector3(0.05f, 0.72f, 1.38f), m.HazardAmber);
            AddDecorBox("SlitHazard_N", decor, new Vector3(4.62f, 0.37f, 8.5f), new Vector3(0.05f, 0.72f, 0.25f), m.HazardAmber);
            // ThinBarrier collider blocks possessed objects & Fuse above y = 0.75 while letting Spirit pass through!
            var cribBarrier = AddSolidBox("Crib_ThinBarrier", arch, new Vector3(4.8f, 1.88f, 8.1f), new Vector3(0.18f, 2.26f, 8.2f), m.Iron, PhysicsLayers.ThinBarrier, SurfaceType.Metal);
            cribBarrier.GetComponent<MeshRenderer>().enabled = false;
            AddSolidBox("Crib_TopBeam", arch, new Vector3(4.8f, 4.0f, 8.1f), new Vector3(0.36f, 2.0f, 8.2f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddDecorBox("Crib_Rail_Bot", decor, new Vector3(4.8f, 0.77f, 8.1f), new Vector3(0.14f, 0.12f, 8.2f), m.Brass);
            AddDecorBox("Crib_Rail_Top", decor, new Vector3(4.8f, 2.98f, 8.1f), new Vector3(0.14f, 0.12f, 8.2f), m.Iron);
            for (int i = 0; i < 16; i++)
                AddDecorBox($"CribBar_{i}", decor, new Vector3(4.8f, 1.87f, 4.25f + i * 0.50f), new Vector3(0.06f, 2.18f, 0.06f), m.Iron);

            // Shared wall z = 4.0 between Boiler Bay (Zone 3) and Electrical Crib (Zone 4)
            // Open HVAC Transfer Duct: x in [7.4, 11.0], y in [0.65, 2.85]
            AddSolidBox("Part_Hvac_W", arch, new Vector3(6.1f, 2.5f, 4.0f), new Vector3(2.6f, 5f, 0.4f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Part_Hvac_E", arch, new Vector3(11.7f, 2.5f, 4.0f), new Vector3(1.4f, 5f, 0.4f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Part_Hvac_Sill", arch, new Vector3(9.2f, 0.325f, 4.0f), new Vector3(3.6f, 0.65f, 0.4f), m.Steel, PhysicsLayers.Walkable, SurfaceType.Metal);
            AddSolidBox("Part_Hvac_Lintel", arch, new Vector3(9.2f, 3.925f, 4.0f), new Vector3(3.6f, 2.15f, 0.4f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            // Galvanized duct collar framing the opening
            AddDecorBox("HvacCollar_Bot", decor, new Vector3(9.2f, 0.67f, 4.0f), new Vector3(3.7f, 0.08f, 0.72f), m.Brass);
            AddDecorBox("HvacCollar_Top", decor, new Vector3(9.2f, 2.83f, 4.0f), new Vector3(3.7f, 0.08f, 0.72f), m.Steel);
            AddDecorBox("HvacCollar_L", decor, new Vector3(7.38f, 1.75f, 4.0f), new Vector3(0.08f, 2.22f, 0.72f), m.Steel);
            AddDecorBox("HvacCollar_R", decor, new Vector3(11.02f, 1.75f, 4.0f), new Vector3(0.08f, 2.22f, 0.72f), m.Steel);

            // Structural trim, wainscoting, timber/steel beams, overhead pipes, clerestory windows
            BuildTrimAndPipes(arch, decor, m);

            // === STAGE 1 & 2: DEBRIS-BURIED DAMAGED ELECTRICAL JUNCTION + PHYSICAL CABLE COUPLER ===
            var juncHousing = AddSolidBox("DamagedJunction_Housing", decor, new Vector3(-11.42f, 1.05f, 4.6f), new Vector3(0.45f, 1.65f, 1.45f), m.Iron, PhysicsLayers.Walkable, SurfaceType.Metal);
            AddDecorBox("DamagedJunction_Trim", juncHousing.transform, new Vector3(0.52f, 0f, 0f), new Vector3(0.08f, 0.90f, 0.88f), m.HazardAmber);
            var juncLed = AddDecorBox("Junction_StatusLED", decor, new Vector3(-11.15f, 2.05f, 4.6f), new Vector3(0.14f, 0.24f, 0.56f), m.EmergencyRed);
            var conduitOrigin = new GameObject("ConduitAnchor_Supply").transform;
            conduitOrigin.SetParent(decor, false);
            conduitOrigin.position = new Vector3(-11.15f, 1.25f, 3.65f);
            AddDecorBox("Conduit_SupplyToCeiling", decor, new Vector3(-11.20f, 3.10f, 4.6f), new Vector3(0.10f, 2.40f, 0.10f), m.Brass);
            AddDecorBox("Conduit_SupplyCrossRoom", decor, new Vector3(-3.35f, 4.25f, 4.6f), new Vector3(15.70f, 0.10f, 0.10f), m.Brass);

            var debrisSocketGo = new GameObject("JunctionDebrisSocket");
            debrisSocketGo.transform.SetParent(puzzles, false);
            debrisSocketGo.transform.position = new Vector3(-10.55f, 0.35f, 4.6f);
            var debrisChunks = new ResettableProp[4];
            for (int i = 0; i < 4; i++)
            {
                float dz = (i - 1.5f) * 0.36f;
                float dx = (i % 2 == 0) ? -0.18f : 0.22f;
                var chunk = AddSolidBox($"JunctionDebris_{i}", puzzles, new Vector3(-10.55f + dx, 0.22f, 4.6f + dz),
                    new Vector3(0.32f, 0.28f, 0.32f), m.Cardboard, PhysicsLayers.DynamicProp, SurfaceType.Concrete);
                var cRb = chunk.AddComponent<Rigidbody>();
                cRb.mass = 0.65f;
                cRb.linearDamping = 0.3f;
                cRb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                chunk.AddComponent<PhysicsNoiseEmitter>().Configure(soundBus, SurfaceType.Concrete);
                debrisChunks[i] = chunk.AddComponent<ResettableProp>();
                debrisChunks[i].Configure($"junction_debris_{i}", keyItem: false, minY: -0.5f);
            }
            var junctionDebris = debrisSocketGo.AddComponent<ClogSocket>();
            junctionDebris.Configure(debrisChunks, 1.45f, juncLed.GetComponent<Renderer>());

            var cableMount = new GameObject("CableSocketMount").transform;
            cableMount.SetParent(puzzles, false);
            cableMount.position = new Vector3(-10.75f, 0.68f, 4.6f);
            var cableSocketGo = new GameObject("CableJunctionSocket");
            cableSocketGo.transform.SetParent(puzzles, false);
            cableSocketGo.transform.position = new Vector3(-10.55f, 0.68f, 4.6f);
            var cableCol = cableSocketGo.AddComponent<BoxCollider>();
            cableCol.isTrigger = true;
            cableCol.size = new Vector3(1.8f, 1.6f, 1.8f);
            var cableSocket = cableSocketGo.AddComponent<KeySocket>();
            cableSocket.Configure("supply_coupler", cableMount, juncLed.GetComponent<Renderer>());
            cableSocket.SetPrerequisites(junctionDebris, powerGated: false,
                debrisMsg: "Junction obstructed — clear maintenance debris first");

            var couplerGo = AddSolidBox("PowerCableCoupler", puzzles, new Vector3(-9.2f, 0.26f, 3.35f), new Vector3(0.46f, 0.34f, 0.56f), m.Brass, PhysicsLayers.DynamicProp, SurfaceType.Metal);
            var couplerRb = couplerGo.AddComponent<Rigidbody>();
            couplerRb.mass = 1.4f;
            couplerRb.linearDamping = 0.3f;
            couplerRb.interpolation = RigidbodyInterpolation.Interpolate;
            couplerRb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            couplerGo.AddComponent<PhysicsNoiseEmitter>().Configure(soundBus, SurfaceType.Metal);
            couplerGo.AddComponent<ResettableProp>().Configure("supply_coupler", keyItem: true, minY: -0.5f);
            var couplerTerminal = new GameObject("CableTerminal").transform;
            couplerTerminal.SetParent(couplerGo.transform, false);
            couplerTerminal.localPosition = new Vector3(0f, 0f, -0.5f);
            var coupler = couplerGo.AddComponent<CableCouplerProp>();
            coupler.Configure(conduitOrigin, couplerTerminal, m.Iron, sag: 0.48f);

            // === STAGE 3: INVESTIGATIVE UV WIRING DIAGRAM + 3 MECHANICAL CIRCUIT RELAYS (A / B / C) ===
            var uvPlaque = GameObject.CreatePrimitive(PrimitiveType.Quad);
            uvPlaque.name = "UVReveal_WiringBoard";
            uvPlaque.transform.SetParent(puzzles, false);
            uvPlaque.transform.localPosition = new Vector3(4.56f, 2.05f, 2.55f);
            uvPlaque.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            uvPlaque.transform.localScale = new Vector3(1.65f, 1.65f, 1f);
            uvPlaque.GetComponent<MeshRenderer>().sharedMaterial = uvRevealMat;
            Object.DestroyImmediate(uvPlaque.GetComponent<Collider>());
            AddDecorBox("UVFrame_T", decor, new Vector3(4.57f, 2.91f, 2.55f), new Vector3(0.08f, 0.10f, 1.80f), m.Brass);
            AddDecorBox("UVFrame_B", decor, new Vector3(4.57f, 1.19f, 2.55f), new Vector3(0.08f, 0.10f, 1.80f), m.Brass);

            // Boiler Service Relay Panel (3 bumpable physical switches; UV diagram identifies Circuit B!)
            AddDecorBox("RelayPanel_Backplate", decor, new Vector3(4.52f, 0.85f, 2.25f), new Vector3(0.14f, 1.25f, 2.35f), m.Iron);
            var relayA = BuildCircuitRelay(puzzles, "CircuitRelay_A", "Circuit A", false, new Vector3(4.36f, 0.78f, 1.45f), m, "Circuit A: Exhaust Vent — not linked to Boiler Bay Gate");
            var relayB = BuildCircuitRelay(puzzles, "CircuitRelay_B", "Circuit B", true, new Vector3(4.36f, 0.78f, 2.25f), m, "");
            var relayC = BuildCircuitRelay(puzzles, "CircuitRelay_C", "Circuit C", false, new Vector3(4.36f, 0.78f, 3.05f), m, "Circuit C: Sump Auxiliary — inactive");
            var allRelays = new[] { relayA, relayB, relayC };

            var boilerGateRoot = new GameObject("BoilerBayGate");
            boilerGateRoot.transform.SetParent(puzzles, false);
            boilerGateRoot.transform.localPosition = new Vector3(4.8f, 0f, -0.2f);
            var boilerLeaf = AddSolidBox("BoilerGateLeaf", boilerGateRoot.transform, new Vector3(0f, 1.6f, 0f), new Vector3(0.28f, 3.2f, 3.6f), m.Steel, PhysicsLayers.Walkable, SurfaceType.Metal);
            var boilerLed = AddDecorBox("BoilerGateLED", boilerGateRoot.transform, new Vector3(-0.22f, 3.45f, 0f), new Vector3(0.14f, 0.28f, 0.56f), m.EmergencyRed);
            var boilerGate = boilerGateRoot.AddComponent<PuzzleDoor>();
            boilerGate.Configure(null, null, null, boilerLeaf.transform, new[] { boilerLed.GetComponent<Renderer>() }, new Vector3(0f, 3.2f, 0f));
            boilerGate.SetRequiredRelays(new[] { relayB });

            // Brass conduit from Relay Panel into Boiler Gate motor
            AddDecorBox("Conduit_Stage1_A", decor, new Vector3(4.56f, 3.45f, 1.28f), new Vector3(0.08f, 0.08f, 2.95f), m.Brass);
            AddDecorBox("Conduit_Stage1_B", decor, new Vector3(4.56f, 2.30f, 2.25f), new Vector3(0.08f, 2.35f, 0.08f), m.Brass);

            // === STAGE 2: BOILER RAMP (Alt Chair Route) + DUCT LEDGE + MAIN FUSE + BREAKER PANEL ===
            var catwalkRamp = AddSolidBox("BoilerSteelRamp", arch, new Vector3(6.6f, 0.48f, 0.0f), new Vector3(2.2f, 0.22f, 3.8f), m.Steel, PhysicsLayers.Walkable, SurfaceType.Metal);
            catwalkRamp.transform.localRotation = Quaternion.Euler(-15f, 0f, 0f);
            AddSolidBox("BoilerCatwalk", arch, new Vector3(6.6f, 0.475f, 2.75f), new Vector3(2.6f, 0.95f, 1.9f), m.Steel, PhysicsLayers.Walkable, SurfaceType.Metal);
            var pusher = AddSolidBox("DuctPusherCrate", puzzles, new Vector3(7.4f, 1.26f, 2.9f), new Vector3(0.62f, 0.62f, 0.62f), m.Cardboard, PhysicsLayers.DynamicProp, SurfaceType.Wood);
            var pusherRb = pusher.AddComponent<Rigidbody>();
            pusherRb.mass = 2.0f;
            pusherRb.linearDamping = 0.35f;
            pusherRb.interpolation = RigidbodyInterpolation.Interpolate;
            pusherRb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            pusher.AddComponent<PhysicsNoiseEmitter>().Configure(soundBus, SurfaceType.Wood);
            pusher.AddComponent<ResettableProp>().Configure("duct_pusher", keyItem: false, minY: -0.5f);

            // Interior HVAC Duct Ledge inside Electrical Crib (top at y = 0.80m, aligned straight with DeskFan nozzle!)
            AddSolidBox("Crib_HvacDuctLedge", arch, new Vector3(9.2f, 0.40f, 4.7f), new Vector3(3.4f, 0.80f, 1.0f), m.Steel, PhysicsLayers.Walkable, SurfaceType.Metal);

            // Main Fuse Cartridge perched on the Duct Ledge!
            var mainFuse = (GameObject)PrefabUtility.InstantiatePrefab(p.MainFuseCartridge);
            mainFuse.name = "MainFuseCartridge";
            mainFuse.transform.SetParent(puzzles, false);
            mainFuse.transform.position = new Vector3(9.2f, 0.82f, 4.7f);

            // Main Breaker Panel (KeySocket) on North Workshop wall
            var breakerPanel = PlacePrefab(p.ElectricalPanel, "MainBreakerPanel", puzzles, new Vector3(3.4f, 0f, 11.78f), 0f);
            var breakerLed = AddDecorBox("BreakerStatusLED", breakerPanel.transform, new Vector3(0f, 2.55f, -0.24f), new Vector3(0.45f, 0.22f, 0.08f), m.EmergencyRed);
            var fuseMount = new GameObject("FuseMount").transform;
            fuseMount.SetParent(breakerPanel.transform, false);
            fuseMount.localPosition = new Vector3(0f, 1.25f, -0.32f);

            var breakerTriggerGo = new GameObject("KeySocket_MainBreaker");
            breakerTriggerGo.transform.SetParent(puzzles, false);
            breakerTriggerGo.transform.position = new Vector3(3.4f, 0.95f, 10.6f);
            var breakerCol = breakerTriggerGo.AddComponent<BoxCollider>();
            breakerCol.isTrigger = true;
            breakerCol.size = new Vector3(2.6f, 1.9f, 2.4f);
            var breakerSocket = breakerTriggerGo.AddComponent<KeySocket>();
            breakerSocket.Configure("main_fuse", fuseMount, breakerLed.GetComponent<Renderer>());
            breakerSocket.SetPrerequisites(null, powerGated: true,
                unpoweredMsg: "Power unavailable — reconnect main supply cable");

            // Conduit linking Breaker Panel directly to North Bulkhead Door
            AddDecorBox("Conduit_Breaker_H", decor, new Vector3(2.25f, 3.88f, 11.92f), new Vector3(2.4f, 0.09f, 0.09f), m.Brass);

            // North Service Bulkhead Door (unlocked directly by restored Main Breaker — zero floor pressure plate!)
            var bulkheadRoot = new GameObject("NorthBulkheadDoor");
            bulkheadRoot.transform.SetParent(puzzles, false);
            bulkheadRoot.transform.localPosition = new Vector3(0f, 0f, 12.2f);
            var bulkheadLeaf = AddSolidBox("BulkheadLeaf", bulkheadRoot.transform, new Vector3(0f, 1.8f, 0f), new Vector3(4.4f, 3.6f, 0.44f), m.Steel, PhysicsLayers.Walkable, SurfaceType.Metal);
            var bLed1 = AddDecorBox("BulkheadLED_1", bulkheadRoot.transform, new Vector3(-0.75f, 4.15f, -0.34f), new Vector3(0.55f, 0.28f, 0.14f), m.EmergencyRed);
            var bulkheadDoor = bulkheadRoot.AddComponent<PuzzleDoor>();
            bulkheadDoor.Configure(
                null,
                new[] { breakerSocket },
                null,
                bulkheadLeaf.transform,
                new[] { bLed1.GetComponent<Renderer>() },
                new Vector3(0f, 3.6f, 0f));

            var goalGo = new GameObject("RoomExitGoalTrigger");
            goalGo.transform.position = new Vector3(0f, 1.5f, 15.6f);
            var goalCol = goalGo.AddComponent<BoxCollider>();
            goalCol.isTrigger = true;
            goalCol.size = new Vector3(6.2f, 3.0f, 3.8f);
            var goalTrigger = goalGo.AddComponent<RoomExitGoalTrigger>();
            goalTrigger.Configure(bulkheadDoor);

            // Cross-scene Lobby links (non-destructive additions preserving all M01 geometry & puzzles)
            var spawnFromLobby = new GameObject("Spawn_FromLobby");
            spawnFromLobby.transform.position = new Vector3(0f, 1.35f, -11.0f);
            spawnFromLobby.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            spawnFromLobby.AddComponent<SceneSpawnPoint>().Configure("FromLobby", defaultSpawn: true);

            var entryPortalGo = new GameObject("Portal_ToLobby_Entry");
            entryPortalGo.transform.SetParent(puzzles, false);
            entryPortalGo.transform.position = new Vector3(0f, 1.5f, -13.0f);
            var entryPortalCol = entryPortalGo.AddComponent<BoxCollider>();
            entryPortalCol.isTrigger = true;
            entryPortalCol.size = new Vector3(4.6f, 3.0f, 1.0f);
            entryPortalGo.AddComponent<ScenePortalTrigger>().Configure(
                sceneName: "R00_GrandLobby",
                spawnId: "FromMaintenance",
                door: null,
                stopper: null,
                graceSeconds: 1.2f,
                saveOnTransition: true);

            var returnPortalGo = new GameObject("Portal_ToLobby_Return");
            returnPortalGo.transform.SetParent(puzzles, false);
            returnPortalGo.transform.position = new Vector3(0f, 1.5f, 17.3f);
            var returnPortalCol = returnPortalGo.AddComponent<BoxCollider>();
            returnPortalCol.isTrigger = true;
            returnPortalCol.size = new Vector3(5.4f, 3.0f, 1.2f);
            returnPortalGo.AddComponent<ScenePortalTrigger>().Configure(
                sceneName: "M03_SumpPumpRoom",
                spawnId: "FromM01",
                door: bulkheadDoor,
                stopper: null,
                graceSeconds: 1.2f,
                saveOnTransition: true);

            // Return spawns & West-wall side doors to M02 (Alt Route) and O01 (Testing Bay)
            var spawnFromM03 = new GameObject("Spawn_FromM03");
            spawnFromM03.transform.position = new Vector3(0f, 1.35f, 14.8f);
            spawnFromM03.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            spawnFromM03.AddComponent<SceneSpawnPoint>().Configure("FromM03", defaultSpawn: false);

            var spawnFromM02 = new GameObject("Spawn_FromM02");
            spawnFromM02.transform.position = new Vector3(-9.5f, 1.35f, -4.2f);
            spawnFromM02.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            spawnFromM02.AddComponent<SceneSpawnPoint>().Configure("FromM02", defaultSpawn: false);

            var portalToM02 = new GameObject("Portal_ToM02");
            portalToM02.transform.SetParent(puzzles, false);
            portalToM02.transform.position = new Vector3(-11.4f, 1.5f, -4.2f);
            var pM02Col = portalToM02.AddComponent<BoxCollider>();
            pM02Col.isTrigger = true;
            pM02Col.size = new Vector3(1.1f, 3.0f, 2.4f);
            portalToM02.AddComponent<ScenePortalTrigger>().Configure("M02_ServicePassage", "FromM01", null, null, 1.2f, true);

            var spawnFromO01 = new GameObject("Spawn_FromO01");
            spawnFromO01.transform.position = new Vector3(-9.5f, 1.35f, 7.2f);
            spawnFromO01.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            spawnFromO01.AddComponent<SceneSpawnPoint>().Configure("FromO01", defaultSpawn: false);

            var portalToO01 = new GameObject("Portal_ToO01");
            portalToO01.transform.SetParent(puzzles, false);
            portalToO01.transform.position = new Vector3(-11.4f, 1.5f, 7.2f);
            var pO01Col = portalToO01.AddComponent<BoxCollider>();
            pO01Col.isTrigger = true;
            pO01Col.size = new Vector3(1.1f, 3.0f, 2.4f);
            portalToO01.AddComponent<ScenePortalTrigger>().Configure("O01_TestingBay", "FromM01", null, null, 1.2f, true);

            // === BELIEVABLE FURNITURE & STORYTELLING FILLER PROPS (USING SWAPPABLE PREFABS!) ===
            // Zone 1 — Utility Entry Corridor
            PlacePrefab(p.LockerBank, "Corridor_Lockers", decor, new Vector3(-2.62f, 0f, -10.5f), 90f);
            PlacePrefab(p.MopBucket, "Corridor_MopBucket", decor, new Vector3(2.38f, 0f, -9.8f), -25f);
            PlacePrefab(p.Noticeboard, "Corridor_Notices", decor, new Vector3(-2.88f, 2.0f, -7.6f), -90f);
            PlacePrefab(p.OilDrum, "Corridor_Drum", decor, new Vector3(2.42f, 0f, -6.9f), 0f);

            // Zone 2 — Main Maintenance Workshop
            PlacePrefab(p.Workbench, "Workshop_Workbench", decor, new Vector3(-11.15f, 0f, -1.5f), 90f);
            PlacePrefab(p.ToolCabinet, "Workshop_ToolCabinet", decor, new Vector3(-11.15f, 0f, 1.5f), 90f);
            PlacePrefab(p.StorageRack, "Workshop_Rack_W", decor, new Vector3(-11.20f, 0f, 5.2f), 90f);
            PlacePrefab(p.StorageRack, "Workshop_Rack_N", decor, new Vector3(-8.4f, 0f, 11.45f), 180f);
            PlacePrefab(p.Noticeboard, "Workshop_Noticeboard", decor, new Vector3(-11.68f, 2.52f, -1.5f), -90f);
            PlacePrefab(p.WallClock, "Workshop_WallClock", decor, new Vector3(-11.68f, 2.65f, 1.0f), -90f);
            PlacePrefab(p.OilDrum, "Workshop_Drum_1", decor, new Vector3(-10.8f, 0f, 8.6f), 0f);
            PlacePrefab(p.OilDrum, "Workshop_Drum_2", decor, new Vector3(-9.95f, 0f, 9.2f), 32f);
            PlacePrefab(p.OilDrum, "Workshop_Drum_3", decor, new Vector3(-5.8f, 0f, -4.6f), 12f);

            // 3 Heavy movable Toolboxes (3 x 4 kg = 12 kg -> alternative to Chair on Hydraulic Scale!)
            PlacePrefab(p.ToolboxProp, "Toolbox_1", puzzles, new Vector3(-8.6f, 0.02f, 4.2f), 14f);
            PlacePrefab(p.ToolboxProp, "Toolbox_2", puzzles, new Vector3(-7.6f, 0.02f, 4.3f), -18f);
            PlacePrefab(p.ToolboxProp, "Toolbox_3", puzzles, new Vector3(-8.1f, 0.02f, 5.1f), 6f);

            // Zone 3 — Boiler & Ventilation Bay
            PlacePrefab(p.BoilerUnit, "Boiler_MainTank", decor, new Vector3(11.1f, 0f, -3.4f), 0f);
            PlacePrefab(p.StorageRack, "Boiler_Rack", decor, new Vector3(11.65f, 0f, 0.6f), -90f);
            PlacePrefab(p.OilDrum, "Boiler_Drum", decor, new Vector3(6.2f, 0f, -4.4f), 0f);

            // Zone 4 — Locked Electrical Crib
            PlacePrefab(p.StorageRack, "Crib_Rack_E", decor, new Vector3(11.65f, 0f, 8.8f), -90f);
            PlacePrefab(p.ElectricalPanel, "Crib_SubPanel", decor, new Vector3(8.6f, 0f, 11.75f), 0f);

            // Zone 5 — Lobby Transition Hall
            var bench = AddSolidBox("Lobby_Bench", decor, new Vector3(2.85f, 0.44f, 15.6f), new Vector3(0.62f, 0.08f, 2.2f), m.Timber, PhysicsLayers.Walkable, SurfaceType.Wood);
            AddDecorBox("Lobby_BenchBack", bench.transform, new Vector3(0.42f, 4.0f, 0f), new Vector3(0.14f, 7.0f, 1.0f), m.TimberDark);
            AddDecorBox("Lobby_Transom", decor, new Vector3(0f, 3.85f, 17.68f), new Vector3(2.0f, 0.36f, 0.14f), m.HazardAmber);

            // === POSSESSABLES (Logically Placed Maintenance Equipment!) ===
            var chair = (GameObject)PrefabUtility.InstantiatePrefab(chairPrefab);
            chair.name = "OfficeChair_Maint";
            chair.transform.position = new Vector3(-7.6f, 0.05f, -1.8f);
            chair.transform.rotation = Quaternion.Euler(0f, -24f, 0f);

            var lamp = (GameObject)PrefabUtility.InstantiatePrefab(lampPrefab);
            lamp.name = "UVLamp_Maint";
            lamp.transform.position = new Vector3(-4.2f, 0.05f, 2.4f);
            lamp.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

            var vacuum = (GameObject)PrefabUtility.InstantiatePrefab(vacuumPrefab);
            vacuum.name = "VacuumCleaner_Maint";
            vacuum.transform.position = new Vector3(-7.2f, 0.05f, 5.2f);
            vacuum.transform.rotation = Quaternion.Euler(0f, -95f, 0f);

            var fan = (GameObject)PrefabUtility.InstantiatePrefab(fanPrefab);
            fan.name = "DeskFan_Maint";
            fan.transform.position = new Vector3(9.2f, 0.05f, 1.2f);
            fan.transform.rotation = Quaternion.Euler(0f, 0f, 0f);

            // === LIGHTING, POWER CONTROLLER & AMBIENCE ===
            var emergencyLights = new List<Light>
            {
                AddPointLight("EmergLight_Corridor", decor, new Vector3(0f, 3.6f, -9.2f), new Color(1f, 0.32f, 0.24f), 8f, 11f),
                AddPointLight("EmergLight_Bulkhead", decor, new Vector3(0f, 3.8f, 9.6f), new Color(1f, 0.32f, 0.24f), 8f, 12f)
            };

            var boilerLights = new List<Light>
            {
                AddPointLight("BoilerLight_Main", decor, new Vector3(8.8f, 3.9f, -0.5f), BorrowedBodyPalette.PendantWarm, 18f, 13f)
            };

            var workBulbs = new List<Renderer>();
            var workLights = new List<Light>
            {
                SpawnFluorescent(p.OverheadFluorescent, decor, new Vector3(-3.5f, 4.35f, 2.0f), 0f, out Renderer b1),
                SpawnFluorescent(p.OverheadFluorescent, decor, new Vector3(-3.5f, 4.35f, 8.6f), 0f, out Renderer b2),
                SpawnFluorescent(p.OverheadFluorescent, decor, new Vector3(0f, 4.35f, -9.5f), 0f, out Renderer b3)
            };
            workBulbs.Add(b1); workBulbs.Add(b2); workBulbs.Add(b3);

            // Always-on dim practical lighting so room reads richly even before power restore!
            AddPointLight("Workbench_TaskLight", decor, new Vector3(-10.1f, 2.1f, -1.5f), BorrowedBodyPalette.PendantWarm, 11f, 9.5f);
            AddPointLight("Crib_CageLight", decor, new Vector3(9.2f, 3.3f, 6.2f), BorrowedBodyPalette.PendantWarm, 13f, 10.5f);
            AddPointLight("Workshop_WindowFill", decor, new Vector3(-7.0f, 3.6f, 2.5f), BorrowedBodyPalette.WindowCool, 10f, 16f);
            AddPointLight("Lobby_Light", decor, new Vector3(0f, 3.6f, 15.6f), BorrowedBodyPalette.PendantWarm, 14f, 12f);

            // Dust motes across workshop
            BuildDustMotes(decor);

            // Ambience Controller (base room tone + spatialized electrical hum & HVAC drone)
            var hvacAnchor = new GameObject("HvacAudioAnchor").transform;
            hvacAnchor.SetParent(puzzles, false);
            hvacAnchor.position = new Vector3(9.2f, 1.8f, 4.0f);
            var ambGo = new GameObject("MaintenanceAmbience");
            var ambience = ambGo.AddComponent<MaintenanceAmbienceController>();
            ambience.Configure(breakerPanel.transform, hvacAnchor);

            // Subtle yellow surveyor inspection tags on corridor/boiler pipes (pure decor, zero spoilers)
            AddDecorBox("SurveyTag_Corridor", decor, new Vector3(1.8f, 4.52f, -8.2f), new Vector3(0.08f, 0.16f, 0.04f), m.HazardAmber);
            AddDecorBox("SurveyTag_Boiler", decor, new Vector3(-4.2f, 4.52f, 2.2f), new Vector3(0.08f, 0.16f, 0.04f), m.HazardAmber);

            // Power progression controller (4-stage interconnected electrical chain)
            var powerGo = new GameObject("MaintenancePowerController");
            var powerCtrl = powerGo.AddComponent<MaintenancePowerController>();
            powerCtrl.ConfigureElectricalChain(junctionDebris, cableSocket, allRelays, relayB, breakerSocket,
                emergencyLights.ToArray(), boilerLights.ToArray(), workLights.ToArray(), workBulbs.ToArray(), ambience);

            new GameObject("MaintenanceProgressBridge").AddComponent<MaintenanceProgressBridge>()
                .Configure(powerCtrl, goalTrigger);

            // === SPIRIT, CAMERA RIG, POSSESSION, RESET & HUD ===
            var spiritGo = (GameObject)PrefabUtility.InstantiatePrefab(spiritPrefab);
            spiritGo.transform.position = new Vector3(0f, 1.35f, -11.5f);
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
            camGo.transform.position = new Vector3(0f, 2.9f, -13.0f);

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
            exitSolver.SetPlayableBounds(new Bounds(new Vector3(0.2f, 3f, 2.2f), new Vector3(25f, 12f, 33f)), true);
            var manager = possGo.AddComponent<PossessionManager>();
            manager.ConfigureReferences(spiritController, director, spiritCamProfile, inputRouter, selector, exitSolver);

            var resetController = new GameObject("RoomResetController").AddComponent<RoomResetController>();
            resetController.ConfigureReferences(manager, inputRouter);

            new GameObject("SceneEntrySpawnApplier").AddComponent<SceneEntrySpawnApplier>()
                .Configure(spiritController, proxyGo.transform);

            var oobGo = new GameObject("PropOOBRecoveryVolume");
            oobGo.transform.position = new Vector3(0f, -6f, 0f);
            var oobCol = oobGo.AddComponent<BoxCollider>();
            oobCol.isTrigger = true;
            oobCol.size = new Vector3(100f, 2f, 100f);
            var oobComp = oobGo.AddComponent<PropOOBRecoveryVolume>();
            var oobSo = new SerializedObject(oobComp);
            oobSo.FindProperty("possessionManager").objectReferenceValue = manager;
            oobSo.ApplyModifiedPropertiesWithoutUndo();

            var m01Obj = new GameObject("M01_ObjectiveSource").AddComponent<M01RoomObjectiveSource>();
            m01Obj.Configure(powerCtrl, boilerGate, bulkheadDoor, goalTrigger);

            var uiRootGo = new GameObject("UIRoot");
            var uiDoc = uiRootGo.AddComponent<UIDocument>();
            var uiDocSo = new SerializedObject(uiDoc);
            uiDocSo.FindProperty("m_PanelSettings").objectReferenceValue = panelSettings;
            uiDocSo.ApplyModifiedPropertiesWithoutUndo();
            uiDoc.sortingOrder = 5;
            var uiMgr = uiRootGo.AddComponent<UIManager>();
            uiMgr.ConfigureReferences(manager, inputRouter, director, resetController, m01Obj);
            var pauseFacade = uiRootGo.AddComponent<PauseMenuController>();
            pauseFacade.ConfigureReferences(inputRouter, director, resetController, accessibility);

            // UI Toolkit HUD — ENVIRONMENTAL-FIRST (showObjectiveChecklist = false!)
            var hudGo = new GameObject("HUD");
            var hudDoc = hudGo.AddComponent<UIDocument>();
            var hudDocSo = new SerializedObject(hudDoc);
            hudDocSo.FindProperty("m_PanelSettings").objectReferenceValue = panelSettings;
            hudDocSo.ApplyModifiedPropertiesWithoutUndo();
            var hud = hudGo.AddComponent<PossessionHudController>();
            var hudSo = new SerializedObject(hud);
            hudSo.FindProperty("possessionManager").objectReferenceValue = manager;
            hudSo.FindProperty("inputRouter").objectReferenceValue = inputRouter;
            hudSo.FindProperty("puzzleDoor").objectReferenceValue = bulkheadDoor;
            hudSo.FindProperty("roomResetController").objectReferenceValue = resetController;
            hudSo.FindProperty("exitGoalTrigger").objectReferenceValue = goalTrigger;
            hudSo.FindProperty("showObjectiveChecklist").boolValue = false;
            hudSo.FindProperty("victoryMessage").stringValue = "MAINTENANCE WING RESTORED";
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            var dbgGo = new GameObject("DebugOverlay");
            dbgGo.transform.SetParent(hudGo.transform, false);
            var dbgDoc = dbgGo.AddComponent<UIDocument>();
            var dbgDocSo = new SerializedObject(dbgDoc);
            dbgDocSo.FindProperty("m_PanelSettings").objectReferenceValue = panelSettings;
            dbgDocSo.ApplyModifiedPropertiesWithoutUndo();
            dbgDoc.sortingOrder = 10;
            var dbg = dbgGo.AddComponent<RuntimeDebugPanel>();
            var dbgSo = new SerializedObject(dbg);
            dbgSo.FindProperty("possessionManager").objectReferenceValue = manager;
            dbgSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, MaintScenePath);
        }

        private static CircuitRelaySwitch BuildCircuitRelay(
            Transform parent,
            string name,
            string label,
            bool isTarget,
            Vector3 pos,
            MaintenanceMaterialSet m,
            string wrongFeedback)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(0.7f, 1.3f, 0.65f);

            var housing = AddDecorBox("Housing", go.transform, Vector3.zero, new Vector3(0.22f, 0.56f, 0.42f), m.Steel);
            var led = AddDecorBox("LED", go.transform, new Vector3(-0.14f, 0.18f, 0f), new Vector3(0.08f, 0.12f, 0.24f), m.EmergencyRed);
            var leverPivot = new GameObject("LeverPivot").transform;
            leverPivot.SetParent(go.transform, false);
            leverPivot.localPosition = new Vector3(-0.14f, -0.04f, 0f);
            AddDecorBox("LeverArm", leverPivot, new Vector3(-0.10f, 0.10f, 0f), new Vector3(0.24f, 0.08f, 0.08f), isTarget ? m.Brass : m.HazardAmber);

            var relay = go.AddComponent<CircuitRelaySwitch>();
            relay.Configure(name.ToLowerInvariant(), label, isTarget, powerGated: true, leverPivot, led.GetComponent<Renderer>(), wrongFeedback);
            return relay;
        }

        private static void BuildTrimAndPipes(Transform arch, Transform decor, MaintenanceMaterialSet m)
        {
            // Exposed overhead steel beams & conduit pipes across Main Workshop
            float[] beamZ = { -3.5f, 1.5f, 6.5f, 10.5f };
            foreach (float z in beamZ)
                AddDecorBox($"Beam_{z}", arch, new Vector3(0.2f, 4.82f, z), new Vector3(24.4f, 0.36f, 0.38f), m.Iron);

            AddDecorBox("Pipe_Overhead_Brass", decor, new Vector3(-4.2f, 4.62f, 3.35f), new Vector3(0.12f, 0.12f, 17.6f), m.Brass);
            AddDecorBox("Pipe_Overhead_Steel", decor, new Vector3(1.8f, 4.62f, -0.5f), new Vector3(0.14f, 0.14f, 25.0f), m.Steel);

            // Clerestory dusk windows along West Workshop wall
            float[] winZ = { -2.0f, 3.5f, 8.5f };
            foreach (float z in winZ)
            {
                AddDecorBox($"WinGlass_{z}", decor, new Vector3(-11.72f, 3.85f, z), new Vector3(0.06f, 1.25f, 3.0f), m.WindowGlass);
                AddDecorBox($"WinTop_{z}", decor, new Vector3(-11.68f, 4.50f, z), new Vector3(0.12f, 0.10f, 3.16f), m.Iron);
                AddDecorBox($"WinBot_{z}", decor, new Vector3(-11.68f, 3.20f, z), new Vector3(0.16f, 0.12f, 3.20f), m.Iron);
                AddDecorBox($"WinMullion_{z}", decor, new Vector3(-11.68f, 3.85f, z), new Vector3(0.10f, 1.25f, 0.08f), m.Iron);
            }

            // Wainscoting along main West & North walls
            AddDecorBox("Wainscot_W", decor, new Vector3(-11.72f, 0.58f, 3.35f), new Vector3(0.06f, 1.16f, 17.6f), m.Wainscot);
            AddDecorBox("Rail_W", decor, new Vector3(-11.68f, 1.18f, 3.35f), new Vector3(0.09f, 0.08f, 17.6f), m.TimberDark);
        }

        private static Light SpawnFluorescent(GameObject prefab, Transform parent, Vector3 pos, float yaw, out Renderer bulbRenderer)
        {
            var go = PlacePrefab(prefab, "FluorescentFixture", parent, pos, yaw);
            Transform bulb = go.transform.Find("Visuals/BulbStrip");
            bulbRenderer = bulb != null ? bulb.GetComponent<Renderer>() : null;
            return AddPointLight("WorkLight", go.transform, new Vector3(0f, -0.35f, 0f), BorrowedBodyPalette.PendantWarm, 18f, 15f);
        }

        private static void BuildDustMotes(Transform parent)
        {
            var go = new GameObject("ArchiveDustMotes");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(0f, 2.6f, 2.0f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true; main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(8f, 12f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.04f, 0.12f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.045f, 0.095f);
            main.startColor = BorrowedBodyPalette.DustMoteTint;
            main.maxParticles = 42;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission; emission.enabled = true; emission.rateOverTime = 4.2f;
            var shape = ps.shape; shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(22f, 4.0f, 22f);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.07f, 0.09f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.05f, 0.04f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.06f, 0.07f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(BorrowedBodyPalette.DustMoteTint, 0f), new GradientColorKey(BorrowedBodyPalette.DustMoteTint, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/Mat_DustMote_Particle.mat");
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;
        }

        private static void UpdateBootstrapInitialScene()
        {
            LobbySceneBuilder.UpdateBootstrapAndBuildSettings();
        }

        private static void UpdateBuildSettings()
        {
            LobbySceneBuilder.UpdateBootstrapAndBuildSettings();
        }

        private static void AddArchFrame(string name, Transform parent, Vector3 pos, float width, float height, float yaw, MaintenanceMaterialSet m)
        {
            var g = CreateGroup(name, parent);
            g.localPosition = pos;
            g.localRotation = Quaternion.Euler(0f, yaw, 0f);
            AddDecorBox("Jamb_L", g, new Vector3(-width * 0.5f - 0.14f, height * 0.5f, 0f), new Vector3(0.32f, height + 0.12f, 0.58f), m.Iron);
            AddDecorBox("Jamb_R", g, new Vector3(width * 0.5f + 0.14f, height * 0.5f, 0f), new Vector3(0.32f, height + 0.12f, 0.58f), m.Iron);
            AddDecorBox("Header", g, new Vector3(0f, height + 0.16f, 0f), new Vector3(width + 0.64f, 0.36f, 0.62f), m.Iron);
            AddDecorBox("HazardLip", g, new Vector3(0f, height + 0.02f, -0.31f), new Vector3(width + 0.2f, 0.10f, 0.04f), m.HazardAmber);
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

        private static Transform CreateGroup(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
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
