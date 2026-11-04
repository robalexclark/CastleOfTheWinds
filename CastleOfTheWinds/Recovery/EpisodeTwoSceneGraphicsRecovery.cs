using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoSceneGraphicsRecovery
{
    const string FixtureName = "CastleOfTheWinds.EpisodeTwoSceneOracle.gz";
    const string LevelOneFixtureName = "CastleOfTheWinds.EpisodeTwoLevelOneSceneOracle.gz";
    const string LevelTwoFixtureName = "CastleOfTheWinds.EpisodeTwoLevelTwoSceneOracle.gz";
    const string GeneratedFixtureName = "CastleOfTheWinds.EpisodeTwoGeneratedSceneOracle.gz";
    const string PostApplicationSaveMapHash = "ddd60b9804138761e60c667b0e987019c848915a3f6319c51a91f653db936bf9";
    const string PostApplicationSaveOperationsHash = "3299477f8e643ac36d7788b768ac8e8e91a194b2e6e4a458ff695dbcfdfdb025";
    const string ColdApplicationSaveMapHash = "e1ab12123e614abee4e4959755e692b40c12d6c93b4c2b19db4900582216487d";
    const string ColdApplicationSaveOperationsHash = "483aaa861f05edfe68a38c31d5436a9aab1887563934a57e9497cfe45b2bb0c4";
    const string LevelZeroReturnResultHash = "475ba2242f520364f15b136f47b6d7f7ae25455145d4708071e586db52b62ec5";
    const string LevelTwoMovementHash = "6ad46f707b20d22c8c24956760a7a8de6f287f80662caedc5a0e2b94047e9f9c";
    const string LevelTwoEncounterHash = "e00d13e6f21c98dc08cb0d20bd2bf4e5bf9cafc6b23de4ad121b78a3fb59ed42";
    const string LevelTwoPostMeleeHash = "6e41970c1b031d64c5919f1eafb8cef09309b9f457e151ef714830e458075ad1";
    const string LevelTwoPostMeleeWestwardHash = "11b5ba200b02eb18cadb8aefb2ac57bf791ae8fd7a24da0de5b4b1b12ecea370";
    const string LevelTwoPostMeleeWestwardApproachHash = "7754e879607f98c9268c76083c999e4643f70895f94ac372651f9d6bc303143c";
    const string LevelTwoPostMeleeWestwardCombatHash = "b19fa422f4e8b37960f3031944ebed8d841823ba0ef99daeb70888161881847f";
    const string LevelTwoPostMeleeWestwardRepeatHash = "64db9bcd4be0dc1cf3061147ab2a25bd47310a0b4ec0ef71ee61af8c2a7cfe76";
    const string LevelTwoPostMeleeWestwardDueHash = "af963a3eb869b44275629354cb59b90fb1e53d5863ad91c524e50856fd0240d2";
    const string LevelTwoPostMeleeWestwardNextHash = "a365c4fb9ae0811e77b1acdd3b96f768f31a5faa84759e037b0ef18027e2b980";
    const string LevelTwoPostMeleeWestwardLethalHash = "e2fbbb29b893f923a60e1cb057f465ab5fba9e0c0e2b1336b9f3e9f6d3abc191";
    const string LevelTwoEastRoomHash = "03c86745c9da7ac3d24fb6f90a68c93a216ef68cb70c5f84f4df77d359d5b5d1";
    const string LevelTwoWestNorthHash = "657315d90c29f255bd559ccd16107b274a46564a8b15e0b6458ebac069ee087c";
    const string LevelTwoWestOgreHash = "658a0e69ec0cc2886bac1dbca6dcfc35b369b28de17de0bdaa538f2ca6af1c4e";
    const string LevelTwoSceneHash = "bb922cce9e082c08c9d512b1ad3f4d34e8716419187634d3965a5deba5c92617";
    const string LevelOneRepeatDescentResultHash = "6cf5272a6223f70df7b54cb6bb1c06aac023413c857e42899d3426852f9057e1";
    const string LevelOneSecondReturnResultHash = "d47413e18caa3d2e9717c82e630d86717e161b3955c9e62a764bd5ee3346fe13";
    const string LevelOneThirdDescentResultHash = "050f691cb1aa059e9d1e7c599a6fdb164bc2aa50167fd0363465274b91194017";
    const string LevelOneThirdReturnResultHash = "17abb721282744bb969b30e98f29b449b235f79d5ab94a6334c2b507785b315e";
    const string LevelOneFourthDescentResultHash = "0a45ad0532e1e129b41aaf10892d46731ba33e3a23dc2793b0bbcf49e2f78f06";
    const string LevelOneFourthReturnResultHash = "e607d2bdec5cb2caa6b91e64e4663b4b848a3eb1acba564e949fe2276d5860df";

    public static RecoveredSceneGraphics Read(NeImage image, RecoveredEpisodeTwoStartWorld world)
    {
        byte[] data = world.Player.Data;
        ushort level = Word(data, 0x96);
        if (level > 5)
            throw new NotSupportedException("Episode Two scene rendering is recovered only for fixed levels zero and one, captured level-two states, and 479 captured generated-floor states.");
        bool generated = level is >= 3 and <= 5;
        using JsonDocument fixture = generated ? ReadGeneratedFixture(image) : ReadFixture(image, level);
        JsonElement root = fixture.RootElement;
        int width = level == 0 ? 48 : level == 1 ? 64 : level == 2 ? 25 : 0;
        int height = level == 0 ? 48 : level == 1 ? 40 : level == 2 ? 25 : 0;
        string mapHash = Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000)));
        JsonElement paint = root;
        JsonElement expectedObjects = generated ? default : root.GetProperty("objects");
        if (generated)
        {
            string creatureHash = GeneratedCreatureRecordsHash(world);
            paint = root.GetProperty("frames").EnumerateArray().FirstOrDefault(frame =>
                frame.GetProperty("level").GetInt32() == level &&
                frame.GetProperty("mapSha256").GetString() == mapHash &&
                frame.GetProperty("creatureRecordsSha256").GetString() == creatureHash &&
                frame.GetProperty("sourceObjectsSha256").GetString() == GeneratedMapObjectsHash(world) &&
                frame.GetProperty("gameDataSha256").GetString() == Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0x6000))) &&
                frame.GetProperty("playerPosition")[0].GetByte() == data[0x4E23] &&
                frame.GetProperty("playerPosition")[1].GetByte() == data[0x4E22]);
            if (paint.ValueKind == JsonValueKind.Undefined)
                throw new NotSupportedException("Episode Two generated-floor scene rendering is recovered only for the 479 captured level-three, level-four, and level-five states.");
            ValidateGeneratedOperations(paint);
            JsonElement dimensions = paint.GetProperty("dimensions");
            width = dimensions[0].GetInt32();
            height = dimensions[1].GetInt32();
            expectedObjects = paint.GetProperty("objects");
        }
        else if (level == 2)
        {
            string creatureHash = CreatureRecordsHash(world, data);
            paint = root.GetProperty("frames").EnumerateArray()
                .FirstOrDefault(frame => frame.GetProperty("mapSha256").GetString() == mapHash &&
                    frame.GetProperty("creatureRecordsSha256").GetString() == creatureHash);
            if (paint.ValueKind == JsonValueKind.Undefined)
            {
                JsonElement unmodeled = root.GetProperty("unmodeledFrames").EnumerateArray()
                    .FirstOrDefault(frame => frame.GetProperty("mapSha256").GetString() == mapHash &&
                        frame.GetProperty("creatureRecordsSha256").GetString() == creatureHash);
                if (unmodeled.ValueKind != JsonValueKind.Undefined)
                    throw new NotSupportedException(unmodeled.GetProperty("refusal").GetString());
                throw new NotSupportedException("Episode Two level-two scene rendering is recovered only for captured corridor, hallway, east-room-to-west-hallway, north-and-east west-room, and lethal Huge Ogre route states.");
            }
        }
        else if (mapHash != root.GetProperty("mapSha256").GetString())
        {
            if (level == 0 && root.TryGetProperty("postApplicationSaveLevelZero", out JsonElement postSave) &&
                postSave.GetProperty("mapSha256").GetString() == mapHash &&
                postSave.GetProperty("mapSha256").GetString() == PostApplicationSaveMapHash &&
                postSave.GetProperty("simpleOperationSha256").GetString() == PostApplicationSaveOperationsHash &&
                postSave.GetProperty("operationCount").GetInt32() == 1340)
            {
                paint = postSave;
                expectedObjects = postSave.GetProperty("objects");
                ValidateOperations(paint);
            }
            else if (level == 0 && root.TryGetProperty("postApplicationSaveColdStartLevelZero", out JsonElement coldSave) &&
                coldSave.GetProperty("loadResultSha256").GetString() == "984eff7520071c30e525340775d84a25499207a5edc672ac6510d1302a3a7f67" &&
                coldSave.GetProperty("mapSha256").GetString() == mapHash && mapHash == ColdApplicationSaveMapHash &&
                coldSave.GetProperty("simpleOperationSha256").GetString() == ColdApplicationSaveOperationsHash &&
                coldSave.GetProperty("operationCount").GetInt32() == 1341 && coldSave.GetProperty("objects").GetArrayLength() == 66)
            {
                paint = coldSave;
                expectedObjects = coldSave.GetProperty("objects");
                ValidateOperations(paint);
            }
            else if (level == 0 && root.TryGetProperty("returnedLevelZero", out JsonElement returned) &&
                returned.GetProperty("returnResultSha256").GetString() == LevelZeroReturnResultHash &&
                returned.GetProperty("mapSha256").GetString() == mapHash)
            {
                paint = returned;
                expectedObjects = returned.GetProperty("objects");
                ValidateOperations(paint);
            }
            else if (level == 0 && root.TryGetProperty("repeatedReturnLevelZero", out JsonElement repeatedReturn) &&
                repeatedReturn.GetProperty("returnResultSha256").GetString() == LevelOneSecondReturnResultHash &&
                repeatedReturn.GetProperty("mapSha256").GetString() == mapHash)
            {
                paint = repeatedReturn;
                expectedObjects = repeatedReturn.GetProperty("objects");
                ValidateOperations(paint);
            }
            else if (level == 0 && root.TryGetProperty("thirdReturnedLevelZero", out JsonElement thirdReturn) &&
                thirdReturn.GetProperty("returnResultSha256").GetString() == LevelOneThirdReturnResultHash &&
                thirdReturn.GetProperty("mapSha256").GetString() == mapHash)
            {
                paint = thirdReturn;
                expectedObjects = thirdReturn.GetProperty("objects");
                ValidateOperations(paint);
            }
            else if (level == 0 && root.TryGetProperty("fourthReturnedLevelZero", out JsonElement fourthReturn) &&
                fourthReturn.GetProperty("returnResultSha256").GetString() == LevelOneFourthReturnResultHash &&
                fourthReturn.GetProperty("mapSha256").GetString() == mapHash)
            {
                paint = fourthReturn;
                expectedObjects = fourthReturn.GetProperty("objects");
                ValidateOperations(paint);
            }
            else if (level == 1 && root.TryGetProperty("reenteredLevelOne", out JsonElement reentered) &&
                reentered.GetProperty("returnResultSha256").GetString() == LevelOneRepeatDescentResultHash &&
                reentered.GetProperty("mapSha256").GetString() == mapHash)
            {
                paint = reentered;
                expectedObjects = reentered.GetProperty("objects");
                ValidateOperations(paint);
            }
            else if (level == 1 && root.TryGetProperty("thirdDescentLevelOne", out JsonElement thirdDescent) &&
                thirdDescent.GetProperty("returnResultSha256").GetString() == LevelOneThirdDescentResultHash &&
                thirdDescent.GetProperty("mapSha256").GetString() == mapHash)
            {
                paint = thirdDescent;
                expectedObjects = thirdDescent.GetProperty("objects");
                ValidateOperations(paint);
            }
            else if (level == 1 && root.TryGetProperty("fourthDescentLevelOne", out JsonElement fourthDescent) &&
                fourthDescent.GetProperty("returnResultSha256").GetString() == LevelOneFourthDescentResultHash &&
                fourthDescent.GetProperty("mapSha256").GetString() == mapHash)
            {
                paint = fourthDescent;
                expectedObjects = fourthDescent.GetProperty("objects");
                ValidateOperations(paint);
            }
            else
                throw new NotSupportedException($"Episode Two level{level} scene rendering requires its unchanged native map.");
        }
        if (world.Width != width || world.Height != height)
            throw new NotSupportedException($"Episode Two level{level} scene dimensions differ from the captured native map.");
        SceneCell[] cells = new SceneCell[world.Width * world.Height];
        List<SceneObject> objects = [];
        Dictionary<byte, byte[]> generatedObjects = generated
            ? expectedObjects.EnumerateArray().ToDictionary(item => item.GetProperty("index").GetByte(),
                item => Convert.FromHexString(item.GetProperty("recordHex").GetString()!))
            : [];
        if (!generated) RequireObjects(world, expectedObjects);
        for (int y = 0; y < world.Height; y++)
            for (int x = 0; x < world.Width; x++)
            {
                int offset = 0x0CF2 + (y * 64 + x) * 3;
                var cell = cells[y * world.Width + x] = new(data[offset], data[offset + 1], data[offset + 2]);
                if (cell.ObjectIndex != 0)
                {
                    byte[]? state = generatedObjects.GetValueOrDefault(cell.ObjectIndex);
                    if (state is null && !world.MapObjects.TryGetValue(cell.ObjectIndex, out state))
                        throw new InvalidDataException($"Episode Two map object {cell.ObjectIndex} is missing.");
                    objects.Add(new(cell.ObjectIndex, new((short)x, (short)y), state!.ToArray()));
                }
            }

        List<SceneDraw> operations = [];
        ushort playerIcon = checked((ushort)(0x144 - (data[0x4E28] == 0 ? 1 : 0)));
        foreach (JsonElement entry in paint.GetProperty("operations").EnumerateArray())
        {
            SceneDraw draw = ReadOperation(entry);
            if (draw.Kind == 2 && draw.ResourceId is 0x143 or 0x144) continue;
            operations.Add(draw);
        }
        if ((data[0x4E20] & 1) == 0)
        {
            int x = data[0x4E23], y = data[0x4E22];
            if (x >= world.Width || y >= world.Height) throw new NotSupportedException("Episode Two player is outside the recovered full-map view.");
            operations.Add(new(2, playerIcon, checked((short)(x * 32)), checked((short)(y * 32)), 32, 32));
        }

        Dictionary<ushort, SceneBrush> brushes = [];
        foreach (JsonElement item in paint.GetProperty("brushes").EnumerateArray())
        {
            ushort id = checked((ushort)item.GetProperty("id").GetInt32());
            string kind = item.GetProperty("kind").GetString()!;
            if (kind == "pen") continue;
            if (kind == "color") brushes.Add(id, new(id, Color(item.GetProperty("value").GetInt32()), null));
            else if (kind == "bitmap") brushes.Add(id, new(id, null, checked((ushort)item.GetProperty("value").GetInt32())));
            else throw new InvalidDataException($"Unknown Episode Two brush kind {kind}.");
        }
        foreach (SceneDraw draw in operations.Where(draw => draw.Kind == 1))
            if (!brushes.ContainsKey(draw.ResourceId)) throw new InvalidDataException($"Episode Two scene brush {draw.ResourceId} is missing.");

        List<SceneAsset> assets = [];
        foreach (SceneBrush brush in brushes.Values)
            if (brush.BitmapResourceId is ushort bitmap)
                assets.Add(new(1, brush.Id, ResourceIndex(image, "bitmap", bitmap)));
        foreach (var key in operations.Where(draw => draw.Kind is 2 or 3).Select(draw => (draw.Kind, draw.ResourceId)).Distinct())
            assets.Add(new(key.Kind, key.ResourceId, key.Kind == 2
                ? IconResourceIndex(image, key.ResourceId)
                : ResourceIndex(image, "bitmap", key.ResourceId)));

        string[] limitations = level switch
        {
            0 => ["Native C2 level-zero startup, stair-return and captured post-application-save-reload paint operations at zero scroll and normal color; player position is updated from native session state.",
                  "The 48 by 48 full-map viewport is synthetic. Original window sizing, scrolling, Windows GDI pixels and browser equivalence remain unrecovered."],
            1 => ["Native C2 level-one paint operations at zero scroll and normal color; player position is updated from native session state.",
                  "The 64 by 40 full-map viewport is synthetic. Original window sizing, scrolling, Windows GDI pixels and browser equivalence remain unrecovered."],
            2 => ["Native C2 level-two paint operations cover captured corridor, hallway, Huge Ogre routes and the seeded east-room route through Carrion Creeper's wake, first due attack, cooldown, six due pursuit moves, captured west/south/east continuation, three northward steps, north-wall stop, east-room return, south exit, 20 westward moves, species19's wake, and three north/east west-room steps at zero scroll and normal color; the player icon uses live session position.",
                  "The west-facing Carrion Creeper's compatible-bitmap sequences are normalized from the captured 1088:08fa SRCCOPY parameters as horizontal reflections, preserving whether terrain icon33 is drawn; original Windows bitmap pixels remain unverified.",
                  "The 25 by 25 full-map viewport is synthetic. Other level-two maps, original window sizing, scrolling, Windows GDI pixels and browser equivalence remain unrecovered."],
            _ => ["Native C2 1088:03e0 paint operations cover only exact captured generated-floor states for this level. Other seeds, maps, actor states and positions remain explicitly unsupported.",
                  "The full-map viewport is synthetic; original window sizing, scrolling, Windows GDI pixels and browser equivalence remain unrecovered."]
        };
        var scene = new RecoveredOpeningScene(world.Width, world.Height, new(data[0x4E23], data[0x4E22]), cells, objects, limitations);
        return new(scene, operations, assets, brushes.Values.OrderBy(brush => brush.Id).ToArray(), limitations);
    }

    static JsonDocument ReadFixture(NeImage image, ushort level)
    {
        string fixtureName = level switch
        {
            0 => FixtureName,
            1 => LevelOneFixtureName,
            2 => LevelTwoFixtureName,
            _ => throw new ArgumentOutOfRangeException(nameof(level))
        };
        using Stream resource = typeof(EpisodeTwoSceneGraphicsRecovery).Assembly.GetManifestResourceStream(fixtureName)
            ?? throw new InvalidDataException("The recovered Episode Two scene fixture is missing.");
        using GZipStream gzip = new(resource, CompressionMode.Decompress);
        JsonDocument fixture = JsonDocument.Parse(gzip);
        JsonElement root = fixture.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256)
            throw new InvalidDataException("Episode Two scene fixture belongs to a different executable.");
        if (level == 2)
        {
            JsonElement frames = root.GetProperty("frames");
            if (root.GetProperty("levelTwoEntryResultSha256").GetString() != "7ca6de5d4bd905380915318a15561f9f34e1fd9bdcf6ae5c6d2724e6d3e77b11" ||
                root.GetProperty("movementResultSha256").GetString() != LevelTwoMovementHash ||
                root.GetProperty("encounterResultSha256").GetString() != LevelTwoEncounterHash ||
                root.GetProperty("postMeleeResultSha256").GetString() != LevelTwoPostMeleeHash ||
                root.GetProperty("postMeleeWestwardResultSha256").GetString() != LevelTwoPostMeleeWestwardHash ||
                root.GetProperty("postMeleeWestwardApproachResultSha256").GetString() != LevelTwoPostMeleeWestwardApproachHash ||
                root.GetProperty("postMeleeWestwardCombatResultSha256").GetString() != LevelTwoPostMeleeWestwardCombatHash ||
                root.GetProperty("postMeleeWestwardRepeatResultSha256").GetString() != LevelTwoPostMeleeWestwardRepeatHash ||
                root.GetProperty("postMeleeWestwardDueResultSha256").GetString() != LevelTwoPostMeleeWestwardDueHash ||
                root.GetProperty("postMeleeWestwardNextResultSha256").GetString() != LevelTwoPostMeleeWestwardNextHash ||
                root.GetProperty("postMeleeWestwardLethalResultSha256").GetString() != LevelTwoPostMeleeWestwardLethalHash ||
                root.GetProperty("eastRoomResultSha256").GetString() != LevelTwoEastRoomHash ||
                root.GetProperty("westOgreResultSha256").GetString() != LevelTwoWestOgreHash ||
                root.GetProperty("westNorthResultSha256").GetString() != LevelTwoWestNorthHash ||
                root.GetProperty("resultSha256").GetString() != LevelTwoSceneHash || frames.GetArrayLength() != 180 ||
                root.GetProperty("unmodeledFrames").GetArrayLength() != 0 ||
                frames.EnumerateArray().Select(frame => frame.GetProperty("mapSha256").GetString() + ":" +
                    frame.GetProperty("creatureRecordsSha256").GetString()).Distinct().Count() != 180)
            {
                fixture.Dispose();
                throw new InvalidDataException("Episode Two level-two scene fixture identity or map set changed.");
            }
            foreach (JsonElement frame in frames.EnumerateArray()) ValidateOperations(frame);
            using IncrementalHash digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            digest.AppendData(Convert.FromHexString("7ca6de5d4bd905380915318a15561f9f34e1fd9bdcf6ae5c6d2724e6d3e77b11"));
            digest.AppendData(Convert.FromHexString(LevelTwoMovementHash));
            digest.AppendData(Convert.FromHexString(LevelTwoEncounterHash));
            digest.AppendData(Convert.FromHexString(LevelTwoPostMeleeHash));
            digest.AppendData(Convert.FromHexString(LevelTwoPostMeleeWestwardHash));
            digest.AppendData(Convert.FromHexString(LevelTwoPostMeleeWestwardApproachHash));
            digest.AppendData(Convert.FromHexString(LevelTwoPostMeleeWestwardCombatHash));
            digest.AppendData(Convert.FromHexString(LevelTwoPostMeleeWestwardRepeatHash));
            digest.AppendData(Convert.FromHexString(LevelTwoPostMeleeWestwardDueHash));
            digest.AppendData(Convert.FromHexString(LevelTwoPostMeleeWestwardNextHash));
            digest.AppendData(Convert.FromHexString(LevelTwoPostMeleeWestwardLethalHash));
            digest.AppendData(Convert.FromHexString(LevelTwoEastRoomHash));
            digest.AppendData(Convert.FromHexString(LevelTwoWestOgreHash));
            digest.AppendData(Convert.FromHexString(LevelTwoWestNorthHash));
            foreach (JsonElement frame in frames.EnumerateArray())
            {
                digest.AppendData(Convert.FromHexString(frame.GetProperty("mapSha256").GetString()!));
                digest.AppendData(Convert.FromHexString(frame.GetProperty("creatureRecordsSha256").GetString()!));
                digest.AppendData(Convert.FromHexString(frame.GetProperty("simpleOperationSha256").GetString()!));
                digest.AppendData(JsonSerializer.SerializeToUtf8Bytes(frame.GetProperty("brushes")));
                digest.AppendData(JsonSerializer.SerializeToUtf8Bytes(frame.GetProperty("nativeCalls")));
                if (frame.TryGetProperty("nativeGdiOperations", out JsonElement nativeGdiOperations))
                    digest.AppendData(JsonSerializer.SerializeToUtf8Bytes(nativeGdiOperations));
            }
            foreach (JsonElement frame in root.GetProperty("unmodeledFrames").EnumerateArray())
            {
                digest.AppendData(Convert.FromHexString(frame.GetProperty("mapSha256").GetString()!));
                digest.AppendData(Convert.FromHexString(frame.GetProperty("creatureRecordsSha256").GetString()!));
                digest.AppendData(JsonSerializer.SerializeToUtf8Bytes(frame.GetProperty("operations")));
                digest.AppendData(JsonSerializer.SerializeToUtf8Bytes(frame.GetProperty("nativeCalls")));
                digest.AppendData(System.Text.Encoding.UTF8.GetBytes(frame.GetProperty("refusal").GetString()!));
            }
            if (Convert.ToHexStringLower(digest.GetHashAndReset()) != LevelTwoSceneHash)
            {
                fixture.Dispose();
                throw new InvalidDataException("Episode Two level-two scene fixture result digest changed.");
            }
        }
        else ValidateOperations(root);
        foreach (JsonProperty property in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement slice = property.Value;
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            if (offset < 0 || length < 0 || offset + length > code.Length ||
                Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) != slice.GetProperty("sha256").GetString())
            {
                fixture.Dispose();
                throw new InvalidDataException($"Episode Two native scene source slice {property.Name} changed.");
            }
        }
        return fixture;
    }

    static JsonDocument ReadGeneratedFixture(NeImage image)
    {
        using Stream resource = typeof(EpisodeTwoSceneGraphicsRecovery).Assembly.GetManifestResourceStream(GeneratedFixtureName)
            ?? throw new InvalidDataException("The recovered Episode Two generated-scene fixture is missing.");
        using GZipStream gzip = new(resource, CompressionMode.Decompress);
        JsonDocument fixture = JsonDocument.Parse(gzip);
        JsonElement root = fixture.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("frames").GetArrayLength() != 479 ||
            root.GetProperty("frames").EnumerateArray().Select(frame => frame.GetProperty("label").GetString()).Distinct().Count() != 479 ||
            !root.GetProperty("frames").EnumerateArray().Select(frame => frame.GetProperty("level").GetInt32())
                .All(level => level is 3 or 4 or 5))
        {
            fixture.Dispose();
            throw new InvalidDataException("Episode Two generated-scene fixture identity or level set changed.");
        }
        foreach (JsonElement frame in root.GetProperty("frames").EnumerateArray())
            ValidateGeneratedOperations(frame);
        foreach (JsonProperty property in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement slice = property.Value;
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            if (offset < 0 || length < 0 || offset + length > code.Length ||
                Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) != slice.GetProperty("sha256").GetString())
            {
                fixture.Dispose();
                throw new InvalidDataException($"Episode Two generated-scene native source slice {property.Name} changed.");
            }
        }
        return fixture;
    }

    static void ValidateGeneratedOperations(JsonElement record)
    {
        int[][] encoded = record.GetProperty("operations").EnumerateArray()
            .Select(operation => operation.EnumerateArray().Select(value => value.GetInt32()).ToArray()).ToArray();
        string hash = Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(encoded)));
        if (encoded.Length != record.GetProperty("operationCount").GetInt32() ||
            hash != record.GetProperty("operationsSha256").GetString())
            throw new InvalidDataException("Episode Two generated-scene operation fixture failed its digest.");
    }

    static void ValidateOperations(JsonElement record)
    {
        var encoded = record.GetProperty("operations").EnumerateArray()
            .Select(operation => operation.EnumerateArray().Select(value => value.GetInt32()).ToArray()).ToArray();
        string operationsHash = Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(encoded)));
        if (encoded.Length != record.GetProperty("operationCount").GetInt32() ||
            operationsHash != record.GetProperty("simpleOperationSha256").GetString())
            throw new InvalidDataException($"Episode Two native scene operation fixture failed its digest ({encoded.Length}/{record.GetProperty("operationCount").GetInt32()}, {operationsHash}/{record.GetProperty("simpleOperationSha256").GetString()}).");
    }

    internal static SceneDraw ReadOperation(JsonElement entry)
    {
        int length = entry.GetArrayLength();
        if (length is not (6 or 7 or 8 or 9))
            throw new InvalidDataException("Episode Two scene fixture contains an unsupported drawing operation.");
        bool mirrored = false;
        short patternX = 0, patternY = 0;
        if (length is 7 or 9)
        {
            mirrored = entry[6].GetInt32() switch
            {
                0 => false,
                1 => true,
                _ => throw new InvalidDataException("Episode Two scene fixture contains an invalid mirror flag.")
            };
            if (length == 9)
            {
                patternX = checked((short)entry[7].GetInt32());
                patternY = checked((short)entry[8].GetInt32());
            }
        }
        else if (length == 8)
        {
            patternX = checked((short)entry[6].GetInt32());
            patternY = checked((short)entry[7].GetInt32());
        }
        return new(checked((byte)entry[0].GetInt32()), checked((ushort)entry[1].GetInt32()),
            checked((short)entry[2].GetInt32()), checked((short)entry[3].GetInt32()),
            checked((short)entry[4].GetInt32()), checked((short)entry[5].GetInt32()), mirrored, patternX, patternY);
    }

    internal static string CreatureRecordsHash(RecoveredEpisodeTwoStartWorld world, ReadOnlySpan<byte> data)
    {
        ushort listHandle = Word(data, 0x4fd2);
        if (!world.Player.Items.TryGetValue(listHandle, out byte[]? list) || list.Length != 10 || Word(list, 0) != 3)
            throw new NotSupportedException("Episode Two scene creature state is outside the captured level-two actor set.");
        using IncrementalHash digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> handleBytes = stackalloc byte[2];
        for (int index = 0; index < 3; index++)
        {
            ushort handle = Word(list, 4 + index * 2);
            if (!world.Player.Items.TryGetValue(handle, out byte[]? actor) || actor.Length != 38)
                throw new NotSupportedException("Episode Two scene creature record is outside the captured level-two actor set.");
            BinaryPrimitives.WriteUInt16LittleEndian(handleBytes, handle);
            digest.AppendData(handleBytes);
            digest.AppendData(actor);
        }
        return Convert.ToHexStringLower(digest.GetHashAndReset());
    }

    internal static string GeneratedCreatureRecordsHash(RecoveredEpisodeTwoStartWorld world)
    {
        using IncrementalHash digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> handleBytes = stackalloc byte[2];
        ushort listHandle = Word(world.Player.Data, 0x4FD2);
        if (listHandle == 0) return Convert.ToHexStringLower(digest.GetHashAndReset());
        if (!world.Player.Items.TryGetValue(listHandle, out byte[]? list) || list.Length < 4)
            throw new NotSupportedException("Episode Two generated scene creature list is outside the captured states.");
        int count = Word(list, 0);
        if (list.Length < 4 + count * 2)
            throw new InvalidDataException("Episode Two generated scene creature list is truncated.");
        for (int index = 0; index < count; index++)
        {
            ushort handle = Word(list, 4 + index * 2);
            if (!world.Player.Items.TryGetValue(handle, out byte[]? actor))
                throw new NotSupportedException("Episode Two generated scene actor is outside the captured states.");
            BinaryPrimitives.WriteUInt16LittleEndian(handleBytes, handle);
            digest.AppendData(handleBytes);
            digest.AppendData(actor);
        }
        return Convert.ToHexStringLower(digest.GetHashAndReset());
    }

    internal static string GeneratedMapObjectsHash(RecoveredEpisodeTwoStartWorld world)
    {
        using IncrementalHash digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> index = stackalloc byte[1];
        foreach (var pair in world.MapObjects.OrderBy(pair => pair.Key))
        {
            index[0] = pair.Key;
            digest.AppendData(index);
            digest.AppendData(pair.Value);
        }
        return Convert.ToHexStringLower(digest.GetHashAndReset());
    }

    static void RequireObjects(RecoveredEpisodeTwoStartWorld world, JsonElement expected)
    {
        if (world.MapObjects.Count != expected.GetArrayLength())
            throw new NotSupportedException($"Episode Two scene object count {world.MapObjects.Count} is outside the recovered map fixture ({expected.GetArrayLength()}).");
        foreach (JsonElement item in expected.EnumerateArray())
        {
            byte index = item.GetProperty("index").GetByte();
            // Native LocalAlloc handles are process-local; painting resolves map object indices to record bytes.
            byte[] expectedState = Convert.FromHexString(item.GetProperty("recordHex").GetString()!);
            if (!world.MapObjects.TryGetValue(index, out byte[]? state) || !state!.AsSpan().SequenceEqual(expectedState))
                throw new NotSupportedException($"Episode Two scene object {index} state is outside the recovered map fixture.");
        }
    }

    static string Color(int color) => $"#{(color & 0xFF):x2}{((color >> 8) & 0xFF):x2}{((color >> 16) & 0xFF):x2}";

    static int ResourceIndex(NeImage image, string type, int id)
    {
        int index = image.Resources.FindIndex(resource => resource.Type == type &&
            resource.Name == id.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (index < 0) throw new InvalidDataException($"Missing original {type} resource {id}.");
        return index;
    }

    internal static int IconResourceIndex(NeImage image, ushort id)
    {
        if (id == 0) throw new ArgumentOutOfRangeException(nameof(id));
        return image.Resources.Any(resource => resource.Type == "group-icon" && resource.Name == id.ToString())
            ? Images.GroupIconIndex(image, id)
            : ResourceIndex(image, "icon", id);
    }

    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
}
