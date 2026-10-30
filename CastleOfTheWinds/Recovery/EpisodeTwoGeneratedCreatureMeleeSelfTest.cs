using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoGeneratedCreatureMeleeSelfTest
{
    const string FixtureHash = "3b434abf1a5e1ff4aba9c94f669286d4072189c9a2e5e9b2b5cc0b2d711a7001";
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
    const string SearchFixtureHash = "868d7349a42213856d9870d82bfa5e598c1275781f95b8036a171ef51b363405";

    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-creature-melee-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(compressed)) == FixtureHash,
            "C2 generated creature melee fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using JsonDocument document = JsonDocument.Parse(gzip);
        JsonElement root = document.RootElement;
        Require(games[1].Sha256 == SourceHash && root.GetProperty("sourceSha256").GetString() == SourceHash &&
                root.GetProperty("sourceFixtureSha256").GetString() == SearchFixtureHash,
            "C2 generated creature melee fixture targets a different executable or source state.");
        foreach (JsonProperty slice in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement value = slice.Value;
            byte[] code = games[1].Data(games[1].Segments[value.GetProperty("segmentIndex").GetInt32()]);
            int offset = value.GetProperty("offset").GetInt32(), length = value.GetProperty("length").GetInt32();
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) ==
                    value.GetProperty("sha256").GetString(),
                $"C2 native creature attack instruction slice {slice.Name} changed.");
        }

        JsonElement input = root.GetProperty("input"), native = root.GetProperty("result");
        byte[] data = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        byte[] nativeData = Convert.FromHexString(native.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadAllocations(input.GetProperty("allocations"));
        Dictionary<ushort, byte[]> nativeRecords = ReadAllocations(native.GetProperty("allocations"));
        ushort actorHandle = root.GetProperty("actorHandle").GetUInt16();
        if (!records.TryGetValue(actorHandle, out byte[]? actor))
            throw new InvalidDataException("C2 generated creature melee actor record is missing.");
        Require(actor.Length == 50 &&
                actor[1] == 53 && actor[18] == 4 && actor[19] == 0 && actor[20] == 2 &&
                actor.AsSpan(34, 16).SequenceEqual(Convert.FromHexString("0228003202380061022c0081062a0041")) &&
                root.GetProperty("descriptorAttacks").EnumerateArray().Select(call =>
                    call.GetProperty("descriptor").GetString()).SequenceEqual(new[] { "02380061", "022c0081" }) &&
                native.GetProperty("randomCalls").GetArrayLength() == 4 &&
                native.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString())
                    .SequenceEqual(new[] { "The Young Green Dragon lashes you!", "The Young Green Dragon tramples you!" }),
            "C2 native species-53 descriptor-loop fixture changed.");

        var messages = new List<string>();
        EpisodeTwoCreatureAttackActions.Run(data, actor, games[1], messages);
        Require(data.AsSpan(0, 0x6000).SequenceEqual(nativeData.AsSpan(0, 0x6000)) &&
                actor.AsSpan().SequenceEqual(nativeRecords[actorHandle]) &&
                nativeRecords.Count == records.Count && nativeRecords.All(pair =>
                    pair.Key == actorHandle || records[pair.Key].AsSpan().SequenceEqual(pair.Value)) &&
                messages.SequenceEqual(native.GetProperty("statusCalls").EnumerateArray()
                    .Select(call => call[1].GetString()!)) &&
                BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4e02)) == 88 &&
                actor[21] == nativeRecords[actorHandle][21],
            "C2 species-53 type-28/type-22 attack loop differs from native state, RNG, text or timing.");

        JsonElement repeat = root.GetProperty("repeatCase"), repeatInput = repeat.GetProperty("input"),
            repeatNative = repeat.GetProperty("result");
        byte[] repeatData = Convert.FromHexString(repeatInput.GetProperty("dataSegment").GetString()!);
        byte[] repeatNativeData = Convert.FromHexString(repeatNative.GetProperty("dataSegment").GetString()!);
        ushort repeatHandle = repeatInput.GetProperty("actorHandle").GetUInt16();
        byte[] repeatActor = Convert.FromHexString(repeatInput.GetProperty("actor").GetString()!);
        Dictionary<ushort, byte[]> repeatRecords = ReadAllocations(input.GetProperty("allocations"));
        repeatRecords[repeatHandle] = repeatActor;
        Dictionary<ushort, byte[]> repeatNativeRecords = ReadAllocations(repeatNative.GetProperty("allocations"));
        var repeatMessages = new List<string>();
        Require(repeatActor[1] == 53 && repeatActor[18] == 4 && repeatActor[19] == 3 && repeatActor[20] == 1 &&
                repeatActor.AsSpan(34, 4).SequenceEqual(Convert.FromHexString("02280032")) &&
                repeat.GetProperty("descriptorAttacks").EnumerateArray().Single().GetProperty("descriptor").GetString() == "02280032" &&
                repeatNative.GetProperty("randomCalls").EnumerateArray().Select(call => call.GetProperty("bound").GetInt32())
                    .SequenceEqual(new[] { 100, 3, 100, 3 }) &&
                repeatNative.GetProperty("statusCalls").EnumerateArray().Select(call => call[1].GetString())
                    .SequenceEqual(new[] { "The Young Green Dragon attacks you 2 times and claws you 2 times!" }),
            "C2 native repeated species-53 descriptor fixture changed.");
        EpisodeTwoCreatureAttackActions.Run(repeatData, repeatActor, games[1], repeatMessages);
        Require(repeatData.AsSpan(0, 0x6000).SequenceEqual(repeatNativeData.AsSpan(0, 0x6000)) &&
                repeatActor.AsSpan().SequenceEqual(repeatNativeRecords[repeatHandle]) &&
                repeatNativeRecords.Count == repeatRecords.Count && repeatNativeRecords.All(pair =>
                    pair.Key == repeatHandle || repeatRecords[pair.Key].AsSpan().SequenceEqual(pair.Value)) &&
                repeatMessages.SequenceEqual(repeatNative.GetProperty("statusCalls").EnumerateArray()
                    .Select(call => call[1].GetString()!)),
            "C2 species-53 two-repeat attack differs from native state, RNG, damage, text or timing.");
        Console.WriteLine("PASS C2 generated creature attacks: native species53 descriptor loop replays type28 lashes, type22 tramples and the type20 two-repeat claw attack with exact state, RNG and text.");
    }

    static Dictionary<ushort, byte[]> ReadAllocations(JsonElement allocations)
    {
        var result = new Dictionary<ushort, byte[]>();
        foreach (JsonElement item in allocations.EnumerateArray())
        {
            ushort handle = item.GetProperty("handle").GetUInt16();
            byte[] data = Convert.FromHexString(item.GetProperty("hex").GetString()!);
            if (data.Length != item.GetProperty("length").GetInt32() || !result.TryAdd(handle, data))
                throw new InvalidDataException("C2 generated creature melee fixture contains an invalid allocation.");
        }
        return result;
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }
}
