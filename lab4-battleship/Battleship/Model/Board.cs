namespace Battleship.Model;

public class Board
{
    public const int Size = 10;
    public static readonly int[] FleetSizes = { 4, 3, 3, 2, 2, 2, 1, 1, 1, 1 };

    private readonly Cell[,] _cells = new Cell[Size, Size];
    private readonly List<Ship> _ships = new();

    public IReadOnlyList<Ship> Ships => _ships;

    public int AliveShipsCount => _ships.Count(s => !s.IsSunk);

    public Cell GetCell(int x, int y)
    {
        CheckBounds(x, y);
        return _cells[x, y];
    }

    public void Clear()
    {
        Array.Clear(_cells, 0, _cells.Length);
        _ships.Clear();
    }

    public bool CanPlaceShip(int startX, int startY, int length, bool horizontal)
    {
        var coords = BuildCoords(startX, startY, length, horizontal);
        foreach (var c in coords)
        {
            if (!InBounds(c.X, c.Y))
                return false;

            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    int nx = c.X + dx;
                    int ny = c.Y + dy;
                    if (InBounds(nx, ny) && _cells[nx, ny] == Cell.Ship)
                        return false;
                }
            }
        }
        return true;
    }

    public void PlaceShip(int startX, int startY, int length, bool horizontal)
    {
        if (!CanPlaceShip(startX, startY, length, horizontal))
            throw new RuleException("Нельзя поставить корабль: выход за поле или касание другого корабля");

        var coords = BuildCoords(startX, startY, length, horizontal);
        foreach (var c in coords)
            _cells[c.X, c.Y] = Cell.Ship;

        _ships.Add(new Ship(coords));
    }

    public void AutoPlaceFleet(Random? random = null)
    {
        random ??= Random.Shared;

        while (true)
        {
            Clear();
            bool placedAll = true;

            foreach (int length in FleetSizes)
            {
                bool placed = false;
                for (int attempt = 0; attempt < 200; attempt++)
                {
                    bool horizontal = random.Next(2) == 0;
                    int x = random.Next(Size);
                    int y = random.Next(Size);

                    if (CanPlaceShip(x, y, length, horizontal))
                    {
                        PlaceShip(x, y, length, horizontal);
                        placed = true;
                        break;
                    }
                }

                if (!placed)
                {
                    placedAll = false;
                    break;
                }
            }

            if (placedAll)
                return;
        }
    }

    public (ShotResult Result, Ship? SunkShip) ReceiveShot(int x, int y)
    {
        CheckBounds(x, y);

        if (_cells[x, y] is Cell.Miss or Cell.Hit)
            throw new RuleException("В эту клетку уже стреляли");

        var ship = _ships.FirstOrDefault(s => s.Occupies(x, y));
        if (ship is null)
        {
            _cells[x, y] = Cell.Miss;
            return (ShotResult.Miss, null);
        }

        _cells[x, y] = Cell.Hit;
        var result = ship.RegisterHit(x, y);
        if (result == ShotResult.Sunk)
        {
            MarkHaloAround(ship.Cells);
            return (ShotResult.Sunk, ship);
        }

        return (ShotResult.Hit, null);
    }

    public void ApplyEnemyShotResult(int x, int y, ShotResult result, IEnumerable<Coord>? sunkCells = null)
    {
        CheckBounds(x, y);

        if (result == ShotResult.Miss)
        {
            _cells[x, y] = Cell.Miss;
            return;
        }

        _cells[x, y] = Cell.Hit;
        if (result == ShotResult.Sunk && sunkCells is not null)
            MarkHaloAround(sunkCells);
    }

    private void MarkHaloAround(IEnumerable<Coord> shipCells)
    {
        foreach (var c in shipCells)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    int nx = c.X + dx;
                    int ny = c.Y + dy;
                    if (InBounds(nx, ny) && _cells[nx, ny] == Cell.Empty)
                        _cells[nx, ny] = Cell.Miss;
                }
            }
        }
    }

    private static List<Coord> BuildCoords(int startX, int startY, int length, bool horizontal)
    {
        var list = new List<Coord>(length);
        for (int i = 0; i < length; i++)
            list.Add(horizontal ? new Coord(startX + i, startY) : new Coord(startX, startY + i));
        return list;
    }

    private static bool InBounds(int x, int y) => x >= 0 && x < Size && y >= 0 && y < Size;

    private static void CheckBounds(int x, int y)
    {
        if (!InBounds(x, y))
            throw new RuleException("Координаты вне поля 10×10");
    }
}
