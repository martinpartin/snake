using Microsoft.AspNetCore.SignalR;
using SnakeShared;

namespace SnakeServer;

public class SnakeHub : Hub {
    private readonly GameManager _manager;
    public SnakeHub(GameManager manager) { _manager = manager; }

    public async Task JoinGame(string gameId, string name) {
        var g = _manager.GetOrCreate(gameId);
        await Groups.AddToGroupAsync(Context.ConnectionId, gameId);
        _manager.Join(g, Context.ConnectionId, name);
        await Clients.Group(gameId).SendAsync("State", g);
    }

    public Task ChangeDirection(string gameId, string dir) {
        var g = _manager.GetOrCreate(gameId);
        if (Enum.TryParse<Direction>(dir, out var d)) {
            _manager.SetDirection(g, Context.ConnectionId, d);
        }
        return Task.CompletedTask;
    }
}
