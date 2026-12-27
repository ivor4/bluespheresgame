using System;
using System.Collections.Generic;

namespace BlueSpheres.Core
{
    public sealed class ParsedStageLayout
    {
        public int Width { get; }
        public int Height { get; }
        public CellType[,] Cells { get; }
        public GridCoord StartCoord { get; }
        public int BlueCount { get; }
        public int RedCount { get; }
        public int BumperCount { get; }
        public int RingCount { get; }

        public ParsedStageLayout(
            int width,
            int height,
            CellType[,] cells,
            GridCoord startCoord,
            int blueCount,
            int redCount,
            int bumperCount,
            int ringCount)
        {
            Width = width;
            Height = height;
            Cells = cells;
            StartCoord = startCoord;
            BlueCount = blueCount;
            RedCount = redCount;
            BumperCount = bumperCount;
            RingCount = ringCount;
        }
    }

    /// <summary>
    /// Parses human-readable ASCII grid rows into a toroidal board.
    /// Row 0 is the northernmost row (Y = Height - 1), last row is Y = 0.
    /// Legend: '.' Empty, 'B' Blue, 'R' Red, 'M' Bumper/Muelle, 'O' Ring, 'S' Player Start (Empty cell).
    /// </summary>
    public static class StageLayoutParser
    {
        public static ParsedStageLayout Parse(IReadOnlyList<string> rows)
        {
            if (rows == null || rows.Count == 0)
            {
                throw new ArgumentException("Stage layout must have at least one row.", nameof(rows));
            }

            int height = rows.Count;
            int width = rows[0].Length;
            if (width == 0)
            {
                throw new ArgumentException("Stage layout rows cannot be empty.", nameof(rows));
            }

            var cells = new CellType[width, height];
            bool foundStart = false;
            GridCoord startCoord = new GridCoord(width / 2, height / 2);
            int blueCount = 0;
            int redCount = 0;
            int bumperCount = 0;
            int ringCount = 0;

            for (int r = 0; r < height; r++)
            {
                string row = rows[r];
                if (row == null || row.Length != width)
                {
                    throw new ArgumentException($"Row {r} length ({row?.Length ?? 0}) does not match expected width ({width}).");
                }

                int y = height - 1 - r;
                for (int x = 0; x < width; x++)
                {
                    char c = char.ToUpperInvariant(row[x]);
                    switch (c)
                    {
                        case '.':
                        case ' ':
                            cells[x, y] = CellType.Empty;
                            break;
                        case 'B':
                            cells[x, y] = CellType.BlueSphere;
                            blueCount++;
                            break;
                        case 'R':
                            cells[x, y] = CellType.RedSphere;
                            redCount++;
                            break;
                        case 'M':
                            cells[x, y] = CellType.BumperSphere;
                            bumperCount++;
                            break;
                        case 'O':
                            cells[x, y] = CellType.Ring;
                            ringCount++;
                            break;
                        case 'S':
                            cells[x, y] = CellType.Empty;
                            startCoord = new GridCoord(x, y);
                            foundStart = true;
                            break;
                        default:
                            throw new ArgumentException($"Unsupported map symbol '{row[x]}' at row {r}, col {x}.");
                    }
                }
            }

            if (!foundStart)
            {
                startCoord = new GridCoord(0, 0);
            }

            return new ParsedStageLayout(width, height, cells, startCoord, blueCount, redCount, bumperCount, ringCount);
        }
    }
}
