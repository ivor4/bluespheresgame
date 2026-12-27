using BlueSpheres.Core;
using UnityEngine;

namespace BlueSpheres.Runtime.Stage
{
    /// <summary>
    /// Data asset defining a Blue Spheres stage map, visual theme, spherical curvature,
    /// and movement/jump tuning parameters.
    /// </summary>
    [CreateAssetMenu(fileName = "NewStageLayout", menuName = "BlueSpheres/Stage Layout", order = 1)]
    public sealed class StageLayoutAsset : ScriptableObject
    {
        [Header("Stage Identity & Visual Theme")]
        public string stageName = "Test Room";
        public StageColorTheme colorTheme = StageColorTheme.Orange;
        [Range(6f, 24f)] public float sphereRadius = SphericalProjection.DefaultSphereRadius;

        [Header("Player Start")]
        public CardinalDirection startDirection = CardinalDirection.North;

        [Header("Movement & Speed Progression")]
        public float baseSpeed = 4.5f;
        public float maxSpeedMultiplier = 1.5f;
        public float speedRampDurationSeconds = 90f;
        public float bumperKnockbackMultiplier = 1.25f;
        public float bumperRecoverySeconds = 0.5f;

        [Header("Jump Tuning (Clears 2 Spheres When Well Timed)")]
        public float jumpDistanceInCells = 2.4f;
        public float jumpPeakHeight = 1.6f;
        public float jumpSafeClearanceHeight = 0.4f;

        [Header("ASCII Grid Map (. Empty, B Blue, R Red, M Bumper, O Ring, S Start)")]
        [TextArea(12, 36)]
        public string asciiMap;

        public string[] GetRows()
        {
            if (string.IsNullOrWhiteSpace(asciiMap))
            {
                return DefaultTestRoomMap.Rows;
            }

            string normalized = asciiMap.Replace("\r\n", "\n").Replace("\r", "\n").Trim('\n');
            string[] rawLines = normalized.Split('\n');
            var clean = new System.Collections.Generic.List<string>(rawLines.Length);
            for (int i = 0; i < rawLines.Length; i++)
            {
                string line = rawLines[i].Trim();
                if (!string.IsNullOrEmpty(line))
                {
                    clean.Add(line);
                }
            }

            return clean.Count > 0 ? clean.ToArray() : DefaultTestRoomMap.Rows;
        }

        public ParsedStageLayout Parse()
        {
            return StageLayoutParser.Parse(GetRows());
        }
    }

    /// <summary>
    /// Built-in 32x32 Test Room layout with clearly organized zones to test every game rule:
    /// 1) Straight blue line ahead of start
    /// 2) 3x3 solid blue enclosure block
    /// 3) 4x4 solid blue enclosure block
    /// 4) Double red-sphere jump lane (2 consecutive red spheres)
    /// 5) Bumper (spring) sphere alley
    /// 6) Pre-placed collectible rings & isolated red hazards
    /// 7) Toroidal wrap-around blue cluster straddling row 31 -> 0
    /// </summary>
    public static class DefaultTestRoomMap
    {
        public static readonly string[] Rows =
        {
            // Cols: 01234567890123456789012345678901  (32 wide x 32 tall)
            "..............BBB...............", // Y=31 (Toroidal wrap cluster top)
            "..............BBB...............", // Y=30
            "................................", // Y=29
            "....BBBB..........M....M........", // Y=28 (4x4 Enclosure top left + Bumpers right)
            "....BBBB........................", // Y=27
            "....BBBB..........M....M........", // Y=26
            "....BBBB........................", // Y=25
            "..................O..O..O.......", // Y=24 (Collectible rings row)
            "................................", // Y=23
            "................................", // Y=22
            "..............R.................", // Y=21 (Double Red Jump Challenge: 2 consecutive R's at X=14, Y=20..21)
            "..............R.................", // Y=20
            "................................", // Y=19
            "..............B.................", // Y=18 (Lead-in blue before jump)
            "......BBB.............OOO.......", // Y=17 (3x3 Enclosure block left + Rings right)
            "......BBB.......................", // Y=16
            "......BBB.............R.R.......", // Y=15 (Isolated red hazards right)
            "................................", // Y=14
            "..............B.................", // Y=13 (Straight Blue line ahead of start)
            "..............B.................", // Y=12
            "..............B.................", // Y=11
            "..............B.................", // Y=10
            "................................", // Y=9
            "..............S.................", // Y=8  (Player Start facing North)
            "................................", // Y=7
            ".......M..............M.........", // Y=6  (Bumper spheres south)
            "................................", // Y=5
            ".......O..............O.........", // Y=4
            "................................", // Y=3
            "................................", // Y=2
            "..............BBB...............", // Y=1  (Toroidal wrap cluster bottom)
            "..............BBB..............."  // Y=0
        };

        public static string AsMultilineString()
        {
            return string.Join("\n", Rows);
        }
    }
}
