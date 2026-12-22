using System.IO;
using BorrowedBody.Core;
using UnityEditor;
using UnityEngine;

namespace BorrowedBody.Editor
{
    public struct ArchiveTextureSet
    {
        public Texture2D Concrete;
        public Texture2D Plaster;
        public Texture2D WoodPlanks;
        public Texture2D Carpet;
        public Texture2D ExitTiles;
        public Texture2D Corkboard;
        public Texture2D Blueprint;
    }

    /// <summary>
    /// Generates subtle palette-tinted procedural PNG textures persisted under Assets/BorrowedBody/Art/Textures
    /// so every interior surface has visual texture without runtime allocations.
    /// </summary>
    public static class ArchiveTextureGenerator
    {
        private const string TexturesDir = "Assets/BorrowedBody/Art/Textures";
        private const int Size = 256;

        public static ArchiveTextureSet EnsureAllTextures()
        {
            if (!Directory.Exists(TexturesDir))
                Directory.CreateDirectory(TexturesDir);

            return new ArchiveTextureSet
            {
                Concrete = EnsureTexture("Tex_Archive_Concrete.png", GenerateConcrete, wrapRepeat: true),
                Plaster = EnsureTexture("Tex_Archive_Plaster.png", GeneratePlaster, wrapRepeat: true),
                WoodPlanks = EnsureTexture("Tex_Archive_WoodPlanks.png", GenerateWoodPlanks, wrapRepeat: true),
                Carpet = EnsureTexture("Tex_Archive_Carpet.png", GenerateCarpet, wrapRepeat: false),
                ExitTiles = EnsureTexture("Tex_Exit_Tiles.png", GenerateExitTiles, wrapRepeat: true),
                Corkboard = EnsureTexture("Tex_Archive_Corkboard.png", GenerateCorkboard, wrapRepeat: false),
                Blueprint = EnsureTexture("Tex_Archive_Blueprint.png", GenerateBlueprint, wrapRepeat: false)
            };
        }

        private static Texture2D EnsureTexture(string fileName, System.Func<Texture2D> generator, bool wrapRepeat)
        {
            string assetPath = $"{TexturesDir}/{fileName}";
            if (!File.Exists(assetPath))
            {
                Texture2D tex = generator();
                File.WriteAllBytes(assetPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            }

            if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
            {
                bool changed = false;
                var targetWrap = wrapRepeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                if (importer.wrapMode != targetWrap) { importer.wrapMode = targetWrap; changed = true; }
                if (importer.filterMode != FilterMode.Bilinear) { importer.filterMode = FilterMode.Bilinear; changed = true; }
                if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; changed = true; }
                if (importer.textureCompression != TextureImporterCompression.Compressed)
                {
                    importer.textureCompression = TextureImporterCompression.Compressed;
                    changed = true;
                }
                if (changed)
                    importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static Texture2D GenerateConcrete()
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true);
            Color baseCol = BorrowedBodyPalette.FloorConcrete;
            Color seamCol = baseCol * 0.72f;
            int tileStep = Size / 4;

            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float n1 = Hash2D(x / 8, y / 8, 17);
                    float n2 = Hash2D(x / 2, y / 2, 43);
                    float speckle = (n1 - 0.5f) * 0.08f + (n2 - 0.5f) * 0.06f;

                    // Tile-level slight shade variation
                    int tx = x / tileStep;
                    int ty = y / tileStep;
                    float tileShift = (Hash2D(tx, ty, 91) - 0.5f) * 0.06f;

                    Color c = ShiftValue(baseCol, speckle + tileShift);
                    bool seam = (x % tileStep < 2) || (y % tileStep < 2);
                    if (seam)
                        c = Color.Lerp(c, seamCol, 0.75f);

                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GeneratePlaster()
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true);
            Color baseCol = BorrowedBodyPalette.WallPlaster;

            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float coarse = ValueNoise(x * 0.045f, y * 0.03f, 29);
                    float fine = ValueNoise(x * 0.14f, y * 0.08f, 73);
                    float vStreak = ValueNoise(x * 0.12f, y * 0.012f, 11);
                    float delta = (coarse - 0.5f) * 0.08f + (fine - 0.5f) * 0.05f + (vStreak - 0.5f) * 0.05f;

                    // Faint horizontal plaster band near middle
                    if (y == Size / 2 || y == Size / 2 + 1)
                        delta -= 0.10f;

                    Color c = ShiftValue(baseCol, delta);
                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateWoodPlanks()
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true);
            Color baseCol = BorrowedBodyPalette.TimberWood;
            int plankH = Size / 8;

            for (int y = 0; y < Size; y++)
            {
                int plankIdx = y / plankH;
                float plankTone = (Hash2D(plankIdx, 3, 55) - 0.5f) * 0.10f;
                bool seamH = (y % plankH == 0);
                int jointX = (plankIdx * 79 + 40) % Size;

                for (int x = 0; x < Size; x++)
                {
                    float fiber = Mathf.Sin((y * 0.45f) + ValueNoise(x * 0.03f, y * 0.16f, 19) * 3.8f) * 0.035f;
                    float fine = (Hash2D(x / 4, y, 67) - 0.5f) * 0.03f;
                    float delta = plankTone + fiber + fine;
                    if (seamH || Mathf.Abs(x - jointX) <= 1)
                        delta -= 0.18f;

                    Color c = ShiftValue(baseCol, delta);
                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateCarpet()
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true);
            Color field = BorrowedBodyPalette.ArchiveCloth;
            Color amber = BorrowedBodyPalette.AccentAmber * 0.72f;
            Color cream = BorrowedBodyPalette.PaperCream * 0.78f;

            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    int edge = Mathf.Min(Mathf.Min(x, Size - 1 - x), Mathf.Min(y, Size - 1 - y));
                    float weave = (((x + y) & 1) == 0 ? 0.02f : -0.02f) + (Hash2D(x / 3, y / 3, 101) - 0.5f) * 0.03f;
                    Color c = ShiftValue(field, weave);

                    if (edge >= 10 && edge <= 15)
                        c = Color.Lerp(c, amber, 0.8f);
                    else if (edge >= 22 && edge <= 24)
                        c = Color.Lerp(c, cream, 0.65f);
                    else if (edge > 28)
                    {
                        // Subtle geometric center diamond pattern
                        int gx = (x % 32) - 16;
                        int gy = (y % 32) - 16;
                        if (Mathf.Abs(gx) + Mathf.Abs(gy) == 10)
                            c = Color.Lerp(c, amber, 0.25f);
                    }

                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateExitTiles()
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true);
            Color light = BorrowedBodyPalette.ExitTileLight;
            Color mid = BorrowedBodyPalette.ExitTileMid;
            int step = Size / 4;

            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    bool alt = (((x / step) + (y / step)) & 1) == 1;
                    float speckle = (Hash2D(x / 3, y / 3, 37) - 0.5f) * 0.05f;
                    Color c = ShiftValue(alt ? mid : light, speckle);
                    if ((x % step < 2) || (y % step < 2))
                        c *= 0.68f;

                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateCorkboard()
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true);
            Color cork = BorrowedBodyPalette.CorkBase;
            Color card = BorrowedBodyPalette.PaperCream;
            Color tack = new Color(0.76f, 0.24f, 0.18f);
            Color line = BorrowedBodyPalette.IronDark * 1.6f;

            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float g = (Hash2D(x / 2, y / 2, 13) - 0.5f) * 0.11f + (ValueNoise(x * 0.08f, y * 0.08f, 31) - 0.5f) * 0.08f;
                    Color c = ShiftValue(cork, g);

                    bool card1 = x >= 24 && x <= 98 && y >= 132 && y <= 216;
                    bool card2 = x >= 120 && x <= 218 && y >= 110 && y <= 200;
                    bool card3 = x >= 52 && x <= 146 && y >= 28 && y <= 102;
                    bool card4 = x >= 166 && x <= 232 && y >= 34 && y <= 96;

                    if (card1 || card2 || card3 || card4)
                    {
                        c = ShiftValue(card, (Hash2D(x / 3, y / 3, 5) - 0.5f) * 0.03f);
                        if (card2) c *= 0.94f;
                        if (card4) c = Color.Lerp(c, BorrowedBodyPalette.AccentAmber, 0.22f);

                        // Simulated handwritten lines
                        if (y % 12 == 0 && x % 3 != 0 && x > 30 && x < 226)
                            c = Color.Lerp(c, line, 0.32f);
                    }

                    // Red thumbtacks
                    if (InDisc(x, y, 61, 206, 5) || InDisc(x, y, 169, 190, 5) || InDisc(x, y, 99, 93, 5) || InDisc(x, y, 199, 87, 5))
                        c = tack;

                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateBlueprint()
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true);
            Color bg = BorrowedBodyPalette.BlueprintBlue;
            Color ink = BorrowedBodyPalette.PaperCream;

            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float paper = (ValueNoise(x * 0.06f, y * 0.06f, 83) - 0.5f) * 0.06f;
                    Color c = ShiftValue(bg, paper);

                    bool minorGrid = (x % 16 == 0) || (y % 16 == 0);
                    if (minorGrid)
                        c = Color.Lerp(c, ink, 0.14f);

                    // Outer border & floorplan rooms
                    bool border = x == 16 || x == Size - 16 || y == 16 || y == Size - 16 ||
                                  x == 17 || x == Size - 17 || y == 17 || y == Size - 17;
                    bool room1 = RectOutline(x, y, 36, 40, 148, 172, 2);
                    bool room2 = RectOutline(x, y, 148, 40, 224, 128, 2);
                    bool room3 = RectOutline(x, y, 148, 128, 224, 212, 2);
                    bool exitHall = RectOutline(x, y, 78, 172, 134, 222, 2);
                    bool diag = Mathf.Abs((x - 56) - (y - 110)) <= 1 && x >= 50 && x <= 84;
                    bool legend = (y >= 46 && y <= 50 && x >= 46 && x <= 116) || (y >= 60 && y <= 63 && x >= 46 && x <= 98);

                    if (border || room1 || room2 || room3 || exitHall || diag || legend)
                        c = Color.Lerp(c, ink, 0.85f);

                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static bool RectOutline(int x, int y, int x0, int y0, int x1, int y1, int t)
        {
            bool inX = x >= x0 && x <= x1;
            bool inY = y >= y0 && y <= y1;
            return (inX && (Mathf.Abs(y - y0) < t || Mathf.Abs(y - y1) < t)) ||
                   (inY && (Mathf.Abs(x - x0) < t || Mathf.Abs(x - x1) < t));
        }

        private static bool InDisc(int x, int y, int cx, int cy, int r)
        {
            int dx = x - cx;
            int dy = y - cy;
            return dx * dx + dy * dy <= r * r;
        }

        private static Color ShiftValue(Color baseCol, float delta)
        {
            return new Color(
                Mathf.Clamp01(baseCol.r + delta),
                Mathf.Clamp01(baseCol.g + delta),
                Mathf.Clamp01(baseCol.b + delta),
                1f);
        }

        private static float Hash2D(int x, int y, int seed)
        {
            unchecked
            {
                int n = x * 374761393 + y * 668265263 + seed * 1442695041;
                n = (n ^ (n >> 13)) * 1274126177;
                return ((n ^ (n >> 16)) & 0x7fffffff) / (float)0x7fffffff;
            }
        }

        private static float ValueNoise(float x, float y, int seed)
        {
            int ix = Mathf.FloorToInt(x);
            int iy = Mathf.FloorToInt(y);
            float fx = x - ix;
            float fy = y - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);

            float a = Hash2D(ix, iy, seed);
            float b = Hash2D(ix + 1, iy, seed);
            float c = Hash2D(ix, iy + 1, seed);
            float d = Hash2D(ix + 1, iy + 1, seed);

            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }
    }
}
