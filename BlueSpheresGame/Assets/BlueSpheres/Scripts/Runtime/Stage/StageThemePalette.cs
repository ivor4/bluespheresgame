using BlueSpheres.Core;
using UnityEngine;

namespace BlueSpheres.Runtime.Stage
{
    public readonly struct StageThemeColors
    {
        public readonly Color WhiteTile;
        public readonly Color AccentTile;
        public readonly Color HorizonSky;
        public readonly string DisplayName;

        public StageThemeColors(Color whiteTile, Color accentTile, Color horizonSky, string displayName)
        {
            WhiteTile = whiteTile;
            AccentTile = accentTile;
            HorizonSky = horizonSky;
            DisplayName = displayName;
        }
    }

    /// <summary>
    /// Provides the alternating checkerboard palettes (White + Orange/Red/Green/Blue)
    /// and matching retro horizon tones for each stage theme.
    /// </summary>
    public static class StageThemePalette
    {
        public static StageThemeColors GetColors(StageColorTheme theme)
        {
            switch (theme)
            {
                case StageColorTheme.Orange:
                    return new StageThemeColors(
                        new Color(0.97f, 0.96f, 0.94f, 1f),
                        new Color(0.95f, 0.45f, 0.08f, 1f),
                        new Color(0.07f, 0.07f, 0.24f, 1f),
                        "ORANGE");

                case StageColorTheme.Red:
                    return new StageThemeColors(
                        new Color(0.97f, 0.95f, 0.95f, 1f),
                        new Color(0.86f, 0.14f, 0.18f, 1f),
                        new Color(0.14f, 0.04f, 0.18f, 1f),
                        "RED");

                case StageColorTheme.Green:
                    return new StageThemeColors(
                        new Color(0.95f, 0.98f, 0.95f, 1f),
                        new Color(0.12f, 0.72f, 0.26f, 1f),
                        new Color(0.04f, 0.14f, 0.22f, 1f),
                        "GREEN");

                case StageColorTheme.Blue:
                    return new StageThemeColors(
                        new Color(0.94f, 0.96f, 0.99f, 1f),
                        new Color(0.12f, 0.40f, 0.92f, 1f),
                        new Color(0.03f, 0.05f, 0.18f, 1f),
                        "BLUE");

                default:
                    return GetColors(StageColorTheme.Orange);
            }
        }
    }
}
