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
    const string GeneratedTerrainFixtureName = "CastleOfTheWinds.EpisodeTwoGeneratedTerrainTilesOracle.gz";
    const string GeneratedTerrainFixtureHash = "fcda0322b71d3198114bc86e3e0dc2cb228a16cd961f78b99af2722ce24de917";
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
        bool freshDungeon = level is 4 or 5 && data[0x4fce] is 0 or 4 || level == 3 && HasOffMapActors(world);
        if ((level <= 2 || freshDungeon || level is >= 6 and <= 27) && ReadExecutableScene(image, world, level) is { } sceneGraphics)
            return sceneGraphics;
#if GAME_DISTRIBUTION
        if (level is >= 3 and <= 5 && ReadExecutableScene(image, world, level) is { } dungeon) return dungeon;
        throw new NotSupportedException("Episode II scene composition still needs native 1088:03e0 recovery in published builds."); // recovery-guard: e2-scene-composition
#else
        if (level > 5)
            throw new NotSupportedException("Episode Two scene rendering requires a supported full-map terrain and actor layout."); // recovery-guard: e2-scene-composition
        bool generated = level is >= 3 and <= 5;
        using JsonDocument fixture = generated ? ReadGeneratedFixture(image) : ReadFixture(image, level);
        JsonElement root = fixture.RootElement;
        int width = level == 0 ? 48 : level == 1 ? 64 : level == 2 ? 25 : 0;
        int height = level == 0 ? 48 : level == 1 ? 40 : level == 2 ? 25 : 0;
        string mapHash = Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000)));
        JsonElement paint = root;
        JsonElement expectedObjects = generated ? default : root.GetProperty("objects");
        List<SceneDraw>? composedGeneratedTerrain = null;
        Dictionary<ushort, SceneBrush>? composedTerrainBrushes = null;
        List<byte[]> composedActorsToMarkSeen = [];
        if (generated)
        {
            paint = default;
            string creatureHash = GeneratedCreatureRecordsHash(world);
            string floorContentsHash = GeneratedFloorContentsHash(world);
            string gameDataHash = Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0, 0x6000)));
            JsonElement[] exactFrames = root.GetProperty("frames").EnumerateArray().Where(frame =>
                frame.GetProperty("level").GetInt32() == level &&
                frame.GetProperty("mapSha256").GetString() == mapHash &&
                frame.GetProperty("creatureRecordsSha256").GetString() == creatureHash &&
                frame.GetProperty("sourceObjectsSha256").GetString() == GeneratedMapObjectsHash(world) &&
                frame.GetProperty("floorContentsSha256").GetString() == floorContentsHash &&
                frame.GetProperty("gameDataSha256").GetString() == gameDataHash &&
                frame.GetProperty("sceneInputSha256").GetString() == GeneratedSceneInputHash(data) &&
                frame.GetProperty("playerPosition")[0].GetByte() == data[0x4E23] &&
                frame.GetProperty("playerPosition")[1].GetByte() == data[0x4E22]).ToArray();
            JsonElement[] matchingFrames = root.GetProperty("frames").EnumerateArray().Where(frame =>
                frame.GetProperty("level").GetInt32() == level &&
                frame.GetProperty("mapSha256").GetString() == mapHash &&
                frame.GetProperty("creatureRecordsSha256").GetString() == creatureHash &&
                frame.GetProperty("floorContentsSha256").GetString() == floorContentsHash &&
                frame.GetProperty("sceneInputSha256").GetString() == GeneratedSceneInputHash(data) &&
                frame.GetProperty("nativeSelectObjectTrace").ValueKind == JsonValueKind.Null &&
                frame.GetProperty("playerPosition")[0].GetByte() == data[0x4E23] &&
                frame.GetProperty("playerPosition")[1].GetByte() == data[0x4E22]).ToArray();
            if (exactFrames.Length == 1) paint = exactFrames[0];
            else if (exactFrames.Length > 1)
                throw new NotSupportedException("Episode Two generated-floor scene has multiple exact native painter frames.");
            else if (matchingFrames.Length == 1) paint = matchingFrames[0];
            else if (matchingFrames.Length > 1)
                throw new NotSupportedException("Episode Two generated-floor scene frame is ambiguous without its native map-object and floor-buffer state.");
            if (paint.ValueKind == JsonValueKind.Undefined)
            {
                // Preserve the recorded actor visibility updates for exact native frames.
                if (level == 3 && data[0x4fce] is 0 or 4 && ReadExecutableScene(image, world, level) is { } freshScene)
                    return freshScene;
                if (!CanComposeGeneratedTerrain(image, world))
                    throw new NotSupportedException("C2 generated-floor scenes require an exact native painter frame or zero-scroll normal-color terrain with supported floor lists and actor links.");
                using JsonDocument terrainFixture = ReadGeneratedTerrainFixture(image);
                (composedGeneratedTerrain, composedTerrainBrushes, composedActorsToMarkSeen) =
                    ComposeGeneratedTerrain(image, world, terrainFixture.RootElement);
                width = world.Width;
                height = world.Height;
            }
            else
            {
                if (paint.TryGetProperty("nativeSelectObjectTrace", out JsonElement selection) &&
                    selection.ValueKind != JsonValueKind.Null &&
                    // The failed SelectObject in managed memory leaves the same draws as the native frame.
                    !(selection.GetProperty("returnValue").GetInt32() == 0 &&
                      root.GetProperty("frames").EnumerateArray().Any(frame =>
                          frame.GetProperty("nativeSelectObjectTrace").ValueKind == JsonValueKind.Null &&
                          frame.GetProperty("label").GetString() + "-managed-memory" == paint.GetProperty("label").GetString() &&
                          frame.GetProperty("operationsSha256").GetString() == paint.GetProperty("operationsSha256").GetString())))
                    throw new NotSupportedException($"Episode Two scene {paint.GetProperty("label").GetString()} depends on an unresolved Win16 GDI selection handle.");
                ValidateGeneratedOperations(paint);
                JsonElement dimensions = paint.GetProperty("dimensions");
                width = dimensions[0].GetInt32();
                height = dimensions[1].GetInt32();
                expectedObjects = paint.GetProperty("objects");
            }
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
        Dictionary<byte, byte[]> generatedObjects = generated && paint.ValueKind != JsonValueKind.Undefined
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
        if (composedGeneratedTerrain is not null)
            operations.AddRange(composedGeneratedTerrain);
        else foreach (SceneDraw draw in ReadOperations(paint.GetProperty("operations")))
        {
            if (draw.Kind == 2 && draw.ResourceId is 0x143 or 0x144) continue;
            operations.Add(draw);
        }
        Dictionary<ushort, SceneBrush> brushes = [];
        if (composedTerrainBrushes is not null)
            brushes = composedTerrainBrushes;
        else foreach (JsonElement item in paint.GetProperty("brushes").EnumerateArray())
        {
            ushort id = checked((ushort)item.GetProperty("id").GetInt32());
            string kind = item.GetProperty("kind").GetString()!;
            if (kind == "pen") continue;
            if (kind == "color") brushes.Add(id, new(id, Color(item.GetProperty("value").GetInt32()), null));
            else if (kind == "bitmap") brushes.Add(id, new(id, null, checked((ushort)item.GetProperty("value").GetInt32())));
            else throw new InvalidDataException($"Unknown Episode Two brush kind {kind}.");
        }
        return Package(image, world, cells, objects, operations, brushes, composedActorsToMarkSeen, composedGeneratedTerrain is not null);
#endif
    }

    static bool BindFixedObjects(RecoveredEpisodeTwoStartWorld world, RecoveredEpisodeTwoStartArea area, NeImage image, ushort level)
    {
        // Each crossing appends the destination objects. A cold town load appends town twice.
        int retained = world.MapObjects.Count - area.Objects.Length;
        if (retained < 0) return false;
        if (level == 0 && retained is 1 or 2)
            return EpisodeTwoStartAreaRecovery.MatchesTownWithPiles(area, world.Player.Data.AsSpan(0xcf2), world.MapObjects);
        byte[]? layout = null;
        if (level == 0 && retained >= 35 && retained % 35 is 1 or 2)
        {
            layout = world.Player.Data.AsSpan(0xcf2, area.Map.Length).ToArray();
            int count = retained % 35;
            if (EpisodeTwoStartAreaRecovery.StripKeepPiles(layout, world.MapObjects, world.MapObjects.Count - count) != count)
                return false;
            retained -= count;
        }
        if (retained > 0)
        {
            var town = level == 0 ? area : EpisodeTwoStartAreaRecovery.Read(image, 0);
            var corridor = level == 1 ? area : EpisodeTwoStartAreaRecovery.Read(image, 1);
            if (level == 1) town.Map.AsSpan(area.Height * 64 * 3).CopyTo(area.Map.AsSpan(area.Height * 64 * 3));
            int cycle = town.Objects.Length + corridor.Objects.Length;
            if (level == 0 && world.MapObjects.Count == byte.MaxValue)
                retained = byte.MaxValue / cycle * cycle;
            bool coldTown = level == 0 && retained == town.Objects.Length;
            if (!coldTown && retained % cycle != (level == 0 ? 0 : town.Objects.Length)) return false;
            for (int first = 0; first < retained; first += cycle)
            {
                if (!Bind(town, first)) return false;
                int next = first + town.Objects.Length;
                if (next < retained && !Bind(corridor, next)) return false;
            }
        }
        if (!Bind(area, retained)) return false;

        bool Bind(RecoveredEpisodeTwoStartArea source, int first)
        {
            foreach (var obj in source.Objects)
            {
                int cell = (obj.Position.Y * 64 + obj.Position.X) * 3 + 2;
                int slot = first + obj.Index;
                // At exhaustion the final slot holds the last town record and further cells have no index.
                if (slot > byte.MaxValue) { area.Map[cell] = 0; continue; }
                var expected = slot == byte.MaxValue ? source.Objects[^1] : obj;
                if (!world.MapObjects.TryGetValue((byte)slot, out var state)) return false;
                if (level == 0 && first == retained)
                {
                    if (!EpisodeTwoStartAreaRecovery.MatchesTownObject(expected, state)) return false;
                }
                else if (!state.SequenceEqual(expected.State)) return false;
                area.Map[cell] = (byte)slot;
            }
            return true;
        }
        return layout == null ? world.Player.Data.AsSpan(0xcf2, area.Map.Length).SequenceEqual(area.Map)
            : layout.AsSpan().SequenceEqual(area.Map);
    }

    internal static RecoveredSceneGraphics? ReadExecutableScene(NeImage image, RecoveredEpisodeTwoStartWorld world, ushort level)
    {
        if (level >= 3 && !CanComposeGeneratedTerrain(image, world)) return null;
        if (level < 3)
        {
            var area = EpisodeTwoStartAreaRecovery.Read(image, level);
            if (world.Width != area.Width || world.Height != area.Height) return null;
            if (level < 2 && !BindFixedObjects(world, area, image, level)) return null;
        }
        var map = world.Player.Data.AsSpan(0xcf2, 0x3000);
        byte[] tiles = image.Data(image.Segments[17]), resources = image.Data(image.Segments[27]);
        var cells = new SceneCell[world.Width * world.Height];
        List<SceneObject> objects = [];
        Dictionary<int, SceneDraw> overlays = [];
        SceneDraw? visibleActor = null;
        Dictionary<int, SceneDraw> actors = [];
        for (int i = 0; i < cells.Length; i++)
        {
            short x = (short)(i % world.Width), y = (short)(i / world.Width);
            int offset = (y * 64 + x) * 3;
            byte index = map[offset + 2];
            cells[i] = new(map[offset], map[offset + 1], index);
            if (index == 0) continue;
            if (!world.MapObjects.TryGetValue(index, out var record)) return null;
            if (level >= 2 || level == 0 && Word(record, 2) != 0)
            {
                short left = (short)(x * 32), top = (short)(y * 32);
                if ((cells[i].Flags & 2) != 0)
                {
                    if (!TryReadFloorIcon(image, world.Player.Items, world.Player.Data, Word(record, 2), out ushort icon))
                        return null;
                    if (icon != 0) overlays[i] = new(2, icon, left, top, 32, 32);
                }
                if (Word(record, 0) != 0)
                {
                    if (!world.Player.Items.TryGetValue(Word(record, 0), out var actor)) return null;
                    byte[] definitions = image.Data(image.Segments[15]);
                    if (EpisodeTwoEntityGraphicsRules.IsVisible(world.Player.Data, new(x, y), actor[1], definitions, tiles, mapMode: true))
                    {
                        bool mirrored = EpisodeTwoEntityGraphicsRules.ShouldDraw(world.Player.Data, actor, definitions);
                        SceneDraw icon = new(2, EpisodeTwoEntityGraphicsRules.ReadIconResourceId(definitions, actor[1]), left, top, 32, 32, mirrored);
                        bool stairFollower = level == 2 && (actor[1], cells[i].Terrain) is (13, 19) or (100, 1 or 8 or 17 or 20);
                        if (level == 2 && cells[i].Terrain != 20 && !stairFollower && !(actor[1] == 99 && cells[i].Terrain is 1 or 8 or 17))
                        {
                            if (actors.Count != 0 || visibleActor != null || cells[i].Terrain != 10 || mirrored) return null;
                            if (overlays.ContainsKey(i))
                            {
                                // The roster repaint repeats the floor item underneath the Ogre.
                                if (actor[1] != 19) return null;
                                actors.Add(i, icon);
                            }
                            else
                            {
                                overlays[i] = icon;
                                visibleActor = icon;
                            }
                        }
                        else
                        {
                            if ((cells[i].Flags & 2) == 0)
                            {
                                bool stairActor = level == 27 && world.Player.Data[0x4fce] == 0 && actor[1] == 121 &&
                                    cells[i].Terrain == 18 && cells[i].Flags == 44;
                                bool hiddenFloor = stairActor || level == 16 && world.Player.Data[0x4fce] == 0 && actor[1] is 78 or 79 && mirrored &&
                                    cells[i].Terrain == 13 && cells[i].Flags == 32 ||
                                    level == 24 && world.Player.Data[0x4fce] == 0 && actor[1] == 21 && !mirrored &&
                                    cells[i].Terrain == 19 && cells[i].Flags == 44 ||
                                    level == 18 && world.Player.Data[0x4fce] == 0 && actor[1] == 35 &&
                                    cells[i].Terrain == 42 && cells[i].Flags == 0 ||
                                    level == 27 && world.Player.Data[0x4fce] == 0 && actor[1] == 118 && mirrored &&
                                    cells[i].Terrain == 17 && cells[i].Flags == 0 ||
                                    level == 26 && cells[i].Terrain == 43 && cells[i].Flags == 44 ||
                                    level == 21 && world.Player.Data[0x4fce] == 0 && cells[i].Terrain == 19 && cells[i].Flags == 32 ||
                                    level is 8 or 23 && world.Player.Data[0x4fce] == 0 && cells[i].Terrain == 19 && cells[i].Flags == 0 ||
                                    level is 6 or 7 && world.Player.Data[0x4fce] == 0 && mirrored && cells[i].Terrain == 46 && cells[i].Flags == 32 ||
                                    !mirrored && (level is 6 or 7 && world.Player.Data[0x4fce] == 0 && cells[i].Terrain == 10 ||
                                                  level == 3 && world.Player.Data[0x4fce] == 0 && actor[1] is 13 or 23 or 95 && cells[i].Terrain == 10 && cells[i].Flags == 32 ||
                                                  level == 3 && world.Player.Data[0x4fce] == 0 && actor[1] == 95 && cells[i].Terrain == 46 && cells[i].Flags == 32 ||
                                                  level == 6 && world.Player.Data[0x4fce] is 0 or 4 && cells[i].Terrain == 30 && cells[i].Flags == 44 ||
                                                  level == 14 && world.Player.Data[0x4fce] == 0 && cells[i].Terrain == 44 && cells[i].Flags == 44 ||
                                                  level == 10 && cells[i].Terrain == 18 && cells[i].Flags == 44 ||
                                                  level == 11 && cells[i].Terrain == 19 && cells[i].Flags == 32);
                                if (!hiddenFloor && cells[i].Terrain is not (1 or 32 or 33 or 34) && !(level == 16 && cells[i].Terrain == 13) ||
                                    (!hiddenFloor && mirrored && cells[i].Terrain is not (1 or 34) && !(level is 22 or 27 && cells[i].Terrain is 32 or 33))) return null;
                            }
                            else if (level == 2)
                            {
                                if ((!mirrored && actor[1] != 99 && !stairFollower) || overlays.ContainsKey(i) || visibleActor != null) return null;
                            }
                            else if (cells[i].Terrain is not (1 or 2 or 16 or 17 or 18 or 19 or 34 or 61) &&
                                !(level == 16 && world.Player.Data[0x4fce] == 0 && actor[1] == 80 && mirrored && cells[i].Terrain == 0 && cells[i].Flags == 2) &&
                                !(level == 16 && world.Player.Data[0x4fce] == 0 && (actor[1], cells[i].Terrain) is (78 or 79, 13) or (79, 49) && cells[i].Flags == 34) &&
                                !(level == 20 && world.Player.Data[0x4fce] == 0 && actor[1] == 24 && cells[i].Terrain == 33 && cells[i].Flags == 46) &&
                                !(level == 20 && world.Player.Data[0x4fce] == 0 && cells[i].Terrain == 32 && cells[i].Flags == 47) &&
                                !(level == 22 && world.Player.Data[0x4fce] == 0 && mirrored && actor[1] == 57 && cells[i].Terrain == 60 && cells[i].Flags == 38) &&
                                !(level == 22 && world.Player.Data[0x4fce] == 0 && !mirrored &&
                                  (cells[i].Terrain, cells[i].Flags) is (60, 38) or (33, 46) or (59, 39)) &&
                                !(level == 3 && world.Player.Data[0x4fce] == 0 && cells[i].Terrain == 37 && cells[i].Flags == 2) &&
                                !(level is 17 or 22 or 25 && world.Player.Data[0x4fce] == 1 && cells[i].Terrain == 37) &&
                                !(level == 6 && world.Player.Data[0x4fce] is 0 or 1 && cells[i].Terrain == 57) &&
                                !(level == 27 && world.Player.Data[0x4fce] is 0 or 4 && cells[i].Terrain is 32 or 64) &&
                                !((level, actor[1]) is (19, 75) or (8, 80) && world.Player.Data[0x4fce] == 0 && cells[i].Terrain == 0 && cells[i].Flags == 2) &&
                                !(level == 6 && world.Player.Data[0x4fce] == 0 && cells[i].Terrain == 42 && cells[i].Flags == 2 && actor[1] == 19) &&
                                !(level is 23 or 27 && world.Player.Data[0x4fce] == 0 && cells[i].Terrain == 42 && cells[i].Flags == 2 && actor[1] == 39) &&
                                !(level == 21 && world.Player.Data[0x4fce] == 0 && cells[i].Terrain == 42 && cells[i].Flags == 2 && actor[1] == 112) &&
                                !(level == 24 && world.Player.Data[0x4fce] == 0 && cells[i].Terrain == 42 && cells[i].Flags == 2 && actor[1] == 129) &&
                                !(level == 27 && world.Player.Data[0x4fce] == 0 && cells[i].Terrain == 42 && actor[1] is 45 or 57 or 111 or 121 or 131) &&
                                !(level == 3 && world.Player.Data[0x4fce] == 0 && (cells[i].Terrain, cells[i].Flags) is (11, 38) or (60, 38) or (46, 34) or (10, 34) or (8, 6) or (4, 6) or (3, 6) or (98, 6) or (99, 6)) &&
                                !(level == 4 && world.Player.Data[0x4fce] == 0 && (cells[i].Terrain, cells[i].Flags) is (35, 2) or (11, 38)) &&
                                !(level == 4 && world.Player.Data[0x4fce] is 0 or 4 && cells[i].Flags == 6 &&
                                  cells[i].Terrain is 3 or 4 or 98 or 99) &&
                                !(level == 26 && cells[i].Terrain is 37 or 43 or 70) &&
                                !(level is 18 or 20 or 24 or 27 && cells[i].Terrain is 59 or 60) &&
                                !(level == 19 && world.Player.Data[0x4fce] is 0 or 4 && cells[i].Terrain == 58 && cells[i].Flags == 38) &&
                                !(level == 5 && world.Player.Data[0x4fce] is 0 or 4 && actor[1] == 54 && cells[i].Terrain == 97 && cells[i].Flags == 7) &&
                                !(level == 5 && world.Player.Data[0x4fce] is 0 or 4 && cells[i].Flags == 6 &&
                                  (cells[i].Terrain == 3 && !mirrored || cells[i].Terrain == 99)) &&
                                !((level is 5 or 6 or 7 && world.Player.Data[0x4fce] == 0 || level == 5 && world.Player.Data[0x4fce] == 4) && cells[i].Terrain == 4) &&
                                !(level is 6 or 7 && world.Player.Data[0x4fce] == 0 && cells[i].Terrain is 10 or 46) &&
                                !(level == 9 && world.Player.Data[0x4fce] is 0 or 4 && cells[i].Terrain == 4) &&
                                !(level is 8 or 10 && world.Player.Data[0x4fce] is 0 or 4 && (cells[i].Terrain is 4 or 98 || level == 10 && cells[i].Terrain == 3)) &&
                                !(level == 11 && world.Player.Data[0x4fce] is 0 or 4 && cells[i].Terrain is 3 or 4 or 41 or 98 or 99) &&
                                !(level == 14 && world.Player.Data[0x4fce] == 0 && cells[i].Terrain is 71 or 73 && !mirrored) &&
                                !(level == 17 && world.Player.Data[0x4fce] == 0 && actor[1] == 110 && mirrored && cells[i].Terrain == 41 && cells[i].Flags == 2) &&
                                !(level == 25 && world.Player.Data[0x4fce] is 0 or 4 && cells[i].Terrain == 41 && actor[1] == 75) &&
                                !(level == 25 && world.Player.Data[0x4fce] == 0 && cells[i].Terrain == 33 && actor[1] == 77) &&
                                !(level == 12 && world.Player.Data[0x4fce] == 0 && actor[1] == 53 && cells[i].Terrain == 72 && cells[i].Flags == 38) &&
                                !(level == 12 && world.Player.Data[0x4fce] is 0 or 4 && cells[i].Terrain is 4 or 33)) return null;
                            if (mirrored && cells[i].Terrain is 16 or 19 &&
                                !(level == 3 && world.Player.Data[0x4fce] is 0 or 4 && cells[i].Terrain == 19)) overlays.Remove(i);
                            actors.Add(i, icon);
                        }
                    }
                }
            }
            objects.Add(new(index, new(x, y), record.ToArray()));
        }
        SceneBrush[] palette = [
            new(0x9000, "#ffffff", null), new(0x9001, "#c0c0c0", null), new(0x9002, "#808080", null),
            new(0x9102, "#808000", null), new(0x9103, "#008000", null),
            new(0x9200, null, 2), new(0x9201, null, 4), new(0x9204, null, 180), new(0x9205, null, 181), new(0x9206, null, 182),
            new(0x9208, null, 120), new(0x9209, null, 121), new(0x920a, null, 122), new(0x920b, null, 123)];
        HashSet<byte> buildings = [];
        List<SceneDraw> draws = [];
        Dictionary<int, List<SceneDraw>> repaints = [];
        List<byte[]> seenActors = [];
        Dictionary<int, string> symbols = [];
        // 1088:0756 coalesces plain terrain within one row. Decorated tiles get their own background.
        int width = level == 2 ? 64 : world.Width, height = level == 2 ? 40 : world.Height;
        for (short y = 0; y < height; y++)
        for (int x = 0; x < width;)
        {
            int at = y * world.Width + x;
            if (level >= 2 && (x >= world.Width || y >= world.Height || (cells[at].Flags & 2) == 0))
            {
                int end = width;
                if (x < world.Width && y < world.Height)
                {
                    end = x + 1;
                    while (end < world.Width && (cells[y * world.Width + end].Flags & 2) == 0) end++;
                }
                draws.Add(new(1, 0x9000, (short)(x * 32), (short)(y * 32), (short)((end - x) * 32), 32));
                x = end;
                continue;
            }
            byte tile = cells[at].Terrain;
            if (level == 2 && tile is not (0 or 1 or 4 or 8 or 9 or 10 or 11 or 16 or 17 or 19 or 20 or 60 or 74 or 97 or >= 132 and <= 139)) return null;
            if (level >= 3)
            {
                if (level == 4 && world.Player.Data[0x4fce] is not (0 or 4) && tile is not (0 or 1 or 2 or 16 or 17 or 18 or 19 or 25 or 34 or >= 38 and <= 41 or 61 or 65 or 68)) return null;
                if (level >= 5 && !(level is >= 5 and <= 27 && world.Player.Data[0x4fce] is 0 or 4) && tile is not (0 or 1 or 18 or 19 or 34) && !(level is 8 or 9 && tile == 37) &&
                    !(level == 23 && world.Player.Data[0x4fce] == 1 && tile is 16 or 17 or 25) &&
                    !(level == 27 && world.Player.Data[0x4fce] == 1 && tile is 2 or 59 or 60) &&
                    !(level == 26 && world.Player.Data[0x4fce] == 1 && tile is 2 or 70) &&
                    !(level is 22 or 24 or 25 or 26 or 27 && world.Player.Data[0x4fce] == 1 && tile is 16 or 17 or 25 or >= 37 and <= 41) &&
                    !(level == 21 && world.Player.Data[0x4fce] == 1 && tile is 2 or 103) &&
                    !(level == 20 && world.Player.Data[0x4fce] == 1 && tile is 16 or 17 or >= 38 and <= 41) &&
                    !(level == 19 && world.Player.Data[0x4fce] == 1 && tile is 16 or 17 or 32 or 39 or 40) &&
                    !(level == 6 && world.Player.Data[0x4fce] == 1 && tile is 2 or 16 or 57) &&
                    !(level == 17 && world.Player.Data[0x4fce] == 1 && tile is 16 or 17 or 25 or >= 37 and <= 41) &&
                    !(level == 16 && world.Player.Data[0x4fce] == 1 && tile is 16 or 17 or >= 37 and <= 41) &&
                    !(level == 15 && world.Player.Data[0x4fce] == 1 && tile is 16 or 17 or 25 or 38 or 41) &&
                    !(level == 14 && world.Player.Data[0x4fce] == 1 && tile is 16 or 17 or >= 38 and <= 41) &&
                    !(level == 13 && world.Player.Data[0x4fce] == 1 && tile is 16 or 17 or 25 or >= 37 and <= 41) &&
                    !(level == 12 && world.Player.Data[0x4fce] == 1 && tile is 16 or 17 or 36 or >= 38 and <= 41) &&
                    !(level == 11 && world.Player.Data[0x4fce] == 1 && tile is 16 or 17 or 25 or >= 37 and <= 41) &&
                    !(level == 9 && world.Player.Data[0x4fce] == 1 && tile is 16 or 17 or 25 or >= 38 and <= 41) &&
                    !(level == 8 && world.Player.Data[0x4fce] == 1 && tile is 39 or 40 or 61) &&
                    !(level is 7 or 8 && world.Player.Data[0x4fce] == 1 && tile is 2 or 16 or 17 or 25 or 38 or 41) &&
                    !(level == 16 && tile == 25) &&
                    !(level == 18 && tile == 37) &&
                    !(level == 19 && tile is 38 or 41) &&
                    !(level == 10 && tile is 2 or 16 or 17 or 25 or 31 or 33 or >= 38 and <= 41 or 61 or >= 65 and <= 68)) return null;
                if (tile == 121 || tile == 140 && level != 8 && !(level is 5 or 9 or 10 && world.Player.Data[0x4fce] is 0 or 4)) { x++; continue; }
                if (!(level == 5 && tile == 10 && cells[at].Flags == 34 && overlays.ContainsKey(at) || level == 4 && tile == 58 || level == 5 && tile == 58 && cells[at].Flags == 38 || level == 25 && tile == 43 || level == 19 && tile is 31 or 43 or 58 or 61 || level == 27 && tile == 32 || level == 20 && tile is 29 or 31 or 32 or 33 or 61 ||
                      level is 3 or 4 && world.Player.Data[0x4fce] == 0 && tile == 31 && cells[at].Flags == 46 ||
                      level == 19 && world.Player.Data[0x4fce] == 0 && (tile, cells[at].Flags) is (33, 34) or (32, 35) ||
                      (level == 9 || level == 23 && world.Player.Data[0x4fce] == 0) && tile == 32 && cells[at].Flags == 35 ||
                      level == 7 && world.Player.Data[0x4fce] == 0 && tile == 70 && cells[at].Flags == 38 ||
                      level == 3 && world.Player.Data[0x4fce] == 0 && tile is >= 65 and <= 68 && cells[at].Flags == 38 ||
                      level == 5 && tile is >= 65 and <= 68 && cells[at].Flags == 38 ||
                      level is 18 or 26 && world.Player.Data[0x4fce] is 0 or 4 && tile == 36 && cells[at].Flags == 2 ||
                      level is 4 or 5 or 11 && tile == 36 && cells[at].Flags == 2 ||
                      level is 5 or 22 && tile == 61 && cells[at].Flags == 55 ||
                      level == 4 && world.Player.Data[0x4fce] == 0 && tile == 42 && cells[at].Flags == 6 ||
                      level == 4 && world.Player.Data[0x4fce] is 0 or 4 && tile is 65 or 66 && cells[at].Flags == 38 ||
                      level is 5 or 7 or 18 or 23 && world.Player.Data[0x4fce] == 0 && tile == 33 && cells[at].Flags == 34 ||
                      level == 12 && world.Player.Data[0x4fce] == 0 && tile == 72 && cells[at].Flags == 38 ||
                      (level, world.Player.Data[0x4fce]) is (8, 0 or 4) or (4 or 5 or 14, 0) && tile == 31 && cells[at].Flags == 34 ||
                      level == 3 && world.Player.Data[0x4fce] == 0 && tile == 31 && cells[at].Flags is 34 or 38 ||
                      level == 4 && world.Player.Data[0x4fce] == 4 && tile == 10 && cells[at].Flags == 34 ||
                      level is 3 or 4 && world.Player.Data[0x4fce] == 0 && tile is 10 or 46 && cells[at].Flags == 34 ||
                      level == 23 && world.Player.Data[0x4fce] is 0 or 4 && tile is 42 or 61 or 103 ||
                      level == 27 && world.Player.Data[0x4fce] is 0 or 4 && tile is 31 or 64 ||
                      (level, world.Player.Data[0x4fce]) is (19, 0) or (27, 0 or 4) && tile == 36 ||
                      level == 22 && (world.Player.Data[0x4fce] == 0 && tile == 33 || world.Player.Data[0x4fce] is 0 or 4 && tile == 59) ||
                      level == 25 && world.Player.Data[0x4fce] is 0 or 4 && tile is 31 or 33 ||
                      level == 15 && tile is 30 or 31 ||
                      (level, world.Player.Data[0x4fce]) is (9, 0 or 4) or (18, 4) or (6 or 14 or 15 or 16 or 18 or 21 or 22 or 25, 0) or (22, 4) && tile == 42 && cells[at].Flags == 2 ||
                      level == 10 && world.Player.Data[0x4fce] is 0 or 4 && tile == 30 && cells[at].Flags == 34 ||
                      level is 8 or 10 && world.Player.Data[0x4fce] == 0 && tile == 29 ||
                      level is 16 or 19 && world.Player.Data[0x4fce] == 0 && tile == 29 && cells[at].Flags == 35 ||
                      level is 24 or 27 && tile == 42 ||
                      level == 14 && tile is 36 or 61 or 71 or 73 || level == 21 && tile is 61 or 103 || level == 10 && tile is 61 or >= 65 and <= 68 || level is 3 or 4 or 18 or 24 or 27 && tile == 61 || level is 8 or 9 && world.Player.Data[0x4fce] is 0 or 4 && tile == 61 || level == 7 && world.Player.Data[0x4fce] == 0 && tile is 10 or 31 or 32 or 46 or 61 || level is 8 or 9 or 10 or 11 && world.Player.Data[0x4fce] is 0 or 4 && tile is 10 or 46 || level == 6 && world.Player.Data[0x4fce] is 0 or 4 && tile is 10 or 46 or 57 or 61 || level == 4 && world.Player.Data[0x4fce] == 4 && tile is 65 or 68 || level == 26 && tile is 42 or 43 or 61 or 70 || level is 23 or 24 && tile == 31 || level is 18 or 20 or 24 or 27 && tile == 59 || level is 11 or 12 && tile is 42 or 61 || level is 11 or 12 or 14 or 27 && tile == 33 || level == 16 && tile is 13 or 43 or 49 or 50 or 51) && (level == 3 || level == 4 && world.Player.Data[0x4fce] is 0 or 4 || level is >= 5 and <= 27 && world.Player.Data[0x4fce] is 0 or 4) && tile is not (0 or 1 or 2 or 3 or 4 or 7 or 8 or 9 or 11 or 15 or 16 or 17 or 18 or 19 or 25 or 34 or 35 or >= 37 and <= 41 or 60 or 74 or
                                 87 or 88 or 89 or >= 97 and <= 102 or >= 132 and <= 139 or 140)) return null;
            }
            int definition = 0xf5 + tile * 4;
            short left = (short)(x * 32), top = (short)(y * 32);
            if (tile is >= 103 and <= 128)
            {
                // 1088:0bbf draws each building once at its first cell.
                if (buildings.Add(tile))
                {
                    int descriptor = Word(tiles, 0x21 + level * 2) + (tile - 103) * 3;
                    ushort id = Word(resources, 0x52e + (Word(tiles, descriptor) - 48) * 2);
                    byte[] dib = image.Data(image.Resources[ResourceIndex(image, "bitmap", id)]);
                    draws.Add(new(3, id, left, top, checked((short)BinaryPrimitives.ReadInt32LittleEndian(dib.AsSpan(4))),
                        checked((short)BinaryPrimitives.ReadInt32LittleEndian(dib.AsSpan(8)))));
                }
                x++;
                continue;
            }
            ushort brush = (tiles[definition] & 0x7f) switch
            {
                0 => 0, 1 or 11 => 0x9001, 2 or 12 => 0x9200, 3 or 13 => 0x9201, 16 => 0x9000, 4 => 0x9102, 5 or 10 => 0x9103, 6 => 0x9204, 7 => 0x9205, 8 => 0x9206,
                _ when level == 16 && tile == 13 => 0x9200,
                _ => throw new InvalidDataException("Unknown Episode Two fixed-area brush.")
            };
            int bitmap = tiles[definition + 1] & 0x3f;
            byte symbol = tiles[definition + 2];
            byte objectIcon = 0;
            if (level >= 3 && symbol == 11)
            {
                if ((cells[at].Flags & 16) == 0 && cells[at].ObjectIndex != 0)
                    objectIcon = world.Player.Data[0x516 + (world.MapObjects[cells[at].ObjectIndex][4] & 0x7f)];
                symbol = 0;
            }
            int run = 1;
            if (bitmap == 0 && symbol == 0 && cells[at].ObjectIndex == 0)
                while (x + run < world.Width && (level >= 3
                    ? cells[at + run].Terrain == tile && cells[at + run].ObjectIndex == 0 && (cells[at + run].Flags & 2) != 0
                    : cells[at + run] == cells[at])) run++;
            int firstDraw = draws.Count;
            if (brush != 0) draws.Add(new(1, brush, left, top, (short)(run * 32), 32));
            AddSymbol(draws, resources, symbol, left, top);
            if (objectIcon != 0) draws.Add(new(2, objectIcon, left, top, 32, 32));
            int bitmapTable = level >= 3 && tile is >= 38 and <= 41 or 66 ? 0x51d : 0x4e0;
            if (bitmap != 0) draws.Add(new(3, resources[bitmapTable + bitmap], left, top, 32, 32));
            // Fast Map follows the same visibility and stacking order as the regular scene.
            if (level >= 2 && tile is 18 or 19) symbols[at] = tile == 18 ? "↑" : "↓";
            else if (objectIcon != 0 || symbol != 0 && symbol is not (33 or 35 or 37 or 39)) symbols[at] = "*";
            if (overlays.TryGetValue(at, out var overlay))
            {
                draws.Add(overlay);
                symbols[at] = overlay == visibleActor ? "☹" : "†";
            }
            if (actors.TryGetValue(at, out var actor))
            {
                draws.Add(actor);
                repaints.Add(at, draws.GetRange(firstDraw, draws.Count - firstDraw));
            }
            x += run;
        }
        if (level == 2 && visibleActor is { } creature)
        {
            draws.Add(new(1, 0x9200, creature.X, creature.Y, 32, 32));
            draws.Add(creature);
        }
        else if (actors.Count != 0)
        {
            // CanComposeGeneratedTerrain verified each roster position against its map link.
            byte[] roster = world.Player.Items[Word(world.Player.Data, 0x4FD2)];
            for (int i = 0; i < Word(roster, 0); i++)
            {
                byte[] actor = world.Player.Items[Word(roster, 4 + 2 * i)];
                if (actor[22] >= world.Height || actor[23] >= world.Width) continue;
                int cell = actor[22] * world.Width + actor[23];
                if (!actors.TryGetValue(cell, out var icon)) continue;
                if (repaints.TryGetValue(cell, out var repaint)) draws.AddRange(repaint);
                else
                {
                    // 1088:08fa uses a blank backing for a mirrored actor on unexplored floor.
                    // Regenerated smaller floors retain off-map actors and use the unshifted repaint.
                    short originY = level == 3 && !icon.Mirrored && cells[cell].Terrain == 1 &&
                        cells[cell].Flags == 32 && !HasOffMapActors(world) ? (short)6 : (short)0;
                    bool whiteBacking = icon.Mirrored || level is 10 or 27 && cells[cell].Terrain == 18 ||
                        level is 11 or 24 && cells[cell].Terrain == 19;
                    draws.Add(new(1, whiteBacking ? (ushort)0x9000 : (ushort)0x9200, icon.X, icon.Y, 32, 32, PatternOriginY: originY));
                    bool blankFloor = level == 27 && icon.Mirrored && cells[cell].Terrain == 17 ||
                        level == 3 && cells[cell].Terrain == 10 && actor[1] is 13 or 23 ||
                        level == 8 && icon.Mirrored && cells[cell].Terrain == 19 ||
                        level is 6 or 7 && (cells[cell].Terrain == 10 || icon.Mirrored && cells[cell].Terrain == 46);
                    if (!blankFloor && cells[cell].Terrain != 34 && !(icon.Mirrored && cells[cell].Terrain is 32 or 33))
                        AddSymbol(draws, resources, tiles[0xf7 + cells[cell].Terrain * 4], icon.X, icon.Y);
                    draws.Add(icon);
                }
                symbols[cell] = "☹";
                seenActors.Add(actor);
            }
        }
        var used = draws.Where(draw => draw.Kind == 1).Select(draw => draw.ResourceId).ToHashSet();
        if ((world.Player.Data[0x4e20] & 1) == 0)
            symbols[world.Player.Data[0x4e22] * world.Width + world.Player.Data[0x4e23]] = "@";
        return Package(image, world, cells, objects, draws, palette.Where(b => used.Contains(b.Id)).ToDictionary(b => b.Id), seenActors, level >= 3)
            with { MapSymbols = symbols };
    }

    static void AddSymbol(List<SceneDraw> draws, byte[] resources, byte symbol, short left, short top)
    {
        if (symbol is 33 or 35 or 37 or 39)
            foreach (var draw in SceneGraphicsRecovery.ReadStatefulSymbol(symbol, left, top))
                draws.Add(draw with { ResourceId = draw.ResourceId switch
                    { 1 => 0x9001, 2 => 0x9002, 20 => 0x9208, 21 => 0x9209, 22 => 0x920a, 23 => 0x920b, _ => draw.ResourceId } });
        else if (symbol != 0)
            draws.Add(new(2, resources[0x4da + symbol], left, top, 32, 32));
    }

    static RecoveredSceneGraphics Package(NeImage image, RecoveredEpisodeTwoStartWorld world, SceneCell[] cells,
        List<SceneObject> objects, List<SceneDraw> operations, Dictionary<ushort, SceneBrush> brushes,
        List<byte[]> actorsToMarkSeen, bool composed)
    {
        byte[] data = world.Player.Data;
        ushort level = Word(data, 0x96);
        ushort playerIcon = checked((ushort)(0x144 - (data[0x4E28] == 0 ? 1 : 0)));
        if ((data[0x4E20] & 1) == 0)
        {
            int x = data[0x4E23], y = data[0x4E22];
            if (x >= world.Width || y >= world.Height) throw new NotSupportedException("Episode Two player is outside the recovered full-map view.");
            operations.Add(new(2, playerIcon, checked((short)(x * 32)), checked((short)(y * 32)), 32, 32));
        }

        foreach (SceneDraw draw in operations.Where(draw => draw.Kind == 1))
            if (!brushes.ContainsKey(draw.ResourceId)) throw new InvalidDataException($"Episode Two scene brush {draw.ResourceId} is missing.");

        List<SceneAsset> assets = [];
        foreach (SceneBrush brush in brushes.Values)
            if (brush.BitmapResourceId is ushort bitmap)
                assets.Add(new(1, brush.Id, ResourceIndex(image, "bitmap", bitmap)));
        foreach (var key in operations.Where(draw => draw.Kind is 2 or 3).Select(draw => (draw.Kind, draw.ResourceId)).Distinct())
        {
            if (key.Kind == 3 && key.ResourceId == 0)
                throw new NotSupportedException("Episode Two scene rendering cannot resolve the native bitmap handle used by this blit.");
            assets.Add(new(key.Kind, key.ResourceId, key.Kind == 2
                ? IconResourceIndex(image, key.ResourceId)
                : ResourceIndex(image, "bitmap", key.ResourceId)));
        }

        string[] limitations = level switch
        {
            0 => ["Native C2 level-zero startup, stair-return and captured post-application-save-reload paint operations at zero scroll and normal color; player position is updated from native session state.",
                  "The 48 by 48 full-map viewport is synthetic. Original window sizing, scrolling, Windows GDI pixels and browser equivalence remain unrecovered."],
            1 => ["Native C2 level-one paint operations at zero scroll and normal color; player position is updated from native session state.",
                  "The 64 by 40 full-map viewport is synthetic. Original window sizing, scrolling, Windows GDI pixels and browser equivalence remain unrecovered."],
            2 => ["Native C2 level-two paint operations cover captured corridor, hallway, Huge Ogre routes and the seeded east-room route through Carrion Creeper's wake, first due attack, cooldown, six due pursuit moves, captured west/south/east continuation, three northward steps, north-wall stop, east-room return, south exit, 20 westward moves, species19's wake, and three north/east west-room steps at zero scroll and normal color; the player icon uses live session position.",
                  "The west-facing Carrion Creeper's compatible-bitmap sequences are normalized from the captured 1088:08fa SRCCOPY parameters as horizontal reflections, preserving whether terrain icon33 is drawn; original Windows bitmap pixels remain unverified.",
                  "The 25 by 25 full-map viewport is synthetic. Other level-two maps, original window sizing, scrolling, Windows GDI pixels and browser equivalence remain unrecovered."],
            _ when composed => ["Native C2 1088:03e0 terrain row fills and visible tile dispatch are composed from original 1088:0756/08fa instruction paths for zero-scroll, normal-color generated maps; visible actors use the recovered standard icon path and native actor-list repaint order.",
                  "Actor composites cover captured tile and floor icons beneath mirrored creatures. Other composites, unobserved terrain/flag combinations, scrolling, partial invalidation and Windows GDI/browser pixel equivalence remain unrecovered."],
            _ => ["Native C2 1088:03e0 paint operations cover only exact captured generated-floor states for this level. Other seeds, maps, actor states and positions remain explicitly unsupported.",
                  "The full-map viewport is synthetic; original window sizing, scrolling, Windows GDI pixels and browser equivalence remain unrecovered."]
        };
        var scene = new RecoveredOpeningScene(world.Width, world.Height, new(data[0x4E23], data[0x4E22]), cells, objects, limitations);
        foreach (byte[] actor in actorsToMarkSeen) actor[11] |= 1;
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
        using Stream resource = RecoveryEvidenceAccess.Open(fixtureName)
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
        using Stream resource = RecoveryEvidenceAccess.Open(GeneratedFixtureName)
            ?? throw new InvalidDataException("The recovered Episode Two generated-scene fixture is missing.");
        using GZipStream gzip = new(resource, CompressionMode.Decompress);
        JsonDocument fixture = JsonDocument.Parse(gzip);
        JsonElement root = fixture.RootElement;
        JsonElement excluded = root.GetProperty("sceneInputExcludedRanges");
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("frames").GetArrayLength() != 486 ||
            root.GetProperty("frames").EnumerateArray().Select(frame => frame.GetProperty("label").GetString()).Distinct().Count() != 486 ||
            excluded.GetArrayLength() != 1 || excluded[0][0].GetInt32() != 0x4E02 || excluded[0][1].GetInt32() != 8 ||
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

    static bool HasOffMapActors(RecoveredEpisodeTwoStartWorld world)
    {
        if (!world.Player.Items.TryGetValue(Word(world.Player.Data, 0x4fd2), out var roster) ||
            roster.Length < 4 || roster.Length < 4 + Word(roster, 0) * 2) return false;
        for (int i = 0; i < Word(roster, 0); i++)
            if (world.Player.Items.TryGetValue(Word(roster, 4 + i * 2), out var actor) && actor.Length >= 24 &&
                (actor[22] >= world.Height || actor[23] >= world.Width)) return true;
        return false;
    }

    static bool CanComposeGeneratedTerrain(NeImage image, RecoveredEpisodeTwoStartWorld world)
    {
        byte[] data = world.Player.Data;
        ushort level = Word(data, 0x96);
        if (level is < 3 or > 27 || Word(data, 0x3D92) != 0 || Word(data, 0x4CEE) != 0 ||
            data[0x04D6] != 0 || data[0x04D8] != 0 || Word(data, 0x0388) != world.Width ||
            Word(data, 0x038A) != world.Height || world.Width != world.Height ||
            world.Width != (level == 3 ? 48 : level == 4 ? 56 : 64) ||
            Word(data, 0x3D96 + level * 36) != 2) return false;
        ushort actorListHandle = Word(data, 0x4FD2);
        byte[]? actorList = null;
        ushort actorCount = 0;
        if (actorListHandle != 0)
        {
            if (!world.Player.Items.TryGetValue(actorListHandle, out actorList) || actorList.Length < 4) return false;
            actorCount = Word(actorList, 0);
            if (actorList.Length < 4 + actorCount * 2) return false;
        }
        Dictionary<ushort, MapPosition> actorPositions = [];
        for (int index = 0; index < actorCount; index++)
        {
            ushort handle = Word(actorList!, 4 + index * 2);
            if (!world.Player.Items.TryGetValue(handle, out byte[]? actor) || actor.Length < 24 ||
                !actorPositions.TryAdd(handle, new(actor[23], actor[22]))) return false;
        }
        HashSet<ushort> linkedActors = [];
        for (int y = 0; y < world.Height; y++)
            for (int x = 0; x < world.Width; x++)
            {
                byte index = data[0x0CF2 + (y * 64 + x) * 3 + 2];
                if (index == 0) continue;
                if (!world.MapObjects.TryGetValue(index, out byte[]? mapObject) || mapObject.Length != 8) return false;
                if ((data[0x0CF2 + (y * 64 + x) * 3 + 1] & 2) != 0 &&
                    !TryReadFloorIcon(image, world.Player.Items, data, Word(mapObject, 2), out _)) return false;
                ushort actorHandle = Word(mapObject, 0);
                if (actorHandle == 0) continue;
                if (!actorPositions.TryGetValue(actorHandle, out MapPosition position) ||
                    position.X != x || position.Y != y || !linkedActors.Add(actorHandle)) return false;
            }
        // Returning from a wider floor retains actors outside the current map.
        if (level is 3 or 4 && data[0x4fce] is 0 or 4)
        {
            foreach (var (handle, position) in actorPositions)
            {
                if (position.X < world.Width && position.Y < world.Height) continue;
                if (position.X >= world.Width + 8 || position.Y >= world.Height + 8) return false;
                byte index = data[0x0cf4 + (position.Y * 64 + position.X) * 3];
                if (index == 0 || !world.MapObjects.TryGetValue(index, out var record) ||
                    record.Length != 8 || Word(record, 0) != handle) return false;
                linkedActors.Add(handle);
            }
        }
        return linkedActors.SetEquals(actorPositions.Keys);
    }

    static bool TryReadFloorIcon(NeImage image, IReadOnlyDictionary<ushort, byte[]> items, byte[] data,
        ushort containerHandle, out ushort icon)
    {
        icon = 0;
        if (containerHandle == 0) return true;
        if (!items.TryGetValue(containerHandle, out byte[]? container) || container.Length < 40 ||
            (container[9] & 128) == 0) return false;
        ushort count = Word(container, 36), capacity = Word(container, 38);
        if (count > capacity || container.Length < 40 + capacity * 5) return false;
        if (count == 0) return true;
        if (count > 1)
        {
            // Native 1088:08fa calls 1050:0caa with null for a pile.
            icon = 0x5f;
            try { _ = IconResourceIndex(image, icon); }
            catch (NotSupportedException) { return false; }
            return true;
        }
        if (count != 1) return false;
        ushort itemHandle = Word(container, 43);
        if (itemHandle == 0 || !items.TryGetValue(itemHandle, out byte[]? item) || item.Length < 10) return false;
        icon = EpisodeTwoItemGraphicsRules.ReadIcon(image, item, data);
        try { _ = IconResourceIndex(image, icon); }
        catch (NotSupportedException) { return false; }
        return true;
    }

    static JsonDocument ReadGeneratedTerrainFixture(NeImage image)
    {
        using Stream resource = RecoveryEvidenceAccess.Open(GeneratedTerrainFixtureName)
            ?? throw new InvalidDataException("The recovered Episode Two generated-terrain fixture is missing.");
        using MemoryStream compressed = new(); resource.CopyTo(compressed);
        byte[] bytes = compressed.ToArray();
        if (image.Sha256 != "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e" ||
            Convert.ToHexStringLower(SHA256.HashData(bytes)) != GeneratedTerrainFixtureHash)
            throw new InvalidDataException("Episode Two generated-terrain fixture identity changed.");
        using MemoryStream input = new(bytes); using GZipStream gzip = new(input, CompressionMode.Decompress);
        JsonDocument fixture = JsonDocument.Parse(gzip);
        if (fixture.RootElement.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            fixture.RootElement.GetProperty("visibleTerrainMosaicScenes").GetArrayLength() != 3)
        {
            fixture.Dispose();
            throw new InvalidDataException("Episode Two generated-terrain fixture contents changed.");
        }
        return fixture;
    }

    static (List<SceneDraw> Operations, Dictionary<ushort, SceneBrush> Brushes, List<byte[]> ActorsToMarkSeen) ComposeGeneratedTerrain(
        NeImage image, RecoveredEpisodeTwoStartWorld world, JsonElement fixture)
    {
        byte[] data = world.Player.Data;
        ushort level = Word(data, 0x96);
        byte[] creatureDefinitions = image.Data(image.Segments[15]);
        byte[] terrainDefinitions = image.Data(image.Segments[17]);
        Dictionary<int, (byte[] Record, ushort Icon, bool Mirrored)> visibleActorsByCell = [];
        List<(int Cell, byte[] Record, ushort Icon, bool Mirrored)> visibleActorsInRosterOrder = [];
        Dictionary<int, ushort> visibleFloorIcons = [];
        List<byte[]> actorsToMarkSeen = [];
        ushort actorListHandle = Word(data, 0x4FD2);
        if (actorListHandle != 0)
        {
            byte[] actorList = world.Player.Items[actorListHandle];
            ushort actorCount = Word(actorList, 0);
            Dictionary<ushort, int> actorCells = [];
            for (int y = 0; y < world.Height; y++)
                for (int x = 0; x < world.Width; x++)
                {
                    byte index = data[0x0CF2 + (y * 64 + x) * 3 + 2];
                    if (index == 0) continue;
                    byte[] mapObject = world.MapObjects[index];
                    ushort handle = Word(mapObject, 0);
                    if (handle != 0) actorCells.Add(handle, y * 64 + x);
                }
            for (int index = 0; index < actorCount; index++)
            {
                ushort handle = Word(actorList, 4 + index * 2);
                byte[] actor = world.Player.Items[handle];
                if (actor[22] >= world.Height || actor[23] >= world.Width) continue;
                int cell = actorCells[handle], x = cell % 64, y = cell / 64;
                if (!EpisodeTwoEntityGraphicsRules.IsVisible(data, new((short)x, (short)y), actor[1],
                        creatureDefinitions, terrainDefinitions, mapMode: true)) continue;
                bool mirrored = EpisodeTwoEntityGraphicsRules.ShouldDraw(data, actor, creatureDefinitions);
                ushort icon = EpisodeTwoEntityGraphicsRules.ReadIconResourceId(creatureDefinitions, actor[1]);
                visibleActorsByCell.Add(cell, (actor, icon, mirrored));
                visibleActorsInRosterOrder.Add((cell, actor, icon, mirrored));
                actorsToMarkSeen.Add(actor);
            }
        }
        for (int y = 0; y < world.Height; y++)
            for (int x = 0; x < world.Width; x++)
            {
                int cell = y * 64 + x, offset = 0x0CF2 + cell * 3;
                byte objectIndex = data[offset + 2];
                if ((data[offset + 1] & 2) == 0 || objectIndex == 0) continue;
                if (!TryReadFloorIcon(image, world.Player.Items, data,
                        Word(world.MapObjects[objectIndex], 2), out ushort icon))
                    throw new NotSupportedException("C2 visible floor contents have an unrecovered item record or icon.");
                if (icon != 0) visibleFloorIcons.Add(cell, icon);
            }
        var recipes = fixture.GetProperty("tiles").EnumerateArray()
            .Where(tile => tile.GetProperty("level").GetUInt16() == level ||
                level == 4 && data[0x4fce] == 0 && tile.GetProperty("level").GetUInt16() == 3 &&
                tile.GetProperty("flags").GetByte() == 6 && tile.GetProperty("terrain").GetByte() is >= 134 and <= 138)
            .ToDictionary(tile => (tile.GetProperty("terrain").GetByte(), tile.GetProperty("flags").GetByte()));
        // CASTLE2 1088:089e paints the lit down stair with the same white fill and icon 5.
        if (level is 3 or 4) recipes.TryAdd((19, 38), recipes[(19, 34)]);
        if (level == 4 && data[0x4fce] == 0)
        {
            // Retained town tiles use their ordinary fill under light. The object pass adds contents.
            foreach (byte tile in new byte[] { 0, 1, 3, 4, 8, 16, 87, 88, 89, 98, 99, 100, 101, 102 })
                recipes.TryAdd((tile, 6), recipes[(tile, 2)]);
            foreach (byte tile in new byte[] { 1, 60, 74 })
                recipes.TryAdd((tile, 38), recipes[(tile, 2)]);
            recipes.TryAdd((11, 39), recipes[(11, 2)]);
            recipes.TryAdd((97, 7), recipes[(97, 2)]);
        }
        if (level == 3) recipes.TryAdd((19, 46), recipes[(19, 34)]);
        // The lit room floor beneath the pile uses the same pattern brush (0x9201).
        if (level == 3) recipes.TryAdd((2, 38), recipes[(2, 2)]);
        // Both glyph states use the room floor. The object selector below adds the exposed icon.
        if (level == 3) recipes.TryAdd((61, 39), recipes[(61, 2)]);
        if (level == 3) recipes.TryAdd((61, 55), recipes[(2, 2)]);
        if (level == 3) recipes.TryAdd((34, 35), recipes[(34, 3)]);
        if (level == 3) recipes.TryAdd((25, 6), recipes[(25, 2)]);
        var objectRecipes = fixture.GetProperty("mapObjectOverrides").EnumerateArray()
            .Where(tile => tile.GetProperty("level").GetUInt16() == level)
            .ToDictionary(tile => (tile.GetProperty("terrain").GetByte(), tile.GetProperty("flags").GetByte(),
                tile.GetProperty("mapObjectFlags").GetByte()));
        JsonElement blank = fixture.GetProperty("emptyGeneratedScenes").EnumerateArray()
            .Single(scene => scene.GetProperty("level").GetUInt16() == level);
        ushort background = checked((ushort)blank.GetProperty("operations")[0][1].GetInt32());
        Dictionary<ushort, SceneBrush> brushes = [];
        List<SceneDraw> operations = [];
        void AddBrushes(JsonElement recipe)
        {
            foreach (JsonElement item in recipe.GetProperty("brushes").EnumerateArray())
            {
                string kind = item.GetProperty("kind").GetString()!;
                ushort id = checked((ushort)item.GetProperty("id").GetInt32());
                if (kind == "pen") continue;
                SceneBrush brush = kind switch
                {
                    "color" => new(id, Color(item.GetProperty("value").GetInt32()), null),
                    "bitmap" => new(id, null, checked((ushort)item.GetProperty("value").GetInt32())),
                    _ => throw new InvalidDataException($"Unknown Episode Two terrain brush kind {kind}.")
                };
                if (brushes.TryGetValue(id, out SceneBrush? existing) && existing != brush)
                    throw new InvalidDataException($"Conflicting Episode Two terrain brush {id}.");
                brushes[id] = brush;
            }
        }
        void AddRecipe(JsonElement recipe, int x, int y, ushort? tileIcon = null)
        {
            foreach (SceneDraw draw in recipe.GetProperty("operations").EnumerateArray().Select(ReadOperation))
            {
                SceneDraw selectedDraw = draw;
                if (tileIcon.HasValue && draw.Kind == 2)
                {
                    ushort selectedIcon = tileIcon.Value;
                    tileIcon = null;
                    if (selectedIcon == 0) continue;
                    selectedDraw = draw with { ResourceId = selectedIcon };
                }
                operations.Add(selectedDraw with { X = checked((short)(selectedDraw.X + x * 32)), Y = checked((short)(selectedDraw.Y + y * 32)) });
            }
            if (tileIcon is ushort remainingIcon) AddActorIcon(remainingIcon, x, y, false);
            AddBrushes(recipe);
        }
        void AddActorIcon(ushort icon, int x, int y, bool mirrored)
        {
            if (icon != 0) operations.Add(new(2, icon, checked((short)(x * 32)), checked((short)(y * 32)), 32, 32, mirrored));
        }
        void AddActorTile(JsonElement recipe, int x, int y, ushort icon, bool mirrored, ushort floorIcon = 0,
            ushort? tileIcon = null)
        {
            if (mirrored)
            {
                SceneDraw[] draws = recipe.GetProperty("operations").EnumerateArray().Select(ReadOperation).ToArray();
                // CASTLE2 composites the reversed actor over the tile fill on both paint passes.
                var tile = (recipe.GetProperty("terrain").GetByte(), recipe.GetProperty("flags").GetByte());
                if (draws.Length == 1 && tileIcon is null &&
                    (draws[0].ResourceId == 0x9200 && (floorIcon != 0 || level == 3 && (data[0x4fce] == 1 || tile == (10, 34))) ||
                     (level == 3 && tile == (8, 6) || level == 4 && data[0x4fce] == 0 && tile is (4 or 8, 2)) && floorIcon == 0 && draws[0].ResourceId == 0x9103))
                {
                    AddRecipe(recipe, x, y);
                    AddActorIcon(floorIcon, x, y, false);
                    AddActorIcon(icon, x, y, true);
                    return;
                }
                if (draws.Length != 2 || draws[0].Kind != 1 || draws[0].Width != 32 || draws[0].Height != 32 ||
                    draws[1].Kind != 2 || draws[1].Width != 32 || draws[1].Height != 32)
                    throw new NotSupportedException("C2 generated-floor mirrored actor composite requires an uncaptured tile pattern.");
            }
            AddRecipe(recipe, x, y, tileIcon);
            // Native 1088:08fa exits its mirrored bitmap path before drawing floor contents.
            if (floorIcon != 0 && !mirrored) AddActorIcon(floorIcon, x, y, false);
            AddActorIcon(icon, x, y, mirrored);
        }
        for (int y = 0; y < world.Height; y++)
        {
            int x = 0;
            while (x < world.Width)
            {
                int offset = 0x0CF2 + (y * 64 + x) * 3;
                byte terrain = data[offset], flags = data[offset + 1];
                if ((flags & 2) == 0)
                {
                    int start = x++;
                    while (x < world.Width && (data[0x0CF2 + (y * 64 + x) * 3 + 1] & 2) == 0) x++;
                    operations.Add(new(1, background, checked((short)(start * 32)), checked((short)(y * 32)),
                        checked((short)((x - start) * 32)), 32));
                    continue;
                }
                if (terrain <= 15 && data[offset + 2] == 0)
                {
                    int start = x++;
                    while (x < world.Width)
                    {
                        int next = 0x0CF2 + (y * 64 + x) * 3;
                        if ((data[next + 1] & 2) == 0 || data[next] != terrain || data[next + 2] != 0) break;
                        x++;
                    }
                    if (!recipes.TryGetValue((terrain, (byte)2), out JsonElement recipe))
                        throw new NotSupportedException($"C2 terrain tile {terrain}/2 has no native base-fill recipe.");
                    SceneDraw[] draws = recipe.GetProperty("operations").EnumerateArray().Select(ReadOperation).ToArray();
                    if (draws.Length != 1 || draws[0].Kind != 1 || draws[0].Width != 32 || draws[0].Height != 32)
                        throw new InvalidDataException($"C2 ordinary terrain tile {terrain} no longer has its native single-fill operation.");
                    SceneDraw draw = draws[0] with { X = checked((short)(start * 32)), Y = checked((short)(y * 32)),
                        Width = checked((short)((x - start) * 32)) };
                    operations.Add(draw);
                    AddBrushes(recipe);
                    continue;
                }
                if ((level == 3 && data[0x4fce] is 0 or 4 || level == 4 && data[0x4fce] == 0) && terrain == 121 && flags is 6 or 7)
                {
                    // The retained town building has no draw in the native arrival.
                    x++;
                    continue;
                }
                if ((level == 3 && data[0x4fce] is 0 or 4 || level == 4 && data[0x4fce] == 0) && terrain is 132 or 139 && flags == 6 && data[offset + 2] == 0)
                {
                    short left = (short)(x * 32), top = (short)(y * 32);
                    operations.Add(new(1, 0x9103, left, top, 32, 32));
                    AddSymbol(operations, data, terrainDefinitions[0xf7 + terrain * 4], left, top);
                    brushes[0x9103] = new(0x9103, "#008000", null);
                    if (terrain == 132)
                    {
                        brushes[0x9001] = new(0x9001, "#c0c0c0", null);
                        brushes[0x9002] = new(0x9002, "#808080", null);
                        brushes[0x9208] = new(0x9208, null, 120);
                    }
                    x++;
                    continue;
                }
                if (level == 4 && data[0x4fce] == 0 && terrain == 140 && flags == 7)
                {
                    AddRecipe(recipes[(3, 2)], x, y);
                    AddActorIcon(53, x, y, false);
                    x++;
                    continue;
                }
                if (level == 3 && terrain is 18 or 19 && flags == 6 && data[offset + 2] == 0)
                {
                    short left = (short)(x * 32), top = (short)(y * 32);
                    brushes[0x9000] = new(0x9000, "#ffffff", null);
                    operations.Add(new(1, 0x9000, left, top, 32, 32));
                    AddSymbol(operations, data, terrainDefinitions[0xf7 + terrain * 4], left, top);
                    x++;
                    continue;
                }
                if (level == 3 && terrain == 40 && flags == 6 && data[offset + 2] == 0)
                {
                    short left = (short)(x * 32), top = (short)(y * 32);
                    brushes[0x9001] = new(0x9001, "#c0c0c0", null);
                    operations.Add(new(1, 0x9001, left, top, 32, 32));
                    int bitmap = terrainDefinitions[0xf6 + terrain * 4] & 0x3f;
                    operations.Add(new(3, data[0x51d + bitmap], left, top, 32, 32));
                    x++;
                    continue;
                }
                if (!recipes.TryGetValue((terrain, flags), out JsonElement special))
                    throw new NotSupportedException($"C2 visible terrain tile {terrain}/{flags} has no native painter recipe.");
                JsonElement tileRecipe = special;
                ushort? objectIcon = null;
                byte objectIndex = data[offset + 2];
                if (objectIndex != 0)
                {
                    byte[] mapObject = world.MapObjects[objectIndex];
                    if (mapObject.Length != 8) throw new NotSupportedException("C2 map-object terrain selector has an unrecovered record shape.");
                    if (terrainDefinitions[0xf7 + terrain * 4] == 11 && (flags & 0x10) == 0)
                        objectIcon = data[0x0516 + (mapObject[4] & 0x7f)];
                    else if (objectRecipes.TryGetValue((terrain, flags, (byte)(mapObject[4] & 0x7f)), out JsonElement objectRecipe))
                        tileRecipe = objectRecipe;
                    else if (level == 4 && terrain == 34 && flags == 3 && Word(mapObject, 2) != 0)
                        throw new NotSupportedException($"C2 level-four terrain 34/3 map-object selector {mapObject[4] & 0x7f} has no captured native recipe.");
                }
                int cell = y * 64 + x;
                visibleFloorIcons.TryGetValue(cell, out ushort floorIcon);
                if (visibleActorsByCell.TryGetValue(cell, out var actorAtCell))
                    AddActorTile(tileRecipe, x, y, actorAtCell.Icon, actorAtCell.Mirrored, floorIcon, objectIcon);
                else
                {
                    AddRecipe(tileRecipe, x, y, objectIcon);
                    if (floorIcon != 0) AddActorIcon(floorIcon, x, y, false);
                }
                x++;
            }
        }
        foreach ((int cell, _, ushort icon, bool mirrored) in visibleActorsInRosterOrder)
        {
            int x = cell % 64, y = cell / 64;
            int offset = 0x0CF2 + cell * 3;
            byte terrain = data[offset], flags = data[offset + 1], objectIndex = data[offset + 2];
            if (level == 3 && terrain == 1 && flags == 32)
            {
                // 1088:08fa uses white for reversed icons and a patterned brush for ordinary icons.
                if (!mirrored)
                {
                    brushes[0x9200] = new(0x9200, null, 2);
                    operations.Add(new(1, 0x9200, (short)(x * 32), (short)(y * 32), 32, 32, PatternOriginY: 6));
                    AddActorIcon(icon, x, y, false);
                    continue;
                }
                brushes[0x9000] = new(0x9000, "#ffffff", null);
                operations.Add(new(1, 0x9000, (short)(x * 32), (short)(y * 32), 32, 32));
                AddActorIcon(icon, x, y, true);
                continue;
            }
            if ((flags & 2) == 0 || !recipes.TryGetValue((terrain, flags), out JsonElement recipe))
                throw new NotSupportedException("C2 visible actor repaint requires an uncaptured terrain tile recipe.");
            ushort? tileIcon = null;
            if (objectIndex != 0)
            {
                byte[] mapObject = world.MapObjects[objectIndex];
                if (terrainDefinitions[0xf7 + terrain * 4] == 11 && (flags & 0x10) == 0)
                    tileIcon = data[0x0516 + (mapObject[4] & 0x7f)];
                else if (objectRecipes.TryGetValue((terrain, flags, (byte)(mapObject[4] & 0x7f)), out JsonElement objectRecipe))
                    recipe = objectRecipe;
                else if (level == 4 && terrain == 34 && flags == 3 && Word(mapObject, 2) != 0)
                    throw new NotSupportedException($"C2 level-four terrain 34/3 map-object selector {mapObject[4] & 0x7f} has no captured native recipe.");
            }
            visibleFloorIcons.TryGetValue(cell, out ushort floorIcon);
            AddActorTile(recipe, x, y, icon, mirrored, floorIcon, tileIcon);
        }
        if (!brushes.ContainsKey(background))
        {
            JsonElement brush = blank.GetProperty("brushes").EnumerateArray()
                .Single(item => item.GetProperty("id").GetUInt16() == background);
            brushes.Add(background, new(background, Color(brush.GetProperty("value").GetInt32()), null));
        }
        if (operations.Any(draw => draw.Kind == 1 && !brushes.ContainsKey(draw.ResourceId)))
            throw new NotSupportedException("C2 terrain composition uses a background brush outside the captured native brush catalog.");
        return (operations, brushes, actorsToMarkSeen);
    }

    internal static string GeneratedSceneInputHash(ReadOnlySpan<byte> data)
    {
        if (data.Length < 0x6000) throw new ArgumentException("Expected C2 scene data.", nameof(data));
        byte[] input = data[..0x6000].ToArray();
        input.AsSpan(0x4E02, 8).Clear();
        return Convert.ToHexStringLower(SHA256.HashData(input));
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
        if (length == 12)
        {
            if (entry[0].GetInt32() != 3)
                throw new InvalidDataException("Episode Two scene fixture contains an unsupported native GDI operation.");
            bool mirroredNativeBitmap = entry[6].GetInt32() == 31 && entry[7].GetInt32() == 0 &&
                entry[8].GetInt32() == 0xffe0 && entry[9].GetInt32() == 32;
            return new(3, checked((ushort)entry[1].GetInt32()), checked((short)entry[2].GetInt32()),
                checked((short)entry[3].GetInt32()), checked((short)entry[4].GetInt32()),
                checked((short)entry[5].GetInt32()), mirroredNativeBitmap);
        }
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

    internal static List<SceneDraw> ReadOperations(JsonElement entries)
    {
        JsonElement.ArrayEnumerator operations = entries.EnumerateArray();
        JsonElement[] rows = operations.ToArray();
        List<SceneDraw> result = [];
        for (int i = 0; i < rows.Length;)
        {
            if (i + 3 < rows.Length && TryReadPatternMirroredIcon(rows, i, out SceneDraw[] mirroredIcon))
            {
                result.AddRange(mirroredIcon);
                i += 4;
                continue;
            }
            if (i + 4 < rows.Length && TryReadCompatibleIconComposite(rows, i, out SceneDraw[] composite))
            {
                result.AddRange(composite);
                i += 5;
                continue;
            }
            SceneDraw draw = ReadOperation(rows[i++]);
            if (draw.Kind == 3 && draw.ResourceId == 0)
                throw new NotSupportedException("Episode Two scene rendering cannot resolve this native compatible-bitmap sequence.");
            result.Add(draw);
        }
        return result;
    }

    static bool TryReadPatternMirroredIcon(JsonElement[] rows, int index, out SceneDraw[] composite)
    {
        composite = [];
        SceneDraw fill = ReadOperation(rows[index]);
        SceneDraw firstCopy = ReadOperation(rows[index + 1]);
        SceneDraw icon = ReadOperation(rows[index + 2]);
        SceneDraw finalCopy = ReadOperation(rows[index + 3]);
        if (fill.Kind != 1 || fill.X != 0 || fill.Y != 0 || fill.Width != 32 || fill.Height != 32 ||
            firstCopy.Kind != 3 || firstCopy.ResourceId != 0 || firstCopy.X != 0 || firstCopy.Y != 0 || !firstCopy.Mirrored ||
            icon.Kind != 2 || icon.X != 0 || icon.Y != 0 || icon.Width != 32 || icon.Height != 32 ||
            finalCopy.Kind != 3 || finalCopy.ResourceId != 0 || !finalCopy.Mirrored ||
            firstCopy.Width != finalCopy.Width || firstCopy.Height != finalCopy.Height ||
            rows[index + 1][6].GetInt32() != rows[index + 3][6].GetInt32() ||
            rows[index + 1][7].GetInt32() != rows[index + 3][7].GetInt32() ||
            rows[index + 1][8].GetInt32() != rows[index + 3][8].GetInt32() ||
            rows[index + 1][9].GetInt32() != rows[index + 3][9].GetInt32() ||
            rows[index + 1][10].GetInt32() != 32 || rows[index + 1][11].GetInt32() != 204 ||
            rows[index + 3][10].GetInt32() != 32 || rows[index + 3][11].GetInt32() != 204)
            return false;
        composite = [fill with { X = finalCopy.X, Y = finalCopy.Y },
            icon with { X = finalCopy.X, Y = finalCopy.Y, Mirrored = true }];
        return true;
    }

    static bool TryReadCompatibleIconComposite(JsonElement[] rows, int index, out SceneDraw[] composite)
    {
        composite = [];
        SceneDraw fill = ReadOperation(rows[index]);
        SceneDraw baseIcon = ReadOperation(rows[index + 1]);
        SceneDraw firstCopy = ReadOperation(rows[index + 2]);
        SceneDraw overlay = ReadOperation(rows[index + 3]);
        SceneDraw finalCopy = ReadOperation(rows[index + 4]);
        if (fill.Kind != 1 || fill.X != 0 || fill.Y != 0 || fill.Width != 32 || fill.Height != 32 ||
            baseIcon.Kind != 2 || baseIcon.X != 0 || baseIcon.Y != 0 || baseIcon.Width != 32 || baseIcon.Height != 32 ||
            firstCopy.Kind != 3 || firstCopy.ResourceId != 0 || firstCopy.X != 0 || firstCopy.Y != 0 ||
            !firstCopy.Mirrored || overlay.Kind != 2 || overlay.X != 0 || overlay.Y != 0 ||
            overlay.Width != 32 || overlay.Height != 32 || finalCopy.Kind != 3 || finalCopy.ResourceId != 0 ||
            !finalCopy.Mirrored || firstCopy.Width != finalCopy.Width || firstCopy.Height != finalCopy.Height ||
            rows[index + 2][6].GetInt32() != rows[index + 4][6].GetInt32() ||
            rows[index + 2][7].GetInt32() != rows[index + 4][7].GetInt32() ||
            rows[index + 2][8].GetInt32() != rows[index + 4][8].GetInt32() ||
            rows[index + 2][9].GetInt32() != rows[index + 4][9].GetInt32() ||
            rows[index + 2][10].GetInt32() != 32 || rows[index + 2][11].GetInt32() != 204 ||
            rows[index + 4][10].GetInt32() != 32 || rows[index + 4][11].GetInt32() != 204)
            return false;
        composite =
        [
            fill with { X = finalCopy.X, Y = finalCopy.Y },
            baseIcon with { X = finalCopy.X, Y = finalCopy.Y },
            overlay with { X = finalCopy.X, Y = finalCopy.Y, Mirrored = true }
        ];
        return true;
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

    internal static string GeneratedFloorContentsHash(RecoveredEpisodeTwoStartWorld world)
    {
        using IncrementalHash digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> encoded = stackalloc byte[4];
        Span<byte> marker = stackalloc byte[1];
        byte[] data = world.Player.Data;
        SortedSet<byte> objectIndexes = [];
        HashSet<byte> floorIndexes = [];
        for (int y = 0; y < world.Height; y++)
            for (int x = 0; x < world.Width; x++)
            {
                int offset = 0x0CF2 + (y * 64 + x) * 3;
                byte index = data[offset + 2];
                if (index == 0) continue;
                objectIndexes.Add(index);
                if ((data[offset + 1] & 2) != 0) floorIndexes.Add(index);
            }
        foreach (byte index in objectIndexes)
        {
            marker[0] = index;
            digest.AppendData(marker);
            if (!world.MapObjects.TryGetValue(index, out byte[]? mapObject))
            {
                marker[0] = 0;
                digest.AppendData(marker);
                continue;
            }
            byte[] normalizedMapObject = mapObject.ToArray();
            if (normalizedMapObject.Length >= 2) normalizedMapObject.AsSpan(0, 2).Clear();
            if (normalizedMapObject.Length >= 4) normalizedMapObject.AsSpan(2, 2).Clear();
            AppendGeneratedFloorRecord(digest, normalizedMapObject);
            if (!floorIndexes.Contains(index) || mapObject.Length < 4) continue;
            ushort rootHandle = Word(mapObject, 2);
            if (rootHandle == 0)
            {
                marker[0] = 0;
                digest.AppendData(marker);
                continue;
            }
            marker[0] = 1;
            digest.AppendData(marker);
            if (!world.Player.Items.TryGetValue(rootHandle, out byte[]? root))
            {
                marker[0] = 2;
                digest.AppendData(marker);
                continue;
            }
            byte[] normalizedRoot = root.ToArray();
            bool validList = root.Length >= 40 && (root[9] & 0x80) != 0;
            if (!validList)
            {
                AppendGeneratedFloorRecord(digest, normalizedRoot);
                continue;
            }
            ushort count = Word(root, 36), capacity = Word(root, 38);
            validList = count <= capacity && root.Length >= 40 + capacity * 5;
            if (validList)
                for (int slot = 0; slot < capacity; slot++) normalizedRoot.AsSpan(43 + slot * 5, 2).Clear();
            AppendGeneratedFloorRecord(digest, normalizedRoot);
            if (!validList) continue;
            for (int slot = 0; slot < count; slot++)
            {
                ushort itemHandle = Word(root, 43 + slot * 5);
                if (itemHandle == 0 || !world.Player.Items.TryGetValue(itemHandle, out byte[]? item))
                {
                    marker[0] = 0;
                    digest.AppendData(marker);
                    continue;
                }
                if (item.Length < 10)
                {
                    marker[0] = 2;
                    digest.AppendData(marker);
                    AppendGeneratedFloorRecord(digest, item);
                    continue;
                }
                marker[0] = 1;
                digest.AppendData(marker);
                BinaryPrimitives.WriteUInt32LittleEndian(encoded, checked((uint)item.Length));
                digest.AppendData(encoded);
                digest.AppendData(item.AsSpan(0, 2));
                digest.AppendData(item.AsSpan(9, 1));
            }
        }
        return Convert.ToHexStringLower(digest.GetHashAndReset());
    }

    static void AppendGeneratedFloorRecord(IncrementalHash digest, byte[] record)
    {
        Span<byte> length = stackalloc byte[4];
        digest.AppendData([1]);
        BinaryPrimitives.WriteUInt32LittleEndian(length, checked((uint)record.Length));
        digest.AppendData(length);
        digest.AppendData(record);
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
        if (index < 0) throw new NotSupportedException($"Episode Two scene rendering cannot map native {type} value {id} to an original resource.");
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
