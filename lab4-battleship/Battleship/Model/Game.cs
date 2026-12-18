namespace Battleship.Model;

public class Game
{
    public Board MyBoard { get; } = new();
    public Board EnemyBoard { get; } = new();

    public GameState State { get; private set; } = GameState.Placing;
    public bool? IsVictory { get; private set; }
    public int EnemyShipsLeft { get; private set; } = Board.FleetSizes.Length;

    public Game()
    {
        RearrangeMyFleet();
    }

    public void RearrangeMyFleet()
    {
        if (State != GameState.Placing)
            throw new RuleException("Нельзя переставлять корабли после начала игры");

        MyBoard.AutoPlaceFleet();
    }

    public void StartMatch(bool myTurnFirst)
    {
        EnemyBoard.Clear();
        EnemyShipsLeft = Board.FleetSizes.Length;
        IsVictory = null;
        State = myTurnFirst ? GameState.MyTurn : GameState.EnemyTurn;
    }

    public void ValidateMyShot(int x, int y)
    {
        if (State == GameState.Over)
            throw new RuleException("Игра уже окончена");
        if (State != GameState.MyTurn)
            throw new RuleException("Сейчас ход соперника");

        var cell = EnemyBoard.GetCell(x, y);
        if (cell is Cell.Miss or Cell.Hit)
            throw new RuleException("В эту клетку уже стреляли");
    }

    public void ApplyMyShotResult(int x, int y, ShotResult result, IEnumerable<Coord>? sunkCells = null)
    {
        EnemyBoard.ApplyEnemyShotResult(x, y, result, sunkCells);

        if (result == ShotResult.Sunk)
            EnemyShipsLeft = Math.Max(0, EnemyShipsLeft - 1);

        if (EnemyShipsLeft == 0)
        {
            IsVictory = true;
            State = GameState.Over;
            return;
        }

        State = result == ShotResult.Miss ? GameState.EnemyTurn : GameState.MyTurn;
    }

    public (ShotResult Result, Ship? SunkShip) ReceiveEnemyShot(int x, int y)
    {
        if (State == GameState.Over)
            throw new RuleException("Игра уже окончена");
        if (State != GameState.EnemyTurn)
            throw new RuleException("Сейчас не ход соперника");

        var outcome = MyBoard.ReceiveShot(x, y);

        if (MyBoard.AliveShipsCount == 0)
        {
            IsVictory = false;
            State = GameState.Over;
            return outcome;
        }

        State = outcome.Result == ShotResult.Miss ? GameState.MyTurn : GameState.EnemyTurn;
        return outcome;
    }
    public void ClearMyBoard()
    {
        MyBoard.Clear();
    }

    public void ResetToPlacing()
    {
        EnemyBoard.Clear();
        EnemyShipsLeft = Board.FleetSizes.Length;
        IsVictory = null;
        State = GameState.Placing;
        MyBoard.AutoPlaceFleet();
    }
    public async Task<Coord> RequestShotFromAsync(Player attacker, CancellationToken ct = default)
    {
        Board view = State == GameState.MyTurn ? EnemyBoard : MyBoard;
        return await attacker.ChooseShotAsync(view, ct);
    }
}
