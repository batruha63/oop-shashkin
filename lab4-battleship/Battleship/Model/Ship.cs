namespace Battleship.Model;

public readonly record struct Coord(int X, int Y);

public class Ship
{
    private readonly List<Coord> _cells;
    private readonly HashSet<Coord> _hits = new();

    public Ship(IEnumerable<Coord> cells)
    {
        _cells = cells.ToList();
        if (_cells.Count == 0)
            throw new RuleException("Корабль не может быть пустым");
    }

    public IReadOnlyList<Coord> Cells => _cells;

    public bool IsSunk => _hits.Count == _cells.Count;

    public bool Occupies(int x, int y) => _cells.Contains(new Coord(x, y));

    public ShotResult RegisterHit(int x, int y)
    {
        var c = new Coord(x, y);
        if (!_cells.Contains(c))
            throw new RuleException("Клетка не принадлежит кораблю");

        _hits.Add(c);
        return IsSunk ? ShotResult.Sunk : ShotResult.Hit;
    }
}
