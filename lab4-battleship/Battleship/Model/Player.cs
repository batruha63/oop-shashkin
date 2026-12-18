namespace Battleship.Model;

public abstract class Player
{
    protected Player(string name)
    {
        Name = name;
    }

    public string Name { get; }

    public abstract Task<Coord> ChooseShotAsync(Board enemyView, CancellationToken ct = default);

    public virtual void NotifyShotResult(Coord target, ShotResult result, IEnumerable<Coord>? sunkCells = null)
    {
    }

    public virtual void Reset()
    {
    }
    public sealed class LocalPlayer : Player
    {
        private TaskCompletionSource<Coord>? _pending;

        public LocalPlayer(string name = "Игрок") : base(name) { }

        public override Task<Coord> ChooseShotAsync(Board enemyView, CancellationToken ct = default)
        {
            _pending = new TaskCompletionSource<Coord>(TaskCreationOptions.RunContinuationsAsynchronously);
            using var _ = ct.Register(() => _pending.TrySetCanceled(ct));
            return _pending.Task;
        }

        public void SubmitClick(int x, int y) => _pending?.TrySetResult(new Coord(x, y));

        public override void Reset() => _pending?.TrySetCanceled();
    }

    public sealed class NetworkPlayer : Player
    {
        private readonly Func<CancellationToken, Task<Coord>> _receiveShot;

        public NetworkPlayer(Func<CancellationToken, Task<Coord>> receiveShot, string name = "Соперник по сети")
            : base(name)
        {
            _receiveShot = receiveShot;
        }

        public override Task<Coord> ChooseShotAsync(Board enemyView, CancellationToken ct = default)
            => _receiveShot(ct);
    }

    public sealed class BotPlayer : Player
    {
        private readonly Random _random;
        private readonly List<Coord> _currentHits = new();
        private readonly Queue<Coord> _targets = new();

        public BotPlayer(Random? random = null, string name = "Бот") : base(name)
        {
            _random = random ?? Random.Shared;
        }

        public override Task<Coord> ChooseShotAsync(Board enemyView, CancellationToken ct = default)
        {
            while (_targets.Count > 0)
            {
                var next = _targets.Dequeue();
                if (IsAvailable(enemyView, next))
                    return Task.FromResult(next);
            }

            var free = new List<Coord>();
            for (int y = 0; y < Board.Size; y++)
            {
                for (int x = 0; x < Board.Size; x++)
                {
                    var c = new Coord(x, y);
                    if (IsAvailable(enemyView, c))
                        free.Add(c);
                }
            }

            if (free.Count == 0)
                throw new RuleException("На поле не осталось свободных клеток для выстрела");

            return Task.FromResult(free[_random.Next(free.Count)]);
        }

        public override void NotifyShotResult(Coord target, ShotResult result, IEnumerable<Coord>? sunkCells = null)
        {
            if (result == ShotResult.Miss)
                return;

            if (result == ShotResult.Sunk)
            {
                _currentHits.Clear();
                _targets.Clear();
                return;
            }

            _currentHits.Add(target);
            RebuildTargets();
        }

        public override void Reset()
        {
            _currentHits.Clear();
            _targets.Clear();
        }

        private void RebuildTargets()
        {
            _targets.Clear();

            if (_currentHits.Count == 1)
            {
                var h = _currentHits[0];
                EnqueueIfInside(h.X + 1, h.Y);
                EnqueueIfInside(h.X - 1, h.Y);
                EnqueueIfInside(h.X, h.Y + 1);
                EnqueueIfInside(h.X, h.Y - 1);
                return;
            }

            bool horizontal = _currentHits[0].Y == _currentHits[1].Y;
            if (horizontal)
            {
                int y = _currentHits[0].Y;
                int minX = _currentHits.Min(c => c.X);
                int maxX = _currentHits.Max(c => c.X);
                EnqueueIfInside(minX - 1, y);
                EnqueueIfInside(maxX + 1, y);
            }
            else
            {
                int x = _currentHits[0].X;
                int minY = _currentHits.Min(c => c.Y);
                int maxY = _currentHits.Max(c => c.Y);
                EnqueueIfInside(x, minY - 1);
                EnqueueIfInside(x, maxY + 1);
            }
        }

        private void EnqueueIfInside(int x, int y)
        {
            if (x >= 0 && x < Board.Size && y >= 0 && y < Board.Size)
                _targets.Enqueue(new Coord(x, y));
        }

        private static bool IsAvailable(Board view, Coord c)
            => view.GetCell(c.X, c.Y) is not (Cell.Miss or Cell.Hit);
    }
}
