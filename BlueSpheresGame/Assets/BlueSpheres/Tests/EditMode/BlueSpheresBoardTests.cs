using BlueSpheres.Core;
using NUnit.Framework;

namespace BlueSpheres.Tests.EditMode
{
    public sealed class BlueSpheresBoardTests
    {
        [Test]
        public void SteppingOnBlueSphere_DecrementsRemainingCount_AndTurnsCellRed()
        {
            var board = new BlueSpheresBoard(10, 10);
            board.SetInitialCell(new GridCoord(2, 2), CellType.BlueSphere);
            board.SetInitialCell(new GridCoord(5, 5), CellType.BlueSphere);
            board.StartGame();

            Assert.AreEqual(2, board.RemainingBlueSpheres);

            CellInteractionResult result = board.StepOnCell(new GridCoord(2, 2));

            Assert.AreEqual(CellInteractionKind.BlueCollected, result.Kind);
            Assert.AreEqual(1, board.RemainingBlueSpheres);
            Assert.AreEqual(CellType.RedSphere, board.GetCell(2, 2));
            Assert.AreEqual(GameStatus.Playing, board.Status);
        }

        [Test]
        public void SteppingOnRedSphere_EndsGameWithLoss()
        {
            var board = new BlueSpheresBoard(10, 10);
            board.SetInitialCell(new GridCoord(1, 1), CellType.BlueSphere);
            board.SetInitialCell(new GridCoord(3, 3), CellType.RedSphere);
            board.StartGame();

            CellInteractionResult result = board.StepOnCell(new GridCoord(3, 3));

            Assert.AreEqual(CellInteractionKind.RedHit, result.Kind);
            Assert.IsTrue(result.TriggeredLoss);
            Assert.AreEqual(GameStatus.Lost, board.Status);
        }

        [Test]
        public void SteppingOnLastBlueSphere_EndsGameWithWin()
        {
            var board = new BlueSpheresBoard(10, 10);
            board.SetInitialCell(new GridCoord(4, 4), CellType.BlueSphere);
            board.StartGame();

            CellInteractionResult result = board.StepOnCell(new GridCoord(4, 4));

            Assert.AreEqual(CellInteractionKind.BlueCollected, result.Kind);
            Assert.IsTrue(result.TriggeredWin);
            Assert.AreEqual(0, board.RemainingBlueSpheres);
            Assert.AreEqual(GameStatus.Won, board.Status);
        }

        [Test]
        public void SteppingOnRing_CollectsRingAndAwardsPoints()
        {
            var board = new BlueSpheresBoard(10, 10);
            board.SetInitialCell(new GridCoord(0, 0), CellType.BlueSphere);
            board.SetInitialCell(new GridCoord(2, 3), CellType.Ring);
            board.StartGame();

            CellInteractionResult result = board.StepOnCell(new GridCoord(2, 3));

            Assert.AreEqual(CellInteractionKind.RingCollected, result.Kind);
            Assert.AreEqual(CellType.Empty, board.GetCell(2, 3));
            Assert.AreEqual(1, board.CollectedRings);
            Assert.AreEqual(BlueSpheresBoard.DefaultPointsPerRing, board.Score);
        }

        [Test]
        public void SteppingOnBumperSphere_ReturnsBumperHitAndKeepsCellIntact()
        {
            var board = new BlueSpheresBoard(10, 10);
            board.SetInitialCell(new GridCoord(0, 0), CellType.BlueSphere);
            board.SetInitialCell(new GridCoord(4, 5), CellType.BumperSphere);
            board.StartGame();

            CellInteractionResult result = board.StepOnCell(new GridCoord(4, 5));

            Assert.AreEqual(CellInteractionKind.BumperHit, result.Kind);
            Assert.AreEqual(CellType.BumperSphere, board.GetCell(4, 5));
            Assert.AreEqual(GameStatus.Playing, board.Status);
        }

        [Test]
        public void ToroidalCoordinates_WrapAcrossAllBoundaries()
        {
            var board = new BlueSpheresBoard(8, 8);
            board.SetInitialCell(new GridCoord(7, 0), CellType.BlueSphere);
            board.SetInitialCell(new GridCoord(2, 2), CellType.BlueSphere);
            board.StartGame();

            CellInteractionResult result = board.StepOnCell(new GridCoord(-1, 8));

            Assert.AreEqual(CellInteractionKind.BlueCollected, result.Kind);
            Assert.AreEqual(CellType.RedSphere, board.GetCell(7, 0));
            Assert.AreEqual(1, board.RemainingBlueSpheres);
        }
    }
}
