using System.IO;
using BorrowedBody.Atmosphere;
using BorrowedBody.Core;
using BorrowedBody.Puzzles;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BorrowedBody.Editor
{
    public struct LobbyMaterialSet
    {
        public MaintenanceMaterialSet Maint;
        public Material MarbleTile;
        public Material ArchiveCloth;
        public Material Foliage;
        public Material Terracotta;
        public Material PlasterCream;
        public Material SkylightGlass;
        public Material LedgerDark;
        public Material IndicatorRed;
        public Material IndicatorGreen;
    }

    public struct LobbyPrefabSet
    {
        public GameObject ReceptionDesk;
        public GameObject Bench;
        public GameObject MovingStack;
        public GameObject MailCubbies;
        public GameObject ParlorPalm;
        public GameObject ElevatorFacade;
        public GameObject DoorStopper;
    }

    /// <summary>
    /// Builds reusable R00 Grand Lobby environment & puzzle prefabs with strict Root/Visuals separation
    /// and bottom-center pivots (y = 0) for future production asset swaps.
    /// Zero premature Claire Mercer / murder text on any prop.
    /// </summary>
    public static class LobbyPrefabLibrary
    {
        private const string MaterialsDir = "Assets/BorrowedBody/Art/Materials";
        private const string EnvPrefabsDir = "Assets/BorrowedBody/Prefabs/Environment";
        private const string PuzPrefabsDir = "Assets/BorrowedBody/Prefabs/Puzzles";

        public static LobbyMaterialSet EnsureMaterials(ArchiveTextureSet textures)
        {
            var maint = MaintenancePrefabLibrary.EnsureMaterials(textures);
            return new LobbyMaterialSet
            {
                Maint = maint,
                MarbleTile = CreateTexturedLit("Mat_Lobby_MarbleTile", new Color(0.92f, 0.90f, 0.86f), 0.56f, 0.04f, textures.ExitTiles, new Vector2(4f, 4f)),
                ArchiveCloth = CreateLit("Mat_Lobby_ArchiveCloth", BorrowedBodyPalette.ArchiveCloth, 0.08f, 0f),
                Foliage = CreateLit("Mat_Lobby_Foliage", BorrowedBodyPalette.FoliageDusty, 0.18f, 0f),
                Terracotta = CreateLit("Mat_Lobby_Terracotta", BorrowedBodyPalette.TerracottaPot, 0.16f, 0f),
                PlasterCream = CreateTexturedLit("Mat_Lobby_PlasterCream", new Color(0.76f, 0.74f, 0.70f), 0.16f, 0f, textures.Plaster, new Vector2(3f, 1.5f)),
                SkylightGlass = CreateEmissive("Mat_Lobby_SkylightGlass", BorrowedBodyPalette.WindowCool, BorrowedBodyPalette.WindowCool * 1.1f, 0.82f, 0.08f),
                LedgerDark = CreateLit("Mat_Lobby_LedgerDark", new Color(0.24f, 0.17f, 0.14f), 0.30f, 0.05f),
                IndicatorRed = CreateEmissive("Mat_Lobby_IndicatorRed", new Color(0.92f, 0.24f, 0.20f), new Color(1.3f, 0.22f, 0.18f), 0.6f, 0f),
                IndicatorGreen = CreateEmissive("Mat_Lobby_IndicatorGreen", new Color(0.22f, 0.88f, 0.45f), new Color(0.24f, 1.4f, 0.55f), 0.6f, 0f)
            };
        }

        public static LobbyPrefabSet EnsureAllPrefabs(SoundBus soundBus, LobbyMaterialSet lm)
        {
            Directory.CreateDirectory(EnvPrefabsDir);
            Directory.CreateDirectory(PuzPrefabsDir);

            return new LobbyPrefabSet
            {
                ReceptionDesk = SavePrefab($"{EnvPrefabsDir}/Env_LobbyReceptionDesk.prefab", BuildReceptionDesk(lm)),
                Bench = SavePrefab($"{EnvPrefabsDir}/Env_LobbyBench.prefab", BuildLobbyBench(lm)),
                MovingStack = SavePrefab($"{EnvPrefabsDir}/Env_LobbyMovingStack.prefab", BuildMovingStack(lm)),
                MailCubbies = SavePrefab($"{EnvPrefabsDir}/Env_LobbyMailCubbies.prefab", BuildMailCubbies(lm)),
                ParlorPalm = SavePrefab($"{EnvPrefabsDir}/Env_LobbyParlorPalm.prefab", BuildParlorPalm(lm)),
                ElevatorFacade = SavePrefab($"{EnvPrefabsDir}/Env_LobbyElevatorFacade.prefab", BuildElevatorFacade(lm)),
                DoorStopper = SavePrefab($"{PuzPrefabsDir}/Env_LobbyDoorStopper.prefab", BuildDoorStopper(soundBus, lm))
            };
        }

        private static GameObject BuildReceptionDesk(LobbyMaterialSet lm)
        {
            var root = CreateRoot("Env_LobbyReceptionDesk", PhysicsLayers.Walkable, SurfaceType.Wood,
                new Vector3(0f, 0.52f, 0f), new Vector3(2.8f, 1.04f, 0.92f), out Transform v);

            var m = lm.Maint;
            AddBox(v, "BasePlinth", new Vector3(0f, 0.08f, 0f), new Vector3(2.74f, 0.16f, 0.86f), m.TimberDark);
            AddBox(v, "DeskBody", new Vector3(0f, 0.52f, 0f), new Vector3(2.68f, 0.80f, 0.82f), m.Timber);
            AddBox(v, "CounterTop", new Vector3(0f, 0.96f, 0f), new Vector3(2.84f, 0.09f, 0.98f), m.TimberDark);
            AddBox(v, "BrassTrim_Front", new Vector3(0f, 0.52f, 0.42f), new Vector3(2.58f, 0.06f, 0.04f), m.Brass);
            AddBox(v, "BrassTrim_Top", new Vector3(0f, 1.00f, 0.47f), new Vector3(2.82f, 0.04f, 0.04f), m.Brass);

            // Open Reception Ledger (blank ruled sheets — zero spoilers!)
            AddBox(v, "Ledger_Cover", new Vector3(-0.42f, 1.02f, 0.05f), new Vector3(0.56f, 0.03f, 0.38f), lm.LedgerDark);
            AddBox(v, "Ledger_PageL", new Vector3(-0.55f, 1.04f, 0.05f), new Vector3(0.24f, 0.015f, 0.33f), m.Paper);
            AddBox(v, "Ledger_PageR", new Vector3(-0.29f, 1.04f, 0.05f), new Vector3(0.24f, 0.015f, 0.33f), m.Paper);

            // Closed Clipboard (future Hollis notes!)
            AddBox(v, "Clipboard_Board", new Vector3(0.32f, 1.02f, 0.14f), new Vector3(0.24f, 0.02f, 0.32f), m.TimberDark);
            AddBox(v, "Clipboard_Sheet", new Vector3(0.32f, 1.035f, 0.14f), new Vector3(0.20f, 0.01f, 0.27f), m.Paper);
            AddBox(v, "Clipboard_Clip", new Vector3(0.32f, 1.05f, 0.27f), new Vector3(0.09f, 0.025f, 0.05f), m.Brass);

            // Banker's Desk Lamp
            AddPrim(v, "Lamp_Base", PrimitiveType.Cylinder, new Vector3(0.92f, 1.03f, -0.14f), new Vector3(0.20f, 0.03f, 0.20f), m.Brass);
            AddPrim(v, "Lamp_Stem", PrimitiveType.Cylinder, new Vector3(0.92f, 1.24f, -0.14f), new Vector3(0.04f, 0.20f, 0.04f), m.Brass);
            AddBox(v, "Lamp_Shade", new Vector3(0.92f, 1.42f, -0.10f), new Vector3(0.34f, 0.11f, 0.20f), m.BankerGreen);

            // Rotary Phone Silhouette
            AddBox(v, "Phone_Base", new Vector3(-1.02f, 1.05f, -0.16f), new Vector3(0.22f, 0.09f, 0.20f), m.Iron);
            AddBox(v, "Phone_Handset", new Vector3(-1.02f, 1.12f, -0.16f), new Vector3(0.26f, 0.05f, 0.06f), m.Iron);
            return root;
        }

        private static GameObject BuildLobbyBench(LobbyMaterialSet lm)
        {
            var root = CreateRoot("Env_LobbyBench", PhysicsLayers.Walkable, SurfaceType.Wood,
                new Vector3(0f, 0.44f, 0f), new Vector3(2.4f, 0.88f, 0.68f), out Transform v);
            var m = lm.Maint;
            AddBox(v, "Seat", new Vector3(0f, 0.46f, 0f), new Vector3(2.38f, 0.08f, 0.58f), m.Timber);
            AddBox(v, "Backrest", new Vector3(0f, 0.74f, -0.26f), new Vector3(2.38f, 0.40f, 0.07f), m.TimberDark);
            AddBox(v, "Leg_FL", new Vector3(-1.04f, 0.23f, 0.22f), new Vector3(0.08f, 0.46f, 0.08f), m.Iron);
            AddBox(v, "Leg_FR", new Vector3(1.04f, 0.23f, 0.22f), new Vector3(0.08f, 0.46f, 0.08f), m.Iron);
            AddBox(v, "Leg_BL", new Vector3(-1.04f, 0.36f, -0.22f), new Vector3(0.08f, 0.72f, 0.08f), m.Iron);
            AddBox(v, "Leg_BR", new Vector3(1.04f, 0.36f, -0.22f), new Vector3(0.08f, 0.72f, 0.08f), m.Iron);
            AddBox(v, "Arm_L", new Vector3(-1.14f, 0.62f, 0f), new Vector3(0.08f, 0.06f, 0.58f), m.TimberDark);
            AddBox(v, "Arm_R", new Vector3(1.14f, 0.62f, 0f), new Vector3(0.08f, 0.06f, 0.58f), m.TimberDark);
            return root;
        }

        private static GameObject BuildMovingStack(LobbyMaterialSet lm)
        {
            var root = CreateRoot("Env_LobbyMovingStack", PhysicsLayers.Walkable, SurfaceType.Wood,
                new Vector3(0f, 0.62f, 0f), new Vector3(1.35f, 1.24f, 1.05f), out Transform v);
            var m = lm.Maint;
            AddBox(v, "Crate_Large", new Vector3(-0.25f, 0.34f, -0.10f), new Vector3(0.76f, 0.68f, 0.68f), m.Cardboard);
            AddBox(v, "Crate_Tape1", new Vector3(-0.25f, 0.685f, -0.10f), new Vector3(0.76f, 0.015f, 0.12f), m.Paper);
            AddBox(v, "Crate_Side", new Vector3(0.36f, 0.24f, 0.16f), new Vector3(0.54f, 0.48f, 0.54f), m.Cardboard)
                .transform.localRotation = Quaternion.Euler(0f, 14f, 0f);
            AddBox(v, "Crate_Top", new Vector3(-0.20f, 0.90f, -0.14f), new Vector3(0.50f, 0.44f, 0.46f), m.Cardboard)
                .transform.localRotation = Quaternion.Euler(0f, -9f, 0f);
            AddBox(v, "Label", new Vector3(-0.25f, 0.40f, 0.245f), new Vector3(0.24f, 0.16f, 0.01f), m.Paper);
            return root;
        }

        private static GameObject BuildMailCubbies(LobbyMaterialSet lm)
        {
            var root = CreateRoot("Env_LobbyMailCubbies", PhysicsLayers.Walkable, SurfaceType.Wood,
                new Vector3(0f, 1.05f, 0f), new Vector3(2.2f, 2.1f, 0.44f), out Transform v);
            var m = lm.Maint;
            AddBox(v, "Cabinet_Back", new Vector3(0f, 1.05f, -0.18f), new Vector3(2.16f, 2.06f, 0.08f), m.TimberDark);
            AddBox(v, "Cabinet_SideL", new Vector3(-1.04f, 1.05f, 0f), new Vector3(0.08f, 2.08f, 0.44f), m.TimberDark);
            AddBox(v, "Cabinet_SideR", new Vector3(1.04f, 1.05f, 0f), new Vector3(0.08f, 2.08f, 0.44f), m.TimberDark);
            AddBox(v, "Cabinet_Top", new Vector3(0f, 2.06f, 0f), new Vector3(2.24f, 0.10f, 0.48f), m.TimberDark);
            AddBox(v, "Cabinet_Bot", new Vector3(0f, 0.08f, 0f), new Vector3(2.16f, 0.16f, 0.44f), m.TimberDark);

            for (int r = 0; r < 4; r++)
                AddBox(v, $"Shelf_{r}", new Vector3(0f, 0.45f + r * 0.40f, 0.02f), new Vector3(2.00f, 0.05f, 0.36f), m.Timber);
            for (int c = -2; c <= 2; c++)
                AddBox(v, $"Div_{c}", new Vector3(c * 0.40f, 1.15f, 0.02f), new Vector3(0.04f, 1.72f, 0.34f), m.Timber);
            // Scattered uncollected letters
            AddBox(v, "Letter_1", new Vector3(-0.62f, 0.90f, 0.08f), new Vector3(0.22f, 0.03f, 0.16f), m.Paper);
            AddBox(v, "Letter_2", new Vector3(0.20f, 1.30f, 0.08f), new Vector3(0.24f, 0.03f, 0.16f), m.Paper);
            AddBox(v, "BrassPlaque", new Vector3(0f, 1.98f, 0.24f), new Vector3(0.84f, 0.10f, 0.03f), m.Brass);
            return root;
        }

        private static GameObject BuildParlorPalm(LobbyMaterialSet lm)
        {
            var root = CreateRoot("Env_LobbyParlorPalm", PhysicsLayers.Walkable, SurfaceType.Concrete,
                new Vector3(0f, 0.85f, 0f), new Vector3(0.75f, 1.70f, 0.75f), out Transform v);
            AddPrim(v, "Pot", PrimitiveType.Cylinder, new Vector3(0f, 0.28f, 0f), new Vector3(0.54f, 0.28f, 0.54f), lm.Terracotta);
            AddPrim(v, "PotRim", PrimitiveType.Cylinder, new Vector3(0f, 0.54f, 0f), new Vector3(0.62f, 0.05f, 0.62f), lm.Terracotta);
            AddPrim(v, "Soil", PrimitiveType.Cylinder, new Vector3(0f, 0.54f, 0f), new Vector3(0.50f, 0.04f, 0.50f), lm.Maint.TimberDark);
            AddPrim(v, "Stem", PrimitiveType.Cylinder, new Vector3(0f, 0.90f, 0f), new Vector3(0.09f, 0.36f, 0.09f), lm.Maint.TimberDark);

            for (int i = 0; i < 6; i++)
            {
                float angle = i * 60f;
                var frond = AddBox(v, $"Frond_{i}", Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 1.28f, 0.30f),
                    new Vector3(0.22f, 0.04f, 0.68f), lm.Foliage);
                frond.transform.localRotation = Quaternion.Euler(28f, angle, 0f);
            }
            return root;
        }

        private static GameObject BuildElevatorFacade(LobbyMaterialSet lm)
        {
            var root = CreateRoot("Env_LobbyElevatorFacade", PhysicsLayers.Walkable, SurfaceType.Metal,
                new Vector3(0f, 1.85f, 0f), new Vector3(4.2f, 3.7f, 0.42f), out Transform v);
            var m = lm.Maint;
            AddBox(v, "Frame_L", new Vector3(-1.82f, 1.85f, 0f), new Vector3(0.56f, 3.7f, 0.44f), m.Brass);
            AddBox(v, "Frame_R", new Vector3(1.82f, 1.85f, 0f), new Vector3(0.56f, 3.7f, 0.44f), m.Brass);
            AddBox(v, "Frame_Top", new Vector3(0f, 3.45f, 0f), new Vector3(4.2f, 0.52f, 0.46f), m.Brass);
            AddBox(v, "Door_L", new Vector3(-0.77f, 1.60f, -0.06f), new Vector3(1.50f, 3.16f, 0.14f), m.Steel);
            AddBox(v, "Door_R", new Vector3(0.77f, 1.60f, -0.06f), new Vector3(1.50f, 3.16f, 0.14f), m.Steel);
            AddBox(v, "Door_Seam", new Vector3(0f, 1.60f, 0.02f), new Vector3(0.05f, 3.16f, 0.04f), m.Iron);

            // Floor indicator bar (B · 1 · 2 · 3) — Floor B LED wired by LobbySceneBuilder
            AddBox(v, "IndicatorHousing", new Vector3(0f, 3.48f, -0.25f), new Vector3(1.90f, 0.34f, 0.10f), m.Iron);
            AddBox(v, "LED_FloorB", new Vector3(-0.63f, 3.48f, -0.31f), new Vector3(0.28f, 0.18f, 0.04f), lm.IndicatorRed);
            AddBox(v, "LED_Floor1", new Vector3(-0.21f, 3.48f, -0.31f), new Vector3(0.28f, 0.18f, 0.04f), lm.IndicatorRed);
            AddBox(v, "LED_Floor2", new Vector3(0.21f, 3.48f, -0.31f), new Vector3(0.28f, 0.18f, 0.04f), m.Iron);
            AddBox(v, "LED_Floor3", new Vector3(0.63f, 3.48f, -0.31f), new Vector3(0.28f, 0.18f, 0.04f), m.Iron);

            // Call button panel
            AddBox(v, "CallPanel", new Vector3(1.82f, 1.32f, -0.24f), new Vector3(0.22f, 0.44f, 0.08f), m.Iron);
            AddPrim(v, "CallBtn_Up", PrimitiveType.Cylinder, new Vector3(1.82f, 1.38f, -0.29f), new Vector3(0.07f, 0.02f, 0.07f), m.HazardAmber)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            AddPrim(v, "CallBtn_Dn", PrimitiveType.Cylinder, new Vector3(1.82f, 1.26f, -0.29f), new Vector3(0.07f, 0.02f, 0.07f), m.Brass)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            return root;
        }

        private static GameObject BuildDoorStopper(SoundBus soundBus, LobbyMaterialSet lm)
        {
            var root = new GameObject("Env_LobbyDoorStopper");
            root.layer = PhysicsLayers.DynamicProp;
            root.AddComponent<SurfaceTag>().SetSurface(SurfaceType.Wood);

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.22f, 0f);
            col.size = new Vector3(0.76f, 0.44f, 0.46f);

            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 2.2f;
            rb.linearDamping = 1.6f;
            rb.angularDamping = 1.8f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            root.AddComponent<PhysicsNoiseEmitter>().Configure(soundBus, SurfaceType.Wood);
            root.AddComponent<ResettableProp>().Configure("r00_basement_stopper", keyItem: false, minY: -0.5f);
            root.AddComponent<SimpleBreakableStopper>();

            var v = new GameObject("Visuals").transform;
            v.SetParent(root.transform, false);
            var m = lm.Maint;
            AddBox(v, "TimberBlock", new Vector3(0f, 0.20f, 0f), new Vector3(0.74f, 0.36f, 0.42f), m.TimberDark);
            AddBox(v, "IronCap", new Vector3(0f, 0.40f, 0f), new Vector3(0.78f, 0.06f, 0.46f), m.Iron);
            AddBox(v, "AmberStripe", new Vector3(0f, 0.22f, 0.215f), new Vector3(0.68f, 0.12f, 0.02f), m.HazardAmber);
            AddBox(v, "AmberStripe_Back", new Vector3(0f, 0.22f, -0.215f), new Vector3(0.68f, 0.12f, 0.02f), m.HazardAmber);
            return root;
        }

        private static GameObject CreateRoot(string name, int layer, SurfaceType surface, Vector3 colCenter, Vector3 colSize, out Transform visuals)
        {
            var root = new GameObject(name);
            root.layer = layer;
            root.AddComponent<SurfaceTag>().SetSurface(surface);
            var col = root.AddComponent<BoxCollider>();
            col.center = colCenter;
            col.size = colSize;
            var v = new GameObject("Visuals").transform;
            v.SetParent(root.transform, false);
            visuals = v;
            return root;
        }

        private static GameObject SavePrefab(string path, GameObject tempRoot)
        {
            var asset = PrefabUtility.SaveAsPrefabAsset(tempRoot, path);
            Object.DestroyImmediate(tempRoot);
            return asset;
        }

        private static GameObject AddBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat) =>
            AddPrim(parent, name, PrimitiveType.Cube, pos, scale, mat);

        private static GameObject AddPrim(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static Material CreateLit(string name, Color color, float smoothness, float metallic) =>
            CreateTexturedLit(name, color, smoothness, metallic, null, Vector2.one);

        private static Material CreateTexturedLit(string name, Color color, float smoothness, float metallic, Texture2D map, Vector2 tiling)
        {
            string path = $"{MaterialsDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                mat = shader != null ? new Material(shader) : new Material(GraphicsSettings.currentRenderPipeline.defaultMaterial);
                AssetDatabase.CreateAsset(mat, path);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (map != null && mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", map);
                mat.SetTextureScale("_BaseMap", tiling);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateEmissive(string name, Color baseColor, Color emission, float smoothness, float metallic)
        {
            var mat = CreateLit(name, baseColor, smoothness, metallic);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
