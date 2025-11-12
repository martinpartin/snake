using Microsoft.AspNetCore.SignalR;
using SnakeShared;

namespace SnakeServer;

public class GameLoopHostedService : BackgroundService {
    private readonly GameManager _manager;
    private readonly IHubContext<SnakeHub> _hub;
    public GameLoopHostedService(GameManager manager, IHubContext<SnakeHub> hub) { _manager = manager; _hub = hub; }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken) {
        var interval = TimeSpan.FromMilliseconds(150);
        while (!stoppingToken.IsCancellationRequested) {
            foreach (var game in _manager.AllGames()) {
                _manager.Tick(game);
                await _hub.Clients.Group(game.GameId).SendAsync("State", game, cancellationToken: stoppingToken);
            }
            try { await Task.Delay(interval, stoppingToken); } catch (TaskCanceledException) { }
        }
    }
}
