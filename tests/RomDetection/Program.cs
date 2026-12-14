using System.IO.Compression;
using System.Text;
using System.Text.Json;
using BEAM.Web;

var root = Path.Combine(Path.GetTempPath(), "beam-detection-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
var checks = 0;
void Check(bool condition, string description)
{
    if (!condition) throw new Exception(description);
    checks++;
    Console.WriteLine("PASS: " + description);
}
async Task<RomDetection> Detect(string name, params (string Name, byte[] Bytes)[] files)
{
    var path = Path.Combine(root, Guid.NewGuid() + ".zip");
    using (var zip = ZipFile.Open(path, ZipArchiveMode.Create))
        foreach (var file in files)
        {
            using var output = zip.CreateEntry(file.Name).Open();
            output.Write(file.Bytes);
        }
    return await RomDetector.DetectAsync(path, name);
}
try
{
    var nes = await Detect("original.zip", ("original.nes", "NES\u001a"u8.ToArray()));
    Check(nes.Core == "fceumm", "single NES ZIP selects NES");
    Check((await Detect("mixed.zip", ("a.nes", [1]), ("b.gba", [2]))).Core is null, "multiple games require manual choice");
    Check((await Detect("disc.zip", ("disc.cue", [1]), ("disc.bin", [2]))).Core is null, "CUE/BIN does not guess PlayStation");
    Check((await Detect("unknown.zip", ("file.bin", [1]))).Core is null, "BIN extension alone does not guess hardware");
    Check((await Detect("cfrogger.zip", ("cfrogger.svg", [1]), ("m58846-701p", [2]))).Message.Contains("newer MAME"), "tabletop Frogger reports unavailable emulator");
    Check((await Detect("empty.zip")).Core is null, "empty archive rejected");
    Check((await Detect("pacman.zip", ("pacman.6e", [1, 2, 3]))).Message.Contains("Missing or different"), "arcade filename cannot bypass checksum audit");
    Check((await Detect("many.zip", Enumerable.Range(0, 4097).Select(i => (i + ".bin", Array.Empty<byte>())).ToArray())).Message.Contains("too many"), "archive entry limit enforced");
    var bad = Path.Combine(root, "broken.zip");
    await File.WriteAllTextAsync(bad, "not a zip");
    Check((await RomDetector.DetectAsync(bad, "broken.zip")).Message.Contains("damaged"), "damaged archive gives actionable error");

    // Generate original synthetic data with the catalog's CRCs; no commercial ROM bytes.
    using var resource = typeof(RomDetector).Assembly.GetManifestResourceStream("BEAM.Web.Data.mame2003-plus.json.gz")!;
    using var gzip = new GZipStream(resource, CompressionMode.Decompress);
    using var catalog = await JsonDocument.ParseAsync(gzip);
    var pacman = catalog.RootElement.EnumerateArray().Single(game => game.GetProperty("Name").GetString() == "pacman");
    var roms = pacman.GetProperty("Roms").EnumerateArray().Select(rom =>
        (rom.GetProperty("Name").GetString()!, WithCrc(rom.GetProperty("Size").GetInt32(), rom.GetProperty("Crc").GetUInt32()))).ToArray();
    var arcade = await Detect("pacman.zip", roms);
    Check(arcade.Core == "mame2003_plus" && arcade.Title!.Contains("Pac-Man"), "complete arcade set selected using content CRCs");
    var renamed = await Detect("renamed.zip", roms);
    Check(renamed.Core == "mame2003_plus" && renamed.FileName == "pacman.zip", "renamed arcade ZIP receives canonical launch filename");
    Check((await Detect("pacman.zip", roms.Skip(1).ToArray())).Core is null, "missing parent/shared ROM blocks automatic installation");
    roms[0].Item2[0] ^= 1;
    Check((await Detect("pacman.zip", roms)).Core is null, "changed ROM bytes fail checksum audit");
    Console.WriteLine($"{checks} checks passed.");
}
finally { Directory.Delete(root, true); }

static uint Crc(byte[] bytes)
{
    uint crc = uint.MaxValue;
    foreach (var value in bytes)
    {
        crc ^= value;
        for (var bit = 0; bit < 8; bit++) crc = (crc >> 1) ^ ((crc & 1) != 0 ? 0xedb88320u : 0);
    }
    return ~crc;
}

// Solve the 32 CRC delta equations for a four-byte suffix.
static byte[] WithCrc(int length, uint target)
{
    var bytes = new byte[length];
    var baseline = Crc(bytes);
    var basis = new uint[32];
    var masks = new uint[32];
    for (var bit = 0; bit < 32; bit++)
    {
        bytes[length - 4 + bit / 8] ^= (byte)(1 << (bit % 8));
        var delta = Crc(bytes) ^ baseline;
        bytes[length - 4 + bit / 8] ^= (byte)(1 << (bit % 8));
        var mask = 1u << bit;
        for (var pivot = 31; pivot >= 0; pivot--)
        {
            if ((delta & (1u << pivot)) == 0) continue;
            if (basis[pivot] == 0) { basis[pivot] = delta; masks[pivot] = mask; break; }
            delta ^= basis[pivot]; mask ^= masks[pivot];
        }
    }
    var remaining = target ^ baseline;
    uint solution = 0;
    for (var pivot = 31; pivot >= 0; pivot--)
        if ((remaining & (1u << pivot)) != 0) { remaining ^= basis[pivot]; solution ^= masks[pivot]; }
    if (remaining != 0) throw new Exception("CRC fixture generation failed");
    for (var bit = 0; bit < 32; bit++)
        if ((solution & (1u << bit)) != 0) bytes[length - 4 + bit / 8] ^= (byte)(1 << (bit % 8));
    return bytes;
}
