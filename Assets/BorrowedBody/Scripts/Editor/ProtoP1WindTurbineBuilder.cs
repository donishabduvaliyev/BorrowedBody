using System.Collections.Generic;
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
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace BorrowedBody.Editor
{
    /// <summary>
    /// Builds the isolated Gate P1 prototype scene Proto_P1_WindTurbine.unity to validate:
    /// Fan -> WindTurbineSwitch (braked latch & 12s decay) -> Retractable Catwalk Bridge -> OfficeChair crossing.
    /// </summary>
    public static class ProtoP1WindTurbineBuilder
    {
        private const string RootDir = "Assets/BorrowedBody";
        private const string TestScenesDir = RootDir + "/Scenes/TestScenes";
        public const string ScenePath = TestScenesDir + "/Proto_P1_WindTurbine.unity";
        private const string MaterialsDir = RootDir + "/Art/Materials";
        private const string PrefabsPlayerDir = RootDir + "/Prefabs/Player";
        private const string PrefabsPossessDir = RootDir + "/Prefabs/PossessableObjects";
        private const string SettingsDir = RootDir + "/ScriptableObjects/GameSettings";
        private const string EventChannelsDir = RootDir + "/ScriptableObjects/EventChannels";
        private const string CameraProfilesDir = RootDir + "/ScriptableObjects/CameraProfiles";

        [MenuItem("BorrowedBody/Build Proto P1 Wind Turbine Gate")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(TestScenesDir);
            PhysicsLayers.ApplyCollisionMatrixDefaults();

            var soundBus = AssetDatabase.LoadAssetAtPath<SoundBus>(EventChannelsDir + "/GlobalSoundBus.asset");
            var textures = ArchiveTextureGenerator.EnsureAllTextures();
            var m = MaintenancePrefabLibrary.EnsureMaterials(textures);

            var accessibility = AssetDatabase.LoadAssetAtPath<AccessibilitySettings>(SettingsDir + "/DefaultAccessibilitySettings.asset");
            var spiritCamProfile = AssetDatabase.LoadAssetAtPath<CameraProfile>(CameraProfilesDir + "/SpiritCameraProfile.asset");
            var volumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(MaterialsDir + "/Phase1VolumeProfile.asset");
            var panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(SettingsDir + "/HUD_PanelSettings.asset");
            var spiritPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPlayerDir + "/Spirit.prefab");
            var chairPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPossessDir + "/OfficeChair.prefab");
            var fanPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPossessDir + "/DeskFan.prefab");

            BuildScene(soundBus, accessibility, spiritCamProfile, volumeProfile, panelSettings, spiritPrefab, chairPrefab, fanPrefab, m);
            AppendToBuildSettingsIfMissing(ScenePath);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ProtoP1WindTurbineBuilder] Built Proto_P1_WindTurbine.unity successfully.");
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
            MaintenanceMaterialSet m)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var sunGo = new GameObject("Directional Light");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = BorrowedBodyPalette.KeyLightWarm;
            sun.intensity = 1.0f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(46f, -32f, 0f);

            ArchiveSceneryBuilder.ConfigureAtmosphereAndVolume(volumeProfile);
            var volGo = new GameObject("Global Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = volumeProfile;

            var inputRouter = new GameObject("InputRouter").AddComponent<InputRouter>();
            new GameObject("SurfaceFoleyRouter").AddComponent<SurfaceFoleyRouter>().Configure(soundBus);

            var env = new GameObject("Environment").transform;
            var arch = CreateGroup("Architecture", env);
            var puzzles = CreateGroup("Puzzles", env);

            // Outer 18m x 13m concrete test bay
            AddSolidBox("Floor_SouthDeck", arch, new Vector3(0f, -0.5f, -3.5f), new Vector3(18.0f, 1.0f, 5.0f), m.Floor, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Floor_NorthDeck", arch, new Vector3(0f, -0.5f, 5.0f), new Vector3(18.0f, 1.0f, 3.0f), m.Floor, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Floor_TrenchBottom", arch, new Vector3(0f, -1.1f, 1.25f), new Vector3(18.0f, 1.0f, 4.5f), m.Iron, PhysicsLayers.Walkable, SurfaceType.Concrete);

            // 18° concrete recovery ramp along East edge of trench
            var ramp = AddSolidBox("Trench_RecoveryRamp_E", arch, new Vector3(4.6f, -0.35f, -0.1f), new Vector3(2.4f, 0.25f, 2.6f), m.Steel, PhysicsLayers.Walkable, SurfaceType.Metal);
            ramp.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);

            // Outer perimeter walls (4.2m high)
            AddSolidBox("Wall_S", arch, new Vector3(0f, 2.1f, -6.2f), new Vector3(18.6f, 4.2f, 0.4f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_N", arch, new Vector3(0f, 2.1f, 6.7f), new Vector3(18.6f, 4.2f, 0.4f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_W", arch, new Vector3(-9.2f, 2.1f, 0.25f), new Vector3(0.4f, 4.2f, 13.0f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);
            AddSolidBox("Wall_E", arch, new Vector3(9.2f, 2.1f, 0.25f), new Vector3(0.4f, 4.2f, 13.0f), m.Wall, PhysicsLayers.Walkable, SurfaceType.Concrete);

            // Painted Rubber Fan Mat
            AddDecorBox("FanRubberMat", arch, new Vector3(2.0f, 0.015f, -2.2f), new Vector3(1.6f, 0.03f, 1.6f), m.HazardAmber);

            // Goal zone visual marker on North Dry Deck
            AddDecorBox("GoalZone_Marker", arch, new Vector3(0f, 0.015f, 5.0f), new Vector3(2.6f, 0.03f, 1.6f), m.BankerGreen);

            // Retractable Steel Catwalk Bridge (submerged at y=-0.58 -> rises +0.53 to flush y=-0.05)
            var bridgeGo = AddSolidBox("RetractableCatwalkBridge", puzzles, new Vector3(0f, -0.66f, 1.25f), new Vector3(2.6f, 0.16f, 4.5f), m.Steel, PhysicsLayers.Walkable, SurfaceType.Metal);
            var bridgeRb = bridgeGo.AddComponent<Rigidbody>();
            bridgeRb.isKinematic = true;
            bridgeRb.interpolation = RigidbodyInterpolation.Interpolate;
            AddDecorBox("BridgeStripe_L", bridgeGo.transform, new Vector3(-0.46f, 0.55f, 0f), new Vector3(0.06f, 0.15f, 0.98f), m.HazardAmber);
            AddDecorBox("BridgeStripe_R", bridgeGo.transform, new Vector3(0.46f, 0.55f, 0f), new Vector3(0.06f, 0.15f, 0.98f), m.HazardAmber);

            // Wall-mounted WindTurbineSwitch at (2.0, 1.0, 3.6) — 5.8m from Fan nozzle
            var turbineRoot = new GameObject("Proto_WindTurbine");
            turbineRoot.transform.SetParent(puzzles, false);
            turbineRoot.transform.position = new Vector3(2.0f, 1.0f, 3.6f);
            var tCol = turbineRoot.AddComponent<BoxCollider>();
            tCol.size = new Vector3(1.8f, 1.8f, 0.6f);
            turbineRoot.layer = PhysicsLayers.Default;

            AddDecorBox("TurbineHousing", turbineRoot.transform, Vector3.zero, new Vector3(1.75f, 1.75f, 0.35f), m.Iron);
            var rotorPivot = new GameObject("RotorPivot").transform;
            rotorPivot.SetParent(turbineRoot.transform, false);
            rotorPivot.localPosition = new Vector3(0f, 0f, -0.24f);
            for (int i = 0; i < 4; i++)
            {
                var blade = AddDecorBox($"Blade_{i}", rotorPivot, Vector3.zero, new Vector3(0.22f, 1.45f, 0.05f), m.Brass);
                blade.transform.localRotation = Quaternion.Euler(0f, 0f, i * 45f);
            }
            var needlePivot = new GameObject("GaugeNeedle").transform;
            needlePivot.SetParent(turbineRoot.transform, false);
            needlePivot.localPosition = new Vector3(0f, 1.15f, -0.22f);
            AddDecorBox("NeedleBar", needlePivot, new Vector3(0f, 0.16f, 0f), new Vector3(0.06f, 0.32f, 0.05f), m.Paper);
            var statusLed = AddDecorBox("TurbineStatusLED", turbineRoot.transform, new Vector3(0f, 1.55f, -0.20f), new Vector3(0.45f, 0.22f, 0.10f), m.HazardAmber);

            var turbine = turbineRoot.AddComponent<WindTurbineSwitch>();
            turbine.Configure(
                chargeDuration: 2.2f,
                decayDuration: 12.0f,
                rotor: rotorPivot,
                needle: needlePivot,
                platform: bridgeGo.transform,
                raisedOffset: new Vector3(0f, 0.58f, 0f),
                moveSpeed: 2.4f,
                led: statusLed.GetComponent<Renderer>(),
                permanentLatch: false,
                targetPoint: turbineRoot.transform);

            // Possessables
            var fan = (GameObject)PrefabUtility.InstantiatePrefab(fanPrefab);
            fan.name = "DeskFan_ProtoP1";
            fan.transform.position = new Vector3(2.0f, 0.05f, -2.2f);
            fan.transform.rotation = Quaternion.Euler(0f, 0f, 0f);

            var chair = (GameObject)PrefabUtility.InstantiatePrefab(chairPrefab);
            chair.name = "OfficeChair_ProtoP1";
            chair.transform.position = new Vector3(0.0f, 0.05f, -2.5f);
            chair.transform.rotation = Quaternion.Euler(0f, 0f, 0f);

            // Lighting
            AddPointLight("DeckLight_S", arch, new Vector3(0f, 3.6f, -3.0f), BorrowedBodyPalette.PendantWarm, 18f, 14f);
            AddPointLight("DeckLight_N", arch, new Vector3(1.0f, 3.6f, 4.2f), BorrowedBodyPalette.WindowCool, 18f, 14f);

            // Spirit, Camera Rig, Possession, Reset & HUD
            var spiritGo = (GameObject)PrefabUtility.InstantiatePrefab(spiritPrefab);
            spiritGo.transform.position = new Vector3(-2.5f, 1.35f, -3.5f);
            var spiritController = spiritGo.GetComponent<SpiritController>();

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 200f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CinemachineBrain>();
            camGo.transform.position = new Vector3(-2.5f, 3.2f, -5.8f);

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
            exitSolver.SetPlayableBounds(new Bounds(new Vector3(0f, 2f, 0.25f), new Vector3(18f, 10f, 12.5f)), true);
            var manager = possGo.AddComponent<PossessionManager>();
            manager.ConfigureReferences(spiritController, director, spiritCamProfile, inputRouter, selector, exitSolver);

            var resetCtrl = new GameObject("RoomResetController").AddComponent<RoomResetController>();
            resetCtrl.ConfigureReferences(manager, inputRouter);

            var hudGo = new GameObject("HUD");
            hudGo.AddComponent<UIDocument>().panelSettings = panelSettings;
            var hudSo = new SerializedObject(hudGo.AddComponent<PossessionHudController>());
            hudSo.FindProperty("possessionManager").objectReferenceValue = manager;
            hudSo.FindProperty("inputRouter").objectReferenceValue = inputRouter;
            hudSo.FindProperty("roomResetController").objectReferenceValue = resetCtrl;
            hudSo.FindProperty("showObjectiveChecklist").boolValue = false;
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static void AppendToBuildSettingsIfMissing(string scenePath)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].path == scenePath)
                {
                    list[i].enabled = true;
                    EditorBuildSettings.scenes = list.ToArray();
                    return;
                }
            }
            list.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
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

        private static void AddPointLight(string name, Transform parent, Vector3 localPos, Color color, float intensity, float range)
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
        }
    }
}
