using BorrowedBody.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BorrowedBody.Editor
{
    /// <summary>
    /// Dresses the Phase 4 Archive Puzzle Room with architectural trim, clerestory windows,
    /// overhead trusses, storytelling vignettes, puzzle conduits, pendant lights, custom skybox,
    /// gradient ambient lighting, URP Volume overrides, and prewarmed dust motes.
    /// Strict spatial clearances keep every puzzle lane and camera sightline unobstructed.
    /// </summary>
    public static class ArchiveSceneryBuilder
    {
        private const string MaterialsDir = "Assets/BorrowedBody/Art/Materials";

        private struct SceneryMaterials
        {
            public Material Wainscot;
            public Material Timber;
            public Material TimberDark;
            public Material Brass;
            public Material Iron;
            public Material Paper;
            public Material Cardboard;
            public Material BookCloth;
            public Material Olive;
            public Material Foliage;
            public Material Terracotta;
            public Material BankerGreen;
            public Material WindowGlass;
            public Material WarmBulb;
            public Material AmberLamp;
            public Material ExitGlow;
            public Material Corkboard;
            public Material Blueprint;
            public Material Ceiling;
            public Material Skybox;
        }

        public static void BuildArchiveScenery(Transform envParent, ArchiveTextureSet textures)
        {
            var mats = CreateSceneryMaterials(textures);

            var root = new GameObject("Scenery").transform;
            root.SetParent(envParent, false);

            var arch = CreateGroup("Architecture", root);
            var desk = CreateGroup("Vignette_ArchivistDesk", root);
            var south = CreateGroup("Vignette_SouthWall", root);
            var storage = CreateGroup("Vignette_StorageBay", root);
            var vault = CreateGroup("Vignette_KeyVault", root);
            var nook = CreateGroup("Vignette_ReadingNook", root);
            var exitHall = CreateGroup("Vignette_ExitHall", root);
            var lighting = CreateGroup("FixturesAndLights", root);

            BuildArchitecture(arch, mats);
            BuildArchivistDeskVignette(desk, mats);
            BuildSouthWallVignette(south, mats);
            BuildStorageBayVignette(storage, mats);
            BuildKeyVaultVignette(vault, mats);
            BuildReadingNookVignette(nook, mats);
            BuildExitHallVignette(exitHall, mats);
            BuildFixturesAndLights(lighting, mats);
            BuildDustMotes(lighting);
        }

        public static void ConfigureAtmosphereAndVolume(VolumeProfile volumeProfile)
        {
            var skyMat = CreateOrLoadSkyboxMaterial(MaterialsDir + "/Mat_Archive_Skybox.mat");
            RenderSettings.skybox = skyMat;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = BorrowedBodyPalette.AmbientSky;
            RenderSettings.ambientEquatorColor = BorrowedBodyPalette.AmbientEquator;
            RenderSettings.ambientGroundColor = BorrowedBodyPalette.AmbientGround;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = BorrowedBodyPalette.FogColor;
            RenderSettings.fogDensity = 0.011f;

            if (volumeProfile == null)
                return;

            var tonemapping = GetOrAddOverride<Tonemapping>(volumeProfile);
            tonemapping.active = true;
            tonemapping.mode.Override(TonemappingMode.ACES);

            var bloom = GetOrAddOverride<Bloom>(volumeProfile);
            bloom.active = true;
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.35f);
            bloom.scatter.Override(0.65f);

            var vignette = GetOrAddOverride<Vignette>(volumeProfile);
            vignette.active = true;
            vignette.intensity.Override(0.24f);
            vignette.smoothness.Override(0.45f);
            vignette.color.Override(BorrowedBodyPalette.ShadowCool);

            var colorAdj = GetOrAddOverride<ColorAdjustments>(volumeProfile);
            colorAdj.active = true;
            colorAdj.postExposure.Override(0.55f);
            colorAdj.contrast.Override(10f);
            colorAdj.saturation.Override(10f);

            var whiteBal = GetOrAddOverride<WhiteBalance>(volumeProfile);
            whiteBal.active = true;
            whiteBal.temperature.Override(6f);

            EditorUtility.SetDirty(volumeProfile);
        }

        private static T GetOrAddOverride<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet(out T existing))
                return existing;

            T comp = profile.Add<T>(overrides: true);
            comp.name = typeof(T).Name;
            comp.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(comp, profile);
            EditorUtility.SetDirty(comp);
            EditorUtility.SetDirty(profile);
            return comp;
        }

        private static SceneryMaterials CreateSceneryMaterials(ArchiveTextureSet textures)
        {
            return new SceneryMaterials
            {
                Wainscot = CreateLit("Mat_Scenery_Wainscot", BorrowedBodyPalette.WainscotDark, 0.25f, 0.05f),
                Timber = CreateTexturedLit("Mat_Scenery_Timber", Color.white, 0.28f, 0.02f, textures.WoodPlanks, new Vector2(2f, 2f)),
                TimberDark = CreateTexturedLit("Mat_Scenery_TimberDark", new Color(0.68f, 0.62f, 0.56f), 0.24f, 0.04f, textures.WoodPlanks, new Vector2(2f, 1f)),
                Brass = CreateLit("Mat_Scenery_Brass", BorrowedBodyPalette.BrassMetal, 0.68f, 0.85f),
                Iron = CreateLit("Mat_Scenery_Iron", BorrowedBodyPalette.IronDark, 0.42f, 0.72f),
                Paper = CreateLit("Mat_Scenery_Paper", BorrowedBodyPalette.PaperCream, 0.08f, 0f),
                Cardboard = CreateLit("Mat_Scenery_Cardboard", BorrowedBodyPalette.CardboardTan, 0.12f, 0f),
                BookCloth = CreateLit("Mat_Scenery_BookCloth", BorrowedBodyPalette.ArchiveCloth, 0.14f, 0f),
                Olive = CreateLit("Mat_Scenery_Olive", BorrowedBodyPalette.OliveCabinet, 0.36f, 0.42f),
                Foliage = CreateLit("Mat_Scenery_Foliage", BorrowedBodyPalette.FoliageDusty, 0.22f, 0f),
                Terracotta = CreateLit("Mat_Scenery_Terracotta", BorrowedBodyPalette.TerracottaPot, 0.18f, 0f),
                BankerGreen = CreateLit("Mat_Scenery_BankerGreen", BorrowedBodyPalette.BankerGreen, 0.62f, 0.08f),
                WindowGlass = CreateEmissive("Mat_Scenery_WindowGlass", BorrowedBodyPalette.WindowCool, BorrowedBodyPalette.WindowCool * 1.15f, 0.75f, 0.05f),
                WarmBulb = CreateEmissive("Mat_Scenery_WarmBulb", BorrowedBodyPalette.PendantWarm, BorrowedBodyPalette.PendantWarm * 2.2f, 0.65f, 0f),
                AmberLamp = CreateEmissive("Mat_Scenery_AmberLamp", BorrowedBodyPalette.AccentAmber, BorrowedBodyPalette.AccentAmber * 1.65f, 0.5f, 0.1f),
                ExitGlow = CreateEmissive("Mat_Scenery_ExitGlow", BorrowedBodyPalette.AccentAmber, BorrowedBodyPalette.AccentAmber * 2.1f, 0.5f, 0f),
                Corkboard = CreateTexturedLit("Mat_Scenery_Corkboard", Color.white, 0.10f, 0f, textures.Corkboard, Vector2.one),
                Blueprint = CreateTexturedLit("Mat_Scenery_Blueprint", Color.white, 0.18f, 0f, textures.Blueprint, Vector2.one),
                Ceiling = CreateLit("Mat_Scenery_Ceiling", Color.Lerp(BorrowedBodyPalette.WainscotDark, BorrowedBodyPalette.ShadowCool, 0.45f), 0.15f, 0f),
                Skybox = CreateOrLoadSkyboxMaterial(MaterialsDir + "/Mat_Archive_Skybox.mat")
            };
        }

        private static void BuildArchitecture(Transform parent, SceneryMaterials m)
        {
            // Wainscoting, baseboards, chair rail, and crown molding along all 4 walls
            AddWallTrimBand(parent, "Trim_South", new Vector3(0f, 0f, -12.66f), 25.4f, 0f, m);
            AddWallTrimBand(parent, "Trim_West", new Vector3(-12.66f, 0f, 0f), 25.4f, 90f, m);
            AddWallTrimBand(parent, "Trim_East", new Vector3(12.66f, 0f, 0f), 25.4f, -90f, m);
            AddWallTrimBand(parent, "Trim_North_L", new Vector3(-7.45f, 0f, 12.66f), 10.5f, 180f, m);
            AddWallTrimBand(parent, "Trim_North_R", new Vector3(7.45f, 0f, 12.66f), 10.5f, 180f, m);

            // Structural wall pilasters spaced cleanly around the room
            float[] sideZ = { -12.4f, -6.4f, -0.4f, 5.6f, 11.8f };
            for (int i = 0; i < sideZ.Length; i++)
            {
                AddDecorBox($"Pilaster_W_{i}", parent, new Vector3(-12.56f, 2.5f, sideZ[i]), new Vector3(0.28f, 5.0f, 0.46f), m.TimberDark);
                AddDecorBox($"Pilaster_E_{i}", parent, new Vector3(12.56f, 2.5f, sideZ[i]), new Vector3(0.28f, 5.0f, 0.46f), m.TimberDark);
                AddDecorBox($"PilasterBase_W_{i}", parent, new Vector3(-12.52f, 0.16f, sideZ[i]), new Vector3(0.36f, 0.32f, 0.56f), m.Iron);
                AddDecorBox($"PilasterBase_E_{i}", parent, new Vector3(12.52f, 0.16f, sideZ[i]), new Vector3(0.36f, 0.32f, 0.56f), m.Iron);
            }
            float[] southX = { -7.0f, -2.5f, 2.5f, 7.0f };
            for (int i = 0; i < southX.Length; i++)
            {
                AddDecorBox($"Pilaster_S_{i}", parent, new Vector3(southX[i], 2.5f, -12.56f), new Vector3(0.46f, 5.0f, 0.28f), m.TimberDark);
                AddDecorBox($"PilasterBase_S_{i}", parent, new Vector3(southX[i], 0.16f, -12.52f), new Vector3(0.56f, 0.32f, 0.36f), m.Iron);
            }

            // Overhead ceiling slab (bottom at y = 5.00m, flush with wall tops -> zero skybox seam leak)
            AddDecorBox("Ceiling_Main", parent, new Vector3(0f, 5.20f, 0f), new Vector3(26.6f, 0.4f, 26.6f), m.Ceiling);
            AddDecorBox("Ceiling_Exit", parent, new Vector3(0f, 5.20f, 16f), new Vector3(8.5f, 0.4f, 6.5f), m.Ceiling);
            float[] beamZ = { -9.5f, -3.5f, 2.5f, 8.5f };
            for (int i = 0; i < beamZ.Length; i++)
            {
                AddDecorBox($"Beam_Main_{i}", parent, new Vector3(0f, 4.82f, beamZ[i]), new Vector3(25.4f, 0.36f, 0.44f), m.TimberDark);
                // Iron strap brackets at beam ends
                AddDecorBox($"BeamBracket_L_{i}", parent, new Vector3(-12.3f, 4.60f, beamZ[i]), new Vector3(0.75f, 0.40f, 0.36f), m.Iron);
                AddDecorBox($"BeamBracket_R_{i}", parent, new Vector3(12.3f, 4.60f, beamZ[i]), new Vector3(0.75f, 0.40f, 0.36f), m.Iron);
            }
            AddDecorBox("OverheadPipe_1", parent, new Vector3(-3.2f, 4.62f, 0f), new Vector3(0.11f, 0.11f, 25.0f), m.Brass);
            AddDecorBox("OverheadPipe_2", parent, new Vector3(3.6f, 4.62f, 0f), new Vector3(0.10f, 0.10f, 25.0f), m.Iron);

            // High clerestory dusk windows along West & South walls
            float[] winZ = { -9.2f, -3.4f, 2.6f, 8.6f };
            for (int i = 0; i < winZ.Length; i++)
                BuildClerestoryWindow($"Clerestory_W_{i}", parent, new Vector3(-12.62f, 3.85f, winZ[i]), 90f, 3.4f, 1.3f, m);

            float[] sWinX = { -9.5f, 9.5f };
            for (int i = 0; i < sWinX.Length; i++)
                BuildClerestoryWindow($"Clerestory_S_{i}", parent, new Vector3(sWinX[i], 3.85f, -12.62f), 0f, 3.4f, 1.3f, m);

            // Grand molded North Exit Door Frame & flanking sconces
            AddDecorBox("DoorFrame_Left", parent, new Vector3(-2.38f, 1.95f, 12.64f), new Vector3(0.42f, 3.9f, 0.38f), m.Iron);
            AddDecorBox("DoorFrame_Right", parent, new Vector3(2.38f, 1.95f, 12.64f), new Vector3(0.42f, 3.9f, 0.38f), m.Iron);
            AddDecorBox("DoorFrame_Header", parent, new Vector3(0f, 3.80f, 12.62f), new Vector3(5.3f, 0.44f, 0.44f), m.TimberDark);
            AddDecorBox("DoorFrame_BrassSign", parent, new Vector3(0f, 4.55f, 12.62f), new Vector3(3.6f, 0.24f, 0.10f), m.Brass);
            BuildWallSconce("DoorSconce_L", parent, new Vector3(-3.1f, 2.4f, 12.56f), 180f, m);
            BuildWallSconce("DoorSconce_R", parent, new Vector3(3.1f, 2.4f, 12.56f), 180f, m);

            // Ornate brass frame around UVReveal_ArchivePlaque (-6.2, 2.3, 12.62, 2.8x2.8)
            AddDecorBox("UVFrame_Top", parent, new Vector3(-6.2f, 3.76f, 12.61f), new Vector3(3.04f, 0.14f, 0.12f), m.Brass);
            AddDecorBox("UVFrame_Bot", parent, new Vector3(-6.2f, 0.84f, 12.61f), new Vector3(3.04f, 0.14f, 0.12f), m.Brass);
            AddDecorBox("UVFrame_L", parent, new Vector3(-7.66f, 2.3f, 12.61f), new Vector3(0.14f, 3.04f, 0.12f), m.Brass);
            AddDecorBox("UVFrame_R", parent, new Vector3(-4.74f, 2.3f, 12.61f), new Vector3(0.14f, 3.04f, 0.12f), m.Brass);

            // WoodPlatform Mezzanine Balustrade (West & North outer edges only; East & South ramp open)
            AddDecorBox("Rail_North_Top", parent, new Vector3(-9.5f, 2.88f, 11.25f), new Vector3(5.3f, 0.08f, 0.08f), m.TimberDark);
            AddDecorBox("Rail_West_Top", parent, new Vector3(-12.05f, 2.88f, 9.2f), new Vector3(0.08f, 0.08f, 4.2f), m.TimberDark);
            for (int i = 0; i < 5; i++)
                AddDecorBox($"RailPost_N_{i}", parent, new Vector3(-12.0f + i * 1.25f, 2.42f, 11.25f), new Vector3(0.07f, 0.92f, 0.07f), m.Iron);
            for (int i = 0; i < 4; i++)
                AddDecorBox($"RailPost_W_{i}", parent, new Vector3(-12.05f, 2.42f, 7.2f + i * 1.3f), new Vector3(0.07f, 0.92f, 0.07f), m.Iron);

            // Floor-to-door Puzzle Conduit Pipes routed AROUND door jambs (never across the open doorway!)
            // Conduit 1: PressurePlate (-5.0, 2.5) -> Left Door Jamb (-2.42, 12.64) -> DoorLockLED_1 (-1.1, 4.15)
            AddConduitSegment("Conduit_L1_A", parent, new Vector3(-3.72f, 0.015f, 2.5f), new Vector3(2.65f, 0.03f, 0.09f), m.Brass);
            AddConduitSegment("Conduit_L1_B", parent, new Vector3(-2.42f, 0.015f, 7.57f), new Vector3(0.09f, 0.03f, 10.22f), m.Brass);
            AddConduitSegment("Conduit_L1_Up", parent, new Vector3(-2.42f, 2.08f, 12.43f), new Vector3(0.09f, 4.15f, 0.09f), m.Brass);
            AddConduitSegment("Conduit_L1_Top", parent, new Vector3(-1.76f, 4.15f, 12.43f), new Vector3(1.38f, 0.09f, 0.09f), m.Brass);

            // Conduit 2: KeySocket_Pedestal (5.2, 10.6) -> Right Door Jamb (+2.42, 12.64) -> DoorLockLED_2 (0.0, 4.15)
            AddConduitSegment("Conduit_L2_A", parent, new Vector3(3.81f, 0.015f, 10.6f), new Vector3(2.85f, 0.03f, 0.09f), m.Brass);
            AddConduitSegment("Conduit_L2_B", parent, new Vector3(2.42f, 0.015f, 11.62f), new Vector3(0.09f, 0.03f, 2.12f), m.Brass);
            AddConduitSegment("Conduit_L2_Up", parent, new Vector3(2.42f, 2.08f, 12.43f), new Vector3(0.09f, 4.15f, 0.09f), m.Brass);
            AddConduitSegment("Conduit_L2_Top", parent, new Vector3(1.21f, 4.15f, 12.43f), new Vector3(2.48f, 0.09f, 0.09f), m.Brass);

            // Conduit 3: UVLock_Sensor3 (-6.2, 2.3, 12.45) -> Left Jamb -> Lintel above door -> DoorLockLED_3 (+1.1, 4.15)
            AddConduitSegment("Conduit_L3_A", parent, new Vector3(-4.42f, 2.3f, 12.62f), new Vector3(3.60f, 0.09f, 0.09f), m.Brass);
            AddConduitSegment("Conduit_L3_Up", parent, new Vector3(-2.65f, 3.30f, 12.62f), new Vector3(0.09f, 2.08f, 0.09f), m.Brass);
            AddConduitSegment("Conduit_L3_Top", parent, new Vector3(-0.78f, 4.34f, 12.62f), new Vector3(3.82f, 0.09f, 0.09f), m.Brass);
        }

        private static void BuildArchivistDeskVignette(Transform parent, SceneryMaterials m)
        {
            // Two tall wooden archive bookshelves along SW West wall
            BuildBookshelf("Bookshelf_SW_1", parent, new Vector3(-12.05f, 0f, -9.8f), 90f, m, seed: 11);
            BuildBookshelf("Bookshelf_SW_2", parent, new Vector3(-12.05f, 0f, -5.8f), 90f, m, seed: 23);

            // Archivist's desk (SW open corner, clear of Fan at -5.0, -7.2)
            var desk = CreateGroup("ArchivistDesk", parent);
            desk.position = new Vector3(-9.4f, 0f, -9.8f);
            AddSolidBox("DeskCollider", desk, new Vector3(0f, 0.42f, 0f), new Vector3(2.0f, 0.84f, 1.05f), m.Timber, PhysicsLayers.Walkable, hideRenderer: true);
            AddDecorBox("DeskTop", desk, new Vector3(0f, 0.78f, 0f), new Vector3(2.05f, 0.09f, 1.1f), m.Timber);
            AddDecorBox("DeskBlotter", desk, new Vector3(0f, 0.83f, 0.04f), new Vector3(0.95f, 0.015f, 0.56f), m.BankerGreen);
            AddDecorBox("DrawerPedestal_L", desk, new Vector3(-0.68f, 0.37f, 0f), new Vector3(0.55f, 0.74f, 0.92f), m.TimberDark);
            AddDecorBox("Leg_FR", desk, new Vector3(0.84f, 0.37f, 0.40f), new Vector3(0.10f, 0.74f, 0.10f), m.TimberDark);
            AddDecorBox("Leg_BR", desk, new Vector3(0.84f, 0.37f, -0.40f), new Vector3(0.10f, 0.74f, 0.10f), m.TimberDark);
            AddDecorBox("DrawerPull_1", desk, new Vector3(-0.68f, 0.56f, 0.48f), new Vector3(0.22f, 0.04f, 0.04f), m.Brass);
            AddDecorBox("DrawerPull_2", desk, new Vector3(-0.68f, 0.32f, 0.48f), new Vector3(0.22f, 0.04f, 0.04f), m.Brass);

            // Desk props: banker's lamp, stacked ledgers, coffee mug, leaning binder
            AddDecorBox("LampBase", desk, new Vector3(-0.58f, 0.85f, -0.26f), new Vector3(0.20f, 0.04f, 0.20f), m.Brass);
            AddDecorBox("LampStem", desk, new Vector3(-0.58f, 1.04f, -0.26f), new Vector3(0.05f, 0.36f, 0.05f), m.Brass);
            AddDecorBox("LampShade", desk, new Vector3(-0.58f, 1.24f, -0.20f), new Vector3(0.30f, 0.10f, 0.18f), m.BankerGreen);
            AddDecorBox("LampBulb", desk, new Vector3(-0.58f, 1.18f, -0.20f), new Vector3(0.20f, 0.05f, 0.08f), m.WarmBulb);
            AddLight("BankerLampLight", desk, new Vector3(-0.58f, 1.16f, -0.15f), BorrowedBodyPalette.PendantWarm, 3.2f, 5.0f);

            AddDecorBox("Ledger_1", desk, new Vector3(0.55f, 0.86f, -0.16f), new Vector3(0.34f, 0.07f, 0.44f), m.BookCloth);
            var l2 = AddDecorBox("Ledger_2", desk, new Vector3(0.53f, 0.93f, -0.14f), new Vector3(0.32f, 0.06f, 0.42f), m.Olive);
            l2.transform.localRotation = Quaternion.Euler(0f, 11f, 0f);
            AddDecorBox("PaperStack", desk, new Vector3(0.02f, 0.845f, 0.06f), new Vector3(0.28f, 0.02f, 0.36f), m.Paper);
            var mug = AddDecorPrimitive("CoffeeMug", desk, PrimitiveType.Cylinder, new Vector3(0.34f, 0.89f, 0.24f), new Vector3(0.11f, 0.06f, 0.11f), m.Paper);
            mug.transform.localRotation = Quaternion.Euler(0f, 15f, 0f);

            // Wall-mounted Cork Noticeboard (West wall) & Framed Blueprint (South wall)
            AddFramedArt("Noticeboard_SW", parent, new Vector3(-12.60f, 2.25f, -7.8f), 90f, 1.65f, 1.1f, m.Corkboard, m.TimberDark);
            AddFramedArt("Blueprint_SW", parent, new Vector3(-9.4f, 2.15f, -12.60f), 0f, 1.8f, 1.2f, m.Blueprint, m.TimberDark);
        }

        private static void BuildSouthWallVignette(Transform parent, SceneryMaterials m)
        {
            // Olive steel filing cabinet row on South wall (flanking spawn left)
            for (int i = 0; i < 3; i++)
            {
                float x = -6.6f + i * 0.92f;
                var cab = CreateGroup($"FilingCabinet_{i}", parent);
                cab.position = new Vector3(x, 0f, -12.05f);
                AddSolidBox("Body", cab, new Vector3(0f, 0.72f, 0f), new Vector3(0.82f, 1.44f, 0.72f), m.Olive, PhysicsLayers.Walkable);
                for (int d = 0; d < 3; d++)
                {
                    float dy = 0.28f + d * 0.44f;
                    float pullOut = (i == 1 && d == 2) ? 0.26f : 0f;
                    AddDecorBox($"DrawerFront_{d}", cab, new Vector3(0f, dy, 0.37f + pullOut), new Vector3(0.74f, 0.36f, 0.04f), m.Olive);
                    AddDecorBox($"Pull_{d}", cab, new Vector3(0f, dy + 0.06f, 0.40f + pullOut), new Vector3(0.22f, 0.04f, 0.04f), m.Brass);
                    if (pullOut > 0.05f)
                        AddDecorBox("DrawerFiles", cab, new Vector3(0f, dy + 0.04f, 0.22f + pullOut), new Vector3(0.66f, 0.26f, 0.26f), m.Paper);
                }
            }

            // Centerpiece Wall Clock above spawn view
            var clock = CreateGroup("ArchiveWallClock", parent);
            clock.position = new Vector3(0f, 3.65f, -12.60f);
            AddDecorPrimitive("ClockRim", clock, PrimitiveType.Cylinder, Vector3.zero, new Vector3(1.1f, 0.07f, 1.1f), m.Brass)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            AddDecorPrimitive("ClockFace", clock, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.04f), new Vector3(0.94f, 0.05f, 0.94f), m.Paper)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var hHand = AddDecorBox("HourHand", clock, new Vector3(0.08f, 0.11f, 0.09f), new Vector3(0.05f, 0.28f, 0.02f), m.Iron);
            hHand.transform.localRotation = Quaternion.Euler(0f, 0f, -35f);
            var mHand = AddDecorBox("MinuteHand", clock, new Vector3(-0.08f, 0.16f, 0.10f), new Vector3(0.035f, 0.40f, 0.02f), m.Iron);
            mHand.transform.localRotation = Quaternion.Euler(0f, 0f, 22f);

            // Abandoned packing pile on South wall (flanking spawn right)
            var pile = CreateGroup("AbandonedPackingPile", parent);
            pile.position = new Vector3(5.2f, 0f, -11.6f);
            AddSolidBox("PileCollider", pile, new Vector3(0f, 0.65f, 0f), new Vector3(2.8f, 1.3f, 1.4f), m.Cardboard, PhysicsLayers.Walkable, hideRenderer: true);
            AddCardboardBox("Box_A", pile, new Vector3(-0.85f, 0.40f, 0f), new Vector3(0.9f, 0.8f, 0.85f), 6f, m);
            AddCardboardBox("Box_B", pile, new Vector3(0.15f, 0.36f, -0.05f), new Vector3(0.85f, 0.72f, 0.8f), -8f, m);
            AddCardboardBox("Box_C", pile, new Vector3(-0.45f, 1.06f, -0.02f), new Vector3(0.72f, 0.56f, 0.68f), 14f, m);
            AddCardboardBox("Box_D", pile, new Vector3(1.05f, 0.32f, 0.15f), new Vector3(0.68f, 0.64f, 0.66f), -16f, m);

            AddFramedArt("Blueprint_SE", parent, new Vector3(5.2f, 2.55f, -12.60f), 0f, 1.7f, 1.15f, m.Blueprint, m.TimberDark);
        }

        private static void BuildStorageBayVignette(Transform parent, SceneryMaterials m)
        {
            BuildMetalRack("StorageRack_SE_1", parent, new Vector3(12.0f, 0f, -9.5f), -90f, m, seed: 37);

            // Wall electrical breaker box
            var breaker = CreateGroup("BreakerBox_SE", parent);
            breaker.position = new Vector3(12.54f, 1.85f, -6.5f);
            AddDecorBox("Panel", breaker, Vector3.zero, new Vector3(0.24f, 1.05f, 0.78f), m.Iron);
            AddDecorBox("PilotLED", breaker, new Vector3(-0.13f, 0.32f, 0.18f), new Vector3(0.03f, 0.08f, 0.08f), m.AmberLamp);
            AddConduitSegment("BreakerPipe_Up", breaker, new Vector3(0.02f, 1.55f, 0f), new Vector3(0.08f, 2.4f, 0.08f), m.Brass);
            AddConduitSegment("BreakerPipe_Dn", breaker, new Vector3(0.02f, -1.15f, 0f), new Vector3(0.08f, 1.35f, 0.08f), m.Iron);

            // Wooden coat rack + corner planter
            var coat = CreateGroup("CoatRack_SE", parent);
            coat.position = new Vector3(9.4f, 0f, -11.4f);
            AddDecorBox("Base_1", coat, new Vector3(0f, 0.04f, 0f), new Vector3(0.70f, 0.07f, 0.12f), m.TimberDark);
            AddDecorBox("Base_2", coat, new Vector3(0f, 0.04f, 0f), new Vector3(0.12f, 0.07f, 0.70f), m.TimberDark);
            AddDecorBox("Pole", coat, new Vector3(0f, 0.98f, 0f), new Vector3(0.09f, 1.92f, 0.09f), m.TimberDark);
            for (int i = 0; i < 4; i++)
            {
                var peg = AddDecorBox($"Peg_{i}", coat, Quaternion.Euler(0f, i * 90f, 0f) * new Vector3(0f, 1.72f, 0.16f), new Vector3(0.04f, 0.04f, 0.24f), m.Brass);
                peg.transform.localRotation = Quaternion.Euler(-25f, i * 90f, 0f);
            }

            BuildPottedPlant("Plant_SE", parent, new Vector3(11.1f, 0f, -11.4f), 1.0f, m);
        }

        private static void BuildKeyVaultVignette(Transform parent, SceneryMaterials m)
        {
            // Metal records shelving tucked against East wall inside Key Alcove (behind ArchiveKey at x=8.5)
            BuildMetalRack("VaultRack_E", parent, new Vector3(12.0f, 0f, 1.0f), -90f, m, seed: 53);

            // Real see-through vertical iron bars for West & South grates (colliders remain on ThinBarrier cubes)
            AddDecorBox("WestGrate_TopRail", parent, new Vector3(6.4f, 2.96f, 1.0f), new Vector3(0.14f, 0.12f, 5.45f), m.Iron);
            AddDecorBox("WestGrate_BotRail", parent, new Vector3(6.4f, 0.78f, 1.0f), new Vector3(0.14f, 0.12f, 5.45f), m.Brass);
            for (int i = 0; i < 12; i++)
            {
                float bz = -1.52f + i * 0.46f;
                AddDecorBox($"WestBar_{i}", parent, new Vector3(6.4f, 1.87f, bz), new Vector3(0.06f, 2.16f, 0.06f), m.Iron);
            }

            AddDecorBox("SouthGrate_TopRail", parent, new Vector3(9.5f, 2.96f, -1.8f), new Vector3(6.25f, 0.12f, 0.14f), m.Iron);
            AddDecorBox("SouthGrate_BotRail", parent, new Vector3(9.5f, 0.78f, -1.8f), new Vector3(6.25f, 0.12f, 0.14f), m.Brass);
            for (int i = 0; i < 13; i++)
            {
                float bx = 6.6f + i * 0.48f;
                AddDecorBox($"SouthBar_{i}", parent, new Vector3(bx, 1.87f, -1.8f), new Vector3(0.06f, 2.16f, 0.06f), m.Iron);
            }

            // Subtle amber trim framing the West slit extraction slot
            AddDecorBox("SlitTrim_L", parent, new Vector3(6.24f, 0.37f, 3.1f), new Vector3(0.05f, 0.72f, 1.24f), m.AmberLamp);
            AddDecorBox("SlitTrim_R", parent, new Vector3(6.24f, 0.37f, -1.1f), new Vector3(0.05f, 0.72f, 1.24f), m.AmberLamp);

            // Dedicated warm cage spotlight illuminating the golden ArchiveKey clearly through the bars
            AddDecorBox("VaultLampFixture", parent, new Vector3(8.5f, 3.45f, 1.0f), new Vector3(0.32f, 0.18f, 0.32f), m.Iron);
            AddDecorBox("VaultLampBulb", parent, new Vector3(8.5f, 3.32f, 1.0f), new Vector3(0.18f, 0.08f, 0.18f), m.WarmBulb);
            AddLight("VaultKeyLight", parent, new Vector3(8.5f, 2.85f, 1.0f), BorrowedBodyPalette.PendantWarm, 14f, 9.0f);
        }

        private static void BuildReadingNookVignette(Transform parent, SceneryMaterials m)
        {
            BuildBookshelf("Bookshelf_NE_E", parent, new Vector3(12.05f, 0f, 8.8f), -90f, m, seed: 71);
            BuildBookshelf("Bookshelf_NE_N", parent, new Vector3(9.8f, 0f, 12.05f), 180f, m, seed: 89);

            // Reading table tucked safely inside NE nook (far clear of KeySocket trigger at 4.0..6.4)
            var table = CreateGroup("ReadingTable_NE", parent);
            table.position = new Vector3(9.8f, 0f, 8.6f);
            AddSolidBox("TableCollider", table, new Vector3(0f, 0.4f, 0f), new Vector3(1.5f, 0.8f, 1.0f), m.Timber, PhysicsLayers.Walkable, hideRenderer: true);
            AddDecorBox("Top", table, new Vector3(0f, 0.76f, 0f), new Vector3(1.55f, 0.08f, 1.05f), m.Timber);
            float[] lx = { -0.66f, 0.66f };
            float[] lz = { -0.40f, 0.40f };
            foreach (float x in lx)
                foreach (float z in lz)
                    AddDecorBox($"Leg_{x}_{z}", table, new Vector3(x, 0.36f, z), new Vector3(0.08f, 0.72f, 0.08f), m.TimberDark);

            AddDecorBox("OpenBook", table, new Vector3(-0.22f, 0.82f, 0.05f), new Vector3(0.46f, 0.04f, 0.34f), m.Paper);
            AddDecorBox("LanternBody", table, new Vector3(0.45f, 0.94f, -0.18f), new Vector3(0.18f, 0.28f, 0.18f), m.Brass);
            AddDecorBox("LanternCore", table, new Vector3(0.45f, 0.94f, -0.18f), new Vector3(0.11f, 0.16f, 0.11f), m.WarmBulb);

            // Potted plant framing KeySocket Pedestal from far NE corner
            BuildPottedPlant("Plant_NE", parent, new Vector3(7.6f, 0f, 11.7f), 1.1f, m);
        }

        private static void BuildExitHallVignette(Transform parent, SceneryMaterials m)
        {
            // Exit alcove trim & pilasters
            AddDecorBox("ExitTrim_Back", parent, new Vector3(0f, 0.12f, 18.68f), new Vector3(7.6f, 0.24f, 0.12f), m.TimberDark);
            AddDecorBox("ExitTrim_L", parent, new Vector3(-3.68f, 0.12f, 16f), new Vector3(0.12f, 0.24f, 5.5f), m.TimberDark);
            AddDecorBox("ExitTrim_R", parent, new Vector3(3.68f, 0.12f, 16f), new Vector3(0.12f, 0.24f, 5.5f), m.TimberDark);

            // Waiting bench along East exit wall
            var bench = CreateGroup("ExitBench", parent);
            bench.position = new Vector3(3.15f, 0f, 16.4f);
            AddSolidBox("BenchSeat", bench, new Vector3(0f, 0.44f, 0f), new Vector3(0.62f, 0.08f, 2.2f), m.Timber, PhysicsLayers.Walkable);
            AddDecorBox("BenchBack", bench, new Vector3(0.26f, 0.80f, 0f), new Vector3(0.08f, 0.60f, 2.2f), m.TimberDark);
            AddDecorBox("BenchLeg_N", bench, new Vector3(0f, 0.22f, 0.88f), new Vector3(0.56f, 0.44f, 0.10f), m.Iron);
            AddDecorBox("BenchLeg_S", bench, new Vector3(0f, 0.22f, -0.88f), new Vector3(0.56f, 0.44f, 0.10f), m.Iron);

            // Corner plants flanking back wall + glowing Exit transom bar
            BuildPottedPlant("ExitPlant_L", parent, new Vector3(-2.85f, 0f, 17.95f), 1.15f, m);
            BuildPottedPlant("ExitPlant_R", parent, new Vector3(2.85f, 0f, 17.95f), 1.15f, m);
            AddDecorBox("ExitTransomHousing", parent, new Vector3(0f, 3.85f, 18.62f), new Vector3(2.1f, 0.48f, 0.18f), m.Iron);
            AddDecorBox("ExitTransomGlow", parent, new Vector3(0f, 3.85f, 18.52f), new Vector3(1.85f, 0.30f, 0.04f), m.ExitGlow);
        }

        private static void BuildFixturesAndLights(Transform parent, SceneryMaterials m)
        {
            // 4 warm suspended brass pendant lamps over key gameplay hubs
            Vector3[] pendantPos =
            {
                new Vector3(0f, 4.35f, -3.5f),
                new Vector3(-5.0f, 4.35f, 2.0f),
                new Vector3(5.2f, 4.35f, 10.0f),
                new Vector3(-7.5f, 4.35f, 8.5f)
            };

            for (int i = 0; i < pendantPos.Length; i++)
            {
                Vector3 p = pendantPos[i];
                var fix = CreateGroup($"PendantFixture_{i + 1}", parent);
                fix.position = p;
                AddDecorBox("Rod", fix, new Vector3(0f, 0.56f, 0f), new Vector3(0.05f, 1.0f, 0.05f), m.Iron);
                AddDecorPrimitive("Shade", fix, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.88f, 0.12f, 0.88f), m.Brass);
                AddDecorPrimitive("Bulb", fix, PrimitiveType.Sphere, new Vector3(0f, -0.14f, 0f), Vector3.one * 0.24f, m.WarmBulb);
                AddLight($"PendantLight_{i + 1}", fix, new Vector3(0f, -0.35f, 0f), BorrowedBodyPalette.PendantWarm, 18f, 14f);
            }

            // 2 cool overcast dusk bounce lights near the clerestory windows for warm/cool separation
            AddLight("WindowBounce_West", parent, new Vector3(-10.5f, 3.6f, -1.0f), BorrowedBodyPalette.WindowCool, 10f, 15f);
            AddLight("WindowBounce_South", parent, new Vector3(0f, 3.6f, -10.5f), BorrowedBodyPalette.WindowCool, 8.5f, 14f);
        }

        private static void BuildDustMotes(Transform parent)
        {
            var go = new GameObject("ArchiveDustMotes");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(0f, 2.8f, 0f);

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(8f, 12f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.045f, 0.10f);
            main.startColor = BorrowedBodyPalette.DustMoteTint;
            main.maxParticles = 40;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 4.2f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(22f, 4.2f, 22f);

            // Set ALL 3 axes to the same curve mode (TwoConstants) to avoid Unity mixed-mode errors.
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.08f, 0.10f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.05f, 0.04f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.06f, 0.08f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(BorrowedBodyPalette.DustMoteTint, 0f), new GradientColorKey(BorrowedBodyPalette.DustMoteTint, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;

            var psr = go.GetComponent<ParticleSystemRenderer>();
            var matPath = MaterialsDir + "/Mat_DustMote_Particle.mat";
            var particleMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (particleMat == null)
            {
                var shader = Shader.Find("Sprites/Default");
                particleMat = new Material(shader != null ? shader : Shader.Find("Universal Render Pipeline/Unlit"));
                particleMat.color = BorrowedBodyPalette.DustMoteTint;
                AssetDatabase.CreateAsset(particleMat, matPath);
            }
            psr.sharedMaterial = particleMat;
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;
        }

        private static void BuildBookshelf(string name, Transform parent, Vector3 pos, float yaw, SceneryMaterials m, int seed)
        {
            var g = CreateGroup(name, parent);
            g.position = pos;
            g.rotation = Quaternion.Euler(0f, yaw, 0f);

            // Single clean Walkable BoxCollider covering the shelf footprint
            AddSolidBox("ShelfCollider", g, new Vector3(0f, 1.5f, 0f), new Vector3(2.8f, 3.0f, 0.62f), m.TimberDark, PhysicsLayers.Walkable, hideRenderer: true);

            // Outer frame & shelves
            AddDecorBox("Back", g, new Vector3(0f, 1.5f, -0.26f), new Vector3(2.8f, 3.0f, 0.08f), m.TimberDark);
            AddDecorBox("Side_L", g, new Vector3(-1.35f, 1.5f, 0f), new Vector3(0.10f, 3.0f, 0.60f), m.Timber);
            AddDecorBox("Side_R", g, new Vector3(1.35f, 1.5f, 0f), new Vector3(0.10f, 3.0f, 0.60f), m.Timber);
            AddDecorBox("TopCrown", g, new Vector3(0f, 3.02f, 0.04f), new Vector3(2.94f, 0.14f, 0.68f), m.TimberDark);

            Material[] bookMats = { m.BookCloth, m.Olive, m.Cardboard, m.Paper, m.Timber };
            for (int s = 0; s < 5; s++)
            {
                float sy = 0.22f + s * 0.58f;
                AddDecorBox($"Shelf_{s}", g, new Vector3(0f, sy, 0f), new Vector3(2.7f, 0.06f, 0.56f), m.Timber);

                if (s == 4)
                    continue;

                float bx = -1.16f;
                int idx = 0;
                while (bx < 1.1f)
                {
                    float h = 0.28f + ((seed + s * 7 + idx * 13) % 5) * 0.04f;
                    float w = 0.10f + ((seed + s * 3 + idx * 5) % 3) * 0.045f;
                    bool gap = ((seed + s * 11 + idx * 7) % 8) == 0;
                    if (!gap)
                    {
                        var mat = bookMats[(seed + s + idx) % bookMats.Length];
                        var book = AddDecorBox($"Book_{s}_{idx}", g, new Vector3(bx, sy + 0.03f + h * 0.5f, 0.02f), new Vector3(w, h, 0.36f), mat);
                        if ((seed + s + idx) % 6 == 0)
                            book.transform.localRotation = Quaternion.Euler(0f, 0f, -10f);
                    }
                    bx += w + 0.035f;
                    idx++;
                }
            }
        }

        private static void BuildMetalRack(string name, Transform parent, Vector3 pos, float yaw, SceneryMaterials m, int seed)
        {
            var g = CreateGroup(name, parent);
            g.position = pos;
            g.rotation = Quaternion.Euler(0f, yaw, 0f);

            AddSolidBox("RackCollider", g, new Vector3(0f, 1.4f, 0f), new Vector3(2.8f, 2.8f, 0.72f), m.Iron, PhysicsLayers.Walkable, hideRenderer: true);

            float[] px = { -1.35f, 1.35f };
            float[] pz = { -0.32f, 0.32f };
            foreach (float x in px)
                foreach (float z in pz)
                    AddDecorBox($"Post_{x}_{z}", g, new Vector3(x, 1.4f, z), new Vector3(0.08f, 2.8f, 0.08f), m.Iron);

            for (int s = 0; s < 4; s++)
            {
                float sy = 0.35f + s * 0.76f;
                AddDecorBox($"Plate_{s}", g, new Vector3(0f, sy, 0f), new Vector3(2.74f, 0.05f, 0.66f), m.Iron);

                // Populate with banker boxes / cardboard cartons / rolled paper tubes
                if ((seed + s) % 2 == 0)
                {
                    AddCardboardBox($"Carton_{s}_A", g, new Vector3(-0.75f, sy + 0.24f, 0f), new Vector3(0.68f, 0.44f, 0.50f), 4f, m);
                    AddCardboardBox($"Carton_{s}_B", g, new Vector3(0.25f, sy + 0.22f, 0f), new Vector3(0.62f, 0.40f, 0.48f), -6f, m);
                    AddDecorPrimitive($"Canister_{s}", g, PrimitiveType.Cylinder, new Vector3(0.95f, sy + 0.22f, 0f), new Vector3(0.26f, 0.20f, 0.26f), m.Brass);
                }
                else
                {
                    AddDecorBox($"Banker_{s}_A", g, new Vector3(-0.45f, sy + 0.20f, 0f), new Vector3(0.55f, 0.36f, 0.44f), m.Paper);
                    AddCardboardBox($"Carton_{s}_C", g, new Vector3(0.55f, sy + 0.26f, 0f), new Vector3(0.76f, 0.48f, 0.52f), 5f, m);
                }
            }
        }

        private static void BuildPottedPlant(string name, Transform parent, Vector3 pos, float scale, SceneryMaterials m)
        {
            var g = CreateGroup(name, parent);
            g.position = pos;
            g.localScale = Vector3.one * scale;
            AddDecorPrimitive("Pot", g, PrimitiveType.Cylinder, new Vector3(0f, 0.28f, 0f), new Vector3(0.52f, 0.28f, 0.52f), m.Terracotta);
            AddDecorPrimitive("Rim", g, PrimitiveType.Cylinder, new Vector3(0f, 0.54f, 0f), new Vector3(0.60f, 0.06f, 0.60f), m.Terracotta);
            AddDecorPrimitive("Soil", g, PrimitiveType.Cylinder, new Vector3(0f, 0.53f, 0f), new Vector3(0.50f, 0.04f, 0.50f), m.TimberDark);

            for (int i = 0; i < 6; i++)
            {
                float angle = i * 60f;
                var leaf = AddDecorBox($"Leaf_{i}", g, Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 0.92f, 0.20f), new Vector3(0.16f, 0.72f, 0.04f), m.Foliage);
                leaf.transform.localRotation = Quaternion.Euler(28f + (i % 2) * 10f, angle, 0f);
            }
        }

        private static void AddWallTrimBand(Transform parent, string name, Vector3 center, float length, float yaw, SceneryMaterials m)
        {
            var g = CreateGroup(name, parent);
            g.position = center;
            g.rotation = Quaternion.Euler(0f, yaw, 0f);
            AddDecorBox("Wainscot", g, new Vector3(0f, 0.58f, 0.04f), new Vector3(length, 1.16f, 0.08f), m.Wainscot);
            AddDecorBox("Baseboard", g, new Vector3(0f, 0.09f, 0.09f), new Vector3(length, 0.18f, 0.08f), m.TimberDark);
            AddDecorBox("ChairRail", g, new Vector3(0f, 1.18f, 0.09f), new Vector3(length, 0.09f, 0.10f), m.Timber);
            AddDecorBox("Crown", g, new Vector3(0f, 4.86f, 0.09f), new Vector3(length, 0.24f, 0.12f), m.TimberDark);
        }

        private static void BuildClerestoryWindow(string name, Transform parent, Vector3 pos, float yaw, float width, float height, SceneryMaterials m)
        {
            var g = CreateGroup(name, parent);
            g.position = pos;
            g.rotation = Quaternion.Euler(0f, yaw, 0f);
            AddDecorBox("Glass", g, Vector3.zero, new Vector3(width, height, 0.06f), m.WindowGlass);
            AddDecorBox("FrameTop", g, new Vector3(0f, height * 0.5f, 0.05f), new Vector3(width + 0.18f, 0.12f, 0.14f), m.TimberDark);
            AddDecorBox("FrameBot", g, new Vector3(0f, -height * 0.5f, 0.06f), new Vector3(width + 0.22f, 0.14f, 0.18f), m.TimberDark);
            AddDecorBox("MullionL", g, new Vector3(-width * 0.5f, 0f, 0.05f), new Vector3(0.12f, height, 0.14f), m.TimberDark);
            AddDecorBox("MullionR", g, new Vector3(width * 0.5f, 0f, 0.05f), new Vector3(0.12f, height, 0.14f), m.TimberDark);
            AddDecorBox("MullionC1", g, new Vector3(-width * 0.16f, 0f, 0.05f), new Vector3(0.08f, height, 0.10f), m.TimberDark);
            AddDecorBox("MullionC2", g, new Vector3(width * 0.16f, 0f, 0.05f), new Vector3(0.08f, height, 0.10f), m.TimberDark);
        }

        private static void BuildWallSconce(string name, Transform parent, Vector3 pos, float yaw, SceneryMaterials m)
        {
            var g = CreateGroup(name, parent);
            g.position = pos;
            g.rotation = Quaternion.Euler(0f, yaw, 0f);
            AddDecorBox("Plate", g, Vector3.zero, new Vector3(0.24f, 0.42f, 0.08f), m.Brass);
            AddDecorPrimitive("Globe", g, PrimitiveType.Sphere, new Vector3(0f, 0.12f, 0.18f), Vector3.one * 0.22f, m.AmberLamp);
        }

        private static void AddFramedArt(string name, Transform parent, Vector3 pos, float yaw, float w, float h, Material artMat, Material frameMat)
        {
            var g = CreateGroup(name, parent);
            g.position = pos;
            g.rotation = Quaternion.Euler(0f, yaw, 0f);
            AddDecorBox("FrameBack", g, new Vector3(0f, 0f, 0.02f), new Vector3(w + 0.16f, h + 0.16f, 0.08f), frameMat);
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "ArtCanvas";
            quad.transform.SetParent(g, false);
            quad.transform.localPosition = new Vector3(0f, 0f, 0.07f);
            quad.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            quad.transform.localScale = new Vector3(w, h, 1f);
            quad.GetComponent<MeshRenderer>().sharedMaterial = artMat;
            Object.DestroyImmediate(quad.GetComponent<Collider>());
        }

        private static void AddCardboardBox(string name, Transform parent, Vector3 localPos, Vector3 size, float yaw, SceneryMaterials m)
        {
            var box = AddDecorBox(name, parent, localPos, size, m.Cardboard);
            box.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            AddDecorBox("Tape", box.transform, new Vector3(0f, 0.505f, 0f), new Vector3(0.18f, 0.02f, 1.01f), m.Paper);
        }

        private static void AddConduitSegment(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            AddDecorBox(name, parent, localPos, scale, mat);
        }

        private static void AddLight(string name, Transform parent, Vector3 localPos, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None; // Keep M1 real-time shadow cost low.
        }

        private static Transform CreateGroup(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        private static GameObject AddDecorBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            return AddDecorPrimitive(name, parent, PrimitiveType.Cube, localPos, scale, mat);
        }

        private static GameObject AddDecorPrimitive(string name, Transform parent, PrimitiveType type, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static GameObject AddSolidBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, int layer, bool hideRenderer = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            if (hideRenderer)
                r.enabled = false;
            return go;
        }

        private static Material CreateLit(string name, Color color, float smoothness, float metallic)
        {
            return CreateTexturedLit(name, color, smoothness, metallic, null, Vector2.one);
        }

        private static Material CreateTexturedLit(string name, Color color, float smoothness, float metallic, Texture2D baseMap, Vector2 tiling)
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
            if (baseMap != null && mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", baseMap);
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

        private static Material CreateOrLoadSkyboxMaterial(string path)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var shader = Shader.Find("Skybox/Procedural");
                mat = new Material(shader != null ? shader : Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            if (mat.HasProperty("_SkyTint")) mat.SetColor("_SkyTint", BorrowedBodyPalette.AmbientSky);
            if (mat.HasProperty("_GroundColor")) mat.SetColor("_GroundColor", BorrowedBodyPalette.ShadowCool);
            if (mat.HasProperty("_AtmosphereThickness")) mat.SetFloat("_AtmosphereThickness", 0.9f);
            if (mat.HasProperty("_Exposure")) mat.SetFloat("_Exposure", 0.65f);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
