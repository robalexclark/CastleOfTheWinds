using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class MapObjectReclaimSelfTest
{
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
    const string FixtureHash = "92ea1e15920520af4463539c3ff0a53fbb5f7f705d300da844ffd0bb6b1d39ce";
    const string ResultHash = "fd3f5e341d9e559c9fbc3a90678f8d2028541724d86ff56835848573153a7c10";

    public static void Run(NeImage[] games)
    {
        NeImage image = games[1];
        if (image.Sha256 != SourceHash) throw new InvalidDataException("C2 map-object reclaim fixture targets a different executable.");
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-map-object-reclaim-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != FixtureHash)
            throw new InvalidDataException("C2 map-object reclaim fixture bytes changed.");
        using var file = new MemoryStream(compressed, writable: false);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != SourceHash ||
            root.GetProperty("resultSha256").GetString() != ResultHash || root.GetProperty("cases").GetArrayLength() != 8)
            throw new InvalidDataException("C2 map-object reclaim fixture identity or case count changed.");

        JsonElement slice = root.GetProperty("instructionSlice");
        byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
        int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
        if (Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) != slice.GetProperty("sha256").GetString())
            throw new InvalidDataException("C2 map-object reclaim instruction slice changed.");

        foreach (JsonElement item in root.GetProperty("cases").EnumerateArray())
        {
            byte[] mapObject = Convert.FromHexString(item.GetProperty("mapObject").GetString()!);
            bool expected = item.GetProperty("nativeReturn").GetInt32() != 0;
            ushort contentsCount = item.GetProperty("contentsWord24").GetUInt16();
            bool actual = new MapObjectRecord(
                System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(mapObject),
                System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(mapObject.AsSpan(2)),
                mapObject[4], mapObject[5],
                System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(mapObject.AsSpan(6)), contentsCount).IsDiscardable;
            if (actual != expected)
                throw new InvalidDataException($"C2 map-object reclaim differs from native for {item.GetProperty("name").GetString()}.");
        }
        Console.WriteLine("PASS C2 map-object reclaim: eight native 1070:1afa flag and linked-list cases.");
    }
}
