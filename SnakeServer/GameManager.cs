using SnakeShared;
using System.Collections.Concurrent;

namespace SnakeServer;

public class GameManager {
    private readonly ConcurrentDictionary<string, GameState> _games = new();
    private readonly Random _rnd = new();

    public GameState GetOrCreate(string gameId) {
        return _games.GetOrAdd(gameId, _ => {
            var g = new GameState();
            g.GameId = gameId;
            g.Food = RandomFood(g);
            return g;
        });
    }

    public void Join(GameState game, string connectionId, string name) {
        if (game.Players.ContainsKey(connectionId)) return;
        // Ensure unique display name
        var baseName = string.IsNullOrWhiteSpace(name) ? $"Player" : name.Trim();
        var finalName = baseName;
        int suffix = 2;
        while (game.Players.Values.Any(p => p.Name.Equals(finalName, StringComparison.OrdinalIgnoreCase))) {
            finalName = baseName + suffix++;
        }
        var p = new PlayerState {
            ConnectionId = connectionId,
            Name = finalName
        };
        // Spawn away from immediate walls (leave 1-cell margin) to avoid instant death
        Point spawn;
        int attempts = 0;
        do {
            spawn = new Point(_rnd.Next(1, game.Width - 1), _rnd.Next(1, game.Height - 1));
        } while (game.Players.Values.Any(pl => pl.Snake.Contains(spawn)) && attempts++ < 50);
        p.Snake.Add(spawn);
        // Random initial direction but avoid moving out of bounds next tick
        var dirs = new List<Direction> { Direction.Up, Direction.Down, Direction.Left, Direction.Right };
        dirs = dirs.Where(d => d switch {
            Direction.Up => spawn.Y > 0,
            Direction.Down => spawn.Y < game.Height - 1,
            Direction.Left => spawn.X > 0,
            Direction.Right => spawn.X < game.Width - 1,
            _ => true
        }).ToList();
        p.Direction = dirs[_rnd.Next(dirs.Count)];
        game.Players[connectionId] = p;
    }

    public void SetDirection(GameState game, string connectionId, Direction d) {
        if (!game.Players.TryGetValue(connectionId, out var p) || !p.Alive) return;
        var cur = p.Direction;
        if ((cur,d) is (Direction.Up,Direction.Down) or (Direction.Down,Direction.Up) or (Direction.Left,Direction.Right) or (Direction.Right,Direction.Left)) return;
        p.Direction = d;
    }

    public void Tick(GameState game) {
        if (!game.Running) return;
        foreach (var p in game.Players.Values.Where(x => x.Alive)) {
            var head = p.Snake[0];
            var next = p.Direction switch {
                Direction.Up => head with { Y = head.Y - 1 },
                Direction.Down => head with { Y = head.Y + 1 },
                Direction.Left => head with { X = head.X - 1 },
                Direction.Right => head with { X = head.X + 1 },
                _ => head
            };
            // walls
            if (next.X < 0 || next.Y < 0 || next.X >= game.Width || next.Y >= game.Height) { p.Alive = false; continue; }
            // self
            if (p.Snake.Contains(next)) { p.Alive = false; continue; }
            // others
            foreach (var other in game.Players.Values.Where(o => o.ConnectionId != p.ConnectionId && o.Alive)) {
                if (other.Snake.Contains(next)) { p.Alive = false; break; }
            }
            if (!p.Alive) continue;
            p.Snake.Insert(0, next);
            if (next == game.Food) {
                p.Score += 10;
                game.Food = RandomFood(game);
            } else {
                p.Snake.RemoveAt(p.Snake.Count - 1);
            }
        }
        game.Ticks++;
        // Only finish if at least 2 players have joined and a few ticks elapsed
        if (game.Ticks > 3 && game.Players.Count >= 2 && game.Players.Values.Count(v => v.Alive) <= 1) {
            game.Running = false;
        }
    }

    private Point RandomFood(GameState g) {
        Point p;
        do {
            p = new Point(_rnd.Next(0, g.Width), _rnd.Next(0, g.Height));
        } while (g.Players.Values.Any(pl => pl.Snake.Contains(p)));
        return p;
    }

    public IEnumerable<GameState> AllGames() => _games.Values;
}
