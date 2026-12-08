using System.Text.Json;
using System.Text.RegularExpressions;
using BEAM.Web.Components.Games;

namespace BEAM.Web;

// Local game edits live on the same persistent volume as uploaded packages.
public sealed class LocalGameCatalog(IWebHostEnvironment environment, IConfiguration configuration)
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly string path = Path.Combine(configuration["GameStorage:Path"]
        ?? Path.Combine(environment.ContentRootPath, "App_Data", "games"), "catalog.json");
    public sealed record Entry(GameCover Game, bool Deleted = false);

    private async Task<Dictionary<string, Entry>> ReadAsync() => File.Exists(path)
        ? JsonSerializer.Deserialize<Dictionary<string, Entry>>(await File.ReadAllTextAsync(path)) ?? new()
        : new();

    public async Task<IReadOnlyList<GameCover>> ListAsync()
    {
        await gate.WaitAsync();
        try
        {
            var games = DemoGameCatalog.Games.ToDictionary(game => game.Id);
            var root = Path.Combine(environment.WebRootPath, "games");
            if (Directory.Exists(root))
                foreach (var directory in Directory.GetDirectories(root))
                {
                    var id = Path.GetFileName(directory);
                    var index = Path.Combine(directory, "index.html");
                    if (games.ContainsKey(id) || !File.Exists(index)) continue;
                    var title = Regex.Match(await File.ReadAllTextAsync(index), @"<title>(.*?)</title>", RegexOptions.IgnoreCase).Groups[1].Value;
                    games[id] = new(id, System.Net.WebUtility.HtmlDecode(string.IsNullOrWhiteSpace(title) ? id : title),
                        "arcade", "/images/games/default-cover.svg", ["homemade", "arcade"], $"/games/{Uri.EscapeDataString(id)}/index.html");
                }
            foreach (var (id, entry) in await ReadAsync())
                if (entry.Deleted) games.Remove(id); else games[id] = entry.Game;
            return games.Values.OrderBy(game => game.Title, StringComparer.OrdinalIgnoreCase).ToArray();
        }
        finally { gate.Release(); }
    }

    public async Task RemoveCategoryAsync(string id)
    {
        var games = await ListAsync();
        await gate.WaitAsync();
        try
        {
            var entries = await ReadAsync();
            foreach (var game in games)
                if (!entries.ContainsKey(game.Id)) entries[game.Id] = new(game);
            foreach (var (key, entry) in entries.ToArray())
                entries[key] = entry with { Game = entry.Game with { CategoryIds = entry.Game.CategoryIds
                    .Where(category => !category.Equals(id, StringComparison.OrdinalIgnoreCase)).ToArray() } };
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path + ".tmp", JsonSerializer.Serialize(entries));
            File.Move(path + ".tmp", path, overwrite: true);
        }
        finally { gate.Release(); }
    }

    public async Task SaveAsync(GameCover game, bool deleted = false)
    {
        await gate.WaitAsync();
        try
        {
            var entries = await ReadAsync();
            entries[game.Id] = new(game, deleted);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var temporary = path + ".tmp";
            await File.WriteAllTextAsync(temporary, JsonSerializer.Serialize(entries));
            File.Move(temporary, path, overwrite: true);
        }
        finally { gate.Release(); }
    }
}
