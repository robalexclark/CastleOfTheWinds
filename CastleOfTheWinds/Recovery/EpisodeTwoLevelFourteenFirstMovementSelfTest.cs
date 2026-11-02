using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoLevelFourteenFirstMovementSelfTest
{
    public static void Run(NeImage[] games)
    {
        int exactMoves = 0, explicitRefusals = 0;
        JsonDocument first = ReadFixture("episode-2-level-fourteen-first-moves-oracle.json.gz",
            "6eddffbf10dc79e5d79c06b5da07c260b4a363e6dc29ab96c38d982ebdc32a72");
        using (first)
        {
            JsonElement root = first.RootElement;
            Require(root.GetProperty("nativeSourceSha256").GetString() == games[1].Sha256 &&
                root.GetProperty("sourceSha256").GetString() ==
                    "89fd9b4279fcab28baa6e61291b5843f587485c2c47198d38fb791ae13e9c9c3" &&
                root.GetProperty("actions").GetArrayLength() == 8,
                "C2 level-fourteen first-movement fixture targets another source or is incomplete.");
            foreach (JsonElement action in root.GetProperty("actions").EnumerateArray())
                Count(VerifyMove(games[1], root.GetProperty("source"), action));

            JsonDocument second = ReadFixture("episode-2-level-fourteen-second-moves-oracle.json.gz",
                "a7f9f112e7823dcdc829f6c427334005ff530343aa2ed6a3337311d170090d27");
            using (second)
            {
                JsonElement branches = second.RootElement.GetProperty("branches");
                Require(second.RootElement.GetProperty("nativeSourceSha256").GetString() == games[1].Sha256 &&
                    second.RootElement.GetProperty("sourceSha256").GetString() ==
                        "6eddffbf10dc79e5d79c06b5da07c260b4a363e6dc29ab96c38d982ebdc32a72" &&
                    branches.GetArrayLength() == 16,
                    "C2 level-fourteen second-movement fixture targets another source or is incomplete.");
                foreach (JsonElement branch in branches.EnumerateArray())
                {
                    JsonElement parent = root.GetProperty("actions").EnumerateArray().Single(action =>
                        action.GetProperty("action").GetInt32() == branch.GetProperty("firstAction").GetInt32());
                    Count(VerifyMove(games[1], parent.GetProperty("state"), branch));
                }

                JsonDocument third = ReadFixture("episode-2-level-fourteen-third-moves-oracle.json.gz",
                    "f4d0f92718f5881d8bc4d671f40d4c0a6482db0c6f821b39ecf066e8b79a8db4");
                using (third)
                {
                    JsonElement thirdBranches = third.RootElement.GetProperty("branches");
                    Require(third.RootElement.GetProperty("nativeSourceSha256").GetString() == games[1].Sha256 &&
                        third.RootElement.GetProperty("sourceSha256").GetString() ==
                            "a7f9f112e7823dcdc829f6c427334005ff530343aa2ed6a3337311d170090d27" &&
                        thirdBranches.GetArrayLength() == 32,
                        "C2 level-fourteen third-movement fixture targets another source or is incomplete.");
                    foreach (JsonElement branch in thirdBranches.EnumerateArray())
                    {
                        JsonElement parent = branches.EnumerateArray().Single(action =>
                            action.GetProperty("firstAction").GetInt32() == branch.GetProperty("firstAction").GetInt32() &&
                            action.GetProperty("action").GetInt32() == branch.GetProperty("secondAction").GetInt32());
                        Count(VerifyMove(games[1], parent.GetProperty("state"), branch));
                    }

                    JsonDocument fourth = ReadFixture("episode-2-level-fourteen-fourth-moves-oracle.json.gz",
                        "bb3b9739e32e5bf6befbbb25bca906ed240910eba8704955c08a6d0d8d426bdc");
                    using (fourth)
                    {
                        JsonElement fourthBranches = fourth.RootElement.GetProperty("branches");
                        Require(fourth.RootElement.GetProperty("nativeSourceSha256").GetString() == games[1].Sha256 &&
                            fourth.RootElement.GetProperty("sourceSha256").GetString() ==
                                "f4d0f92718f5881d8bc4d671f40d4c0a6482db0c6f821b39ecf066e8b79a8db4" &&
                            fourthBranches.GetArrayLength() == 56,
                            "C2 level-fourteen fourth-movement fixture targets another source or is incomplete.");
                        foreach (JsonElement branch in fourthBranches.EnumerateArray())
                        {
                            JsonElement parent = thirdBranches.EnumerateArray().Single(action =>
                                action.GetProperty("firstAction").GetInt32() == branch.GetProperty("firstAction").GetInt32() &&
                                action.GetProperty("secondAction").GetInt32() == branch.GetProperty("secondAction").GetInt32() &&
                                action.GetProperty("action").GetInt32() == branch.GetProperty("thirdAction").GetInt32());
                            Count(VerifyMove(games[1], parent.GetProperty("state"), branch));
                        }

                        JsonDocument fifth = ReadFixture("episode-2-level-fourteen-fifth-moves-oracle.json.gz",
                            "8cbbfcb866dcd17d70d04ed6b8a53958211e66211167a8a4ca9bbdc42fc0b8bb");
                        using (fifth)
                        {
                            JsonElement fifthBranches = fifth.RootElement.GetProperty("branches");
                            Require(fifth.RootElement.GetProperty("nativeSourceSha256").GetString() == games[1].Sha256 &&
                                fifth.RootElement.GetProperty("sourceSha256").GetString() ==
                                    "bb3b9739e32e5bf6befbbb25bca906ed240910eba8704955c08a6d0d8d426bdc" &&
                                fifthBranches.GetArrayLength() == 80,
                                "C2 level-fourteen fifth-movement fixture targets another source or is incomplete.");
                            foreach (JsonElement branch in fifthBranches.EnumerateArray())
                            {
                                JsonElement parent = fourthBranches.EnumerateArray().Single(action =>
                                    action.GetProperty("firstAction").GetInt32() == branch.GetProperty("firstAction").GetInt32() &&
                                    action.GetProperty("secondAction").GetInt32() == branch.GetProperty("secondAction").GetInt32() &&
                                    action.GetProperty("thirdAction").GetInt32() == branch.GetProperty("thirdAction").GetInt32() &&
                                    action.GetProperty("action").GetInt32() == branch.GetProperty("fourthAction").GetInt32());
                                Count(VerifyMove(games[1], parent.GetProperty("state"), branch));
                            }
                        }
                    }
                }
            }
        }
        JsonDocument currency = ReadFixture("episode-2-level-fourteen-thief-currency-oracle.json.gz",
            "c9b0c2f29472193d052cefd5438f862820f1a442076cf8e49960e1673e5b7bbb");
        using (currency)
        {
            JsonElement root = currency.RootElement;
            Require(root.GetProperty("nativeSourceSha256").GetString() == games[1].Sha256 &&
                root.GetProperty("sourceFixtureSha256").GetString() ==
                    "8cbbfcb866dcd17d70d04ed6b8a53958211e66211167a8a4ca9bbdc42fc0b8bb" &&
                root.GetProperty("trace").GetProperty("randomCalls").EnumerateArray().Any(call =>
                    call.GetProperty("species").ValueKind == JsonValueKind.Number &&
                    call.GetProperty("species").GetInt32() == 1 && call.GetProperty("bound").GetInt32() == 100) &&
                root.GetProperty("statusDelta").EnumerateArray().Any(call => call[1].GetString() == "Your purse feels lighter..."),
                "C2 level-fourteen Thief currency fixture is not the recorded success branch.");
            Count(VerifyMove(games[1], root.GetProperty("source"), root));
        }
        JsonDocument failedCurrency = ReadFixture("episode-2-level-fourteen-thief-failed-currency-oracle.json.gz",
            "35359925e98c7035522e2a67ab184b5e8addc364394cbfd5ddc552828d343988");
        using (failedCurrency)
        {
            JsonElement root = failedCurrency.RootElement;
            Require(root.GetProperty("nativeSourceSha256").GetString() == games[1].Sha256 &&
                root.GetProperty("sourceFixtureSha256").GetString() ==
                    "8cbbfcb866dcd17d70d04ed6b8a53958211e66211167a8a4ca9bbdc42fc0b8bb" &&
                root.GetProperty("trace").GetProperty("randomCalls").EnumerateArray().Any(call =>
                    call.GetProperty("species").ValueKind == JsonValueKind.Number &&
                    call.GetProperty("species").GetInt32() == 1 && call.GetProperty("bound").GetInt32() == 100) &&
                root.GetProperty("statusDelta").EnumerateArray().Any(call => call[1].GetString() == "You feel a tug on your purse"),
                "C2 level-fourteen Thief failed-currency fixture is not the recorded threshold-failure branch.");
            Count(VerifyMove(games[1], root.GetProperty("source"), root));
        }
        Console.WriteLine($"PASS C2 level-fourteen movement: {exactMoves} native outcomes match; {explicitRefusals} object/event/trap paths remain explicit refusals across five frontiers plus Thief currency success and failure.");

        void Count(bool matched)
        {
            if (matched) exactMoves++;
            else explicitRefusals++;
        }
    }

    static JsonDocument ReadFixture(string name, string hash)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra", name));
        byte[] bytes = File.ReadAllBytes(path);
        if (Convert.ToHexStringLower(SHA256.HashData(bytes)) != hash)
            throw new InvalidDataException($"C2 {name} fixture bytes changed.");
        return JsonDocument.Parse(new GZipStream(new MemoryStream(bytes), CompressionMode.Decompress));
    }

    static bool VerifyMove(NeImage image, JsonElement source, JsonElement action)
    {
        byte[] data = Convert.FromHexString(source.GetProperty("dataSegment").GetString()!);
        Dictionary<ushort, byte[]> records = ReadRecords(source.GetProperty("allocations"));
        var objects = new Dictionary<byte, byte[]>();
        var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index <= byte.MaxValue; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4a66 + index * 2);
            if (handle == 0) continue;
            objects.Add((byte)index, records[handle]);
            handles.Add((byte)index, handle);
        }
        var world = new RecoveredEpisodeTwoStartWorld(
            new RecoveredEpisodeTwoNewPlayer(data, ItemStore.Word(data, 0x4ef0), records),
            (short)ItemStore.Word(data, 0x0388), (short)ItemStore.Word(data, 0x038a),
            new(data[0x4e23], data[0x4e22]), objects, handles);
        var session = new EpisodeTwoStartSession(image, world, importedPartOne: false,
            showPartOneStory: false, movementAllowed: true,
            generatedFloorNextHandle: source.GetProperty("nextHandle").GetUInt16());
        byte[] originalData = data.ToArray();
        Dictionary<ushort, byte[]> originalRecords = records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        ushort originalNextHandle = session.GeneratedFloorNextHandle ?? throw new InvalidDataException("C2 level-fourteen allocator cursor is missing.");
        JsonElement expected = action.GetProperty("state");
        byte[] expectedData = Convert.FromHexString(expected.GetProperty("dataSegment").GetString()!);
        bool nativeMoved = expectedData[0x4e22] != data[0x4e22] || expectedData[0x4e23] != data[0x4e23];
        EpisodeTwoMoveResult actual;
        try { actual = session.Move(action.GetProperty("action").GetUInt16()); }
        catch (NotSupportedException exception) when (
            exception.Message == "C2 generated-floor movement through objects, events or traps is not recovered.")
        {
            if (!session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(originalData.AsSpan(0, 0x6000)) ||
                !SameRecords(session.World.Player.Items, originalRecords) ||
                session.GeneratedFloorNextHandle != originalNextHandle)
                throw new InvalidDataException("C2 level-fourteen explicit refusal mutated the player or world heap.");
            return false;
        }
        Dictionary<ushort, byte[]> expectedRecords = ReadRecords(expected.GetProperty("allocations"));
        string expectedMessage = string.Join("\n", action.GetProperty("statusDelta").EnumerateArray()
            .Select(call => call[1].GetString()).Where(message => message is not null));
        if (actual.Moved != nativeMoved ||
            (actual.Message ?? "") != expectedMessage ||
            !session.World.Player.Data.AsSpan(0, 0x6000).SequenceEqual(expectedData.AsSpan(0, 0x6000)) ||
            !SameRecords(session.World.Player.Items, expectedRecords) ||
            session.GeneratedFloorNextHandle != expected.GetProperty("nextHandle").GetUInt16())
        {
            int offset = Enumerable.Range(0, 0x6000).FirstOrDefault(i => session.World.Player.Data[i] != expectedData[i], -1);
            string recordDelta = string.Join(",", expectedRecords.Where(pair =>
                !session.World.Player.Items.TryGetValue(pair.Key, out byte[]? value) || !value.AsSpan().SequenceEqual(pair.Value))
                .Take(3).Select(pair => $"{pair.Key:X4}"));
            throw new InvalidDataException($"C2 level-fourteen action {action.GetProperty("action").GetUInt16()} differs from native: moved {actual.Moved}/{nativeMoved}, message '{actual.Message}'/'{expectedMessage}', data offset 0x{offset:X4}, records {SameRecords(session.World.Player.Items, expectedRecords)} [{recordDelta}], allocator {session.GeneratedFloorNextHandle:X4}/{expected.GetProperty("nextHandle").GetUInt16():X4}.");
        }
        return true;
    }

    static Dictionary<ushort, byte[]> ReadRecords(JsonElement allocations) => allocations.EnumerateArray()
        .ToDictionary(item => item.GetProperty("handle").GetUInt16(),
            item => Convert.FromHexString(item.GetProperty("hex").GetString()!));

    static bool SameRecords(IReadOnlyDictionary<ushort, byte[]> actual, Dictionary<ushort, byte[]> expected) =>
        actual.Count == expected.Count && expected.All(pair => actual.TryGetValue(pair.Key, out byte[]? value) &&
            value.AsSpan().SequenceEqual(pair.Value));

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }
}
