using Microsoft.JSInterop;
using System.Text.Json;

namespace SnakeGame.Game
{
    public class HighScoreEntry
    {
        public string PlayerName { get; set; } = "Anonymous";
        public int Score { get; set; }
        public int Level { get; set; }
        public GameMode Mode { get; set; }
        public DateTime Date { get; set; }
        public string FormattedDate => Date.ToString("MMM dd, yyyy");
    }

    public class HighScoreService
    {
        private readonly IJSRuntime _jsRuntime;
        private const string StorageKey = "snakeHighScores";
        private const int MaxScores = 10;

        public HighScoreService(IJSRuntime jsRuntime)
        {
            _jsRuntime = jsRuntime;
        }

        public async Task<List<HighScoreEntry>> GetHighScoresAsync(GameMode? mode = null)
        {
            try
            {
                var json = await _jsRuntime.InvokeAsync<string>("localStorage.getItem", StorageKey);
                if (string.IsNullOrEmpty(json))
                    return new List<HighScoreEntry>();

                var scores = JsonSerializer.Deserialize<List<HighScoreEntry>>(json) ?? new List<HighScoreEntry>();
                
                if (mode.HasValue)
                {
                    scores = scores.Where(s => s.Mode == mode.Value).ToList();
                }
                
                return scores.OrderByDescending(s => s.Score).Take(MaxScores).ToList();
            }
            catch
            {
                return new List<HighScoreEntry>();
            }
        }

        public async Task<bool> IsHighScoreAsync(int score, GameMode mode)
        {
            var scores = await GetHighScoresAsync(mode);
            return scores.Count < MaxScores || score > scores.Min(s => s.Score);
        }

        public async Task SaveHighScoreAsync(HighScoreEntry entry)
        {
            try
            {
                var allScores = await GetHighScoresAsync();
                allScores.Add(entry);
                
                // Keep only top scores per mode
                var topScores = new List<HighScoreEntry>();
                foreach (var mode in Enum.GetValues<GameMode>())
                {
                    var modeScores = allScores
                        .Where(s => s.Mode == mode)
                        .OrderByDescending(s => s.Score)
                        .Take(MaxScores)
                        .ToList();
                    topScores.AddRange(modeScores);
                }

                var json = JsonSerializer.Serialize(topScores);
                await _jsRuntime.InvokeVoidAsync("localStorage.setItem", StorageKey, json);
            }
            catch
            {
                // Handle localStorage errors gracefully
            }
        }

        public async Task ClearHighScoresAsync()
        {
            try
            {
                await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", StorageKey);
            }
            catch
            {
                // Handle localStorage errors gracefully
            }
        }
    }
}