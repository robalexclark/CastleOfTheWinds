using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoCreaturePassabilitySelfTest
{
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
    const string FixtureHash = "47deaa8100c1785f0befbbb5b844d7db7e8b82332ad42e375936aeda2294d484";
    const string ResultHash = "b49d2ad777488fefd7d61b7a044b21550c928f142eaecd2032558cec0892791e";

    public static void Run(NeImage[] games)
    {
        NeImage image = games[1];
        if (image.Sha256 != SourceHash) throw new InvalidDataException("C2 creature passability fixture targets a different executable.");
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-creature-can-enter-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != FixtureHash)
            throw new InvalidDataException("C2 creature passability fixture bytes changed.");
        using var file = new MemoryStream(compressed, writable: false);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != SourceHash ||
            root.GetProperty("resultSha256").GetString() != ResultHash || root.GetProperty("cases").GetArrayLength() != 15)
            throw new InvalidDataException("C2 creature passability fixture identity or case count changed.");

        JsonElement slice = root.GetProperty("instructionSlices").GetProperty("validateMove");
        byte[] instructions = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
        int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
        if (Convert.ToHexStringLower(SHA256.HashData(instructions.AsSpan(offset, length))) != slice.GetProperty("sha256").GetString())
            throw new InvalidDataException("C2 creature passability instruction slice changed.");

        byte[] creatureDefinitions = image.Data(image.Segments[15]);
        byte[] terrainDefinitions = image.Data(image.Segments[17]);
        foreach (JsonElement native in root.GetProperty("cases").EnumerateArray())
        {
            int x = native.GetProperty("x").GetInt32(), y = native.GetProperty("y").GetInt32();
            JsonElement playerJson = native.GetProperty("player");
            var player = new MapPosition((short)playerJson[0].GetInt32(), (short)playerJson[1].GetInt32());
            ushort? objectFirstWord = native.GetProperty("objectFirstWord").ValueKind == JsonValueKind.Null
                ? null : native.GetProperty("objectFirstWord").GetUInt16();
            bool actual = EpisodeTwoCreatureMovementRules.CanEnter(creatureDefinitions, terrainDefinitions,
                25, 25, player, x, y, native.GetProperty("tile").GetByte(), native.GetProperty("originTile").GetByte(),
                native.GetProperty("mode").GetUInt16(), native.GetProperty("species").GetByte(), objectFirstWord);
            if (actual != native.GetProperty("result").GetBoolean())
                throw new InvalidDataException($"C2 creature destination admission differs for {native.GetProperty("name").GetString()}.");
        }
        Console.WriteLine("PASS C2 creature passability: native 1078:3cda dimensions/player/object checks, terrain traits and blocked/open terrain match 15 cases.");
    }
}
