using UnityEngine;

namespace SansadSurfers.Core
{
    /// <summary>
    /// Single-source Art Bible color palette for Sansad Surfers: Rail Se Sansad.
    /// Every material, light, skybox, particle, and UI color reads from here.
    /// </summary>
    public static class Palette
    {
        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return c;
        }

        // Environment & Track
        public static readonly Color TrackBallast = Hex("#7C7267");
        public static readonly Color SleeperConcrete = Hex("#B5ADA1");
        public static readonly Color SteelRail = Hex("#58616B");
        public static readonly Color PlatformConcrete = Hex("#D7CEBE");
        public static readonly Color SandstoneWarm = Hex("#E0B483");
        public static readonly Color SandstoneDeep = Hex("#B37B56");
        public static readonly Color GalvanizedSteel = Hex("#9CA5AE");
        public static readonly Color ChaiWood = Hex("#7A4D28");

        // Indian Railways & Festival Accents
        public static readonly Color SaffronAccent = Hex("#FF6D1F");
        public static readonly Color MarigoldGold = Hex("#F5A623");
        public static readonly Color StationYellow = Hex("#F7C600");
        public static readonly Color RailwayBlue = Hex("#1D56A3");
        public static readonly Color RajdhaniRed = Hex("#C42B31");
        public static readonly Color MumbaiMaroon = Hex("#7C223B");
        public static readonly Color AutoGreen = Hex("#1E9448");
        public static readonly Color CreamBand = Hex("#F5EFE0");
        public static readonly Color SteelSilver = Hex("#B9C0C8");
        public static readonly Color BogieDark = Hex("#2B2D3A");
        public static readonly Color CoinGold = Hex("#FFD23F");
        public static readonly Color CoinRim = Hex("#DB941A");

        // Characters & Skin / Clothing
        public static readonly Color SkinWarm = Hex("#DB9E70");
        public static readonly Color SkinFair = Hex("#E8B38A");
        public static readonly Color SkinDeep = Hex("#B87A52");
        public static readonly Color WhiteHair = Hex("#F0F0F5");
        public static readonly Color DarkHair = Hex("#24212B");
        public static readonly Color NavySuit = Hex("#263359");
        public static readonly Color TealSweater = Hex("#297A75");
        public static readonly Color CoralAccent = Hex("#F2573D");
        public static readonly Color KhakiUniform = Hex("#B39963");
        public static readonly Color MaroonCap = Hex("#8F2430");
        public static readonly Color Terracotta = Hex("#C26138");
        public static readonly Color GlassLens = Hex("#94D1F5");
        public static readonly Color CowCream = Hex("#F2EBDB");
        public static readonly Color CowSpot = Hex("#3D2E29");
        public static readonly Color CowPink = Hex("#F2A69E");

            // Sky, Lighting, Shadow & UI
        public static readonly Color SunWarmLight = Hex("#FFD79A");
        public static readonly Color SkyZenith = Hex("#2C6FD1");
        public static readonly Color SkyMid = Hex("#6AA8E8");
        public static readonly Color SkyHorizon = Hex("#F7BC6B");
        public static readonly Color FogWarm = Hex("#F2C482");
        public static readonly Color AmbientSky = Hex("#6FA8E8");
        public static readonly Color AmbientEquator = Hex("#E8BA84");
        public static readonly Color AmbientGround = Hex("#695043");
        public static readonly Color ShadowIndigo = Hex("#2D3154");
        public static readonly Color ShadowToonTint = Hex("#6B729E");

        // UI & VFX
        public static readonly Color UIPanelDark = Hex("#1F233D");
        public static readonly Color RailIndigo = Hex("#112A4E");
        public static readonly Color UIPanelCream = Hex("#FFF7E6");
        public static readonly Color UIInkDark = Hex("#1D2036");
        public static readonly Color GlowCyan = Hex("#33E0FA");
        public static readonly Color HeadlightGlow = Hex("#FFF4B8");
    }
}
