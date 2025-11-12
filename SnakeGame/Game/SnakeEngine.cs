using System;
using System.Collections.Generic;
using System.Linq;

namespace SnakeGame.Game
{
    public enum Direction { Up, Down, Left, Right }
    public enum PowerUpType { None, SpeedBoost, SlowMotion, Invincibility, DoublePoints, ShrinkSnake }
    public enum GameMode { Classic, Challenge, TimeAttack }
    
    public readonly record struct Point(int X, int Y);
    
    public class PowerUp
    {
        public Point Position { get; set; }
        public PowerUpType Type { get; set; }
        public int Duration { get; set; }
        public int RemainingTicks { get; set; }
        public string Color { get; set; } = "yellow";
        public bool IsActive => RemainingTicks > 0;
    }
    
    public class Obstacle
    {
        public Point Position { get; set; }
        public string Color { get; set; } = "gray";
    }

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
        public int Level { get; private set; } = 1;
        public GameMode CurrentMode { get; private set; } = GameMode.Classic;
        public List<PowerUp> PowerUps { get; } = new();
        public List<Obstacle> Obstacles { get; } = new();
        public List<PowerUp> ActivePowerUps { get; } = new();
        public int TimeRemaining { get; private set; } = 0; // for time attack mode
        public int Multiplier { get; private set; } = 1;
        public bool IsInvincible { get; private set; } = false;
        public int ParticleEffects { get; private set; } = 0; // for triggering effects
        
        private readonly Random _rnd = new();
        private int _tickCount = 0;
        private int _baseSpeed = 140;

        public SnakeEngine(int gridWidth = 24, int gridHeight = 24, GameMode mode = GameMode.Classic)
        {
            GridWidth = gridWidth;
            GridHeight = gridHeight;
            CurrentMode = mode;
            Restart();
        }

        public void Restart()
        {
            Snake.Clear();
            Snake.Add(new Point(GridWidth / 2, GridHeight / 2));
            Direction = Direction.Right;
            IsAlive = true;
            Score = 0;
            Level = 1;
            SpeedMs = _baseSpeed;
            Multiplier = 1;
            IsInvincible = false;
            _tickCount = 0;
            ParticleEffects = 0;
            
            PowerUps.Clear();
            Obstacles.Clear();
            ActivePowerUps.Clear();
            
            // Set time for time attack mode
            TimeRemaining = CurrentMode == GameMode.TimeAttack ? 1200 : 0; // 2 minutes
            
            SpawnFood();
        }

        public void SetGameMode(GameMode mode)
        {
            CurrentMode = mode;
            Restart();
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
            } while (Snake.Contains(p) || Obstacles.Any(o => o.Position == p) || PowerUps.Any(pu => pu.Position == p));
            Food = p;
        }

        private void SpawnPowerUp()
        {
            if (PowerUps.Count >= 2) return; // max 2 power-ups on screen
            
            Point p;
            do
            {
                p = new Point(_rnd.Next(0, GridWidth), _rnd.Next(0, GridHeight));
            } while (Snake.Contains(p) || p == Food || Obstacles.Any(o => o.Position == p) || PowerUps.Any(pu => pu.Position == p));
            
            var types = Enum.GetValues<PowerUpType>().Where(t => t != PowerUpType.None).ToArray();
            var type = types[_rnd.Next(types.Length)];
            
            var powerUp = new PowerUp
            {
                Position = p,
                Type = type,
                Duration = type switch
                {
                    PowerUpType.SpeedBoost => 150,
                    PowerUpType.SlowMotion => 200,
                    PowerUpType.Invincibility => 100,
                    PowerUpType.DoublePoints => 250,
                    PowerUpType.ShrinkSnake => 1, // instant effect
                    _ => 150
                },
                Color = type switch
                {
                    PowerUpType.SpeedBoost => "cyan",
                    PowerUpType.SlowMotion => "purple",
                    PowerUpType.Invincibility => "gold",
                    PowerUpType.DoublePoints => "orange",
                    PowerUpType.ShrinkSnake => "pink",
                    _ => "yellow"
                }
            };
            
            PowerUps.Add(powerUp);
        }

        private void SpawnObstacle()
        {
            if (Obstacles.Count >= Level + 2) return; // increase obstacles with level
            
            Point p;
            var attempts = 0;
            do
            {
                p = new Point(_rnd.Next(2, GridWidth - 2), _rnd.Next(2, GridHeight - 2));
                attempts++;
            } while ((Snake.Contains(p) || p == Food || PowerUps.Any(pu => pu.Position == p) || 
                     Obstacles.Any(o => o.Position == p)) && attempts < 50);
            
            if (attempts < 50)
            {
                Obstacles.Add(new Obstacle { Position = p });
            }
        }

        public bool Tick()
        {
            if (!IsAlive) return false;
            
            _tickCount++;
            
            // Update time for time attack mode
            if (CurrentMode == GameMode.TimeAttack)
            {
                TimeRemaining--;
                if (TimeRemaining <= 0)
                {
                    IsAlive = false;
                    return false;
                }
            }
            
            // Update active power-ups
            for (int i = ActivePowerUps.Count - 1; i >= 0; i--)
            {
                ActivePowerUps[i].RemainingTicks--;
                if (ActivePowerUps[i].RemainingTicks <= 0)
                {
                    DeactivatePowerUp(ActivePowerUps[i]);
                    ActivePowerUps.RemoveAt(i);
                }
            }
            
            // Spawn power-ups occasionally
            if (_tickCount % 300 == 0 && _rnd.Next(100) < 30) // 30% chance every 300 ticks
            {
                SpawnPowerUp();
            }
            
            // Spawn obstacles based on mode and score
            int obstacleChance = CurrentMode switch
            {
                GameMode.Challenge => 60, // Higher chance in challenge mode
                GameMode.Classic => 30,
                GameMode.TimeAttack => 40,
                _ => 30
            };
            
            int obstacleFrequency = CurrentMode == GameMode.Challenge ? 150 : 200;
            
            if (Score > 0 && Score % 100 == 0 && _tickCount % obstacleFrequency == 0 && _rnd.Next(100) < obstacleChance)
            {
                SpawnObstacle();
            }
            
            var head = Snake[0];
            var next = Direction switch
            {
                Direction.Up => head with { Y = head.Y - 1 },
                Direction.Down => head with { Y = head.Y + 1 },
                Direction.Left => head with { X = head.X - 1 },
                Direction.Right => head with { X = head.X + 1 },
                _ => head
            };

            // collision with walls, self, or obstacles
            bool wallCollision = next.X < 0 || next.Y < 0 || next.X >= GridWidth || next.Y >= GridHeight;
            bool selfCollision = Snake.Contains(next);
            bool obstacleCollision = Obstacles.Any(o => o.Position == next);
            
            if (!IsInvincible && (wallCollision || selfCollision || obstacleCollision))
            {
                IsAlive = false;
                ParticleEffects = 3; // death effect
                return false;
            }

            Snake.Insert(0, next);
            
            // Check food collision
            if (next == Food)
            {
                int points = 10 * Multiplier;
                Score += points;
                ParticleEffects = 1; // food eaten effect
                
                // Level up every 200 points
                int newLevel = (Score / 200) + 1;
                if (newLevel > Level)
                {
                    Level = newLevel;
                    ParticleEffects = 2; // level up effect
                }
                
                // speed up based on mode
                int speedIncrement = CurrentMode switch
                {
                    GameMode.Challenge => 8, // Faster speed increase in challenge mode
                    GameMode.TimeAttack => 3, // Slower in time attack to balance difficulty
                    _ => 5
                };
                
                if (Score % 50 == 0 && SpeedMs > 40)
                {
                    SpeedMs -= speedIncrement;
                }
                SpawnFood();
            }
            else
            {
                Snake.RemoveAt(Snake.Count - 1);
            }
            
            // Check power-up collision
            for (int i = PowerUps.Count - 1; i >= 0; i--)
            {
                if (PowerUps[i].Position == next)
                {
                    ActivatePowerUp(PowerUps[i]);
                    PowerUps.RemoveAt(i);
                    ParticleEffects = 4; // power-up effect
                    break;
                }
            }
            
            return true;
        }

        private void ActivatePowerUp(PowerUp powerUp)
        {
            switch (powerUp.Type)
            {
                case PowerUpType.SpeedBoost:
                    SpeedMs = Math.Max(40, SpeedMs - 60);
                    powerUp.RemainingTicks = powerUp.Duration;
                    ActivePowerUps.Add(powerUp);
                    break;
                    
                case PowerUpType.SlowMotion:
                    SpeedMs += 80;
                    powerUp.RemainingTicks = powerUp.Duration;
                    ActivePowerUps.Add(powerUp);
                    break;
                    
                case PowerUpType.Invincibility:
                    IsInvincible = true;
                    powerUp.RemainingTicks = powerUp.Duration;
                    ActivePowerUps.Add(powerUp);
                    break;
                    
                case PowerUpType.DoublePoints:
                    Multiplier = 2;
                    powerUp.RemainingTicks = powerUp.Duration;
                    ActivePowerUps.Add(powerUp);
                    break;
                    
                case PowerUpType.ShrinkSnake:
                    if (Snake.Count > 3)
                    {
                        int removeCount = Math.Min(3, Snake.Count - 3);
                        Snake.RemoveRange(Snake.Count - removeCount, removeCount);
                        Score += 20; // bonus for shrinking
                    }
                    break;
            }
        }

        private void DeactivatePowerUp(PowerUp powerUp)
        {
            switch (powerUp.Type)
            {
                case PowerUpType.SpeedBoost:
                    SpeedMs = Math.Min(_baseSpeed, SpeedMs + 60);
                    break;
                    
                case PowerUpType.SlowMotion:
                    SpeedMs = Math.Max(60, SpeedMs - 80);
                    break;
                    
                case PowerUpType.Invincibility:
                    IsInvincible = false;
                    break;
                    
                case PowerUpType.DoublePoints:
                    Multiplier = 1;
                    break;
            }
        }

        public string GetActiveEffectsText()
        {
            var effects = new List<string>();
            foreach (var powerUp in ActivePowerUps)
            {
                var remaining = (powerUp.RemainingTicks / 60.0).ToString("F1");
                var effect = powerUp.Type switch
                {
                    PowerUpType.SpeedBoost => $"Speed Boost ({remaining}s)",
                    PowerUpType.SlowMotion => $"Slow Motion ({remaining}s)",
                    PowerUpType.Invincibility => $"Invincible ({remaining}s)",
                    PowerUpType.DoublePoints => $"Double Points ({remaining}s)",
                    _ => ""
                };
                if (!string.IsNullOrEmpty(effect))
                    effects.Add(effect);
            }
            return string.Join(" | ", effects);
        }
    }
}
