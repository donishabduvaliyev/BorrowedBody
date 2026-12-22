using System.IO;
using BorrowedBody.Atmosphere;
using BorrowedBody.Core;
using BorrowedBody.Puzzles;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BorrowedBody.Editor
{
    public struct MaintenancePrefabSet
    {
        public GameObject Workbench;
        public GameObject StorageRack;
        public GameObject ToolCabinet;
        public GameObject ElectricalPanel;
        public GameObject BoilerUnit;
        public GameObject OverheadFluorescent;
        public GameObject OilDrum;
        public GameObject LockerBank;
        public GameObject MopBucket;
        public GameObject Noticeboard;
        public GameObject WallClock;
        public GameObject ToolboxProp;
        public GameObject MainFuseCartridge;
    }

    public struct MaintenanceMaterialSet
    {
        public Material Floor;
        public Material Wall;
        public Material Wainscot;
        public Material Timber;
        public Material TimberDark;
        public Material Steel;
        public Material Iron;
        public Material Brass;
        public Material Olive;
        public Material RedTool;
        public Material HazardAmber;
        public Material Cardboard;
        public Material Paper;
        public Material BankerGreen;
        public Material WindowGlass;
        public Material WarmBulb;
        public Material EmergencyRed;
        public Material Ceiling;
        public Material Corkboard;
        public Material Blueprint;
        public Material ExitTile;
    }

    /// <summary>
    /// Generates reusable Maintenance Wing environment & puzzle prefabs with strict separation:
    /// Root (Colliders + SurfaceTag + Logic) vs. Visuals (Swappable Mesh Hierarchy), bottom-center pivot (y = 0).
    /// </summary>
    public static class MaintenancePrefabLibrary
    {
        private const string MaterialsDir = "Assets/BorrowedBody/Art/Materials";
        private const string EnvPrefabsDir = "Assets/BorrowedBody/Prefabs/Environment";
        private const string PuzPrefabsDir = "Assets/BorrowedBody/Prefabs/Puzzles";

        public static MaintenanceMaterialSet EnsureMaterials(ArchiveTextureSet textures)
        {
            return new MaintenanceMaterialSet
            {
                Floor = CreateTexturedLit("Mat_Maint_Floor", Color.white, 0.22f, 0.04f, textures.Concrete, new Vector2(6f, 6f)),
                Wall = CreateTexturedLit("Mat_Maint_Wall", Color.white, 0.14f, 0.0f, textures.Plaster, new Vector2(4f, 1.5f)),
                Wainscot = CreateLit("Mat_Maint_Wainscot", BorrowedBodyPalette.WainscotDark, 0.28f, 0.08f),
                Timber = CreateTexturedLit("Mat_Maint_Timber", Color.white, 0.26f, 0.02f, textures.WoodPlanks, new Vector2(2f, 2f)),
                TimberDark = CreateTexturedLit("Mat_Maint_TimberDark", new Color(0.72f, 0.66f, 0.60f), 0.22f, 0.04f, textures.WoodPlanks, new Vector2(2f, 1f)),
                Steel = CreateLit("Mat_Maint_Steel", new Color(0.46f, 0.50f, 0.54f), 0.52f, 0.65f),
                Iron = CreateLit("Mat_Maint_Iron", BorrowedBodyPalette.IronDark, 0.42f, 0.72f),
                Brass = CreateLit("Mat_Maint_Brass", BorrowedBodyPalette.BrassMetal, 0.68f, 0.85f),
                Olive = CreateLit("Mat_Maint_Olive", BorrowedBodyPalette.OliveCabinet, 0.38f, 0.40f),
                RedTool = CreateLit("Mat_Maint_RedTool", new Color(0.68f, 0.22f, 0.18f), 0.48f, 0.35f),
                HazardAmber = CreateEmissive("Mat_Maint_HazardAmber", BorrowedBodyPalette.AccentAmber, BorrowedBodyPalette.AccentAmber * 0.65f, 0.50f, 0.10f),
                Cardboard = CreateLit("Mat_Maint_Cardboard", BorrowedBodyPalette.CardboardTan, 0.12f, 0f),
                Paper = CreateLit("Mat_Maint_Paper", BorrowedBodyPalette.PaperCream, 0.08f, 0f),
                BankerGreen = CreateLit("Mat_Maint_BankerGreen", BorrowedBodyPalette.BankerGreen, 0.55f, 0.05f),
                WindowGlass = CreateEmissive("Mat_Maint_WindowGlass", BorrowedBodyPalette.WindowCool, BorrowedBodyPalette.WindowCool * 1.15f, 0.75f, 0.05f),
                WarmBulb = CreateEmissive("Mat_Maint_WarmBulb", BorrowedBodyPalette.PendantWarm, BorrowedBodyPalette.PendantWarm * 1.8f, 0.60f, 0f),
                EmergencyRed = CreateEmissive("Mat_Maint_EmergencyRed", new Color(0.95f, 0.25f, 0.20f), new Color(1.4f, 0.24f, 0.18f), 0.55f, 0f),
                Ceiling = CreateLit("Mat_Maint_Ceiling", Color.Lerp(BorrowedBodyPalette.WainscotDark, BorrowedBodyPalette.ShadowCool, 0.45f), 0.14f, 0f),
                Corkboard = CreateTexturedLit("Mat_Maint_Corkboard", Color.white, 0.10f, 0f, textures.Corkboard, Vector2.one),
                Blueprint = CreateTexturedLit("Mat_Maint_Blueprint", Color.white, 0.18f, 0f, textures.Blueprint, Vector2.one),
                ExitTile = CreateTexturedLit("Mat_Maint_ExitTile", Color.white, 0.48f, 0.04f, textures.ExitTiles, new Vector2(2f, 2f))
            };
        }

        public static MaintenancePrefabSet EnsureAllPrefabs(SoundBus soundBus, MaintenanceMaterialSet m)
        {
            Directory.CreateDirectory(EnvPrefabsDir);
            Directory.CreateDirectory(PuzPrefabsDir);

            return new MaintenancePrefabSet
            {
                Workbench = SavePrefab($"{EnvPrefabsDir}/Env_Workbench.prefab", BuildWorkbench(m)),
                StorageRack = SavePrefab($"{EnvPrefabsDir}/Env_StorageRack.prefab", BuildStorageRack(m)),
                ToolCabinet = SavePrefab($"{EnvPrefabsDir}/Env_ToolCabinet.prefab", BuildToolCabinet(m)),
                ElectricalPanel = SavePrefab($"{EnvPrefabsDir}/Env_ElectricalPanel.prefab", BuildElectricalPanel(m)),
                BoilerUnit = SavePrefab($"{EnvPrefabsDir}/Env_BoilerUnit.prefab", BuildBoilerUnit(m)),
                OverheadFluorescent = SavePrefab($"{EnvPrefabsDir}/Env_OverheadFluorescent.prefab", BuildOverheadFluorescent(m)),
                OilDrum = SavePrefab($"{EnvPrefabsDir}/Env_OilDrum.prefab", BuildOilDrum(m)),
                LockerBank = SavePrefab($"{EnvPrefabsDir}/Env_LockerBank.prefab", BuildLockerBank(m)),
                MopBucket = SavePrefab($"{EnvPrefabsDir}/Env_MopBucket.prefab", BuildMopBucket(m)),
                Noticeboard = SavePrefab($"{EnvPrefabsDir}/Env_Noticeboard.prefab", BuildNoticeboard(m)),
                WallClock = SavePrefab($"{EnvPrefabsDir}/Env_WallClock.prefab", BuildWallClock(m)),
                ToolboxProp = SavePrefab($"{EnvPrefabsDir}/Env_ToolboxProp.prefab", BuildToolboxProp(soundBus, m)),
                MainFuseCartridge = SavePrefab($"{PuzPrefabsDir}/Puz_MainFuseCartridge.prefab", BuildMainFuseCartridge(soundBus, m))
            };
        }

        private static GameObject CreatePrefabRoot(string name, int layer, SurfaceType surface, Vector3? boxCenter, Vector3? boxSize, out Transform visuals)
        {
            var root = new GameObject(name);
            root.layer = layer;
            root.AddComponent<SurfaceTag>().SetSurface(surface);

            if (boxCenter.HasValue && boxSize.HasValue)
            {
                var col = root.AddComponent<BoxCollider>();
                col.center = boxCenter.Value;
                col.size = boxSize.Value;
            }

            var v = new GameObject("Visuals").transform;
            v.SetParent(root.transform, false);
            visuals = v;
            return root;
        }

        private static GameObject BuildWorkbench(MaintenanceMaterialSet m)
        {
            var root = CreatePrefabRoot("Env_Workbench", PhysicsLayers.Walkable, SurfaceType.Wood, new Vector3(0f, 0.45f, 0f), new Vector3(2.4f, 0.90f, 0.95f), out Transform v);
            AddBox(v, "BenchTop", new Vector3(0f, 0.86f, 0f), new Vector3(2.44f, 0.09f, 0.98f), m.Timber);
            AddBox(v, "LowerShelf", new Vector3(0f, 0.24f, 0f), new Vector3(2.26f, 0.05f, 0.82f), m.Steel);
            AddBox(v, "BackBoard", new Vector3(0f, 1.38f, -0.44f), new Vector3(2.40f, 0.96f, 0.06f), m.Wainscot);
            float[] lx = { -1.10f, 1.10f };
            float[] lz = { -0.40f, 0.40f };
            foreach (float x in lx)
                foreach (float z in lz)
                    AddBox(v, $"Leg_{x}_{z}", new Vector3(x, 0.42f, z), new Vector3(0.08f, 0.84f, 0.08f), m.Iron);

            // Unfinished maintenance repair details
            AddBox(v, "BlueprintMat", new Vector3(-0.32f, 0.91f, 0.04f), new Vector3(0.86f, 0.015f, 0.56f), m.Blueprint);
            AddBox(v, "ViseBase", new Vector3(0.86f, 0.95f, 0.18f), new Vector3(0.28f, 0.10f, 0.22f), m.Iron);
            AddBox(v, "ViseJaw", new Vector3(0.86f, 1.05f, 0.18f), new Vector3(0.18f, 0.14f, 0.26f), m.Steel);
            AddBox(v, "ToolTray", new Vector3(0.32f, 0.93f, -0.22f), new Vector3(0.42f, 0.06f, 0.26f), m.RedTool);
            AddPrim(v, "OilBottle", PrimitiveType.Cylinder, new Vector3(-0.88f, 1.01f, -0.22f), new Vector3(0.12f, 0.11f, 0.12f), m.Brass);
            AddPrim(v, "CoffeeMug", PrimitiveType.Cylinder, new Vector3(-0.82f, 0.96f, 0.22f), new Vector3(0.10f, 0.06f, 0.10f), m.Paper);
            AddBox(v, "SpareCarton", new Vector3(-0.55f, 0.44f, 0f), new Vector3(0.62f, 0.36f, 0.50f), m.Cardboard);
            AddBox(v, "LampArm", new Vector3(0.95f, 1.24f, -0.34f), new Vector3(0.05f, 0.68f, 0.05f), m.Iron);
            AddBox(v, "LampShade", new Vector3(0.88f, 1.56f, -0.18f), new Vector3(0.28f, 0.09f, 0.22f), m.BankerGreen);
            AddBox(v, "LampBulb", new Vector3(0.88f, 1.51f, -0.18f), new Vector3(0.16f, 0.04f, 0.10f), m.WarmBulb);
            return root;
        }

        private static GameObject BuildStorageRack(MaintenanceMaterialSet m)
        {
            var root = CreatePrefabRoot("Env_StorageRack", PhysicsLayers.Walkable, SurfaceType.Metal, new Vector3(0f, 1.4f, 0f), new Vector3(2.8f, 2.8f, 0.72f), out Transform v);
            float[] px = { -1.35f, 1.35f };
            float[] pz = { -0.32f, 0.32f };
            foreach (float x in px)
                foreach (float z in pz)
                    AddBox(v, $"Post_{x}_{z}", new Vector3(x, 1.4f, z), new Vector3(0.08f, 2.8f, 0.08f), m.Iron);

            for (int s = 0; s < 4; s++)
            {
                float sy = 0.34f + s * 0.76f;
                AddBox(v, $"Shelf_{s}", new Vector3(0f, sy, 0f), new Vector3(2.74f, 0.05f, 0.66f), m.Steel);
                if (s % 2 == 0)
                {
                    AddBox(v, $"Carton_{s}_A", new Vector3(-0.76f, sy + 0.24f, 0f), new Vector3(0.68f, 0.44f, 0.50f), m.Cardboard);
                    AddBox(v, $"Tape_{s}_A", new Vector3(-0.76f, sy + 0.47f, 0f), new Vector3(0.14f, 0.015f, 0.51f), m.Paper);
                    AddPrim(v, $"PaintCan_{s}", PrimitiveType.Cylinder, new Vector3(0.15f, sy + 0.18f, 0f), new Vector3(0.26f, 0.16f, 0.26f), m.RedTool);
                    AddPrim(v, $"Spool_{s}", PrimitiveType.Cylinder, new Vector3(0.88f, sy + 0.20f, 0f), new Vector3(0.36f, 0.18f, 0.36f), m.Brass);
                }
                else
                {
                    AddBox(v, $"PaperBox_{s}", new Vector3(-0.55f, sy + 0.20f, 0f), new Vector3(0.58f, 0.36f, 0.46f), m.Paper);
                    AddBox(v, $"Carton_{s}_B", new Vector3(0.58f, sy + 0.26f, 0f), new Vector3(0.76f, 0.48f, 0.52f), m.Cardboard);
                }
            }
            return root;
        }

        private static GameObject BuildToolCabinet(MaintenanceMaterialSet m)
        {
            var root = CreatePrefabRoot("Env_ToolCabinet", PhysicsLayers.Walkable, SurfaceType.Metal, new Vector3(0f, 0.56f, 0f), new Vector3(1.15f, 1.12f, 0.62f), out Transform v);
            AddBox(v, "Body", new Vector3(0f, 0.58f, 0f), new Vector3(1.12f, 0.96f, 0.58f), m.RedTool);
            AddBox(v, "TopMat", new Vector3(0f, 1.08f, 0f), new Vector3(1.14f, 0.05f, 0.60f), m.Iron);
            for (int d = 0; d < 4; d++)
            {
                float dy = 0.24f + d * 0.22f;
                AddBox(v, $"Drawer_{d}", new Vector3(0f, dy, 0.30f), new Vector3(1.00f, 0.17f, 0.03f), m.RedTool);
                AddBox(v, $"Pull_{d}", new Vector3(0f, dy + 0.03f, 0.325f), new Vector3(0.32f, 0.03f, 0.03f), m.Brass);
            }
            float[] wx = { -0.44f, 0.44f };
            float[] wz = { -0.20f, 0.20f };
            foreach (float x in wx)
                foreach (float z in wz)
                    AddPrim(v, $"Caster_{x}_{z}", PrimitiveType.Cylinder, new Vector3(x, 0.06f, z), new Vector3(0.12f, 0.04f, 0.12f), m.Iron)
                        .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            return root;
        }

        private static GameObject BuildElectricalPanel(MaintenanceMaterialSet m)
        {
            var root = CreatePrefabRoot("Env_ElectricalPanel", PhysicsLayers.Walkable, SurfaceType.Metal, new Vector3(0f, 1.4f, 0f), new Vector3(1.35f, 1.85f, 0.42f), out Transform v);
            AddBox(v, "Cabinet", new Vector3(0f, 1.40f, 0f), new Vector3(1.32f, 1.82f, 0.38f), m.Steel);
            AddBox(v, "TrimFrame", new Vector3(0f, 1.40f, -0.18f), new Vector3(1.42f, 1.92f, 0.06f), m.Iron);
            AddBox(v, "HazardStripe", new Vector3(0f, 2.22f, -0.20f), new Vector3(1.24f, 0.12f, 0.03f), m.HazardAmber);
            AddBox(v, "FuseBayRecess", new Vector3(0f, 1.25f, -0.20f), new Vector3(0.56f, 0.62f, 0.04f), m.Iron);
            AddBox(v, "SwitchBank", new Vector3(0.42f, 1.72f, -0.20f), new Vector3(0.28f, 0.42f, 0.05f), m.Olive);
            AddBox(v, "Conduit_L", new Vector3(-0.42f, 2.95f, 0.02f), new Vector3(0.10f, 1.4f, 0.10f), m.Brass);
            AddBox(v, "Conduit_R", new Vector3(0.42f, 2.95f, 0.02f), new Vector3(0.10f, 1.4f, 0.10f), m.Iron);
            return root;
        }

        private static GameObject BuildBoilerUnit(MaintenanceMaterialSet m)
        {
            var root = CreatePrefabRoot("Env_BoilerUnit", PhysicsLayers.Walkable, SurfaceType.Metal, new Vector3(0f, 1.5f, 0f), new Vector3(1.6f, 3.0f, 1.6f), out Transform v);
            AddPrim(v, "Tank", PrimitiveType.Cylinder, new Vector3(0f, 1.48f, 0f), new Vector3(1.48f, 1.38f, 1.48f), m.Olive);
            AddBox(v, "BasePlinth", new Vector3(0f, 0.12f, 0f), new Vector3(1.62f, 0.24f, 1.62f), m.Iron);
            AddPrim(v, "TopCap", PrimitiveType.Cylinder, new Vector3(0f, 2.86f, 0f), new Vector3(1.56f, 0.10f, 1.56f), m.Iron);
            AddPrim(v, "ValveWheel", PrimitiveType.Cylinder, new Vector3(-0.76f, 1.52f, 0f), new Vector3(0.40f, 0.04f, 0.40f), m.RedTool)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            AddPrim(v, "PressureGauge", PrimitiveType.Cylinder, new Vector3(-0.75f, 2.08f, 0.24f), new Vector3(0.28f, 0.04f, 0.28f), m.Paper)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            AddBox(v, "Pipe_Up", new Vector3(0f, 3.70f, 0f), new Vector3(0.24f, 1.65f, 0.24f), m.Brass);
            AddBox(v, "Pipe_Side", new Vector3(0f, 2.45f, 0.85f), new Vector3(0.18f, 0.18f, 1.1f), m.Iron);
            return root;
        }

        private static GameObject BuildOverheadFluorescent(MaintenanceMaterialSet m)
        {
            var root = CreatePrefabRoot("Env_OverheadFluorescent", PhysicsLayers.Default, SurfaceType.Metal, null, null, out Transform v);
            AddBox(v, "Rod_L", new Vector3(-0.65f, 0.35f, 0f), new Vector3(0.04f, 0.70f, 0.04f), m.Iron);
            AddBox(v, "Rod_R", new Vector3(0.65f, 0.35f, 0f), new Vector3(0.04f, 0.70f, 0.04f), m.Iron);
            AddBox(v, "Housing", new Vector3(0f, 0f, 0f), new Vector3(1.85f, 0.12f, 0.36f), m.Steel);
            var bulb = AddBox(v, "BulbStrip", new Vector3(0f, -0.07f, 0f), new Vector3(1.68f, 0.04f, 0.22f), m.WarmBulb);
            bulb.tag = "Untagged";
            return root;
        }

        private static GameObject BuildOilDrum(MaintenanceMaterialSet m)
        {
            // Clean BoxCollider (never squashed cylinder collider!)
            var root = CreatePrefabRoot("Env_OilDrum", PhysicsLayers.Walkable, SurfaceType.Metal, new Vector3(0f, 0.48f, 0f), new Vector3(0.66f, 0.96f, 0.66f), out Transform v);
            AddPrim(v, "Drum", PrimitiveType.Cylinder, new Vector3(0f, 0.48f, 0f), new Vector3(0.64f, 0.48f, 0.64f), m.Olive);
            AddPrim(v, "Band_Top", PrimitiveType.Cylinder, new Vector3(0f, 0.74f, 0f), new Vector3(0.67f, 0.04f, 0.67f), m.Iron);
            AddPrim(v, "Band_Bot", PrimitiveType.Cylinder, new Vector3(0f, 0.22f, 0f), new Vector3(0.67f, 0.04f, 0.67f), m.Iron);
            AddPrim(v, "BungCap", PrimitiveType.Cylinder, new Vector3(0.16f, 0.97f, 0f), new Vector3(0.09f, 0.03f, 0.09f), m.Brass);
            return root;
        }

        private static GameObject BuildLockerBank(MaintenanceMaterialSet m)
        {
            var root = CreatePrefabRoot("Env_LockerBank", PhysicsLayers.Walkable, SurfaceType.Metal, new Vector3(0f, 1.0f, 0f), new Vector3(1.92f, 2.0f, 0.56f), out Transform v);
            AddBox(v, "Shell", new Vector3(0f, 1.0f, 0f), new Vector3(1.88f, 1.98f, 0.54f), m.Olive);
            for (int i = 0; i < 3; i++)
            {
                float lx = -0.60f + i * 0.60f;
                var door = AddBox(v, $"Door_{i}", new Vector3(lx, 1.0f, 0.28f), new Vector3(0.54f, 1.84f, 0.04f), m.Steel);
                if (i == 1)
                {
                    door.transform.localPosition = new Vector3(lx + 0.16f, 1.0f, 0.44f);
                    door.transform.localRotation = Quaternion.Euler(0f, -42f, 0f);
                    AddBox(v, "InteriorDark", new Vector3(lx, 1.0f, 0.22f), new Vector3(0.48f, 1.72f, 0.08f), m.Iron);
                    AddBox(v, "FoldedJacket", new Vector3(lx, 0.42f, 0.16f), new Vector3(0.36f, 0.16f, 0.30f), m.HazardAmber);
                }
                AddBox(v, $"Handle_{i}", new Vector3(lx + 0.18f, 1.05f, 0.31f), new Vector3(0.04f, 0.16f, 0.04f), m.Brass);
            }
            return root;
        }

        private static GameObject BuildMopBucket(MaintenanceMaterialSet m)
        {
            var root = CreatePrefabRoot("Env_MopBucket", PhysicsLayers.Default, SurfaceType.Concrete, null, null, out Transform v);
            AddBox(v, "Bucket", new Vector3(0f, 0.24f, 0f), new Vector3(0.42f, 0.42f, 0.48f), m.HazardAmber);
            AddBox(v, "Wringer", new Vector3(0f, 0.48f, -0.10f), new Vector3(0.38f, 0.18f, 0.22f), m.Iron);
            var handle = AddBox(v, "MopHandle", new Vector3(0.04f, 0.82f, 0.04f), new Vector3(0.04f, 1.38f, 0.04f), m.Timber);
            handle.transform.localRotation = Quaternion.Euler(14f, 0f, -8f);
            return root;
        }

        private static GameObject BuildNoticeboard(MaintenanceMaterialSet m)
        {
            var root = CreatePrefabRoot("Env_Noticeboard", PhysicsLayers.Default, SurfaceType.Wood, null, null, out Transform v);
            AddBox(v, "Frame", new Vector3(0f, 0f, 0f), new Vector3(1.76f, 1.22f, 0.08f), m.TimberDark);
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "CorkSurface";
            quad.transform.SetParent(v, false);
            quad.transform.localPosition = new Vector3(0f, 0f, -0.05f);
            quad.transform.localScale = new Vector3(1.62f, 1.08f, 1f);
            quad.GetComponent<MeshRenderer>().sharedMaterial = m.Corkboard;
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            return root;
        }

        private static GameObject BuildWallClock(MaintenanceMaterialSet m)
        {
            var root = CreatePrefabRoot("Env_WallClock", PhysicsLayers.Default, SurfaceType.Metal, null, null, out Transform v);
            AddPrim(v, "Rim", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.95f, 0.06f, 0.95f), m.Brass)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            AddPrim(v, "Face", PrimitiveType.Cylinder, new Vector3(0f, 0f, -0.03f), new Vector3(0.82f, 0.04f, 0.82f), m.Paper)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var h = AddBox(v, "Hour", new Vector3(-0.04f, 0.12f, -0.07f), new Vector3(0.045f, 0.24f, 0.02f), m.Iron);
            h.transform.localRotation = Quaternion.Euler(0f, 0f, 18f);
            var min = AddBox(v, "Minute", new Vector3(0.09f, 0.11f, -0.08f), new Vector3(0.03f, 0.34f, 0.02f), m.Iron);
            min.transform.localRotation = Quaternion.Euler(0f, 0f, -55f);
            return root;
        }

        private static GameObject BuildToolboxProp(SoundBus soundBus, MaintenanceMaterialSet m)
        {
            var root = CreatePrefabRoot("Env_ToolboxProp", PhysicsLayers.DynamicProp, SurfaceType.Metal, new Vector3(0f, 0.20f, 0f), new Vector3(0.68f, 0.40f, 0.42f), out Transform v);
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 4.0f;
            rb.linearDamping = 0.55f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            root.AddComponent<PhysicsNoiseEmitter>().Configure(soundBus, SurfaceType.Metal);
            root.AddComponent<ResettableProp>().Configure("toolbox", keyItem: false, minY: -0.5f);

            AddBox(v, "Chest", new Vector3(0f, 0.17f, 0f), new Vector3(0.66f, 0.32f, 0.40f), m.RedTool);
            AddBox(v, "Lid", new Vector3(0f, 0.35f, 0f), new Vector3(0.68f, 0.08f, 0.42f), m.Iron);
            AddBox(v, "Handle", new Vector3(0f, 0.43f, 0f), new Vector3(0.28f, 0.04f, 0.05f), m.Brass);
            AddBox(v, "Latch_L", new Vector3(-0.20f, 0.30f, 0.21f), new Vector3(0.06f, 0.09f, 0.03f), m.Brass);
            AddBox(v, "Latch_R", new Vector3(0.20f, 0.30f, 0.21f), new Vector3(0.06f, 0.09f, 0.03f), m.Brass);
            return root;
        }

        private static GameObject BuildMainFuseCartridge(SoundBus soundBus, MaintenanceMaterialSet m)
        {
            var root = CreatePrefabRoot("Puz_MainFuseCartridge", PhysicsLayers.DynamicProp, SurfaceType.Metal, new Vector3(0f, 0.18f, 0f), new Vector3(0.46f, 0.36f, 0.62f), out Transform v);
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 0.85f;
            rb.linearDamping = 0.15f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            root.AddComponent<PhysicsNoiseEmitter>().Configure(soundBus, SurfaceType.Metal);
            root.AddComponent<ResettableProp>().Configure("main_fuse", keyItem: true, minY: -0.35f);

            AddPrim(v, "GlassCore", PrimitiveType.Cylinder, new Vector3(0f, 0.18f, 0f), new Vector3(0.28f, 0.22f, 0.28f), m.HazardAmber)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            AddPrim(v, "Cap_Front", PrimitiveType.Cylinder, new Vector3(0f, 0.18f, 0.22f), new Vector3(0.32f, 0.08f, 0.32f), m.Brass)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            AddPrim(v, "Cap_Back", PrimitiveType.Cylinder, new Vector3(0f, 0.18f, -0.22f), new Vector3(0.32f, 0.08f, 0.32f), m.Brass)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            return root;
        }

        private static GameObject SavePrefab(string path, GameObject tempRoot)
        {
            var asset = PrefabUtility.SaveAsPrefabAsset(tempRoot, path);
            Object.DestroyImmediate(tempRoot);
            return asset;
        }

        private static GameObject AddBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            return AddPrim(parent, name, PrimitiveType.Cube, pos, scale, mat);
        }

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

        private static Material CreateLit(string name, Color color, float smoothness, float metallic)
        {
            return CreateTexturedLit(name, color, smoothness, metallic, null, Vector2.one);
        }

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
