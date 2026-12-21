using System.Collections.Generic;
using System.IO;
using BorrowedBody.CameraRig;
using BorrowedBody.Core;
using BorrowedBody.Input;
using BorrowedBody.Player;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace BorrowedBody.Editor
{
    public static class Phase1SceneBuilder
    {
        private const string RootDir = "Assets/BorrowedBody";
        private const string MaterialsDir = RootDir + "/Art/Materials";
        private const string PrefabsPlayerDir = RootDir + "/Prefabs/Player";
        private const string SettingsDir = RootDir + "/ScriptableObjects/GameSettings";
        private const string ObjectProfilesDir = RootDir + "/ScriptableObjects/ObjectProfiles";
        private const string CameraProfilesDir = RootDir + "/ScriptableObjects/CameraProfiles";
        private const string BootstrapScenePath = RootDir + "/Scenes/Bootstrap/Bootstrap.unity";
        private const string TestRoomScenePath = RootDir + "/Scenes/TestScenes/Phase1_TestRoom.unity";

        [MenuItem("BorrowedBody/Build Phase 1 Scenes & Assets")]
        public static void BuildAll()
        {
            ApplyProjectBaseline();
            EnsureDirectories();

            var accessibility = CreateOrLoadAsset<AccessibilitySettings>(SettingsDir + "/DefaultAccessibilitySettings.asset");
            var spiritConfig = CreateOrLoadAsset<SpiritConfig>(ObjectProfilesDir + "/DefaultSpiritConfig.asset");
            var spiritCamProfile = CreateOrLoadAsset<CameraProfile>(CameraProfilesDir + "/SpiritCameraProfile.asset");
            ConfigureCameraProfileDefaults(spiritCamProfile);

            var floorMat = CreateLitMaterial(MaterialsDir + "/Mat_Floor_Concrete.mat", new Color(0.56f, 0.54f, 0.50f), 0.18f, 0.05f);
            var wallMat = CreateLitMaterial(MaterialsDir + "/Mat_Wall_Slate.mat", new Color(0.32f, 0.35f, 0.39f), 0.12f, 0.02f);
            var accentMat = CreateLitMaterial(MaterialsDir + "/Mat_Accent_Amber.mat", new Color(0.84f, 0.56f, 0.24f), 0.35f, 0.10f);
            var barrierMat = CreateLitMaterial(MaterialsDir + "/Mat_ThinBarrier_Grate.mat", new Color(0.18f, 0.20f, 0.22f), 0.65f, 0.85f);
            var propMat = CreateLitMaterial(MaterialsDir + "/Mat_TestProp_Teal.mat", new Color(0.24f, 0.56f, 0.58f), 0.35f, 0.08f);
            var spiritMat = CreateEmissiveMaterial(MaterialsDir + "/Mat_Spirit_Core.mat", new Color(0.45f, 0.90f, 1.0f), new Color(0.60f, 1.50f, 1.90f));

            var volumeProfile = CreateOrLoadVolumeProfile(MaterialsDir + "/Phase1VolumeProfile.asset");
            var spiritPrefab = CreateSpiritPrefab(spiritConfig, spiritMat);

            BuildBootstrapScene();
            BuildTestRoomScene(spiritPrefab, spiritCamProfile, accessibility, volumeProfile, floorMat, wallMat, accentMat, barrierMat, propMat);
            UpdateBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Phase1SceneBuilder] Built Phase 1 baseline assets, Bootstrap, and Phase1_TestRoom.");
        }

        public static void ApplyProjectBaseline()
        {
            // 1. Locked 60 Hz Fixed Timestep
            Time.fixedDeltaTime = 1f / 60f;
            Time.maximumDeltaTime = 0.05f;

            // 2. Named User Layers (TagManager)
            var tagAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagAssets != null && tagAssets.Length > 0)
            {
                var tagManager = new SerializedObject(tagAssets[0]);
                var layers = tagManager.FindProperty("layers");
                SetLayerName(layers, PhysicsLayers.Walkable, "Walkable");
                SetLayerName(layers, PhysicsLayers.Spirit, "Spirit");
                SetLayerName(layers, PhysicsLayers.Possessable, "Possessable");
                SetLayerName(layers, PhysicsLayers.ThinBarrier, "ThinBarrier");
                SetLayerName(layers, PhysicsLayers.Hazard, "Hazard");
                SetLayerName(layers, PhysicsLayers.SpiritTransparent, "SpiritTransparent");
                SetLayerName(layers, PhysicsLayers.CameraBlocker, "CameraBlocker");
                tagManager.ApplyModifiedPropertiesWithoutUndo();
            }

            // 3. Collision Matrix (Spirit ignores ThinBarrier; Possessable collides)
            PhysicsLayers.ApplyCollisionMatrixDefaults();

            // 4. Desktop highest URP quality tier
            int tierCount = QualitySettings.names.Length;
            if (tierCount > 0)
                QualitySettings.SetQualityLevel(tierCount - 1, true);

            AssetDatabase.SaveAssets();
        }

        private static void SetLayerName(SerializedProperty layersProp, int index, string layerName)
        {
            if (layersProp == null || index < 0 || index >= layersProp.arraySize)
                return;

            var elem = layersProp.GetArrayElementAtIndex(index);
            if (elem != null && elem.stringValue != layerName)
                elem.stringValue = layerName;
        }

        private static void EnsureDirectories()
        {
            string[] dirs =
            {
                RootDir + "/Art/Characters",
                RootDir + "/Art/Objects",
                RootDir + "/Art/Environments",
                MaterialsDir,
                RootDir + "/Art/VFX",
                RootDir + "/Audio/Objects",
                RootDir + "/Audio/Environment",
                RootDir + "/Audio/UI",
                PrefabsPlayerDir,
                RootDir + "/Prefabs/PossessableObjects",
                RootDir + "/Prefabs/Puzzles",
                RootDir + "/Prefabs/Environment",
                RootDir + "/Scenes/Bootstrap",
                RootDir + "/Scenes/Hub",
                RootDir + "/Scenes/Regions",
                RootDir + "/Scenes/TestScenes",
                ObjectProfilesDir,
                CameraProfilesDir,
                RootDir + "/ScriptableObjects/EventChannels",
                RootDir + "/ScriptableObjects/SurfaceAudio",
                SettingsDir
            };

            foreach (string dir in dirs)
            {
                if (!Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
            }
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

        private static void ConfigureCameraProfileDefaults(CameraProfile profile)
        {
            profile.profileName = "Spirit";
            profile.orbitRadius = 4.0f;
            profile.shoulderOffset = Vector3.zero;
            profile.verticalOffset = 0.45f;
            profile.targetFov = 60f;
            profile.minPitch = -25f;
            profile.maxPitch = 65f;
            profile.positionDamping = new Vector3(0.15f, 0.2f, 0.15f);
            profile.blendTime = 0.25f;
            EditorUtility.SetDirty(profile);
        }

        private static Material CreateLitMaterial(string path, Color baseColor, float smoothness, float metallic)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                {
                    Debug.LogWarning($"[Phase1SceneBuilder] Could not find URP/Lit shader; falling back to pipeline default material for {path}");
                    var defaultMat = GraphicsSettings.currentRenderPipeline != null
                        ? GraphicsSettings.currentRenderPipeline.defaultMaterial
                        : null;
                    if (defaultMat == null)
                        throw new System.InvalidOperationException("No active URP render pipeline material found.");
                    mat = new Material(defaultMat);
                }
                else
                {
                    mat = new Material(shader);
                }
                AssetDatabase.CreateAsset(mat, path);
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateEmissiveMaterial(string path, Color baseColor, Color emissionColor)
        {
            var mat = CreateLitMaterial(path, baseColor, 0.85f, 0.0f);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emissionColor);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static VolumeProfile CreateOrLoadVolumeProfile(string path)
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            if (!profile.TryGet<Tonemapping>(out var tonemapping))
            {
                tonemapping = profile.Add<Tonemapping>(true);
                tonemapping.name = "Tonemapping";
                AssetDatabase.AddObjectToAsset(tonemapping, profile);
            }
            tonemapping.mode.overrideState = true;
            tonemapping.mode.value = TonemappingMode.ACES;
            EditorUtility.SetDirty(tonemapping);

            if (!profile.TryGet<Bloom>(out var bloom))
            {
                bloom = profile.Add<Bloom>(true);
                bloom.name = "Bloom";
                AssetDatabase.AddObjectToAsset(bloom, profile);
            }
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 0.9f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.45f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.65f;
            EditorUtility.SetDirty(bloom);

            if (!profile.TryGet<Vignette>(out var vignette))
            {
                vignette = profile.Add<Vignette>(true);
                vignette.name = "Vignette";
                AssetDatabase.AddObjectToAsset(vignette, profile);
            }
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.22f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.45f;
            EditorUtility.SetDirty(vignette);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        }

        private static GameObject CreateSpiritPrefab(SpiritConfig config, Material spiritMat)
        {
            string prefabPath = PrefabsPlayerDir + "/Spirit.prefab";

            var root = new GameObject("Spirit");
            root.layer = PhysicsLayers.Spirit;

            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.radius = 0.35f;
            capsule.height = 1.0f;
            capsule.center = Vector3.zero;

            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 1f;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            rb.linearDamping = 0.5f;

            root.AddComponent<SpiritBreadcrumbTracker>();
            var controller = root.AddComponent<SpiritController>();

            var anchor = new GameObject("CameraAnchor");
            anchor.transform.SetParent(root.transform, false);
            anchor.transform.localPosition = new Vector3(0f, 0.3f, 0f);

            var bodyVisual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bodyVisual.name = "VisualCore";
            bodyVisual.layer = PhysicsLayers.Spirit;
            Object.DestroyImmediate(bodyVisual.GetComponent<Collider>());
            bodyVisual.transform.SetParent(root.transform, false);
            bodyVisual.transform.localScale = new Vector3(0.55f, 0.68f, 0.55f);
            bodyVisual.GetComponent<MeshRenderer>().sharedMaterial = spiritMat;

            var so = new SerializedObject(controller);
            so.FindProperty("config").objectReferenceValue = config;
            so.FindProperty("cameraAnchor").objectReferenceValue = anchor.transform;
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void BuildBootstrapScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var bootstrapGo = new GameObject("GameBootstrapper");
            var bootstrap = bootstrapGo.AddComponent<GameBootstrapper>();
            var sceneFlow = bootstrapGo.AddComponent<SceneFlowManager>();
            bootstrapGo.AddComponent<InputRouter>();

            var so = new SerializedObject(bootstrap);
            so.FindProperty("sceneFlowManager").objectReferenceValue = sceneFlow;
            so.FindProperty("initialWorldSceneName").stringValue = "Phase1_TestRoom";
            so.FindProperty("autoLoadInitialScene").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, BootstrapScenePath);
        }

        private static void BuildTestRoomScene(
            GameObject spiritPrefab,
            CameraProfile spiritCamProfile,
            AccessibilitySettings accessibility,
            VolumeProfile volumeProfile,
            Material floorMat,
            Material wallMat,
            Material accentMat,
            Material barrierMat,
            Material propMat)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Lighting
            var sunGo = new GameObject("Directional Light");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.96f, 0.88f);
            sun.intensity = 1.6f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);

            // Global Volume
            var volumeGo = new GameObject("Global Volume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = volumeProfile;

            // InputRouter (present for direct scene testing; GameBootstrapper keeps persistent one in Bootstrap flow)
            var inputGo = new GameObject("InputRouter");
            var inputRouter = inputGo.AddComponent<InputRouter>();

            // Environment Geometry Root
            var envRoot = new GameObject("Environment");

            // Main floor (24m x 24m, top surface at y = 0)
            CreateBox("MainFloor", envRoot.transform, new Vector3(0f, -0.5f, 0f), new Vector3(24f, 1f, 24f), floorMat, PhysicsLayers.Walkable);

            // Perimeter walls
            CreateBox("Wall_North", envRoot.transform, new Vector3(0f, 2.5f, 12f), new Vector3(24f, 5f, 0.6f), wallMat, PhysicsLayers.Walkable);
            CreateBox("Wall_South", envRoot.transform, new Vector3(0f, 2.5f, -12f), new Vector3(24f, 5f, 0.6f), wallMat, PhysicsLayers.Walkable);
            CreateBox("Wall_West", envRoot.transform, new Vector3(-12f, 2.5f, 0f), new Vector3(0.6f, 5f, 24f), wallMat, PhysicsLayers.Walkable);
            CreateBox("Wall_East", envRoot.transform, new Vector3(12f, 2.5f, 0f), new Vector3(0.6f, 5f, 24f), wallMat, PhysicsLayers.Walkable);

            // Walkable 18-degree ramp leading to elevated ledge platform
            var ramp = CreateBox("Ramp_18deg", envRoot.transform, new Vector3(-5.5f, 1.0f, 2.0f), new Vector3(3.2f, 0.4f, 7.2f), accentMat, PhysicsLayers.Walkable);
            ramp.transform.rotation = Quaternion.Euler(-18f, 0f, 0f);

            // Elevated platform (top at y ~ 2.2) with open ledge on the east side
            CreateBox("ElevatedPlatform", envRoot.transform, new Vector3(-5.5f, 1.1f, 7.6f), new Vector3(5.0f, 2.2f, 4.4f), floorMat, PhysicsLayers.Walkable);

            // Narrow Corridor (tests CinemachineDeoccluder)
            CreateBox("Corridor_Left", envRoot.transform, new Vector3(5.5f, 1.6f, 4.0f), new Vector3(0.4f, 3.2f, 7.0f), wallMat, PhysicsLayers.CameraBlocker);
            CreateBox("Corridor_Right", envRoot.transform, new Vector3(8.1f, 1.6f, 4.0f), new Vector3(0.4f, 3.2f, 7.0f), wallMat, PhysicsLayers.CameraBlocker);
            CreateBox("Corridor_Ceiling", envRoot.transform, new Vector3(6.8f, 3.2f, 4.0f), new Vector3(3.0f, 0.35f, 7.0f), wallMat, PhysicsLayers.CameraBlocker);

            // ThinBarrier Vent Grate (Spirit passes through, Possessable crate blocked)
            CreateBox("ThinBarrier_FrameLeft", envRoot.transform, new Vector3(0.5f, 1.5f, -5.0f), new Vector3(0.5f, 3.0f, 0.5f), wallMat, PhysicsLayers.Walkable);
            CreateBox("ThinBarrier_FrameRight", envRoot.transform, new Vector3(3.5f, 1.5f, -5.0f), new Vector3(0.5f, 3.0f, 0.5f), wallMat, PhysicsLayers.Walkable);
            CreateBox("ThinBarrier_Grate", envRoot.transform, new Vector3(2.0f, 1.2f, -5.0f), new Vector3(2.6f, 2.4f, 0.16f), barrierMat, PhysicsLayers.ThinBarrier);

            // Test Possessable Crate (dynamic Rigidbody on Possessable layer, blocked by ThinBarrier)
            var crate = CreateBox("TestCrate_PossessableLayer", envRoot.transform, new Vector3(2.0f, 0.45f, -3.5f), new Vector3(0.8f, 0.8f, 0.8f), propMat, PhysicsLayers.Possessable);
            var crateRb = crate.AddComponent<Rigidbody>();
            crateRb.mass = 8f;
            crateRb.interpolation = RigidbodyInterpolation.Interpolate;

            // OOB Recovery Trigger below floor
            var oobGo = new GameObject("OOBRecoveryVolume");
            oobGo.transform.position = new Vector3(0f, -6f, 0f);
            var oobCol = oobGo.AddComponent<BoxCollider>();
            oobCol.isTrigger = true;
            oobCol.size = new Vector3(80f, 2f, 80f);
            oobGo.AddComponent<OOBRecoveryTrigger>();

            // Spirit Player Instance
            var spiritGo = (GameObject)PrefabUtility.InstantiatePrefab(spiritPrefab);
            spiritGo.transform.position = new Vector3(0f, 1.35f, 0f);
            var spiritController = spiritGo.GetComponent<SpiritController>();

            // Main Camera + CinemachineBrain + URP Post-Processing
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 200f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CinemachineBrain>();
            var urpCamData = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCamData.renderPostProcessing = true;
            camGo.transform.position = new Vector3(0f, 3.0f, -4.5f);

            // CameraAnchorProxy
            var proxyGo = new GameObject("CameraAnchorProxy");
            proxyGo.transform.position = spiritController.CameraAnchor.position;

            // Cinemachine 3 Single Rig + CameraDirector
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
            var dirSo = new SerializedObject(director);
            dirSo.FindProperty("cinemachineCamera").objectReferenceValue = vcam;
            dirSo.FindProperty("orbitalFollow").objectReferenceValue = orbital;
            dirSo.FindProperty("rotationComposer").objectReferenceValue = vcamGo.GetComponent<CinemachineRotationComposer>();
            dirSo.FindProperty("deoccluder").objectReferenceValue = deoccluder;
            dirSo.FindProperty("inputRouter").objectReferenceValue = inputRouter;
            dirSo.FindProperty("accessibilitySettings").objectReferenceValue = accessibility;
            dirSo.FindProperty("anchorProxy").objectReferenceValue = proxyGo.transform;
            dirSo.FindProperty("initialTarget").objectReferenceValue = spiritController.CameraAnchor;
            dirSo.FindProperty("initialProfile").objectReferenceValue = spiritCamProfile;
            dirSo.ApplyModifiedPropertiesWithoutUndo();

            // Wire Spirit references
            var spSo = new SerializedObject(spiritController);
            spSo.FindProperty("inputRouter").objectReferenceValue = inputRouter;
            spSo.FindProperty("cameraReference").objectReferenceValue = cam.transform;
            spSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, TestRoomScenePath);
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

        private static void UpdateBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(BootstrapScenePath, true),
                new EditorBuildSettingsScene(TestRoomScenePath, true)
            };
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
