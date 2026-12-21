using System.Collections.Generic;
using BorrowedBody.CameraRig;
using BorrowedBody.Core;
using BorrowedBody.Input;
using BorrowedBody.Objects;
using BorrowedBody.Player;
using BorrowedBody.Possession;
using BorrowedBody.Rendering;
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
    public static class Phase2SceneBuilder
    {
        private const string RootDir = "Assets/BorrowedBody";
        private const string MaterialsDir = RootDir + "/Art/Materials";
        private const string ShadersDir = RootDir + "/Art/Shaders";
        private const string PrefabsPlayerDir = RootDir + "/Prefabs/Player";
        private const string PrefabsPossessDir = RootDir + "/Prefabs/PossessableObjects";
        private const string SettingsDir = RootDir + "/ScriptableObjects/GameSettings";
        private const string ObjectProfilesDir = RootDir + "/ScriptableObjects/ObjectProfiles";
        private const string CameraProfilesDir = RootDir + "/ScriptableObjects/CameraProfiles";
        private const string BootstrapScenePath = RootDir + "/Scenes/Bootstrap/Bootstrap.unity";
        private const string Phase1ScenePath = RootDir + "/Scenes/TestScenes/Phase1_TestRoom.unity";
        private const string Phase2ScenePath = RootDir + "/Scenes/TestScenes/Phase2_PossessionTest.unity";
        private const string PcRendererPath = "Assets/Settings/PC_Renderer.asset";

        [MenuItem("BorrowedBody/Build Phase 2 Scene & Assets")]
        public static void BuildAll()
        {
            RegisterRenderingLayers();
            var outlineMaskMat = CreateShaderMaterial(MaterialsDir + "/Mat_ResonanceOutlineMask.mat", "BorrowedBody/ResonanceOutlineMask");
            var outlineCompMat = CreateShaderMaterial(MaterialsDir + "/Mat_ResonanceOutlineComposite.mat", "BorrowedBody/ResonanceOutlineComposite");
            EnsureOutlineRendererFeature(outlineMaskMat, outlineCompMat);

            var accessibility = AssetDatabase.LoadAssetAtPath<AccessibilitySettings>(SettingsDir + "/DefaultAccessibilitySettings.asset");
            var spiritCamProfile = AssetDatabase.LoadAssetAtPath<CameraProfile>(CameraProfilesDir + "/SpiritCameraProfile.asset");
            var spiritPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsPlayerDir + "/Spirit.prefab");
            var volumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(MaterialsDir + "/Phase1VolumeProfile.asset");

            var floorMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/Mat_Floor_Concrete.mat");
            var wallMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/Mat_Wall_Slate.mat");
            var accentMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/Mat_Accent_Amber.mat");
            var barrierMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/Mat_ThinBarrier_Grate.mat");
            var propMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/Mat_TestProp_Teal.mat");
            var chairFabricMat = CreateLitMaterial(MaterialsDir + "/Mat_Chair_Fabric.mat", new Color(0.20f, 0.34f, 0.48f), 0.22f, 0.0f);
            var chairMetalMat = CreateLitMaterial(MaterialsDir + "/Mat_Chair_Metal.mat", new Color(0.22f, 0.23f, 0.25f), 0.68f, 0.85f);

            var chairConfig = CreateOrLoadAsset<OfficeChairConfig>(ObjectProfilesDir + "/DefaultOfficeChairConfig.asset");
            var chairCamProfile = CreateOrLoadAsset<CameraProfile>(CameraProfilesDir + "/OfficeChairCameraProfile.asset");
            chairCamProfile.profileName = "OfficeChair";
            chairCamProfile.orbitRadius = 3.0f;
            chairCamProfile.verticalOffset = 0.65f;
            chairCamProfile.shoulderOffset = new Vector3(0f, 0.2f, 0f);
            chairCamProfile.targetFov = 62f;
            chairCamProfile.minPitch = -18f;
            chairCamProfile.maxPitch = 65f;
            chairCamProfile.positionDamping = new Vector3(0.12f, 0.18f, 0.12f);
            chairCamProfile.blendTime = 0.25f;
            EditorUtility.SetDirty(chairCamProfile);

            var chairProfile = CreateOrLoadAsset<PossessableProfile>(ObjectProfilesDir + "/OfficeChairProfile.asset");
            chairProfile.objectId = "office_chair";
            chairProfile.displayName = "Office Chair";
            chairProfile.possessionRange = 9.0f;
            chairProfile.cameraProfile = chairCamProfile;
            chairProfile.preferredLocalExitOffset = new Vector3(0f, 0f, -1.35f);
            chairProfile.enterDuration = 0.24f;
            chairProfile.exitDuration = 0.22f;
            chairProfile.hopDuration = 0.28f;
            chairProfile.hopArcHeight = 1.25f;
            chairProfile.hopTimeoutSeconds = 0.6f;
            EditorUtility.SetDirty(chairProfile);

            var panelSettings = CreateOrLoadPanelSettings(SettingsDir + "/HUD_PanelSettings.asset");
            var chairPrefab = CreateOfficeChairPrefab(chairConfig, chairProfile, chairFabricMat, chairMetalMat);

            BuildPhase2Scene(
                spiritPrefab, chairPrefab, spiritCamProfile, accessibility, volumeProfile, panelSettings,
                floorMat, wallMat, accentMat, barrierMat, propMat);

            UpdateBootstrapInitialScene();
            UpdateBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Phase2SceneBuilder] Built Phase 2 assets, Render Graph outline feature, OfficeChair prefab, and Phase2_PossessionTest scene.");
        }

        private static void RegisterRenderingLayers()
        {
            var tagAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagAssets == null || tagAssets.Length == 0)
                return;

            var tagManager = new SerializedObject(tagAssets[0]);
            var layers = tagManager.FindProperty("m_RenderingLayers");
            if (layers == null)
                return;

            while (layers.arraySize <= PhysicsLayers.TargetHighlightIndex)
                layers.InsertArrayElementAtIndex(layers.arraySize);

            layers.GetArrayElementAtIndex(PhysicsLayers.ResonanceOutlineIndex).stringValue = "ResonanceOutline";
            layers.GetArrayElementAtIndex(PhysicsLayers.TargetHighlightIndex).stringValue = "TargetHighlight";
            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Material CreateShaderMaterial(string path, string shaderName)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null)
                return mat;

            var shader = Shader.Find(shaderName);
            if (shader == null)
                throw new System.InvalidOperationException($"Shader not found: {shaderName}. Ensure {ShadersDir} compiled cleanly.");

            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void EnsureOutlineRendererFeature(Material maskMat, Material compMat)
        {
            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(PcRendererPath);
            if (rendererData == null)
            {
                Debug.LogWarning($"[Phase2SceneBuilder] Could not load {PcRendererPath}.");
                return;
            }

            foreach (var existing in rendererData.rendererFeatures)
            {
                if (existing is ResonanceOutlineRendererFeature existingOutline)
                {
                    existingOutline.FeatureSettings.maskMaterial = maskMat;
                    existingOutline.FeatureSettings.compositeMaterial = compMat;
                    EditorUtility.SetDirty(existingOutline);
                    EditorUtility.SetDirty(rendererData);
                    return;
                }
            }

            var feature = ScriptableObject.CreateInstance<ResonanceOutlineRendererFeature>();
            feature.name = "ResonanceOutlineRendererFeature";
            feature.FeatureSettings.maskMaterial = maskMat;
            feature.FeatureSettings.compositeMaterial = compMat;
            feature.FeatureSettings.passEvent = RenderPassEvent.AfterRenderingTransparents;

            AssetDatabase.AddObjectToAsset(feature, rendererData);
            rendererData.rendererFeatures.Add(feature);

            var so = new SerializedObject(rendererData);
            var mapProp = so.FindProperty("m_RendererFeatureMap");
            if (mapProp != null)
            {
                mapProp.arraySize = rendererData.rendererFeatures.Count;
                for (int i = 0; i < rendererData.rendererFeatures.Count; i++)
                {
                    if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(rendererData.rendererFeatures[i], out _, out long localId))
                        mapProp.GetArrayElementAtIndex(i).longValue = localId;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            rendererData.SetDirty();
            EditorUtility.SetDirty(rendererData);
            AssetDatabase.SaveAssets();
        }

        private static PanelSettings CreateOrLoadPanelSettings(string path)
        {
            var ps = AssetDatabase.LoadAssetAtPath<PanelSettings>(path);
            if (ps != null)
                return ps;

            ps = ScriptableObject.CreateInstance<PanelSettings>();
            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            ps.referenceResolution = new Vector2Int(1920, 1080);
            ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            ps.match = 0.5f;
            AssetDatabase.CreateAsset(ps, path);
            return ps;
        }

        private static GameObject CreateOfficeChairPrefab(
            OfficeChairConfig config,
            PossessableProfile profile,
            Material fabricMat,
            Material metalMat)
        {
            string prefabPath = PrefabsPossessDir + "/OfficeChair.prefab";

            var root = new GameObject("OfficeChair");
            root.layer = PhysicsLayers.Possessable;

            var rb = root.AddComponent<Rigidbody>();
            rb.mass = config.mass;
            rb.linearDamping = config.baseLinearDamping;
            rb.angularDamping = config.angularDamping;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var controller = root.AddComponent<OfficeChairController>();
            controller.Configure(config);

            var possessable = root.AddComponent<PossessableObject>();

            // Compound primitive colliders + stylized meshes
            AddChairPart("BaseHub", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.28f, 0f), new Vector3(0.14f, 0.22f, 0.14f), metalMat, addCollider: false);
            AddChairPart("Seat", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.50f, 0f), new Vector3(0.62f, 0.10f, 0.58f), fabricMat, addCollider: true);
            AddChairPart("Backrest", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.88f, -0.25f), new Vector3(0.56f, 0.62f, 0.10f), fabricMat, addCollider: true);
            AddChairPart("ArmLeft", root.transform, PrimitiveType.Cube, new Vector3(-0.33f, 0.68f, -0.02f), new Vector3(0.08f, 0.06f, 0.42f), metalMat, addCollider: false);
            AddChairPart("ArmRight", root.transform, PrimitiveType.Cube, new Vector3(0.33f, 0.68f, -0.02f), new Vector3(0.08f, 0.06f, 0.42f), metalMat, addCollider: false);

            // Base collision box spanning the 5-caster footprint so the chair rolls cleanly on floors/ramps.
            var baseCol = root.AddComponent<BoxCollider>();
            baseCol.center = new Vector3(0f, 0.22f, 0f);
            baseCol.size = new Vector3(0.68f, 0.44f, 0.68f);

            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f;
                var leg = AddChairPart($"CasterLeg_{i}", root.transform, PrimitiveType.Cube,
                    new Vector3(Mathf.Sin(a) * 0.24f, 0.09f, Mathf.Cos(a) * 0.24f),
                    new Vector3(0.06f, 0.05f, 0.36f), metalMat, addCollider: false);
                leg.transform.localRotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f);

                AddChairPart($"Wheel_{i}", root.transform, PrimitiveType.Sphere,
                    new Vector3(Mathf.Sin(a) * 0.34f, 0.045f, Mathf.Cos(a) * 0.34f),
                    new Vector3(0.09f, 0.09f, 0.09f), metalMat, addCollider: false);
            }

            var camAnchor = new GameObject("CameraAnchor");
            camAnchor.transform.SetParent(root.transform, false);
            camAnchor.transform.localPosition = new Vector3(0f, 0.65f, 0f);

            possessable.Configure(profile, controller, camAnchor.transform);
            EditorUtility.SetDirty(possessable);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject AddChairPart(string name, Transform parent, PrimitiveType type, Vector3 localPos, Vector3 localScale, Material mat, bool addCollider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.layer = PhysicsLayers.Possessable;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!addCollider)
                Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static void BuildPhase2Scene(
            GameObject spiritPrefab,
            GameObject chairPrefab,
            CameraProfile spiritCamProfile,
            AccessibilitySettings accessibility,
            VolumeProfile volumeProfile,
            PanelSettings panelSettings,
            Material floorMat,
            Material wallMat,
            Material accentMat,
            Material barrierMat,
            Material propMat)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Lighting & Global Volume
            var sunGo = new GameObject("Directional Light");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.96f, 0.88f);
            sun.intensity = 1.6f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);

            var volumeGo = new GameObject("Global Volume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = volumeProfile;

            // InputRouter
            var inputGo = new GameObject("InputRouter");
            var inputRouter = inputGo.AddComponent<InputRouter>();

            // Environment Geometry
            var env = new GameObject("Environment");
            CreateBox("MainFloor", env.transform, new Vector3(0f, -0.5f, 0f), new Vector3(28f, 1f, 28f), floorMat, PhysicsLayers.Walkable);
            CreateBox("Wall_North", env.transform, new Vector3(0f, 2.5f, 14f), new Vector3(28f, 5f, 0.6f), wallMat, PhysicsLayers.Walkable);
            CreateBox("Wall_South", env.transform, new Vector3(0f, 2.5f, -14f), new Vector3(28f, 5f, 0.6f), wallMat, PhysicsLayers.Walkable);
            CreateBox("Wall_West", env.transform, new Vector3(-14f, 2.5f, 0f), new Vector3(0.6f, 5f, 28f), wallMat, PhysicsLayers.Walkable);
            CreateBox("Wall_East", env.transform, new Vector3(14f, 2.5f, 0f), new Vector3(0.6f, 5f, 28f), wallMat, PhysicsLayers.Walkable);

            // Ramp & Elevated Platform
            var ramp = CreateBox("Ramp_18deg", env.transform, new Vector3(-6.5f, 1.0f, 2.5f), new Vector3(3.6f, 0.4f, 7.2f), accentMat, PhysicsLayers.Walkable);
            ramp.transform.rotation = Quaternion.Euler(-18f, 0f, 0f);
            CreateBox("ElevatedPlatform", env.transform, new Vector3(-6.5f, 1.1f, 8.1f), new Vector3(5.6f, 2.2f, 4.4f), floorMat, PhysicsLayers.Walkable);

            // Narrow Corridor (camera deocclusion check)
            CreateBox("Corridor_Left", env.transform, new Vector3(7.0f, 1.6f, 5.0f), new Vector3(0.4f, 3.2f, 7.0f), wallMat, PhysicsLayers.CameraBlocker);
            CreateBox("Corridor_Right", env.transform, new Vector3(9.8f, 1.6f, 5.0f), new Vector3(0.4f, 3.2f, 7.0f), wallMat, PhysicsLayers.CameraBlocker);
            CreateBox("Corridor_Ceiling", env.transform, new Vector3(8.4f, 3.2f, 5.0f), new Vector3(3.2f, 0.35f, 7.0f), wallMat, PhysicsLayers.CameraBlocker);

            // Obstructing Divider Wall (hides Chair_03 for LOS rejection testing)
            CreateBox("DividerWall_LOS", env.transform, new Vector3(4.5f, 1.5f, -4.5f), new Vector3(0.5f, 3.0f, 6.0f), wallMat, PhysicsLayers.Walkable);

            // ThinBarrier Vent Grate
            CreateBox("ThinBarrier_FrameLeft", env.transform, new Vector3(-2.0f, 1.5f, -6.5f), new Vector3(0.5f, 3.0f, 0.5f), wallMat, PhysicsLayers.Walkable);
            CreateBox("ThinBarrier_FrameRight", env.transform, new Vector3(1.0f, 1.5f, -6.5f), new Vector3(0.5f, 3.0f, 0.5f), wallMat, PhysicsLayers.Walkable);
            CreateBox("ThinBarrier_Grate", env.transform, new Vector3(-0.5f, 1.2f, -6.5f), new Vector3(2.6f, 2.4f, 0.16f), barrierMat, PhysicsLayers.ThinBarrier);

            // Knockable Physical Props (playful physics comedy!)
            Vector3[] propPositions =
            {
                new Vector3(1.6f, 0.45f, 6.0f),
                new Vector3(2.3f, 0.45f, 6.0f),
                new Vector3(1.95f, 1.25f, 6.0f),
                new Vector3(-1.5f, 0.45f, 7.5f),
                new Vector3(-0.8f, 0.45f, 7.5f)
            };
            for (int i = 0; i < propPositions.Length; i++)
            {
                var box = CreateBox($"PhysicsBox_{i + 1}", env.transform, propPositions[i], new Vector3(0.65f, 0.65f, 0.65f), propMat, PhysicsLayers.Default);
                var brb = box.AddComponent<Rigidbody>();
                brb.mass = 2.0f;
                brb.interpolation = RigidbodyInterpolation.Interpolate;
            }

            // OOB Recovery Volume
            var oobGo = new GameObject("OOBRecoveryVolume");
            oobGo.transform.position = new Vector3(0f, -6f, 0f);
            var oobCol = oobGo.AddComponent<BoxCollider>();
            oobCol.isTrigger = true;
            oobCol.size = new Vector3(90f, 2f, 90f);
            oobGo.AddComponent<OOBRecoveryTrigger>();

            // 3 Independently Possessable Office Chairs
            var chair1 = (GameObject)PrefabUtility.InstantiatePrefab(chairPrefab);
            chair1.name = "OfficeChair_01";
            chair1.transform.position = new Vector3(0f, 0.05f, 3.6f);

            var chair2 = (GameObject)PrefabUtility.InstantiatePrefab(chairPrefab);
            chair2.name = "OfficeChair_02";
            chair2.transform.position = new Vector3(-3.6f, 0.05f, 4.4f);

            var chair3 = (GameObject)PrefabUtility.InstantiatePrefab(chairPrefab);
            chair3.name = "OfficeChair_03_BehindWall";
            chair3.transform.position = new Vector3(7.2f, 0.05f, -4.5f);

            // Spirit Player
            var spiritGo = (GameObject)PrefabUtility.InstantiatePrefab(spiritPrefab);
            spiritGo.transform.position = new Vector3(0f, 1.35f, -0.5f);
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
            camGo.transform.position = new Vector3(0f, 2.8f, -4.8f);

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

            // Wire Spirit references
            var spSo = new SerializedObject(spiritController);
            spSo.FindProperty("inputRouter").objectReferenceValue = inputRouter;
            spSo.FindProperty("cameraReference").objectReferenceValue = cam.transform;
            spSo.ApplyModifiedPropertiesWithoutUndo();

            // PossessionManager + TargetSelector + SafeExitSolver
            var possGo = new GameObject("PossessionSystem");
            var selector = possGo.AddComponent<TargetSelector>();
            var exitSolver = possGo.AddComponent<SafeExitSolver>();
            exitSolver.SetPlayableBounds(new Bounds(new Vector3(0f, 3f, 0f), new Vector3(26f, 12f, 26f)), true);
            var manager = possGo.AddComponent<PossessionManager>();
            manager.ConfigureReferences(spiritController, director, spiritCamProfile, inputRouter, selector, exitSolver);

            // UI Toolkit HUD + Dev Debug Panel
            var hudGo = new GameObject("HUD");
            var uiDoc = hudGo.AddComponent<UIDocument>();
            uiDoc.panelSettings = panelSettings;
            var hud = hudGo.AddComponent<PossessionHudController>();
            var hudSo = new SerializedObject(hud);
            hudSo.FindProperty("possessionManager").objectReferenceValue = manager;
            hudSo.FindProperty("inputRouter").objectReferenceValue = inputRouter;
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            // Dev Debug Panel on its own child UIDocument
            var dbgGo = new GameObject("DebugOverlay");
            dbgGo.transform.SetParent(hudGo.transform, false);
            var dbgDoc = dbgGo.AddComponent<UIDocument>();
            dbgDoc.panelSettings = panelSettings;
            dbgDoc.sortingOrder = 10;
            var dbg = dbgGo.AddComponent<RuntimeDebugPanel>();
            var dbgSo = new SerializedObject(dbg);
            dbgSo.FindProperty("possessionManager").objectReferenceValue = manager;
            dbgSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, Phase2ScenePath);
        }

        private static void UpdateBootstrapInitialScene()
        {
            Scene bootstrap = EditorSceneManager.OpenScene(BootstrapScenePath, OpenSceneMode.Single);
            var boot = Object.FindAnyObjectByType<GameBootstrapper>();
            if (boot != null)
            {
                var so = new SerializedObject(boot);
                so.FindProperty("initialWorldSceneName").stringValue = "Phase2_PossessionTest";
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
