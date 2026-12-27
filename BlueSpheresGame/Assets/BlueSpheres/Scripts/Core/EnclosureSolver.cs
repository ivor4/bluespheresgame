using System.Collections.Generic;

namespace BlueSpheres.Core
{
    public sealed class EnclosureResult
    {
        public static readonly EnclosureResult Empty = new EnclosureResult(
            new List<GridCoord>(0),
            new List<GridCoord>(0));

        public IReadOnlyList<GridCoord> InteriorBlueCells { get; }
        public IReadOnlyList<GridCoord> BorderRedCells { get; }

        public bool HasEnclosure => InteriorBlueCells.Count > 0;
        public int TotalConvertedCount => InteriorBlueCells.Count + BorderRedCells.Count;

        public EnclosureResult(IReadOnlyList<GridCoord> interiorBlueCells, IReadOnlyList<GridCoord> borderRedCells)
        {
            InteriorBlueCells = interiorBlueCells;
            BorderRedCells = borderRedCells;
        }
    }

    /// <summary>
    /// Detects closed, completely filled clusters of Blue Spheres surrounded on all 8-adjacent sides
    /// by Red Spheres on a toroidal grid. When triggered, both the interior Blue Spheres and the
    /// exact 8-adjacent Red Sphere perimeter are returned for conversion into Rings.
    /// </summary>
    public static class EnclosureSolver
    {
        public static EnclosureResult FindEnclosures(BlueSpheresBoard board, GridCoord newlyTurnedRed)
        {
            if (board == null || board.GetCell(newlyTurnedRed) != CellType.RedSphere)
            {
                return EnclosureResult.Empty;
            }

            int width = board.Width;
            int height = board.Height;
            int minBorderCells = (width >= 3 && height >= 3) ? 8 : 1;

            var visitedBlueGlobal = new HashSet<GridCoord>();
            var enclosedBlueAll = new HashSet<GridCoord>();
            var enclosedBorderRedAll = new HashSet<GridCoord>();
            var queue = new Queue<GridCoord>();
            var componentBlue = new List<GridCoord>();
            var candidateBorderRed = new HashSet<GridCoord>();

            // Inspect all 8 neighbors of newlyTurnedRed because closing a corner cell
            // only touches the interior blue cluster diagonally.
            for (int i = 0; i < GridCoord.EightNeighbors.Length; i++)
            {
                GridCoord offset = GridCoord.EightNeighbors[i];
                GridCoord seed = newlyTurnedRed.OffsetWrapped(offset.X, offset.Y, width, height);

                if (board.GetCell(seed) != CellType.BlueSphere || visitedBlueGlobal.Contains(seed))
                {
                    continue;
                }

                componentBlue.Clear();
                candidateBorderRed.Clear();
                queue.Clear();

                bool isEnclosed = true;
                visitedBlueGlobal.Add(seed);
                queue.Enqueue(seed);

                while (queue.Count > 0)
                {
                    GridCoord current = queue.Dequeue();
                    componentBlue.Add(current);

                    for (int n = 0; n < GridCoord.EightNeighbors.Length; n++)
                    {
                        GridCoord nOff = GridCoord.EightNeighbors[n];
                        GridCoord neighbor = current.OffsetWrapped(nOff.X, nOff.Y, width, height);
                        CellType cell = board.GetCell(neighbor);

                        if (cell == CellType.BlueSphere)
                        {
                            if (visitedBlueGlobal.Add(neighbor))
                            {
                                queue.Enqueue(neighbor);
                            }
                        }
                        else if (cell == CellType.RedSphere)
                        {
                            candidateBorderRed.Add(neighbor);
                        }
                        else
                        {
                            // Touches Empty, Ring, or Bumper -> not a fully enclosed solid blue cluster.
                            isEnclosed = false;
                        }
                    }
                }

                if (isEnclosed && componentBlue.Count > 0 && candidateBorderRed.Count >= minBorderCells)
                {
                    for (int b = 0; b < componentBlue.Count; b++)
                    {
                        enclosedBlueAll.Add(componentBlue[b]);
                    }

                    foreach (GridCoord redCell in candidateBorderRed)
                    {
                        enclosedBorderRedAll.Add(redCell);
                    }
                }
            }

            if (enclosedBlueAll.Count == 0)
            {
                return EnclosureResult.Empty;
            }

            return new EnclosureResult(
                new List<GridCoord>(enclosedBlueAll),
                new List<GridCoord>(enclosedBorderRedAll));
        }
    }
}
