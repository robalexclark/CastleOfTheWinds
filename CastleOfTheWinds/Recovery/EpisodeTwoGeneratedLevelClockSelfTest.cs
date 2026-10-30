using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

internal static class EpisodeTwoGeneratedLevelClockSelfTest
{
    const string FixtureHash = "38c08cfb6d6fec5962bd3f6dbf8da164d4d257bcc9e20d998016d5bbf077a8ec";
    const string ResultHash = "822b03e817fdd5666d961b3e3a380825979c9f04e9d13f98d57953e1a70db4a3";
    static readonly string[] ConstructorHashes =
    [
        "98308c760917a3bb0d0018cccc18d1d4ba6809285999193c9594b0e6c621dc7a",
        "ed019f404a42a5e0aacfb02252be4ce767dfda86f75d29a6d9f2b84062700f90",
        "92a0d463a8f54ae7abde9c95a30272f860159c8ca59163aed3ae3e4ceb73efc6"
    ];

    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-clock-oracle.json.gz"));
        byte[] compressed = File.ReadAllBytes(path);
        Require(Convert.ToHexStringLower(SHA256.HashData(compressed)) == FixtureHash,
            "C2 generated-level clock fixture bytes changed.");
        using var stream = new MemoryStream(compressed);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        Require(games[1].Sha256 == root.GetProperty("sourceSha256").GetString() &&
                root.GetProperty("resultSha256").GetString() == ResultHash &&
                root.GetProperty("cases").GetArrayLength() == 6,
            "C2 generated-level clock fixture identity or case count changed.");
        JsonElement slice = root.GetProperty("instructionSlice");
        byte[] nativeCode = games[1].Data(games[1].Segments[slice.GetProperty("segmentIndex").GetInt32()]);
        int codeOffset = slice.GetProperty("offset").GetInt32(), codeLength = slice.GetProperty("length").GetInt32();
        Require(Convert.ToHexStringLower(SHA256.HashData(nativeCode.AsSpan(codeOffset, codeLength))) ==
                slice.GetProperty("sha256").GetString(), "C2 native scheduler instructions changed.");

        int count = 0, matched = 0, refused = 0;
        foreach (JsonElement trace in root.GetProperty("cases").EnumerateArray())
        {
            int level = trace.GetProperty("level").GetInt32(), elapsed = trace.GetProperty("elapsed").GetInt32();
            string constructorName = level switch
            {
                3 => "episode-2-generated-level-generator-oracle.json.gz",
                4 => "episode-2-generated-level-generator-level4-oracle.json.gz",
                5 => "episode-2-generated-level-generator-level5-oracle.json.gz",
                _ => throw new InvalidDataException("C2 generated-level clock fixture targets an unsupported dungeon depth.")
            };
            string constructorPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
                "CastleOfTheWinds/evidence/ghidra", constructorName));
            using var constructorFile = File.OpenRead(constructorPath);
            using var constructorGzip = new GZipStream(constructorFile, CompressionMode.Decompress);
            using var constructor = JsonDocument.Parse(constructorGzip);
            JsonElement captured = constructor.RootElement;
            Require(captured.TryGetProperty("resultSha256", out JsonElement constructorResult) &&
                    trace.TryGetProperty("constructorResultSha256", out JsonElement traceResult) &&
                    trace.TryGetProperty("constructorFixtureSha256", out JsonElement constructorFixtureHash) &&
                    captured.TryGetProperty("setup", out JsonElement setup) && setup.TryGetProperty("level", out JsonElement constructorLevel) &&
                    constructorResult.GetString() == traceResult.GetString() &&
                    traceResult.GetString() == ConstructorHashes[level - 3] &&
                    Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(constructorPath))) ==
                    constructorFixtureHash.GetString() && constructorLevel.GetInt32() == level,
                $"C2 generated-level {level} clock fixture constructor changed.");

            byte[] data = Convert.FromHexString(captured.GetProperty("dataSegment").GetString()!);
            Dictionary<ushort, byte[]> records = ReadAllocations(captured.GetProperty("allocations"));
            ushort listHandle = ItemStore.Word(data, 0x4FD2);
            Require(records.TryGetValue(listHandle, out byte[]? list) && list.Length >= 4,
                $"C2 generated-level {level} clock fixture has no scheduler roster.");
            ushort actorCount = ItemStore.Word(list!, 0), capacity = ItemStore.Word(list!, 2);
            Require(actorCount <= capacity && list!.Length >= 4 + actorCount * 2,
                $"C2 generated-level {level} clock fixture scheduler roster is truncated.");
            Dictionary<ushort, byte[]> candidateRecords = records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            var actors = new byte[actorCount][];
            for (int index = 0; index < actorCount; index++)
            {
                ushort handle = ItemStore.Word(list, 4 + index * 2);
                Require(candidateRecords.TryGetValue(handle, out byte[]? actor), "C2 scheduler roster references an absent actor.");
                actors[index] = actor!;
            }

            byte[] candidateData = data.ToArray();
            EpisodeTwoPlayerMovementRules.AdvanceCalendar(candidateData, checked((ushort)elapsed));
            bool supported = EpisodeTwoLevelTwoRecovery.TryRunClockOnlyDefaultActors(games[1], candidateData, actors,
                allowActiveDefault: true);
            byte[] expectedData = Convert.FromHexString(trace.GetProperty("dataSegment").GetString()!);
            uint initialClock = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x3D0A));
            uint nativeClock = BinaryPrimitives.ReadUInt32LittleEndian(expectedData.AsSpan(0x3D0A));
            Require(nativeClock == initialClock + (uint)elapsed,
                $"C2 generated-level {level} native clock did not advance by {elapsed} ticks.");
            if (supported)
            {
                Require(candidateData.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)),
                    $"C2 generated-level {level} {elapsed}-tick supported clock data differs from native.");
                CompareRecords(candidateRecords, trace.GetProperty("allocations"), level, elapsed);
                matched++;
            }
            else refused++;
            if (elapsed == 50) RunGeneratedUnequip(games[1], captured, expectedData,
                trace.GetProperty("allocations"), trace.GetProperty("statusCalls"), level);
            else RunGeneratedEquip(games[1], captured, expectedData,
                trace.GetProperty("allocations"), trace.GetProperty("statusCalls"), level);
            count++;
        }
        Require(count == 6, "C2 generated-level clock fixture did not cover levels3/4/5 at both equipment costs.");
        Require(matched > 0 && refused > 0, "C2 generated-level clock fixture lost its supported or guarded active-turn cases.");
        Console.WriteLine($"PASS C2 generated-level calendar/scheduler: default-only path matches {matched} and refuses {refused} active-turn cases; generated-floor Equip/Unequip API matches all six native time, map, actor and message traces.");
    }

    static void RunGeneratedUnequip(NeImage image, JsonElement constructor, byte[] expectedClockData,
        JsonElement expectedAllocations, JsonElement expectedStatusCalls, int level)
    {
        RecoveredEpisodeTwoStartWorld world = EpisodeTwoFloorPickupSelfTest.RestoreWorld(constructor);
        var items = new ItemStore(world, image);
        ushort handle = items.Allocate(TestWeapon());
        Require(items.InsertPlayer(2, handle), "C2 generated-level test weapon did not fit the equipped slot.");
        world = world with { Player = world.Player with { Items = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value) } };
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoItemUseResult result = session.Unequip(2);
        var resultItems = new ItemStore(session.World, image);
        ushort bag = resultItems.PlayerSlot(13);
        Require(resultItems.PlayerSlot(2) == 0 && resultItems.Contents(bag).Contains(handle),
            $"C2 level{level} native-backed 50-tick unequip did not move the weapon into the bag.");
        CompareActorMessages(result.Messages, expectedStatusCalls, level, 50);
        CompareGeneratedClockResult(session.World, resultItems, expectedClockData, expectedAllocations, level, 50);
    }

    static void RunGeneratedEquip(NeImage image, JsonElement constructor, byte[] expectedClockData,
        JsonElement expectedAllocations, JsonElement expectedStatusCalls, int level)
    {
        RecoveredEpisodeTwoStartWorld world = EpisodeTwoFloorPickupSelfTest.RestoreWorld(constructor);
        var items = new ItemStore(world, image);
        ushort handle = items.Allocate(TestWeapon());
        Require(items.Append(items.PlayerSlot(13), handle), "C2 generated-level test weapon did not fit the bag.");
        world = world with { Player = world.Player with { Items = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value) } };
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false, showPartOneStory: false);
        EpisodeTwoItemUseResult result = session.Equip(handle);
        var resultItems = new ItemStore(session.World, image);
        Require(resultItems.PlayerSlot(2) == handle && !resultItems.Contents(resultItems.PlayerSlot(13)).Contains(handle),
            $"C2 level{level} native-backed 100-tick equip did not place the weapon in slot2.");
        CompareActorMessages(result.Messages, expectedStatusCalls, level, 100);
        CompareGeneratedClockResult(session.World, resultItems, expectedClockData, expectedAllocations, level, 100);
    }

    static byte[] TestWeapon()
    {
        byte[] weapon = new byte[42];
        weapon[0] = 6; weapon[8] = 3; weapon[9] = 1; weapon[10] = 3;
        return weapon;
    }

    static void CompareActorMessages(string[] messages, JsonElement expectedStatusCalls, int level, int elapsed)
    {
        string[] actual = messages.Skip(1).ToArray();
        string[] expected = expectedStatusCalls.EnumerateArray().Select(call => call[1].GetString()!).ToArray();
        Require(actual.SequenceEqual(expected), $"C2 generated-level {level} {elapsed}-tick equipment actor messages differ.");
    }

    static void CompareGeneratedClockResult(RecoveredEpisodeTwoStartWorld world, ItemStore items,
        byte[] expectedClockData, JsonElement expectedAllocations, int level, int elapsed)
    {
        byte[] resultData = world.Player.Data;
        Require(resultData.AsSpan(0x0CF2, 0x3000).SequenceEqual(expectedClockData.AsSpan(0x0CF2, 0x3000)) &&
                BinaryPrimitives.ReadUInt32LittleEndian(resultData.AsSpan(0x3D0A)) ==
                BinaryPrimitives.ReadUInt32LittleEndian(expectedClockData.AsSpan(0x3D0A)),
            $"C2 level{level} {elapsed}-tick equipment action did not reproduce the native map and clock state.");
        ushort scheduler = ItemStore.Word(resultData, 0x4FD2);
        byte[] roster = items.Record(scheduler);
        ushort actors = ItemStore.Word(roster, 0);
        for (int index = 0; index < actors; index++)
        {
            ushort actorHandle = ItemStore.Word(roster, 4 + index * 2);
            JsonElement expected = expectedAllocations.EnumerateArray().Single(entry =>
                entry.GetProperty("handle").GetUInt16() == actorHandle);
            Require(items.Record(actorHandle).AsSpan().SequenceEqual(
                    Convert.FromHexString(expected.GetProperty("hex").GetString()!)),
                $"C2 level{level} {elapsed}-tick equipment actor {actorHandle:x4} differs from native scheduler output.");
        }
    }

    static Dictionary<ushort, byte[]> ReadAllocations(JsonElement values) => values.EnumerateArray().ToDictionary(
        entry => entry.GetProperty("handle").GetUInt16(), entry => Convert.FromHexString(entry.GetProperty("hex").GetString()!));

    static void CompareRecords(Dictionary<ushort, byte[]> actual, JsonElement expected, int level, int elapsed)
    {
        Require(actual.Count == expected.GetArrayLength(), $"C2 generated-level {level} {elapsed}-tick heap count differs.");
        foreach (JsonElement entry in expected.EnumerateArray())
        {
            ushort handle = entry.GetProperty("handle").GetUInt16();
            byte[] raw = Convert.FromHexString(entry.GetProperty("hex").GetString()!);
            Require(actual.TryGetValue(handle, out byte[]? value) && value.AsSpan().SequenceEqual(raw),
                $"C2 generated-level {level} {elapsed}-tick actor/item record {handle:x4} differs from native.");
        }
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }
}
