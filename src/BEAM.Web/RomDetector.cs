using System.IO.Compression;
using System.Text.Json;

namespace BEAM.Web;

public sealed record RomDetection(string? Core, string? Title, string Message, string? FileName = null);

// Reads uploaded data only; never extracts or executes archive entries.
public static class RomDetector
{
    private sealed record Rom(string Name, long Size, uint Crc);
    private sealed record ArcadeGame(string Name, string Title, bool Blocked, Rom[] Roms);
    private static readonly Lazy<ArcadeGame[]> Catalog = new(() =>
    {
        using var resource = typeof(RomDetector).Assembly.GetManifestResourceStream("BEAM.Web.Data.mame2003-plus.json.gz")!;
        using var gzip = new GZipStream(resource, CompressionMode.Decompress);
        return JsonSerializer.Deserialize<ArcadeGame[]>(gzip)!;
    });
    private static readonly uint[] CrcTable = Enumerable.Range(0, 256).Select(value =>
    {
        var crc = (uint)value;
        for (var bit = 0; bit < 8; bit++) crc = (crc >> 1) ^ ((crc & 1) == 1 ? 0xedb88320u : 0);
        return crc;
    }).ToArray();

    private static string? ConsoleCore(string name) => Path.GetExtension(name).ToLowerInvariant() switch
    {
        ".nes" => "fceumm", ".sfc" or ".smc" => "snes9x",
        ".gb" or ".gbc" => "gambatte", ".gba" => "mgba",
        ".md" or ".gen" => "genesis_plus_gx", ".chd" or ".pbp" => "pcsx_rearmed", _ => null
    };

    public static async Task<RomDetection> DetectAsync(string path, string fileName)
    {
        var title = Path.GetFileNameWithoutExtension(fileName).Replace('_', ' ');
        if (!Path.GetExtension(fileName).Equals(".zip", StringComparison.OrdinalIgnoreCase))
            return new(ConsoleCore(fileName), title, "System identified from the ROM extension; gameplay compatibility has not been verified.");

        try
        {
            using var archive = ZipFile.OpenRead(path);
            if (archive.Entries.Count > 4096) return new(null, null, "ZIP contains too many entries (maximum 4096).");
            var files = archive.Entries.Where(entry => entry.Name.Length > 0 && !entry.FullName.StartsWith("__MACOSX/")).ToArray();
            long total = 0;
            foreach (var entry in files)
            {
                if (entry.Length > GameAssetStore.MaxRomBytes - total)
                    return new(null, null, "ZIP expands beyond the 512 MB limit.");
                total += entry.Length;
            }
            if (files.Length == 0) return new(null, null, "ZIP is empty.");

            // Hash decompressed bytes, rather than trusting names or ZIP header CRC fields.
            var signatures = new HashSet<(long, uint)>();
            var buffer = new byte[81920];
            foreach (var entry in files)
            {
                await using var input = entry.Open();
                uint crc = uint.MaxValue;
                long readTotal = 0;
                int count;
                while ((count = await input.ReadAsync(buffer)) > 0)
                {
                    readTotal += count;
                    if (readTotal > entry.Length) throw new InvalidDataException();
                    for (var i = 0; i < count; i++) crc = CrcTable[(crc ^ buffer[i]) & 255] ^ (crc >> 8);
                }
                if (readTotal != entry.Length) throw new InvalidDataException();
                signatures.Add((entry.Length, ~crc));
            }

            var named = Catalog.Value.SingleOrDefault(game => game.Name.Equals(Path.GetFileNameWithoutExtension(fileName), StringComparison.OrdinalIgnoreCase));
            bool Complete(ArcadeGame game) => !game.Blocked && game.Roms.Length > 0 && game.Roms.All(rom => signatures.Contains((rom.Size, rom.Crc)));
            var matches = Catalog.Value.Where(Complete).ToArray();
            var match = named is not null && Complete(named) ? named : matches.Length == 1 ? matches[0] : null;
            if (match is not null)
                return new("mame2003_plus", match.Title, "ROM checksums match the pinned MAME 2003 Plus catalog. Gameplay still depends on the browser core.", match.Name + ".zip");
            if (named is not null)
            {
                var missing = named.Roms.Where(rom => !signatures.Contains((rom.Size, rom.Crc))).Select(rom => rom.Name).Take(8);
                return new(null, named.Title, named.Blocked
                    ? "This arcade set requires disk images or undumped ROMs and cannot be installed automatically."
                    : $"Incomplete or incompatible arcade set. Missing or different ROMs: {string.Join(", ", missing)}. Use a complete set matching MAME 2003 Plus, including parent/BIOS ROMs.");
            }
            if (matches.Length > 1) return new(null, null, "Several arcade sets match. Choose the system and title manually.");
            if (files.Any(entry => entry.Name.Equals("cfrogger.svg", StringComparison.OrdinalIgnoreCase) || entry.Name.Equals("m58846-701p", StringComparison.OrdinalIgnoreCase)))
                return new(null, "Frogger (Coleco)", "Coleco tabletop Frogger requires newer MAME support than BEAM currently provides. It cannot be installed automatically.");

            var candidates = files.Where(entry => ConsoleCore(entry.Name) is not null).ToArray();
            if (candidates.Length == 1 && files.Length == 1)
                return new(ConsoleCore(candidates[0].Name), title, "System identified from the file inside the ZIP; gameplay compatibility has not been verified.");
            var cueFiles = files.Where(entry => entry.Name.EndsWith(".cue", StringComparison.OrdinalIgnoreCase)).ToArray();
            if (cueFiles.Length > 0)
                return new(null, null, "Disc-image ZIP detected. Choose PlayStation manually and ensure every CUE track and any required BIOS is included; CUE/BIN alone does not identify a console.");
            return new(null, null, "No supported system could be identified. Choose a system manually. Arcade ZIPs must match that core; a modern MAME set may require an unavailable emulator.");
        }
        catch (InvalidDataException) { return new(null, null, "ZIP is damaged, encrypted, or uses unsupported compression. Choose a valid ROM ZIP."); }
    }
}
