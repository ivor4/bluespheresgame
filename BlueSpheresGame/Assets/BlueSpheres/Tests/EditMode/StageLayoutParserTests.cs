using BlueSpheres.Core;
using BlueSpheres.Runtime.Stage;
using NUnit.Framework;

namespace BlueSpheres.Tests.EditMode
{
    public sealed class StageLayoutParserTests
    {
        [Test]
        public void DefaultTestRoomMap_ParsesAs32x32_WithAllRequiredItemTypes()
        {
            ParsedStageLayout parsed = StageLayoutParser.Parse(DefaultTestRoomMap.Rows);

            Assert.AreEqual(32, parsed.Width);
            Assert.AreEqual(32, parsed.Height);
            Assert.Greater(parsed.BlueCount, 20, "TestRoom should include straight lines and enclosure blocks of blue spheres");
            Assert.Greater(parsed.RedCount, 2, "TestRoom should include red spheres for jump and Game Over tests");
            Assert.Greater(parsed.BumperCount, 2, "TestRoom should include bumper/spring spheres");
            Assert.Greater(parsed.RingCount, 2, "TestRoom should include collectible rings");
            Assert.AreEqual(CellType.Empty, parsed.Cells[parsed.StartCoord.X, parsed.StartCoord.Y]);
        }

        [Test]
        public void StageThemePalette_ProvidesDistinctColorsForAllFourThemes()
        {
            StageThemeColors orange = StageThemePalette.GetColors(StageColorTheme.Orange);
            StageThemeColors red = StageThemePalette.GetColors(StageColorTheme.Red);
            StageThemeColors green = StageThemePalette.GetColors(StageColorTheme.Green);
            StageThemeColors blue = StageThemePalette.GetColors(StageColorTheme.Blue);

            Assert.AreNotEqual(orange.AccentTile, red.AccentTile);
            Assert.AreNotEqual(red.AccentTile, green.AccentTile);
            Assert.AreNotEqual(green.AccentTile, blue.AccentTile);
            Assert.AreNotEqual(orange.AccentTile, blue.AccentTile);
        }
    }
}
