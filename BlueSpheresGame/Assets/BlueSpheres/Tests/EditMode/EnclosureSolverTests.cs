using BlueSpheres.Core;
using NUnit.Framework;

namespace BlueSpheres.Tests.EditMode
{
    public sealed class EnclosureSolverTests
    {
        [Test]
        public void Enclosing3x3BlueBlock_ConvertsAllNineCellsToRings_AndCreditsInteriorBlue()
        {
            var board = new BlueSpheresBoard(16, 16);
            // Extra blue sphere outside so game stays Playing after 3x3 conversion
            board.SetInitialCell(new GridCoord(15, 15), CellType.BlueSphere);

            for (int x = 5; x <= 7; x++)
                for (int y = 5; y <= 7; y++)
                    board.SetInitialCell(new GridCoord(x, y), CellType.BlueSphere);

            board.StartGame();
            Assert.AreEqual(10, board.RemainingBlueSpheres);

            // Walk the 8 border cells, closing on a side cell last
            GridCoord[] border =
            {
                new GridCoord(5, 5), new GridCoord(6, 5), new GridCoord(7, 5),
                new GridCoord(7, 6), new GridCoord(7, 7), new GridCoord(6, 7),
                new GridCoord(5, 7), new GridCoord(5, 6)
            };

            for (int i = 0; i < border.Length - 1; i++)
            {
                CellInteractionResult r = board.StepOnCell(border[i]);
                Assert.IsFalse(r.Enclosure.HasEnclosure, $"Should not enclose before completing perimeter (step {i})");
            }

            CellInteractionResult finalStep = board.StepOnCell(border[border.Length - 1]);

            Assert.IsTrue(finalStep.Enclosure.HasEnclosure);
            Assert.AreEqual(1, finalStep.Enclosure.InteriorBlueCells.Count);
            Assert.AreEqual(8, finalStep.Enclosure.BorderRedCells.Count);
            Assert.AreEqual(9, finalStep.Enclosure.TotalConvertedCount);
            Assert.AreEqual(1, board.RemainingBlueSpheres); // Only (15, 15) remains!

            for (int x = 5; x <= 7; x++)
                for (int y = 5; y <= 7; y++)
                    Assert.AreEqual(CellType.Ring, board.GetCell(x, y), $"Expected Ring at ({x},{y})");
        }

        [Test]
        public void Enclosing3x3Block_ClosingOnCornerCellLast_StillTriggersEnclosure()
        {
            var board = new BlueSpheresBoard(16, 16);
            board.SetInitialCell(new GridCoord(0, 0), CellType.BlueSphere);

            for (int x = 4; x <= 6; x++)
                for (int y = 4; y <= 6; y++)
                    board.SetInitialCell(new GridCoord(x, y), CellType.BlueSphere);

            board.StartGame();

            // Step on 7 border cells, leaving corner (4, 4) for last
            GridCoord[] borderEndingAtCorner =
            {
                new GridCoord(5, 4), new GridCoord(6, 4), new GridCoord(6, 5),
                new GridCoord(6, 6), new GridCoord(5, 6), new GridCoord(4, 6),
                new GridCoord(4, 5), new GridCoord(4, 4)
            };

            CellInteractionResult last = default;
            for (int i = 0; i < borderEndingAtCorner.Length; i++)
            {
                last = board.StepOnCell(borderEndingAtCorner[i]);
            }

            Assert.IsTrue(last.Enclosure.HasEnclosure, "Closing a perimeter on a diagonal corner must trigger enclosure");
            Assert.AreEqual(CellType.Ring, board.GetCell(5, 5));
            Assert.AreEqual(CellType.Ring, board.GetCell(4, 4));
            Assert.AreEqual(1, board.RemainingBlueSpheres);
        }

        [Test]
        public void Enclosing4x4BlueBlock_ConvertsAllSixteenCells_AndCreditsFourInteriors()
        {
            var board = new BlueSpheresBoard(16, 16);
            board.SetInitialCell(new GridCoord(14, 14), CellType.BlueSphere);

            for (int x = 2; x <= 5; x++)
                for (int y = 2; y <= 5; y++)
                    board.SetInitialCell(new GridCoord(x, y), CellType.BlueSphere);

            board.StartGame();
            Assert.AreEqual(17, board.RemainingBlueSpheres);

            CellInteractionResult last = default;
            for (int x = 2; x <= 5; x++)
            {
                for (int y = 2; y <= 5; y++)
                {
                    bool isBorder = (x == 2 || x == 5 || y == 2 || y == 5);
                    if (isBorder)
                    {
                        last = board.StepOnCell(new GridCoord(x, y));
                    }
                }
            }

            Assert.IsTrue(last.Enclosure.HasEnclosure);
            Assert.AreEqual(4, last.Enclosure.InteriorBlueCells.Count);
            Assert.AreEqual(12, last.Enclosure.BorderRedCells.Count);
            Assert.AreEqual(1, board.RemainingBlueSpheres);

            for (int x = 2; x <= 5; x++)
                for (int y = 2; y <= 5; y++)
                    Assert.AreEqual(CellType.Ring, board.GetCell(x, y));
        }

        [Test]
        public void HollowPerimeterWithEmptyCenter_DoesNotConvertToRings()
        {
            var board = new BlueSpheresBoard(16, 16);
            board.SetInitialCell(new GridCoord(15, 15), CellType.BlueSphere);

            for (int x = 5; x <= 7; x++)
            {
                for (int y = 5; y <= 7; y++)
                {
                    if (x == 6 && y == 6) continue; // Empty center
                    board.SetInitialCell(new GridCoord(x, y), CellType.BlueSphere);
                }
            }

            board.StartGame();

            for (int x = 5; x <= 7; x++)
            {
                for (int y = 5; y <= 7; y++)
                {
                    if (x == 6 && y == 6) continue;
                    CellInteractionResult r = board.StepOnCell(new GridCoord(x, y));
                    Assert.IsFalse(r.Enclosure.HasEnclosure);
                }
            }

            Assert.AreEqual(CellType.RedSphere, board.GetCell(5, 5));
            Assert.AreEqual(CellType.Empty, board.GetCell(6, 6));
        }

        [Test]
        public void AdjacentExternalRedSphere_IsNotConvertedWhenBlockEncloses()
        {
            var board = new BlueSpheresBoard(16, 16);
            board.SetInitialCell(new GridCoord(15, 15), CellType.BlueSphere);
            board.SetInitialCell(new GridCoord(8, 6), CellType.RedSphere); // Loose external red outside 3x3

            for (int x = 5; x <= 7; x++)
                for (int y = 5; y <= 7; y++)
                    board.SetInitialCell(new GridCoord(x, y), CellType.BlueSphere);

            board.StartGame();

            for (int x = 5; x <= 7; x++)
                for (int y = 5; y <= 7; y++)
                    if (x != 6 || y != 6)
                        board.StepOnCell(new GridCoord(x, y));

            Assert.AreEqual(CellType.Ring, board.GetCell(6, 6));
            Assert.AreEqual(CellType.RedSphere, board.GetCell(8, 6), "External Red Sphere not adjacent to interior must stay Red");
        }

        [Test]
        public void EnclosureAcrossToroidalBoundary_ConvertsAllCellsCorrectly()
        {
            var board = new BlueSpheresBoard(16, 16);
            board.SetInitialCell(new GridCoord(8, 8), CellType.BlueSphere);

            // 3x3 block centered at (0, 0), straddling X=15,0,1 and Y=15,0,1
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    board.SetInitialCell(new GridCoord(dx, dy), CellType.BlueSphere);

            board.StartGame();

            CellInteractionResult last = default;
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (dx == 0 && dy == 0) continue;
                    last = board.StepOnCell(new GridCoord(dx, dy));
                }
            }

            Assert.IsTrue(last.Enclosure.HasEnclosure);
            Assert.AreEqual(9, last.Enclosure.TotalConvertedCount);
            Assert.AreEqual(CellType.Ring, board.GetCell(0, 0));
            Assert.AreEqual(CellType.Ring, board.GetCell(15, 15));
            Assert.AreEqual(1, board.RemainingBlueSpheres);
        }

        [Test]
        public void EnclosingFinalBlueSpheresOnBoard_TriggersVictory()
        {
            var board = new BlueSpheresBoard(12, 12);
            for (int x = 4; x <= 6; x++)
                for (int y = 4; y <= 6; y++)
                    board.SetInitialCell(new GridCoord(x, y), CellType.BlueSphere);

            board.StartGame();

            CellInteractionResult last = default;
            for (int x = 4; x <= 6; x++)
                for (int y = 4; y <= 6; y++)
                    if (x != 5 || y != 5)
                        last = board.StepOnCell(new GridCoord(x, y));

            Assert.IsTrue(last.Enclosure.HasEnclosure);
            Assert.IsTrue(last.TriggeredWin);
            Assert.AreEqual(0, board.RemainingBlueSpheres);
            Assert.AreEqual(GameStatus.Won, board.Status);
        }
    }
}
