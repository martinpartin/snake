using System;
using System.Collections.Generic;

namespace SnakeGame.Game
{
    public enum Direction { Up, Down, Left, Right }
    public readonly record struct Point(int X, int Y);

    public class SnakeEngine
    {
        public int GridWidth { get; }
        public int GridHeight { get; }
        public List<Point> Snake { get; } = new();
        public Point Food { get; private set; }
        public Direction Direction { get; private set; } = Direction.Right;
        public bool IsAlive { get; private set; } = true;
        public int Score { get; private set; } = 0;
        public int SpeedMs { get; private set; } = 140; // initial speed
        private readonly Random _rnd = new();

        public SnakeEngine(int gridWidth = 24, int gridHeight = 24)
        {
            GridWidth = gridWidth;
            GridHeight = gridHeight;
            Restart();
        }

        public void Restart()
        {
            Snake.Clear();
            Snake.Add(new Point(GridWidth / 2, GridHeight / 2));
            Direction = Direction.Right;
            IsAlive = true;
            Score = 0;
            SpeedMs = 140;
            SpawnFood();
        }

        public void SetDirection(Direction newDir)
        {
            if (!IsAlive) return;
            // prevent reversal
            if ((Direction == Direction.Up && newDir == Direction.Down) ||
                (Direction == Direction.Down && newDir == Direction.Up) ||
                (Direction == Direction.Left && newDir == Direction.Right) ||
                (Direction == Direction.Right && newDir == Direction.Left))
            {
                return;
            }
            Direction = newDir;
        }

        private void SpawnFood()
        {
            Point p;
            do
            {
                p = new Point(_rnd.Next(0, GridWidth), _rnd.Next(0, GridHeight));
            } while (Snake.Contains(p));
            Food = p;
        }

        public bool Tick()
        {
            if (!IsAlive) return false;
            var head = Snake[0];
            var next = Direction switch
            {
                Direction.Up => head with { Y = head.Y - 1 },
                Direction.Down => head with { Y = head.Y + 1 },
                Direction.Left => head with { X = head.X - 1 },
                Direction.Right => head with { X = head.X + 1 },
                _ => head
            };

            // collision with walls or self
            if (next.X < 0 || next.Y < 0 || next.X >= GridWidth || next.Y >= GridHeight || Snake.Contains(next))
            {
                IsAlive = false;
                return false;
            }

            Snake.Insert(0, next);
            if (next == Food)
            {
                Score += 10;
                // speed up every 50 points
                if (Score % 50 == 0 && SpeedMs > 60)
                {
                    SpeedMs -= 10;
                }
                SpawnFood();
            }
            else
            {
                Snake.RemoveAt(Snake.Count - 1);
            }
            return true;
        }
    }
}
