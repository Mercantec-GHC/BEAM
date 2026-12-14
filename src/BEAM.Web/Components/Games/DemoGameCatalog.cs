using System.Text.Json;

namespace BEAM.Web.Components.Games;

/// <summary>One catalog of games. Category views share the same game objects and artwork.</summary>
public static class DemoGameCatalog
{
    public static IReadOnlyList<GameCover> Games { get; } = LoadGames();

    public static IReadOnlyList<GameCategory> Categories { get; } = BuildCategories([]);

    public static IReadOnlyList<GameCategory> BuildCategories(IEnumerable<GameCover> uploaded, IEnumerable<GameCover>? local = null, IEnumerable<CategoryDefinition>? definitions = null)
    {
        var games = (local ?? Games).Concat(uploaded).Where(game => !string.IsNullOrWhiteSpace(game.LaunchUrl))
            .OrderBy(game => game.Title, StringComparer.OrdinalIgnoreCase).ToArray();
        var categories = new[] { new GameCategory("all", "All games", games) }
            .Concat((definitions ?? GameCategoryStore.Defaults).Select(category => GameCategory.FromCatalog(category.Id, category.Name, games)));
        return categories.Where(category => category.Id == "all" || category.Games.Count > 0).ToArray();
    }

    private static GameCover[] LoadGames()
    {
        using var stream = typeof(DemoGameCatalog).Assembly
            .GetManifestResourceStream("BEAM.Web.Data.demo-games.json")
            ?? throw new InvalidOperationException("The demo game catalog is missing.");
        return JsonSerializer.Deserialize<GameCover[]>(stream, new JsonSerializerOptions(JsonSerializerDefaults.Web)) ?? [];
    }
}
