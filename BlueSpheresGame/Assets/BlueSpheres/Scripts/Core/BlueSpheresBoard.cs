using System;

namespace BlueSpheres.Core
{
    public enum CellInteractionKind
    {
        None = 0,
        BlueCollected = 1,
        RedHit = 2,
        BumperHit = 3,
        RingCollected = 4
    }

    public readonly struct CellInteractionResult
    {
        public static readonly CellInteractionResult None = new CellInteractionResult(
            CellInteractionKind.None, default, EnclosureResult.Empty, false, false);

        public readonly CellInteractionKind Kind;
        public readonly GridCoord Coord;
        public readonly EnclosureResult Enclosure;
        public readonly bool TriggeredWin;
        public readonly bool TriggeredLoss;

        public CellInteractionResult(
            CellInteractionKind kind,
            GridCoord coord,
            EnclosureResult enclosure,
            bool triggeredWin,
            bool triggeredLoss)
        {
            Kind = kind;
            Coord = coord;
            Enclosure = enclosure ?? EnclosureResult.Empty;
            TriggeredWin = triggeredWin;
            TriggeredLoss = triggeredLoss;
        }
    }

    /// <summary>
    /// Pure C# authoritative model of the Blue Spheres toroidal grid and game rules.
    /// </summary>
    public sealed class BlueSpheresBoard
    {
        public const int DefaultPointsPerBlueSphere = 10;
        public const int DefaultPointsPerRing = 100;
        public const int DefaultPerfectBonus = 5000;

        private readonly CellType[,] _cells;

        public int Width { get; }
        public int Height { get; }
        public int InitialBlueSpheres { get; private set; }
        public int RemainingBlueSpheres { get; private set; }
        public int CollectedRings { get; private set; }
        public int RemainingRings { get; private set; }
        public int Score { get; private set; }
        public GameStatus Status { get; private set; }

        public event Action<GridCoord, CellType, CellType> OnCellChanged;
        public event Action<EnclosureResult> OnEnclosureConverted;
        public event Action OnStatsChanged;
        public event Action<GameStatus> OnGameStatusChanged;

        public BlueSpheresBoard(int width, int height)
        {
            if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
            if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));

            Width = width;
            Height = height;
            _cells = new CellType[width, height];
            Status = GameStatus.Ready;
        }

        public static BlueSpheresBoard FromCells(CellType[,] initialCells, bool startPlaying = true)
        {
            if (initialCells == null) throw new ArgumentNullException(nameof(initialCells));
            int w = initialCells.GetLength(0);
            int h = initialCells.GetLength(1);
            var board = new BlueSpheresBoard(w, h);

            for (int x = 0; x < w; x++)
            {
                for (int y = 0; y < h; y++)
                {
                    board._cells[x, y] = initialCells[x, y];
                    if (initialCells[x, y] == CellType.BlueSphere)
                    {
                        board.InitialBlueSpheres++;
                        board.RemainingBlueSpheres++;
                    }
                    else if (initialCells[x, y] == CellType.Ring)
                    {
                        board.RemainingRings++;
                    }
                }
            }

            if (startPlaying)
            {
                board.StartGame();
            }

            return board;
        }

        public void SetInitialCell(GridCoord coord, CellType type)
        {
            GridCoord wrapped = GridCoord.Wrap(coord.X, coord.Y, Width, Height);
            CellType previous = _cells[wrapped.X, wrapped.Y];
            if (previous == type) return;

            if (previous == CellType.BlueSphere)
            {
                InitialBlueSpheres--;
                RemainingBlueSpheres--;
            }
            else if (previous == CellType.Ring)
            {
                RemainingRings--;
            }

            _cells[wrapped.X, wrapped.Y] = type;

            if (type == CellType.BlueSphere)
            {
                InitialBlueSpheres++;
                RemainingBlueSpheres++;
            }
            else if (type == CellType.Ring)
            {
                RemainingRings++;
            }
        }

        public void StartGame()
        {
            if (RemainingBlueSpheres <= 0 && InitialBlueSpheres > 0)
            {
                SetStatus(GameStatus.Won);
                return;
            }

            SetStatus(GameStatus.Playing);
            OnStatsChanged?.Invoke();
        }

        public CellType GetCell(GridCoord coord)
        {
            GridCoord wrapped = GridCoord.Wrap(coord.X, coord.Y, Width, Height);
            return _cells[wrapped.X, wrapped.Y];
        }

        public CellType GetCell(int x, int y)
        {
            return GetCell(new GridCoord(x, y));
        }

        public CellInteractionResult StepOnCell(GridCoord rawCoord)
        {
            if (Status != GameStatus.Playing)
            {
                return CellInteractionResult.None;
            }

            GridCoord coord = GridCoord.Wrap(rawCoord.X, rawCoord.Y, Width, Height);
            CellType current = _cells[coord.X, coord.Y];

            switch (current)
            {
                case CellType.Empty:
                    return CellInteractionResult.None;

                case CellType.RedSphere:
                    SetStatus(GameStatus.Lost);
                    return new CellInteractionResult(
                        CellInteractionKind.RedHit, coord, EnclosureResult.Empty, false, true);

                case CellType.BumperSphere:
                    return new CellInteractionResult(
                        CellInteractionKind.BumperHit, coord, EnclosureResult.Empty, false, false);

                case CellType.Ring:
                    ChangeCellInternal(coord, CellType.Empty);
                    CollectedRings++;
                    RemainingRings = Math.Max(0, RemainingRings - 1);
                    Score += DefaultPointsPerRing;
                    OnStatsChanged?.Invoke();
                    return new CellInteractionResult(
                        CellInteractionKind.RingCollected, coord, EnclosureResult.Empty, false, false);

                case CellType.BlueSphere:
                    return HandleBlueSphereCollected(coord);

                default:
                    return CellInteractionResult.None;
            }
        }

        private CellInteractionResult HandleBlueSphereCollected(GridCoord coord)
        {
            ChangeCellInternal(coord, CellType.RedSphere);
            RemainingBlueSpheres = Math.Max(0, RemainingBlueSpheres - 1);
            Score += DefaultPointsPerBlueSphere;

            EnclosureResult enclosure = EnclosureSolver.FindEnclosures(this, coord);
            if (enclosure.HasEnclosure)
            {
                for (int i = 0; i < enclosure.InteriorBlueCells.Count; i++)
                {
                    GridCoord interior = enclosure.InteriorBlueCells[i];
                    ChangeCellInternal(interior, CellType.Ring);
                    RemainingBlueSpheres = Math.Max(0, RemainingBlueSpheres - 1);
                    RemainingRings++;
                    Score += DefaultPointsPerBlueSphere;
                }

                for (int i = 0; i < enclosure.BorderRedCells.Count; i++)
                {
                    GridCoord border = enclosure.BorderRedCells[i];
                    ChangeCellInternal(border, CellType.Ring);
                    RemainingRings++;
                }

                OnEnclosureConverted?.Invoke(enclosure);
            }

            bool won = RemainingBlueSpheres == 0;
            if (won)
            {
                if (RemainingRings == 0 && CollectedRings > 0)
                {
                    Score += DefaultPerfectBonus;
                }
                SetStatus(GameStatus.Won);
            }

            OnStatsChanged?.Invoke();

            return new CellInteractionResult(
                CellInteractionKind.BlueCollected,
                coord,
                enclosure,
                won,
                false);
        }

        private void ChangeCellInternal(GridCoord coord, CellType newType)
        {
            CellType previous = _cells[coord.X, coord.Y];
            if (previous == newType) return;
            _cells[coord.X, coord.Y] = newType;
            OnCellChanged?.Invoke(coord, previous, newType);
        }

        private void SetStatus(GameStatus newStatus)
        {
            if (Status == newStatus) return;
            Status = newStatus;
            OnGameStatusChanged?.Invoke(newStatus);
        }
    }
}
