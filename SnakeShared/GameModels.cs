namespace SnakeShared;

public enum Direction { Up, Down, Left, Right }
public readonly record struct Point(int X, int Y);

public class PlayerState {
    public string ConnectionId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public List<Point> Snake { get; set; } = new();
    public Direction Direction { get; set; } = Direction.Right;
    public bool Alive { get; set; } = true;
    public int Score { get; set; } = 0;
}

public class GameState {
    public string GameId { get; set; } = Guid.NewGuid().ToString("N");
    public int Width { get; set; } = 30;
    public int Height { get; set; } = 30;
    public Point Food { get; set; } = new(5,5);
    public Dictionary<string, PlayerState> Players { get; set; } = new();
    public bool Running { get; set; } = true;
    public int Ticks { get; set; } = 0; // counts simulation ticks to avoid instant finish
}
