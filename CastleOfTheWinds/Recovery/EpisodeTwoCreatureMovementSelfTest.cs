using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoCreatureMovementSelfTest
{
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
    const string FixtureHash = "205a1d19ed324f4dac8e5f469d74c36631d12d2ddabaf4004f3555b4d2350938";

    public static void Run(NeImage[] games)
    {
        NeImage image = games[1];
        if (image.Sha256 != SourceHash) throw new InvalidDataException("C2 pursuit fixture targets a different executable.");
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-pursuit-candidates-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(compressed)) != FixtureHash)
            throw new InvalidDataException("C2 pursuit fixture bytes changed.");
        using var file = new MemoryStream(compressed, writable: false);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != SourceHash ||
            root.GetProperty("resultSha256").GetString() != "2041797cae2db7d9f3c28eebbbec0e299d328430206e98e344247146256629ba" ||
            root.GetProperty("cases").GetArrayLength() != 5)
            throw new InvalidDataException("C2 pursuit fixture identity or case count changed.");

        foreach (JsonProperty slice in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement info = slice.Value;
            byte[] segment = image.Data(image.Segments[info.GetProperty("segmentIndex").GetInt32()]);
            int offset = info.GetProperty("offset").GetInt32(), length = info.GetProperty("length").GetInt32();
            if (offset < 0 || length < 0 || offset + length > segment.Length ||
                Convert.ToHexStringLower(SHA256.HashData(segment.AsSpan(offset, length))) != info.GetProperty("sha256").GetString())
                throw new InvalidDataException($"C2 pursuit instruction slice {slice.Name} changed.");
        }

        foreach (JsonElement native in root.GetProperty("cases").EnumerateArray())
        {
            MapPosition origin = Position(native.GetProperty("origin"));
            MapPosition target = Position(native.GetProperty("target"));
            JsonElement checks = native.GetProperty("checks");
            int index = 0;
            MapPosition? selected = EpisodeTwoCreatureMovementRules.ChoosePursuitStep(origin, target, candidate =>
            {
                if (index >= checks.GetArrayLength() || Position(checks[index].GetProperty("position")) != candidate)
                    throw new InvalidDataException($"C2 pursuit candidate order differs for {native.GetProperty("name").GetString()}.");
                return checks[index++].GetProperty("result").GetBoolean();
            });
            MapPosition final = Position(native.GetProperty("finalPosition"));
            if (index != checks.GetArrayLength() || selected is MapPosition destination && destination != final ||
                selected is null && final != origin)
                throw new InvalidDataException($"C2 pursuit destination differs for {native.GetProperty("name").GetString()}.");
        }
        Console.WriteLine("PASS C2 creature pursuit: native 1078:3794 candidate order and destination match five blocked/open routes.");
    }

    static MapPosition Position(JsonElement json) => new((short)json[0].GetInt32(), (short)json[1].GetInt32());
}
