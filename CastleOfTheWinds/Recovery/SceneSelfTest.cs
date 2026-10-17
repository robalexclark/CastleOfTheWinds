using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class SceneSelfTest
{
    public static void Run(NeImage[] games)
    {
        // Independent native constructor/allocator and renderer traces, not generated C# expectations.
        // See analysis/check_objects.py, check_scene_graphics.py and their retained JSON oracles.
        Require(Hash(games[0].Data(games[0].Segments[24]).AsSpan(0x0f, 152)) == "acc02d8988c52bdfb1d1094714e4f7862617dbeb93b9890ebbe2f807d0e8fbcd", "Scene constructor source changed.");
        Require(Hash(games[0].Data(games[0].Segments[17]).AsSpan(0x0f, 73)) == "69f295eaef52143c63b17faca90b88d820c47be413ac1b37adc23c0a8be09102", "Object allocator source changed.");
        var scene = OpeningSceneRecovery.Read(games[0]);
        Require(Hash(scene.Cells.SelectMany(cell => new[] { cell.Terrain, cell.Flags, cell.ObjectIndex }).ToArray()) == "d8a47c1b7573753940c8fec257c1e51802af1b384168cd8cc0993ac3a871c4ef", "Scene cells differ from original constructor execution.");
        Require(Hash(scene.Objects.SelectMany(obj => obj.State).ToArray()) == "a5a4a1fc39427f2ece3ea1718f33374f477265617bd749b4ed2ddfbceab31f88", "Object states differ from original constructor execution.");
        using var choices = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        bool[] occupied = new bool[256];
        Span<byte> slot = stackalloc byte[1];
        for (int firstFree = 1; firstFree <= 256; firstFree++)
        {
            for (int index = 0; index < 256; index++) occupied[index] = index < firstFree;
            slot[0] = MapObjectAllocation.FindFreeSlot(occupied);
            choices.AppendData(slot);
        }
        uint seed = 0x12345678;
        for (int test = 0; test < 1024; test++)
        {
            occupied[0] = false;
            for (int index = 1; index < 256; index++)
            {
                seed = unchecked(1664525 * seed + 1013904223);
                occupied[index] = (seed >> 24) < test % 256;
            }
            slot[0] = MapObjectAllocation.FindFreeSlot(occupied);
            choices.AppendData(slot);
        }
        Require(Convert.ToHexStringLower(choices.GetHashAndReset()) == "30d42cee47aba391614945732b07a8eec3f133a31591d37d5fdae1e2481053c1", "Slot choices differ from original allocator.");
        bool rejected = false;
        try { MapObjectAllocation.FindFreeSlot(new bool[255]); }
        catch (ArgumentException) { rejected = true; }
        Require(rejected, "Malformed object table accepted.");
        var graphics = SceneGraphicsRecovery.Read(games[0]);
        using var operations = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> encoded = stackalloc byte[11];
        foreach (var draw in graphics.Operations)
        {
            encoded[0] = draw.Kind;
            BinaryPrimitives.WriteUInt16LittleEndian(encoded[1..], draw.ResourceId);
            BinaryPrimitives.WriteInt16LittleEndian(encoded[3..], draw.X);
            BinaryPrimitives.WriteInt16LittleEndian(encoded[5..], draw.Y);
            BinaryPrimitives.WriteInt16LittleEndian(encoded[7..], draw.Width);
            BinaryPrimitives.WriteInt16LittleEndian(encoded[9..], draw.Height);
            operations.AppendData(encoded);
        }
        Require(graphics.Operations.Count == 704 && Convert.ToHexStringLower(operations.GetHashAndReset()) == "e4a773f719cd6700fa80b4167dc916f1bb423918f2abba68741b9b502e6a7dc9", "C# drawing decisions differ from original renderer trace.");
        foreach (var asset in graphics.Assets) Require(asset.ResourceIndex >= 0 && asset.ResourceIndex < games[0].Resources.Count, "Scene asset is unresolved.");
        string terrainPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/second-area-terrain-graphics-episode-1.json"));
        using (var native = System.Text.Json.JsonDocument.Parse(File.ReadAllText(terrainPath)))
        {
            var terrain = SceneGraphicsRecovery.ReadSecondAreaTerrain(games[0]);
            var expected = native.RootElement.GetProperty("operations");
            Require(terrain.Operations.Count == expected.GetArrayLength(), "Second-area terrain draw count differs.");
            int index = 0;
            foreach (var row in expected.EnumerateArray())
            {
                var draw = new SceneDraw(row[0].GetByte(), row[1].GetUInt16(), row[2].GetInt16(), row[3].GetInt16(), row[4].GetInt16(), row[5].GetInt16());
                Require(terrain.Operations[index++] == draw, "Second-area terrain draw order/resource/extent differs.");
            }
            foreach (var asset in terrain.Assets) Require(asset.ResourceIndex >= 0 && asset.ResourceIndex < games[0].Resources.Count, "Second-area asset is unresolved.");
            Console.WriteLine($"PASS second-area terrain graphics: all{index} native normal-color draw operations and original assets match; overlays/fog excluded.");
        }
        Console.WriteLine("PASS recovered opening scene: native constructor output, 1,280 allocation cases and all 704 drawing operations match; original assets resolved.");
    }
    static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
