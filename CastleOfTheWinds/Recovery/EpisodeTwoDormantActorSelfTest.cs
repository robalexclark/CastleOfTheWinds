using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoDormantActorSelfTest
{
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";

    public static void Run(NeImage[] games)
    {
        NeImage image = games[1];
        if (image.Sha256 != SourceHash) throw new InvalidDataException("Episode Two dormant actor fixture belongs to a different executable.");
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-2-item-use-oracle.json.gz"));
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip);
        JsonElement root = fixture.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != SourceHash)
            throw new InvalidDataException("Episode Two dormant actor fixture source identity changed.");
        JsonElement[] traces = root.GetProperty("traces").EnumerateArray().ToArray();
        foreach (JsonElement trace in traces)
        {
            if (!trace.GetProperty("setup").TryGetProperty("useSlice", out _)) continue;
            ushort flags = trace.GetProperty("setup").TryGetProperty("actorFlags", out JsonElement configuredFlags)
                ? configuredFlags.GetUInt16() : (ushort)0x000e;
            CheckTrace(image, trace, flags);
        }
        Console.WriteLine("PASS Episode Two dormant actors: native default-dispatch no-wake branches match all three level-two records.");
    }

    static void CheckTrace(NeImage image, JsonElement trace, ushort expectedFlags)
    {
        JsonElement slice = trace.GetProperty("setup").GetProperty("useSlice");
        byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
        int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
        if (Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) != slice.GetProperty("sha256").GetString())
            throw new InvalidDataException("Episode Two item-use instruction slice changed.");

        byte[] expectedData = Convert.FromHexString(trace.GetProperty("after").GetProperty("dataSegment").GetString()!);
        byte[] beforeData = Convert.FromHexString(trace.GetProperty("before").GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> before = Records(trace.GetProperty("before").GetProperty("allocations"));
        Dictionary<ushort, byte[]> expected = Records(trace.GetProperty("after").GetProperty("allocations"));
        ushort listHandle = BinaryPrimitives.ReadUInt16LittleEndian(beforeData.AsSpan(0x4FD2));
        byte[] list = before[listHandle];
        ushort count = BinaryPrimitives.ReadUInt16LittleEndian(list);
        var actors = new byte[count][];
        for (int index = 0; index < count; index++)
        {
            ushort handle = BinaryPrimitives.ReadUInt16LittleEndian(list.AsSpan(4 + index * 2));
            actors[index] = before[handle].ToArray();
            ushort flags = BinaryPrimitives.ReadUInt16LittleEndian(actors[index].AsSpan(10));
            if (flags != expectedFlags) throw new InvalidDataException("Native no-wake fixture actor flags differ.");
        }
        byte[] data = expectedData.ToArray();
        if (!EpisodeTwoLevelTwoRecovery.TryRunClockOnlyDefaultActors(image, data, actors))
            throw new InvalidDataException("Managed C2 default clock-only actor branch refused the native fixture.");
        for (int index = 0; index < count; index++)
        {
            ushort handle = BinaryPrimitives.ReadUInt16LittleEndian(list.AsSpan(4 + index * 2));
            if (!actors[index].AsSpan().SequenceEqual(expected[handle]))
                throw new InvalidDataException($"C2 clock-only actor {handle:x4} differs from native.");
        }
        if (trace.GetProperty("name").GetString() is not ("generated-phase-door-scroll" or "generated-detect-traps-scroll-near-and-far" or "generated-detect-traps-potion-near-and-far") &&
            !beforeData.AsSpan(0x4FCA, 4).SequenceEqual(expectedData.AsSpan(0x4FCA, 4)))
            throw new InvalidDataException("Native C2 dormant actor fixture unexpectedly consumes gameplay RNG.");

        byte[] refusedData = expectedData.ToArray();
        byte[][] refusedActors = actors.Select(actor => actor.ToArray()).ToArray();
        refusedActors[0][10] |= 1;
        byte[] refusedBefore = refusedActors[0].ToArray();
        if (EpisodeTwoLevelTwoRecovery.TryRunClockOnlyDefaultActors(image, refusedData, refusedActors) ||
            !refusedData.AsSpan().SequenceEqual(expectedData) || !refusedActors[0].AsSpan().SequenceEqual(refusedBefore))
            throw new InvalidDataException("C2 active-actor no-wake refusal changed state.");

        if ((expectedFlags & 0x200) == 0)
        {
            refusedData = expectedData.ToArray();
            refusedActors = actors.Select(actor => actor.ToArray()).ToArray();
            refusedActors[0][22] = expectedData[0x4E22];
            refusedActors[0][23] = expectedData[0x4E23];
            refusedBefore = refusedActors[0].ToArray();
            if (EpisodeTwoLevelTwoRecovery.TryRunClockOnlyDefaultActors(image, refusedData, refusedActors) ||
                !refusedData.AsSpan().SequenceEqual(expectedData) || !refusedActors[0].AsSpan().SequenceEqual(refusedBefore))
                throw new InvalidDataException("C2 potentially waking actor refusal changed state.");
        }

        foreach (byte species in new byte[] { 133, 136 })
        {
            refusedData = expectedData.ToArray();
            refusedActors = actors.Select(actor => actor.ToArray()).ToArray();
            refusedActors[0][1] = species;
            refusedBefore = refusedActors[0].ToArray();
            if (EpisodeTwoLevelTwoRecovery.TryRunClockOnlyDefaultActors(image, refusedData, refusedActors) ||
                !refusedData.AsSpan().SequenceEqual(expectedData) || !refusedActors[0].AsSpan().SequenceEqual(refusedBefore))
                throw new InvalidDataException($"C2 custom-dispatch species {species} no-wake refusal changed state.");
        }
    }

    static Dictionary<ushort, byte[]> Records(JsonElement allocations) => allocations.EnumerateArray().ToDictionary(
        allocation => allocation.GetProperty("handle").GetUInt16(),
        allocation => Convert.FromHexString(allocation.GetProperty("hex").GetString()!));
}
