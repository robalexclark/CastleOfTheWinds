using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoCreatureRelocationSelfTest
{
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
    const string FixtureHash = "20c86b8f563513b1532f1257d2f39cfab001a6c8d1305156a6d8f1f8f7cd87e1";
    const string ResultHash = "4739ec30220a87eb74a35428288160df0708631a606650b82952c8e8946b08f6";

    public static void Run(NeImage[] games)
    {
        NeImage image = games[1];
        if (image.Sha256 != SourceHash) throw new InvalidDataException("C2 creature relocation fixture targets a different executable.");
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-creature-relocation-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != FixtureHash)
            throw new InvalidDataException("C2 creature relocation fixture bytes changed.");
        using var file = new MemoryStream(compressed, writable: false);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != SourceHash ||
            root.GetProperty("resultSha256").GetString() != ResultHash || root.GetProperty("cases").GetArrayLength() != 3)
            throw new InvalidDataException("C2 creature relocation fixture identity or case count changed.");

        JsonElement slice = root.GetProperty("instructionSlices").GetProperty("relocateCreature");
        byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
        int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
        if (Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) != slice.GetProperty("sha256").GetString())
            throw new InvalidDataException("C2 creature relocation instruction slice changed.");

        foreach (JsonElement native in root.GetProperty("cases").EnumerateArray())
        {
            byte[] data = new byte[0x4c66];
            data[0x388] = 25;
            data[0x38a] = 25;
            byte[] actor = Convert.FromHexString(native.GetProperty("actorBefore").GetString()!);
            byte[] mapObject = Convert.FromHexString(native.GetProperty("objectBefore").GetString()!);
            int[] origin = [native.GetProperty("origin")[0].GetInt32(), native.GetProperty("origin")[1].GetInt32()];
            int[] destination = [native.GetProperty("destination")[0].GetInt32(), native.GetProperty("destination")[1].GetInt32()];
            int oldCell = Cell(origin[0], origin[1]), newCell = Cell(destination[0], destination[1]);
            Convert.FromHexString(native.GetProperty("originBefore").GetString()!).CopyTo(data, oldCell);
            Convert.FromHexString(native.GetProperty("destinationBefore").GetString()!).CopyTo(data, newCell);
            byte objectIndex = native.GetProperty("objectIndex").GetByte();
            Convert.FromHexString(native.GetProperty("objectHandleTable").GetString()!)
                .CopyTo(data, 0x4a66 + objectIndex * 2);

            EpisodeTwoCreatureMovementRules.RelocateToEmptyCell(data, actor, mapObject, code, objectIndex,
                new MapPosition((short)destination[0], (short)destination[1]));

            Check(actor, native, "actorAfter");
            Check(mapObject, native, "objectAfter");
            Check(data.AsSpan(oldCell, 3), native, "originAfter");
            Check(data.AsSpan(newCell, 3), native, "destinationAfter");
            Check(data.AsSpan(0x4a66 + objectIndex * 2, 2), native, "objectHandleTable");
        }
        Console.WriteLine("PASS C2 creature relocation: native 1078:3abe actor-only moves to empty cells match three routes.");
    }

    static int Cell(int x, int y) => 0x0cf2 + (y * 64 + x) * 3;

    static void Check(ReadOnlySpan<byte> actual, JsonElement native, string property)
    {
        if (!actual.SequenceEqual(Convert.FromHexString(native.GetProperty(property).GetString()!)))
            throw new InvalidDataException($"C2 creature relocation differs for {native.GetProperty("name").GetString()} ({property}).");
    }
}
