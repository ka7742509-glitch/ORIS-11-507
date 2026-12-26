using DotAndGame.Shared;

namespace DotAndGame.Server;

public sealed class GameState
{
    private static readonly string[] Palette =
    {
        "#E74C3C", "#3498DB", "#2ECC71", "#9B59B6", "#F39C12", "#1ABC9C"
    };

    private readonly List<Player> _players = new();
    private readonly List<GamePoint> _points = new();
    private readonly object _lock = new();

    public int PlayerCount
    {
        get
        {
            lock (_lock)
            {
                return _players.Count;
            }
        }
    }

    public Player? AddPlayer(string name)
    {
        lock (_lock)
        {
            string? color = Palette.FirstOrDefault(c => _players.All(p => p.Color != c));

            if (color is null)
            {
                return null;
            }

            var player = new Player
            {
                Id = Guid.NewGuid().ToString(),
                Name = name,
                Color = color
            };

            _players.Add(player);
            return Copy(player);
        }
    }

    public bool RemovePlayer(string playerId)
    {
        lock (_lock)
        {
            Player? player = _players.FirstOrDefault(p => p.Id == playerId);

            if (player is null)
            {
                return false;
            }

            _players.Remove(player);

            if (_players.Count == 0)
            {
                _points.Clear();
            }

            return true;
        }
    }

    public GamePoint? AddPoint(string playerId, float x, float y)
    {
        lock (_lock)
        {
            if (!float.IsFinite(x) || !float.IsFinite(y) || x < 0 || x > 1 || y < 0 || y > 1)
            {
                return null;
            }

            Player? player = _players.FirstOrDefault(p => p.Id == playerId);

            if (player is null)
            {
                return null;
            }

            var point = new GamePoint
            {
                X = x,
                Y = y,
                PlayerId = player.Id,
                Color = player.Color
            };

            _points.Add(point);
            return Copy(point);
        }
    }

    public List<Player> GetPlayers()
    {
        lock (_lock)
        {
            return _players.Select(Copy).ToList();
        }
    }

    public List<GamePoint> GetPoints()
    {
        lock (_lock)
        {
            return _points.Select(Copy).ToList();
        }
    }

    private static Player Copy(Player player) => new()
    {
        Id = player.Id,
        Name = player.Name,
        Color = player.Color
    };

    private static GamePoint Copy(GamePoint point) => new()
    {
        X = point.X,
        Y = point.Y,
        PlayerId = point.PlayerId,
        Color = point.Color
    };
}