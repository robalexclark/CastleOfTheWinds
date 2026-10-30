using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoLevelTwentyPopulationSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-level-nineteen-to-twenty-stages-oracle.json.gz"));
        byte[] bytes = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(bytes)) != "19ce641bb1f7b16e7f3eaf06aabf3c59dd693b466fa186b5a91cf27b50ef7b0a")
            throw new InvalidDataException("C2 level-twenty population-stage fixture bytes changed.");
        using var compressed = new MemoryStream(bytes);
        using var gzip = new GZipStream(compressed, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("reusedRouteFixtureSha256").GetString() !=
            "25890aa2d30943a046e0499cf80c20655742bfdce9604ecacf3dd9de0704db90" ||
            games[1].Sha256 != "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e")
            throw new InvalidDataException("C2 level-twenty population fixture targets another executable.");
        JsonElement input = root.GetProperty("stages").GetProperty("container_input");
        JsonElement expected = root.GetProperty("stages").GetProperty("container_output");
        byte[] data = Convert.FromHexString(input.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadRecords(input.GetProperty("allocations"));
        var objects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            if (!records.TryGetValue(handle, out byte[]? record))
                throw new InvalidDataException($"C2 level-twenty fixture object {index} references missing handle {handle:x4}.");
            objects.Add((byte)index, record);
            handles.Add((byte)index, handle);
        }
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records),
            (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
            new(data[0x4e23], data[0x4e22]), objects, handles);
        var items = new ItemStore(world, games[1]);
        items.RestoreNextHandle(input.GetProperty("nextHandle").GetUInt16());
        uint random = input.GetProperty("random").GetUInt32();
        EpisodeTwoDungeonContainerPopulationBuilder.Populate(games[1], data, items, objects, handles, ref random);
        VerifyStage("container", data, items, objects, handles, random, expected);
        JsonElement floorItemsOutput = root.GetProperty("stages").GetProperty("floor_items_input");
        EpisodeTwoDungeonItemPopulationBuilder.Populate(games[1], data, items, objects, handles, ref random);
        VerifyStage("floor-item", data, items, objects, handles, random, floorItemsOutput);
        VerifyStage("trap input", data, items, objects, handles, random,
            root.GetProperty("stages").GetProperty("traps_input"));
        EpisodeTwoDungeonTrapPopulationBuilder.Populate(games[1], data, items, objects, handles, ref random);
        JsonElement trapOutput = root.GetProperty("stages").GetProperty("trap_output");
        VerifyStage("trap output", data, items, objects, handles, random, trapOutput);
        data[0x4fcf] &= 0x7f;
        VerifyStage("constructor finalization", data, items, objects, handles, random,
            root.GetProperty("stages").GetProperty("constructor_output"));
        VerifySpecies133DormantClock(games[1], root);
        VerifySpecies24DefaultTurns(games[1], root);
        VerifySpecies119NoDueTurn(games[1], root);
        Console.WriteLine("PASS C2 level-twenty constructor populations and species24/119/133 no-due turns: native maps, RNG, allocator and complete logical heap match.");
    }

    static void VerifySpecies133DormantClock(NeImage image, JsonElement root)
    {
        const ushort actorHandle = 0x6d6e;
        JsonElement constructor = root.GetProperty("stages").GetProperty("constructor_output");
        JsonElement result = root.GetProperty("result");
        byte[] data = Convert.FromHexString(result.GetProperty("dataSegment").GetString()!);
        byte[] actor = ReadRecords(constructor.GetProperty("allocations"))[actorHandle];
        byte[] expected = ReadRecords(result.GetProperty("allocations"))[actorHandle];
        uint random = ItemStore.Read32(data, 0x4fca);
        if (actor.Length != 42 || actor[1] != 133 || ItemStore.Word(actor, 10) != 0x0e || actor[18] != 2 ||
            !actor.AsSpan(34, 8).SequenceEqual(new byte[] { 0x0a, 0, 0, 0x61, 0x06, 0x3b, 0, 0xc1 }) ||
            ItemStore.Read32(actor, 14) != 0x1050 || ItemStore.Read32(data, 0x3d0a) != 0x1037 ||
            ItemStore.Read32(expected, 14) != 0x1037 ||
            !root.GetProperty("trace").GetProperty("handlerCalls").EnumerateArray().Any(call =>
                call.GetProperty("handle").GetUInt16() == actorHandle && call.GetProperty("mode").GetInt32() == 1 &&
                call.GetProperty("handler").GetString() == "default"))
            throw new InvalidDataException("C2 level-twenty species133 clock fixture differs from the captured default-handler turn.");
        if (!EpisodeTwoLevelTwoRecovery.TryRunClockOnlyDefaultActors(image, data, [actor]) ||
            !actor.AsSpan().SequenceEqual(expected) || ItemStore.Read32(data, 0x4fca) != random)
            throw new InvalidDataException("C2 level-twenty species133 dormant default turn differs from native actor clock or RNG.");
    }

    static void VerifySpecies119NoDueTurn(NeImage image, JsonElement root)
    {
        const ushort actorHandle = 0x6e52;
        JsonElement constructor = root.GetProperty("stages").GetProperty("constructor_output");
        JsonElement result = root.GetProperty("result");
        byte[] data = Convert.FromHexString(result.GetProperty("dataSegment").GetString()!);
        byte[] actor = ReadRecords(constructor.GetProperty("allocations"))[actorHandle];
        byte[] expected = ReadRecords(result.GetProperty("allocations"))[actorHandle];
        uint random = ItemStore.Read32(data, 0x4fca);
        bool dispatched = root.GetProperty("trace").GetProperty("handlerCalls").EnumerateArray().Any(call =>
            call.GetProperty("handle").GetUInt16() == actorHandle && call.GetProperty("mode").GetInt32() == 1 &&
            call.GetProperty("handler").GetString() == "dispatch");
        bool usedDefault = root.GetProperty("trace").GetProperty("handlerCalls").EnumerateArray().Any(call =>
            call.GetProperty("handle").GetUInt16() == actorHandle && call.GetProperty("mode").GetInt32() == 1 &&
            call.GetProperty("handler").GetString() == "default");
        if (actor.Length != 46 || actor[1] != 119 || ItemStore.Word(actor, 10) != 0x0f ||
            ItemStore.Read32(actor, 14) != 0x1050 || ItemStore.Read32(data, 0x3d0a) != 0x1037 ||
            ItemStore.Read32(expected, 14) != 0x1037 || !dispatched || usedDefault)
            throw new InvalidDataException("C2 level-twenty species119 fixture differs from its native custom mode1 no-due dispatch.");
        if (!EpisodeTwoCreatureMovementRules.TryRunSpecies119NoDueTurn(data, actor, image.Data(image.Segments[15]),
                image.Data(image.Segments[17]), out bool active) || active ||
            !actor.AsSpan().SequenceEqual(expected) || ItemStore.Read32(data, 0x4fca) != random)
            throw new InvalidDataException("C2 level-twenty species119 no-due turn differs from native actor clock, state or RNG.");
    }

    static void VerifySpecies24DefaultTurns(NeImage image, JsonElement root)
    {
        JsonElement constructor = root.GetProperty("stages").GetProperty("constructor_output");
        JsonElement result = root.GetProperty("result");
        byte[] data = Convert.FromHexString(result.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> initial = ReadRecords(constructor.GetProperty("allocations"));
        Dictionary<ushort, byte[]> expected = ReadRecords(result.GetProperty("allocations"));
        ItemStore.Put32(data, 0x4fca, 0x739d3769);
        ushort[] handles = root.GetProperty("trace").GetProperty("handlerCalls").EnumerateArray()
            .Where(call => call.GetProperty("species").GetInt32() == 24 && call.GetProperty("mode").GetInt32() == 1 &&
                call.GetProperty("handler").GetString() == "dispatch")
            .Select(call => call.GetProperty("handle").GetUInt16()).ToArray();
        if (handles.Length != 6) throw new InvalidDataException("C2 level-twenty fixture no longer has six species24 mode1 dispatches.");
        foreach (ushort handle in handles)
        {
            byte[] actor = initial[handle].ToArray();
            if (!EpisodeTwoCreatureMovementRules.TryRunSpecies24NoDueTurn(data, actor, image.Data(image.Segments[15]),
                    image.Data(image.Segments[17]), out bool active) || active ||
                !actor.AsSpan().SequenceEqual(expected[handle]))
                throw new InvalidDataException($"C2 level-twenty species24 no-due turn differs for actor {handle:x4}.");
        }
        if (ItemStore.Read32(data, 0x4fca) != ItemStore.Read32(Convert.FromHexString(result.GetProperty("dataSegment").GetString()!), 0x4fca))
            throw new InvalidDataException("C2 level-twenty species24 wake RNG differs from native.");
    }

    static Dictionary<ushort, byte[]> ReadRecords(JsonElement allocations) => allocations.EnumerateArray()
        .ToDictionary(entry => entry.GetProperty("handle").GetUInt16(),
            entry => Convert.FromHexString(entry.GetProperty("hex").GetString()!));

    static void VerifyStage(string name, byte[] data, ItemStore items, Dictionary<byte, byte[]> objects,
        Dictionary<byte, ushort> handles, uint random, JsonElement expected)
    {
        byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> expectedRecords = ReadRecords(expected.GetProperty("allocations"));
        Dictionary<ushort, byte[]> actualRecords = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach ((byte index, ushort handle) in handles) actualRecords[handle] = objects[index];
        ushort? differentHandle = expectedRecords.Keys.Concat(actualRecords.Keys).Distinct().Order()
            .Where(handle => !expectedRecords.TryGetValue(handle, out byte[]? expectedRecord) ||
                !actualRecords.TryGetValue(handle, out byte[]? actualRecord) ||
                !expectedRecord.AsSpan().SequenceEqual(actualRecord)).Select(handle => (ushort?)handle).FirstOrDefault();
        int dataDifference = FirstDifference(data, expectedData, 0x6000);
        if (dataDifference >= 0 || differentHandle is not null ||
            items.NextHandle != expected.GetProperty("nextHandle").GetUInt16() ||
            random != expected.GetProperty("random").GetUInt32())
            throw new InvalidDataException($"C2 level-twenty {name} stage differs: data offset {dataDifference:x4}, heap handle {differentHandle?.ToString("x4") ?? "match"}, allocator {items.NextHandle:x4}/{expected.GetProperty("nextHandle").GetUInt16():x4}, RNG {random:x8}/{expected.GetProperty("random").GetUInt32():x8}.");
    }

    static int FirstDifference(ReadOnlySpan<byte> actual, ReadOnlySpan<byte> expected, int length)
    {
        for (int index = 0; index < length; index++)
            if (actual[index] != expected[index]) return index;
        return -1;
    }
}
