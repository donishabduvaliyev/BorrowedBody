using UnityEngine;

namespace BorrowedBody.Core
{
    /// <summary>
    /// Single source of truth for the Borrowed Body Abandoned Archive art bible palette.
    /// Every material, light tint, fog color, particle tint, and skybox derives from these values.
    /// </summary>
    public static class BorrowedBodyPalette
    {
        public static readonly Color FloorConcrete = Hex("#726D65");
        public static readonly Color WallPlaster = Hex("#565E68");
        public static readonly Color WainscotDark = Hex("#3A424E");
        public static readonly Color TimberWood = Hex("#8C5F3B");
        public static readonly Color TimberDark = Hex("#573A26");
        public static readonly Color BrassMetal = Hex("#B89250");
        public static readonly Color IronDark = Hex("#343A42");
        public static readonly Color PaperCream = Hex("#E5DCC7");
        public static readonly Color CardboardTan = Hex("#AD8D67");
        public static readonly Color ArchiveCloth = Hex("#5A3D43");
        public static readonly Color OliveCabinet = Hex("#4B5D52");
        public static readonly Color FoliageDusty = Hex("#567352");
        public static readonly Color TerracottaPot = Hex("#9E5B40");
        public static readonly Color ExitTileLight = Hex("#9DA098");
        public static readonly Color ExitTileMid = Hex("#787D74");
        public static readonly Color BlueprintBlue = Hex("#2C4868");
        public static readonly Color CorkBase = Hex("#9B754E");
        public static readonly Color BankerGreen = Hex("#316D4D");

        public static readonly Color ShadowCool = Hex("#232B38");
        public static readonly Color AmbientSky = Hex("#6E88A8");
        public static readonly Color AmbientEquator = Hex("#6B6E75");
        public static readonly Color AmbientGround = Hex("#4A3E35");
        public static readonly Color FogColor = Hex("#2B3340");

        public static readonly Color KeyLightWarm = Hex("#FFF0D8");
        public static readonly Color PendantWarm = Hex("#FFD496");
        public static readonly Color WindowCool = Hex("#99C2EC");
        public static readonly Color AccentAmber = Hex("#F0A948");
        public static readonly Color SupernaturalCyan = Hex("#5CE1FF");
        public static readonly Color DustMoteTint = new Color(0.96f, 0.91f, 0.82f, 0.42f);

        private static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;
        }
    }
}
