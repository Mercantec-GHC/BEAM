using System.Text.Json;

namespace BEAM.Web;

public sealed record CategoryDefinition(string Id, string Name);

// IDs stay fixed when names change, so existing game assignments remain intact.
public sealed class GameCategoryStore(IWebHostEnvironment environment, IConfiguration configuration)
{
    public static readonly CategoryDefinition[] Defaults =
    [new("homemade", "Homemade"), new("roms", "ROMS"), new("arcade", "Arcade"), new("fighter", "Fighter")];
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly string path = Path.Combine(configuration["GameStorage:Path"]
        ?? Path.Combine(environment.ContentRootPath, "App_Data", "games"), "categories.json");

    private async Task<List<CategoryDefinition>> ReadAsync() => File.Exists(path)
        ? JsonSerializer.Deserialize<List<CategoryDefinition>>(await File.ReadAllTextAsync(path))
            ?? throw new InvalidDataException("Invalid category catalog.")
        : Defaults.ToList();

    public async Task<IReadOnlyList<CategoryDefinition>> ListAsync()
    {
        await gate.WaitAsync();
        try { return await ReadAsync(); }
        finally { gate.Release(); }
    }

    public async Task DeleteAsync(string id, BEAM.DAL.GameRepository repository, LocalGameCatalog localCatalog)
    {
        await gate.WaitAsync();
        try
        {
            var categories = await ReadAsync();
            if (!categories.Any(category => category.Id == id)) return;
            // Cleanup is idempotent: a failed operation can safely be retried.
            await repository.RemoveCategoryAsync(id);
            await localCatalog.RemoveCategoryAsync(id);
            categories.RemoveAll(category => category.Id == id);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path + ".tmp", JsonSerializer.Serialize(categories));
            File.Move(path + ".tmp", path, overwrite: true);
        }
        finally { gate.Release(); }
    }

    public async Task SaveAsync(string? id, string name)
    {
        name = name.Trim();
        if (name.Length is < 1 or > 60) throw new ArgumentException("Enter a category name of up to 60 characters.");
        await gate.WaitAsync();
        try
        {
            var categories = await ReadAsync();
            if (name.Equals("All games", StringComparison.OrdinalIgnoreCase) || categories.Any(category => category.Id != id && category.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException("A category with this name already exists.");
            if (id is null) categories.Add(new("c" + Guid.NewGuid().ToString("N")[..8], name));
            else
            {
                var index = categories.FindIndex(category => category.Id == id);
                if (index < 0) throw new ArgumentException("This category no longer exists. Reload the page.");
                categories[index] = new(id, name);
            }
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path + ".tmp", JsonSerializer.Serialize(categories));
            File.Move(path + ".tmp", path, overwrite: true);
        }
        finally { gate.Release(); }
    }
}
