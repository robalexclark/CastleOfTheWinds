using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class BurnedTownEntryStorySelfTest
{
    static void CheckEvent19PublicInput(NeImage image)
    {
        foreach (ushort text in new ushort[] { 0x3dd, 0x36b })
        {
            var session = new OpeningGameSession(image, [45, 45, 45, 45], timeProvider: new OpeningCastingSelfTest.CastingClock());
            var levels = Levels(session);
            int connection = Enumerable.Range(0, 6).Select(slot => 0x3d92 + slot * 4)
                .First(offset => session.Data[offset + 2] == 1);
            var target = new MapPosition(session.Data[connection + 1], session.Data[connection]);
            byte index = session.Data[0xce4 + (target.Y * 64 + target.X) * 3];
            byte[] record = levels.World.MapObjects[index];
            record[5] = (byte)((19 << 2) | (record[5] & 3)); ItemStore.Put(record, 6, text);
            ushort action = MoveIntoEvent(session, target);
            Require(session.Supports(action), "Public event19 requires its operation, not a recorded text/source profile.");
            byte destination = session.Data[connection + 2]; session.Data[connection + 2] = 22;
            byte[] before = session.Data.ToArray();
            var records = session.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            bool refused = false;
            try { session.MovePlayerInput(action); }
            catch (NotSupportedException) { refused = true; }
            Require(refused && session.Data.SequenceEqual(before) && records.Count == session.ItemRecords.Count &&
                records.All(pair => session.ItemRecords.TryGetValue(pair.Key, out var current) && current.SequenceEqual(pair.Value)),
                "Unrecovered event19 destination did not refuse before changing state.");
            session.Data[connection + 2] = destination;
            if (text == 0x36b && Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length: > 0 } output)
            {
                string directory = Path.GetDirectoryName(Path.GetFullPath(output))!;
                Directory.CreateDirectory(directory);
                File.WriteAllBytes(Path.Combine(directory, "highway-modal.sav"), session.EncodeApplicationSave());
            }
            byte day = session.Data[0x4c52]; uint clock = ItemStore.Read32(session.Data, 0x3cfa);
            var entered = session.MovePlayerInput(action);
            Require(session.Data[0x4c52] == unchecked((byte)(day + (text == 0x36b ? 1 : 0))),
                "Public event19 selected the wrong recovery branch.");
            if (text == 0x36b)
            {
                Require(entered.Area == 0 && entered.Story is { Id: 0x36b } &&
                    ItemStore.Read32(session.Data, 0x3cfa) == unchecked(clock + 0xd2f00),
                    "Highway modal must retain the source area and defer ordinary movement time.");
                foreach (Action blocked in new Action[] { () => session.MovePlayerInput(40), () => session.Run(3), () => session.EncodeApplicationSave() })
                {
                    byte[] pending = session.Data.ToArray(); bool rejected = false;
                    try { blocked(); } catch (NotSupportedException) { rejected = true; }
                    Require(rejected && session.Data.SequenceEqual(pending) && session.Snapshot().Story == entered.Story,
                        "Highway modal admitted another command or lost its continuation.");
                }
                session.Data[connection + 2] = 22;
                byte[] failedClose = session.Data.ToArray();
                var failedRecords = session.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
                bool closeRefused = false;
                try { session.CloseStory(); } catch (NotSupportedException) { closeRefused = true; }
                Require(closeRefused && session.Data.SequenceEqual(failedClose) && session.Snapshot().Story == entered.Story &&
                    failedRecords.Count == session.ItemRecords.Count && failedRecords.All(pair => session.ItemRecords.TryGetValue(pair.Key, out var current) && current.SequenceEqual(pair.Value)),
                    "Failed highway continuation did not preserve its modal and exact gameplay state.");
                session.Data[connection + 2] = destination;
                entered = session.CloseStory();
                Require(entered.Area == 1 && entered.Story is null, "Highway acknowledgement did not resume entry once.");
                byte[] completed = session.Data.ToArray(); bool duplicateRefused = false;
                try { session.CloseStory(); } catch (ArgumentException) { duplicateRefused = true; }
                Require(duplicateRefused && session.Data.SequenceEqual(completed), "Duplicate highway acknowledgement repeated entry.");
            }
            else Require(entered.Area == 1 && entered.Story is null && entered.Message == OriginalTextRecovery.Read(image, text),
                "Generic event19 did not preserve its original message and immediate transition.");
        }
    }
    static OpeningSnapshot UseOriginalItem(OpeningGameSession session, ushort handle)
    {
        var snapshot = session.Snapshot();
        if (!(snapshot.UseMenu ?? []).Any(entry => entry.Handle == handle))
        {
            ushort held = snapshot.Equipment.Single(entry => entry.Slot == 7).Handle;
            if (held != 0) session.TransferItem(held, "bag");
            snapshot = session.TransferItem(handle, "hand");
        }
        var choice = (snapshot.UseMenu ?? []).Single(entry => entry.Handle == handle);
        return session.UseSelection(choice.SelectionIndex);
    }
    public static void Run(NeImage[] games)
    {
        CheckEvent19PublicInput(games[0]);
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../CastleOfTheWinds/evidence/ghidra/burned-town-entry-story-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress); using var oracle = JsonDocument.Parse(gzip);
        var root = oracle.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != games[0].Sha256 || games[0].Sha256 != "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0")
            throw new InvalidDataException("Burned-town story fixture source mismatch.");
        var traces = root.GetProperty("traces").EnumerateArray().ToDictionary(row => row.GetProperty("name").GetString()!, row => row);
        Require(traces["burned-town-first-entry"].GetProperty("pageCalls")[0][1].GetUInt16() == 3 &&
            traces["burned-town-first-entry"].GetProperty("flags").GetString() == "10" &&
            traces["burned-town-first-entry"].GetProperty("history").GetString()![6..8] == "01", "Native type7 entry page3/flag/history trace changed.");
        Require(traces["burned-town-repeat-entry"].GetProperty("pageCalls").GetArrayLength() == 0 &&
            traces["town-flag8-redirect"].GetProperty("firstConnection").GetString() == "270a1502", "Native burned-town one-time story or redirect changed.");
        var ignoredParchment = traces["town-kind20-subtype2-ignored"];
        Require(ignoredParchment.GetProperty("pageCalls").GetArrayLength() == 0 && ignoredParchment.GetProperty("messageBoxes").GetArrayLength() == 0 &&
            ignoredParchment.GetProperty("flags").GetString() == "00" && ignoredParchment.GetProperty("firstConnection").GetString() == "270a0002" &&
            ignoredParchment.GetProperty("playerBagHandles").EnumerateArray().Any(handle => handle.GetUInt16() == ignoredParchment.GetProperty("otherParchmentHandle").GetUInt16()) &&
            Convert.FromHexString(ignoredParchment.GetProperty("otherParchmentRecord").GetString()!).AsSpan().SequenceEqual(Kind20ItemFactoryRules.Create(2)),
            "Native type1 entry must ignore and retain kind20/subtype2.");
        var parchmentPrompt = traces["town-kind20-entry-prompt"];
        var messageBox = parchmentPrompt.GetProperty("messageBoxes").EnumerateArray().Single();
        Require(parchmentPrompt.GetProperty("pageCalls")[0][0].GetUInt16() == 1 && parchmentPrompt.GetProperty("pageCalls")[0][1].GetUInt16() == 2 &&
            parchmentPrompt.GetProperty("resources")[0][2].GetUInt16() == 2 &&
            messageBox.GetProperty("style").GetInt32() == 0 && messageBox.GetProperty("titleId").GetUInt16() == 0x157 &&
            messageBox.GetProperty("textId").GetUInt16() == 0x36a && messageBox.GetProperty("title").GetString() == OriginalTextRecovery.Read(games[0], 0x157) &&
            messageBox.GetProperty("text").GetString() == OriginalTextRecovery.Read(games[0], 0x36a) &&
            parchmentPrompt.GetProperty("flags").GetString() == "08" && parchmentPrompt.GetProperty("history").GetString()![4..6] == "01" &&
            parchmentPrompt.GetProperty("firstConnection").GetString() == "270a1502" &&
            parchmentPrompt.GetProperty("parchmentAllocated").GetBoolean() == false &&
            parchmentPrompt.GetProperty("playerBagHandlesBeforePrompt").EnumerateArray().Any(handle => handle.GetUInt16() == parchmentPrompt.GetProperty("parchmentHandle").GetUInt16()) &&
            !parchmentPrompt.GetProperty("playerBagHandles").EnumerateArray().Any(handle => handle.GetUInt16() == parchmentPrompt.GetProperty("parchmentHandle").GetUInt16()) &&
            parchmentPrompt.GetProperty("playerBagHandles").EnumerateArray().Any(handle => handle.GetUInt16() == ignoredParchment.GetProperty("otherParchmentHandle").GetUInt16()) &&
            Convert.FromHexString(parchmentPrompt.GetProperty("otherParchmentRecord").GetString()!).AsSpan().SequenceEqual(Kind20ItemFactoryRules.Create(2)),
            "Native kind20/subtype1 prompt, page2, consumption, flag and redirect changed.");
        var townEvents = traces["town-flag16-events"];
        Require(townEvents.GetProperty("indices")[0].GetByte() == 3 && townEvents.GetProperty("indices")[1].GetByte() == 4,
            "Native burned-town object indices changed.");
        foreach (string index in new[] { "3", "4" })
        {
            byte[] mapObject = Convert.FromHexString(townEvents.GetProperty("objects").GetProperty(index).GetString()!);
            Require(mapObject[5] >> 2 == 19 && ItemStore.Word(mapObject, 6) == 0x36b, "Native post-quest event19 record changed.");
        }
        var highwayEvents = root.GetProperty("highwayEvents").EnumerateArray().ToArray();
        Require(highwayEvents.Length == 2 && highwayEvents[0].GetProperty("nativeLoaderArgs")[0][1].GetUInt16() == 0 &&
            highwayEvents[1].GetProperty("nativeLoaderArgs")[0][1].GetUInt16() == 1 &&
            highwayEvents.All(row => row.GetProperty("nativeLoaderArgs")[0][2].GetUInt16() == 7 &&
                row.GetProperty("clockDelta").GetUInt32() == 0x000d2f00 && row.GetProperty("attributeRecoveryCalls").GetInt32() == 24),
            "Native highway dispatcher no longer resolves both level7 links through its 24-hour recovery branch.");
        var fixedDungeonEvents = root.GetProperty("fixedDungeonEvents").EnumerateArray().ToArray();
        string[] fixedRoutes = fixedDungeonEvents.Select(row =>
        {
            int[] position = row.GetProperty("position").EnumerateArray().Select(value => value.GetInt32()).ToArray();
            ushort[] args = row.GetProperty("nativeLoaderArgs").EnumerateArray().Single().EnumerateArray().Select(value => value.GetUInt16()).ToArray();
            byte[] mapObject = Convert.FromHexString(row.GetProperty("object").GetString()!);
            Require(mapObject[5] >> 2 == 7, "A fixed dungeon connection cell is not the native event7 object.");
            return $"{row.GetProperty("level").GetUInt16()}:{position[0]},{position[1]}:{string.Join(',', args)}";
        }).ToArray();
        Require(fixedRoutes.SequenceEqual(["7:11,0:0,0,8", "8:12,0:0,0,9", "8:12,39:0,2,7", "9:12,23:0,2,8"]),
            "Native fixed-dungeon event7 dispatch no longer resolves levels7–9 and their cached returns.");

        var sessionClock = new OpeningCastingSelfTest.CastingClock();
        var session = new OpeningGameSession(games[0], [45, 45, 45, 45], randomSeed: 0x12345678,
            timeProvider: new OpeningCastingSelfTest.CastingClock(), animationTimeProvider: sessionClock);
        var levels = Levels(session);
        // Native stair arrivals can reveal nearby cells; compare the map while masking only that exploration bit.
        // Stair arrival runs the destination scheduler, which can change the dynamic object-reference plane.
        bool SameLevelGeometry(byte[] expected) => Enumerable.Range(0, 0x3000).All(offset => offset % 3 == 2 ||
            expected[offset] == session.Data[0xce2 + offset] || offset % 3 == 1 &&
            (expected[offset] & 0xfd) == (session.Data[0xce2 + offset] & 0xfd));
        // Stair commands advance destination schedulers, so actors and doors can change on a cached return.
        bool SameStairLayout(byte[] expected) => Enumerable.Range(0, 0x3000).All(offset => offset % 3 != 0 ||
            expected[offset] is not (18 or 19) || expected[offset] == session.Data[0xce2 + offset]);
        var sessionItems = Items(session);
        ushort glyph = sessionItems.Allocate(Kind20ItemFactoryRules.Create(1));
        Require(sessionItems.Append(sessionItems.PlayerSlot(13), glyph), "Could not add the recovered level6 parchment to the player bag.");
        var glyphPage = UseOriginalItem(session, glyph);
        Require(glyphPage.Story is { Id: 2 } page && page.Text == StoryTextRecovery.Read(games[0], 2, false) &&
            (session.Data[0x4eb7] & 8) != 0 && session.Data[0x4d30] == 1 && !sessionItems.Records.ContainsKey(glyph),
            "Using the native level6 parchment did not establish its burned-town flag and page2 state.");
        session.CloseStory();
        levels.Enter(1, 0);
        Require(session.Data[0x3d94 + 36] == 21 && session.Data[0x3d95 + 36] == 2, "Town entry did not redirect its native first connection.");
        var burnedExit = new MapPosition(session.Data[0x3d93 + 36], session.Data[0x3d92 + 36]);
        ushort enterAction = MoveIntoEvent(session, burnedExit);
        Require(session.Supports(enterAction), "Native town connection to burned town is not admitted.");
        var entered = session.MovePlayerInput(enterAction);
        Require(entered.Area == 21 && entered.Story?.Id == 3 && session.Data[0x4d31] == 1 && (session.Data[0x4eb7] & 24) == 24,
            "Public town event did not enter level21 and present page3 exactly once.");
        _ = session.Scene();
        var continuation = session.CloseStory();
        Require(continuation.Story?.Id == 4 && continuation.Story.Text == StoryTextRecovery.Read(games[0], 4, false),
            "Burned-town page3 window did not advance to its native second page4.");
        session.CloseStory();

        ushort returnAction = MoveIntoEvent(session, new(13, 0));
        Require(session.Supports(returnAction), "Burned-town north return exit is not admitted.");
        var returned = session.MovePlayerInput(returnAction);
        Require(returned.Area == 1 && returned.Story is null, "Burned-town return did not restore the town without repeating page3.");
        foreach (byte index in new byte[] { 3, 4 })
        {
            byte[] mapObject = levels.World.MapObjects[index];
            Require(mapObject[5] >> 2 == 19 && ItemStore.Word(mapObject, 6) == 0x36b, "Town return did not install native event19 records.");
        }
        _ = session.Scene();

        enterAction = MoveIntoEvent(session, burnedExit);
        Require(session.Supports(enterAction), "Burned-town revisit was not admitted.");
        var revisited = session.MovePlayerInput(enterAction);
        Require(revisited.Area == 21 && revisited.Story is null && session.Data[0x4d31] == 1,
            "Burned-town revisit repeated page3 or lost its native story history.");
        foreach (ushort level in Enumerable.Range(7, 14).Select(value => (ushort)value))
            Require(!levels.CanEnterPlayerRoute(level, 0), $"Unconnected level{level} became enterable from the burned-town route.");

        returnAction = MoveIntoEvent(session, new(13, 0));
        Require(session.MovePlayerInput(returnAction).Area == 1, "Burned-town revisit did not return to the town before the highway route.");
        foreach (byte index in new byte[] { 3, 4 })
            Require(levels.World.MapObjects[index][5] >> 2 == 19 && ItemStore.Word(levels.World.MapObjects[index], 6) == 0x36b,
                "Burned-town revisit lost the town highway event.");

        var highway = highwayEvents[0];
        ItemStore.Put32(session.Data, 0x3cfa, highway.GetProperty("clockBefore").GetUInt32());
        session.Data[0x4c52] = highway.GetProperty("dayBefore").GetByte();
        ItemStore.Put(session.Data, 0x4cfc, highway.GetProperty("healthBefore").GetUInt16());
        ItemStore.Put(session.Data, 0x4cfe, highway.GetProperty("maximumHealth").GetUInt16());
        ItemStore.Put(session.Data, 0x4d00, highway.GetProperty("manaBefore").GetUInt16());
        ItemStore.Put(session.Data, 0x4d02, highway.GetProperty("maximumMana").GetUInt16());
        uint highwayClockBefore = ItemStore.Read32(session.Data, 0x3cfa);
        ItemStore.Put(session.Data, 0x4c6e, 1);
        ushort highwayAction = MoveIntoEvent(session, new(0, 22));
        Require(session.Supports(highwayAction), "Recovered Bjarnarhaven highway event is not admitted.");
        var reachedSeven = session.MovePlayerInput(highwayAction);
        Require(reachedSeven.Area == 1 && reachedSeven.Story is { Id: 0x36b } highwayStory &&
            highwayStory.Text == OriginalTextRecovery.Read(games[0], 0x36b) && highwayStory.Title == OriginalTextRecovery.Read(games[0], 0x157) &&
            ItemStore.Read32(session.Data, 0x3cfa) - highwayClockBefore == highway.GetProperty("clockDelta").GetUInt32() &&
            session.Data[0x4c52] == 2 && ItemStore.Word(session.Data, 0x4cfc) == 33 && ItemStore.Word(session.Data, 0x4d00) == 22,
            "Highway event did not apply native recovery before its source-area modal.");
        Require(session.CloseStory().Area == 7, "Highway modal acknowledgement did not enter level7.");
        Require(levels.CanEnter(8, 0) && !levels.CanEnter(9, 0), "Level9 must remain inaccessible until its native level8 link is reached.");
        ushort northExit = MoveIntoEvent(session, new(11, 0));
        var reachedEight = session.MovePlayerInput(northExit);
        Require(reachedEight.Area == 8 && levels.CanEnter(7, 2) && levels.CanEnter(9, 0), "Level7 north exit did not enter floor8 with its cached return and native level9 route.");
        _ = session.Scene();
        Require(reachedEight.X == 12 && reachedEight.Y == 39, "Level8 did not place the player at its native south entry.");
        ushort[] northConnectionRoute = FindDungeonRoute(session, games[0], new(12, 1), allowEncounters: true);
        Require(northConnectionRoute.Length != 0, "Level8's deterministic public-route map has no eight-direction route from its south entry to the north event approach.");
        ushort northExitToNine = MoveIntoEvent(session, new(12, 0));
        var reachedNine = session.MovePlayerInput(northExitToNine);
        Require(reachedNine.Area == 9 && reachedNine.X == 12 && reachedNine.Y == 23 && levels.CanEnter(8, 2),
            "Level8 north exit did not enter fixed floor9 at its native arrival with the cached return route.");
        for (int y = 22; y >= 9; y--)
        {
            Require(session.Supports(1), $"Level9's native central route is blocked north of y={y + 1}.");
            var step = session.MovePlayerInput(1);
            Require(step.Area == 9 && step.X == 12 && step.Y == y, $"Level9 northward walk stopped before the search corridor at y={y}.");
        }
        ItemStore.Put32(session.Data, 0x4eb2, 0x12345678);
        var searched = session.MovePlayerInput(42);
        int hiddenDoorCell = 0xce2 + (8 * 64 + 12) * 3;
        Require(session.Data[hiddenDoorCell] == 16 && searched.Message == OriginalTextRecovery.Read(games[0], 0x23c),
            "Public search input did not reveal level9's native secret wall or report its recovered message.");
        _ = session.MovePlayerInput(1);
        Require(session.Data[hiddenDoorCell] == 17, "The first northward step did not open the revealed secret door.");
        var crossedDoor = session.MovePlayerInput(1);
        Require(crossedDoor.Area == 9 && crossedDoor.X == 12 && crossedDoor.Y == 7, "The second northward step did not cross the opened secret door.");
        for (int y = 6; y >= 3; y--)
        {
            Require(session.Supports(1), $"Level9's native central route is blocked north of y={y + 1}.");
            var step = session.MovePlayerInput(1);
            Require(step.Area == 9 && step.X == 12 && step.Y == y, $"Level9 northward walk did not reach the down stair at y={y}.");
        }
        int level9Down = 0x3d86 + 9 * 36 + 12 + 2 * 4;
        int level9DownCell = 0xce2 + (session.Data[level9Down] * 64 + session.Data[level9Down + 1]) * 3;
        Require(session.Data[level9Down] == 3 && session.Data[level9Down + 1] == 12 && session.Data[level9Down + 2] == 10 &&
            session.Data[level9Down + 3] == 0 && session.Data[level9DownCell] == 19 && levels.CanEnter(10, 0) && levels.CanEnterPlayerRoute(10, 0) &&
            !levels.CanEnterPlayerRoute(10, 1) && levels.CanEnterPlayerRoute(10, ushort.MaxValue) && !levels.CanEnterPlayerRoute(11, 0),
            "Level9's native down stair or the guarded level10 boundary changed.");
        byte[] level9BeforeWrongRoute = session.Data.ToArray(); string? wrongLevel10Refusal = null;
        try { levels.RequirePlayerRoute(10, 1); } catch (NotSupportedException error) { wrongLevel10Refusal = error.Message; }
        Require(wrongLevel10Refusal == "Native1050:097a player transition requires a current metadata connection to the requested destination and entry." &&
            level9BeforeWrongRoute.AsSpan().SequenceEqual(session.Data),
            "Level10 entry must refuse explicitly without changing the level9 session.");
        _ = session.Scene();
        Require(HasRecordedStairEntry(session, 10) && session.Supports(10), "The level9 native down stair must be available to player input.");
        byte[] beforeRandomLevel10 = session.Data.ToArray(); string? randomLevel10Refusal = null;
        try { levels.RequirePlayerRoute(10, ushort.MaxValue); } catch (NotSupportedException error) { randomLevel10Refusal = error.Message; }
        Require(randomLevel10Refusal is null &&
            beforeRandomLevel10.AsSpan().SequenceEqual(session.Data),
            "Random level10 construction preflight must succeed without changing the level9 session.");
        var reachedTen = session.MovePlayerInput(10);
        int level10 = 0x3d86 + 10 * 36;
        int level10Entry = level10 + 12;
        int level10ArrivalCell = 0xce2 + (session.Data[level10Entry] * 64 + session.Data[level10Entry + 1]) * 3;
        int level10Down = level10 + 12 + 2 * 4;
        int level10SecondDown = level10 + 12 + 3 * 4;
        Require(reachedTen.Area == 10 && ItemStore.Read32(session.Data, 0x4e48 + 10 * 4) == 0xee803e6f &&
            session.Data[level10Entry] == 3 && session.Data[level10Entry + 1] == 43 && session.Data[level10Down] == 41 && session.Data[level10Down + 1] == 8 &&
            levels.World.Width == session.Data[level10 + 11] && levels.World.Height == session.Data[level10 + 10] &&
            session.Data[0x4d1c] == session.Data[level10Entry] && session.Data[0x4d1d] == session.Data[level10Entry + 1] &&
            session.Data[level10ArrivalCell] == 18 && session.Data[level10Down + 2] == 11 && session.Data[level10Down + 3] == 0 &&
            levels.CanEnter(11, 0) && levels.CanEnter(11, 1) && levels.CanEnterPlayerRoute(11, 0) && levels.CanEnterPlayerRoute(11, 1) &&
            !levels.CanEnterPlayerRoute(11, 2) && levels.CanEnterPlayerRoute(11, ushort.MaxValue) &&
            levels.CanEnter(11, 2) && levels.CanEnter(11, 3) && !levels.CanEnterPlayerRoute(11, 3) &&
            Enumerable.Range(12, 9).All(level => !levels.CanEnterPlayerRoute((ushort)level, 0) && levels.CanEnter((ushort)level, ushort.MaxValue)),
            $"Native level9 stair did not construct the expected level10 world (arrival {session.Data[0x4d1c]},{session.Data[0x4d1d]} tile {session.Data[level10ArrivalCell]}; up metadata {session.Data[level10Entry]},{session.Data[level10Entry + 1]}; down links {session.Data[level10Down]},{session.Data[level10Down + 1]}→{session.Data[level10Down + 2]}/{session.Data[level10Down + 3]} and {session.Data[level10SecondDown]},{session.Data[level10SecondDown + 1]}→{session.Data[level10SecondDown + 2]}/{session.Data[level10SecondDown + 3]}; size {levels.World.Width}x{levels.World.Height}).");
        _ = session.Scene();
        byte[] level10Map = session.Data.Slice(0xce2, 0x3000).ToArray();
        Require(HasRecordedStairEntry(session, 9), "Level10's native up stair does not admit the cached level9 return.");
        var returnedToNine = session.MovePlayerInput(9);
        Require(returnedToNine.Area == 9 && levels.CanEnter(10, 0), "Level10 up stair did not restore level9 with its level10 cache.");
        _ = session.Scene();
        Require(HasRecordedStairEntry(session, 10), "Cached level9 return lost the native down stair route to level10.");
        var revisitedTen = session.MovePlayerInput(10);
        string[] level10Differences = Enumerable.Range(0, 0x3000).Where(offset => level10Map[offset] != session.Data[0xce2 + offset])
            .Take(8).Select(offset => $"{offset:x4}:{level10Map[offset]:x2}/{session.Data[0xce2 + offset]:x2}").ToArray();
        Require(revisitedTen.Area == 10 && SameStairLayout(level10Map) &&
            Enumerable.Range(12, 9).All(level => !levels.CanEnterPlayerRoute((ushort)level, 0)),
            $"Cached level10 re-entry changed its map or opened levels12–20 (area {revisitedTen.Area}; first map deltas {string.Join(", ", level10Differences)}).");
        _ = session.Scene();
        var level10Exit = new MapPosition(session.Data[level10Down + 1], session.Data[level10Down]);
        ushort[] level10Walk = FindDungeonRoute(session, games[0], level10Exit);
        Require(level10Walk.Length == 41, $"Native clock-seeded level10 walk changed length ({level10Walk.Length}).");
        bool crossedFloorPile = false;
        foreach (ushort action in level10Walk)
        {
            var origin = new MapPosition(session.Data[0x4d1d], session.Data[0x4d1c]);
            var destination = MovementRules.GetBoundedDestination(action, origin, levels.World.Width, levels.World.Height, 0)!.Value.Position;
            int cell = 0xce2 + (destination.Y * 64 + destination.X) * 3;
            byte index = session.Data[cell + 2];
            if (index != 0)
            {
                byte[] mapObject = levels.World.MapObjects[index];
                ushort floor = ItemStore.Word(mapObject, 2);
                ushort[] contents = floor == 0 ? [] : Items(session).Contents(floor);
                Require(ItemStore.Word(mapObject, 0) == 0 && mapObject[5] >> 2 == 0 && contents.Length == 1 && Items(session).Record(contents[0])[0] == 7,
                    "Native level10 route's occupied cell is not its ordinary floor pile.");
                crossedFloorPile = true;
            }
            Require(session.Supports(action), $"Level10's native walk is blocked before ({destination.X},{destination.Y}).");
            var step = session.MovePlayerInput(action);
            Require(step.Area == 10 && session.Data[0x4d1d] == destination.X && session.Data[0x4d1c] == destination.Y,
                $"Level10's native walk stopped before ({destination.X},{destination.Y}).");
        }
        Require(crossedFloorPile && session.Data[0x4d1d] == level10Exit.X && session.Data[0x4d1c] == level10Exit.Y,
            "Native level10 walk did not cross its floor pile and reach the recorded first down stair.");
        level10Map = session.Data.Slice(0xce2, 0x3000).ToArray(); // Scheduler turns during the walk are part of the cached world.
        Require(HasRecordedStairEntry(session, 10) && session.Supports(10) && levels.CanEnterPlayerRoute(11, 0),
            "Level10's first native down stair must admit its recorded public level11 route.");
        byte[] beforeWrongLevel11Route = session.Data.ToArray(); string? wrongLevel11Refusal = null;
        try { levels.RequirePlayerRoute(11, 2); } catch (NotSupportedException error) { wrongLevel11Refusal = error.Message; }
        Require(wrongLevel11Refusal == "Native1050:097a player transition requires a current metadata connection to the requested destination and entry." &&
            beforeWrongLevel11Route.AsSpan().SequenceEqual(session.Data),
            "A non-native level11 entry must refuse before mutation.");
        var reachedEleven = session.MovePlayerInput(10);
        int level11 = 0x3d86 + 11 * 36;
        int level11Entry = level11 + 12;
        int level11SecondEntry = level11 + 12 + 4;
        int level11Down = level11 + 12 + 2 * 4;
        int level11SecondDown = level11 + 12 + 3 * 4;
        int level11ArrivalCell = 0xce2 + (session.Data[level11Entry] * 64 + session.Data[level11Entry + 1]) * 3;
        Require(reachedEleven.Area == 11 && ItemStore.Read32(session.Data, 0x4e48 + 11 * 4) == 0xee803e6f &&
            session.Data[level11Entry] == 54 && session.Data[level11Entry + 1] == 9 && session.Data[level11Down] == 55 && session.Data[level11Down + 1] == 9 &&
            session.Data[0x4d1c] == session.Data[level11Entry] && session.Data[0x4d1d] == session.Data[level11Entry + 1] &&
            session.Data[level11ArrivalCell] == 18 && session.Data[level11Entry + 2] == 10 && session.Data[level11Entry + 3] == 2 &&
            session.Data[level10SecondDown + 2] == 11 && session.Data[level10SecondDown + 3] == 1 &&
            levels.CanEnter(10, 2) && levels.CanEnter(10, 3) && levels.CanEnterPlayerRoute(10, 2) &&
            levels.CanEnterPlayerRoute(10, 3) && !levels.CanEnterPlayerRoute(10, 0) && levels.CanEnterPlayerRoute(10, ushort.MaxValue) &&
            levels.CanEnter(12, 0) && levels.CanEnter(12, 1) && !levels.CanEnterPlayerRoute(12, 2) && !levels.CanEnterPlayerRoute(12, 3) &&
            Enumerable.Range(13, 8).All(level => !levels.CanEnterPlayerRoute((ushort)level, 0) && levels.CanEnter((ushort)level, ushort.MaxValue)),
            "Native level10 stair did not construct level11 at its up-stair arrival or preserve its recorded level12 links.");
        byte[] level11Map = session.Data.Slice(0xce2, 0x3000).ToArray();
        _ = session.Scene();
        var level11Exit = new MapPosition(session.Data[level11Down + 1], session.Data[level11Down]);
        ushort[] level11Walk = FindDungeonRoute(session, games[0], level11Exit);
        Require(level11Walk.Length == 1 && level11Walk[0] == 5,
            $"Native clock-seeded level11 route changed ({level11Walk.Length} steps).");
        var level11Step = session.MovePlayerInput(level11Walk[0]);
        Require(level11Step.Area == 11 && session.Data[0x4d1c] == level11Exit.Y && session.Data[0x4d1d] == level11Exit.X,
            "The level11 native walk did not reach its first down stair.");
        level11Map = session.Data.Slice(0xce2, 0x3000).ToArray();
        Require(HasRecordedStairEntry(session, 10) && session.Supports(10), "Level11's walked down stair must admit public level12 entry.");
        var enteredTwelveByWalking = session.MovePlayerInput(10);
        int level12Metadata = 0x3d86 + 12 * 36;
        int level12FirstEntry = level12Metadata + 12;
        int level12FirstDown = level12Metadata + 12 + 2 * 4;
        int level12WalkArrival = 0xce2 + (session.Data[level12FirstEntry] * 64 + session.Data[level12FirstEntry + 1]) * 3;
        Require(enteredTwelveByWalking.Area == 12 && ItemStore.Read32(session.Data, 0x4e48 + 12 * 4) == 0xee803e6f &&
            session.Data[level12FirstEntry] == 54 && session.Data[level12FirstEntry + 1] == 9 &&
            session.Data[level12FirstDown] == 55 && session.Data[level12FirstDown + 1] == 9 &&
            session.Data[0x4d1c] == session.Data[level12FirstEntry] &&
            session.Data[0x4d1d] == session.Data[level12FirstEntry + 1] && session.Data[level12WalkArrival] == 18,
            "Walking level11's first down stair did not enter level12 at its native up stair.");
        var level12Exit = new MapPosition(session.Data[level12FirstDown + 1], session.Data[level12FirstDown]);
        ushort[] level12Walk = FindDungeonRoute(session, games[0], level12Exit);
        Require(level12Walk.Length == 1 && level12Walk[0] == 5,
            $"Native clock-seeded level12 route changed ({level12Walk.Length} steps).");
        var level12Step = session.MovePlayerInput(level12Walk[0]);
        Require(level12Step.Area == 12 && session.Data[0x4d1c] == level12Exit.Y && session.Data[0x4d1d] == level12Exit.X,
            "The level12 native walk did not reach its first down stair.");
        Require(HasRecordedStairEntry(session, 10) && session.Supports(10), "Level12's walked down stair must admit public level13 entry.");
        var enteredThirteenByWalking = session.MovePlayerInput(10);
        int level13Metadata = 0x3d86 + 13 * 36;
        int level13FirstEntry = level13Metadata + 12;
        int level13WalkArrival = 0xce2 + (session.Data[level13FirstEntry] * 64 + session.Data[level13FirstEntry + 1]) * 3;
        Require(enteredThirteenByWalking.Area == 13 && ItemStore.Read32(session.Data, 0x4e48 + 13 * 4) == 0xee803e6f &&
            session.Data[0x4d1c] == session.Data[level13FirstEntry] && session.Data[0x4d1d] == session.Data[level13FirstEntry + 1] &&
            session.Data[level13WalkArrival] == 18,
            "Walking level12's first down stair did not enter level13 at its native up stair.");
        _ = session.Scene();
        Require(HasRecordedStairEntry(session, 9) && session.Supports(9), "Level13's native up link must admit public return to level12.");
        var returnedToTwelveDown = session.MovePlayerInput(9);
        Require(returnedToTwelveDown.Area == 12 && session.Data[0x4d1c] == level12Exit.Y && session.Data[0x4d1d] == level12Exit.X,
            "Level13's first up stair did not return to level12's walked down stair.");
        _ = session.Scene();
        Require(session.Supports(1), "Level12's first down stair does not permit the one-step return to its up stair.");
        var walkedToTwelveUp = session.Move(1);
        Require(walkedToTwelveUp.Area == 12 && session.Data[0x4d1c] == session.Data[level12FirstEntry] &&
            session.Data[0x4d1d] == session.Data[level12FirstEntry + 1], "Could not walk back to level12's first up stair.");
        _ = session.Scene();
        Require(HasRecordedStairEntry(session, 9) && session.Supports(9), "Level12's native up link must admit public return to level11.");
        var returnedToElevenDown = session.MovePlayerInput(9);
        Require(returnedToElevenDown.Area == 11 && session.Data[0x4d1c] == level11Exit.Y && session.Data[0x4d1d] == level11Exit.X,
            "Level12's first up stair did not return to level11's walked down stair.");
        _ = session.Scene();
        Require(session.Supports(1), "Level11's first down stair does not permit the one-step return to its up stair.");
        var walkedToElevenUp = session.MovePlayerInput(1);
        Require(walkedToElevenUp.Area == 11 && session.Data[0x4d1c] == session.Data[level11Entry] &&
            session.Data[0x4d1d] == session.Data[level11Entry + 1], "Could not walk back to level11's first up stair.");
        level11Map = session.Data.Slice(0xce2, 0x3000).ToArray();
        _ = session.Scene();
        Require(HasRecordedStairEntry(session, 9) && session.Supports(9), "Level11's native up stair does not admit the cached public level10 return.");
        var returnedToTen = session.MovePlayerInput(9);
        Require(returnedToTen.Area == 10 && session.Data[level10Down] == session.Data[0x4d1c] && session.Data[level10Down + 1] == session.Data[0x4d1d] &&
            SameStairLayout(level10Map),
            "Level11 up stair did not restore cached level10 at its recorded down-stair entry.");
        _ = session.Scene();
        session.Data[0x4d1c] = session.Data[level10Down]; session.Data[0x4d1d] = session.Data[level10Down + 1];
        Require(HasRecordedStairEntry(session, 10), "Cached level10 return lost its native level11 down stair.");
        var revisitedEleven = session.MovePlayerInput(10);
        Require(revisitedEleven.Area == 11 && SameStairLayout(level11Map),
            "Cached level11 re-entry regenerated its map.");
        _ = session.Scene();
        Require(HasRecordedStairEntry(session, 9) && session.MovePlayerInput(9).Area == 10 && SameStairLayout(level10Map),
            "Cached level11 return did not restore the level10 map.");
        session.Data[0x4d1c] = session.Data[level10SecondDown]; session.Data[0x4d1d] = session.Data[level10SecondDown + 1];
        Require(HasRecordedStairEntry(session, 10), "Level10's second native down stair does not admit level11.");
        var reachedElevenSecond = session.MovePlayerInput(10);
        Require(reachedElevenSecond.Area == 11 && session.Data[0x4d1c] == session.Data[level11SecondEntry] &&
            session.Data[0x4d1d] == session.Data[level11SecondEntry + 1] && SameStairLayout(level11Map),
            "Level10's second native down stair did not use level11's second cached entry.");
        _ = session.Scene();
        Require(HasRecordedStairEntry(session, 9), "Level11's second native up stair does not admit the cached level10 return.");
        var returnedToTenSecond = session.MovePlayerInput(9);
        Require(returnedToTenSecond.Area == 10 && session.Data[0x4d1c] == session.Data[level10SecondDown] &&
            session.Data[0x4d1d] == session.Data[level10SecondDown + 1] && SameStairLayout(level10Map),
            "Level11's second native up stair did not restore the matching level10 entry.");
        _ = session.Scene();

        session.Data[0x4d1c] = session.Data[level10SecondDown]; session.Data[0x4d1d] = session.Data[level10SecondDown + 1];
        Require(HasRecordedStairEntry(session, 10), "Cached level10 second down stair lost its level11 route.");
        Require(session.MovePlayerInput(10).Area == 11, "Cached level10 second down stair did not restore level11.");
        int level12 = 0x3d86 + 12 * 36;
        int level12Entry = level12 + 12;
        int level12SecondEntry = level12 + 12 + 4;
        session.Data[0x4d1c] = session.Data[level11Down]; session.Data[0x4d1d] = session.Data[level11Down + 1];
        Require(HasRecordedStairEntry(session, 10), "Level11's first native down stair does not admit level12.");
        Require(session.Supports(10) && levels.CanEnterPlayerRoute(12, 0),
            "Level11's first native down stair must admit its recorded public level12 route.");
        byte[] beforeWrongLevel12Route = session.Data.ToArray(); string? wrongLevel12Refusal = null;
        try { levels.RequirePlayerRoute(12, 2); } catch (NotSupportedException error) { wrongLevel12Refusal = error.Message; }
        Require(wrongLevel12Refusal == "Native1050:097a player transition requires a current metadata connection to the requested destination and entry." &&
            beforeWrongLevel12Route.AsSpan().SequenceEqual(session.Data),
            "A non-native level12 entry must refuse before mutation.");
        var reachedTwelve = session.MovePlayerInput(10);
        int level12ArrivalCell = 0xce2 + (session.Data[level12Entry] * 64 + session.Data[level12Entry + 1]) * 3;
        Require(reachedTwelve.Area == 12 && levels.World.Width == session.Data[level12 + 11] && levels.World.Height == session.Data[level12 + 10] &&
            session.Data[0x4d1c] == session.Data[level12Entry] && session.Data[0x4d1d] == session.Data[level12Entry + 1] &&
            session.Data[level12ArrivalCell] == 18 && session.Data[level12Entry + 2] == 11 && session.Data[level12Entry + 3] == 2 &&
            levels.CanEnterPlayerRoute(11, 2) &&
            session.Data[level11Down + 2] == 12 && session.Data[level11Down + 3] == 0 && levels.CanEnter(11, 2) && levels.CanEnter(11, 3) &&
            levels.CanEnter(13, 0) && levels.CanEnter(13, 1) && !levels.CanEnterPlayerRoute(13, 2) && levels.CanEnter(13, ushort.MaxValue) &&
            Enumerable.Range(14, 7).All(level => !levels.CanEnterPlayerRoute((ushort)level, 0) && levels.CanEnter((ushort)level, ushort.MaxValue)),
            "Native level11 stair did not construct level12 at its first up-stair arrival or levels14–20 became enterable.");
        byte[] level12Map = session.Data.Slice(0xce2, 0x3000).ToArray();
        _ = session.Scene();
        session.Data[0x4d1c] = session.Data[level12Entry]; session.Data[0x4d1d] = session.Data[level12Entry + 1];
        Require(HasRecordedStairEntry(session, 9) && session.Supports(9), "Level12's first native up stair does not admit its cached level11 return.");
        var returnedToEleven = session.MovePlayerInput(9);
        Require(returnedToEleven.Area == 11 && session.Data[0x4d1c] == session.Data[level11Down] &&
            session.Data[0x4d1d] == session.Data[level11Down + 1] && SameStairLayout(level11Map),
            "Level12's first up stair did not restore cached level11 at its matching down-stair entry.");
        _ = session.Scene();
        Require(HasRecordedStairEntry(session, 10), "Cached level11 first down stair lost its level12 route.");
        Require(session.MovePlayerInput(10).Area == 12 && session.Data[0x4d1c] == session.Data[level12Entry] &&
            session.Data[0x4d1d] == session.Data[level12Entry + 1] && SameStairLayout(level12Map),
            "Cached level12 re-entry regenerated its map or changed its first entry.");
        _ = session.Scene();
        Require(HasRecordedStairEntry(session, 9) && session.MovePlayerInput(9).Area == 11 && SameStairLayout(level11Map),
            "Cached level12 first up stair did not restore level11.");
        session.Data[0x4d1c] = session.Data[level11SecondDown]; session.Data[0x4d1d] = session.Data[level11SecondDown + 1];
        Require(HasRecordedStairEntry(session, 10), "Level11's second native down stair does not admit level12.");
        var reachedTwelveSecond = session.MovePlayerInput(10);
        int level12SecondArrivalCell = 0xce2 + (session.Data[level12SecondEntry] * 64 + session.Data[level12SecondEntry + 1]) * 3;
        Require(reachedTwelveSecond.Area == 12 && session.Data[0x4d1c] == session.Data[level12SecondEntry] &&
            session.Data[0x4d1d] == session.Data[level12SecondEntry + 1] && session.Data[level12SecondArrivalCell] == 18 &&
            session.Data[level12SecondEntry + 2] == 11 && session.Data[level12SecondEntry + 3] == 3 &&
            session.Data[level11SecondDown + 2] == 12 && session.Data[level11SecondDown + 3] == 1 &&
            levels.CanEnterPlayerRoute(11, 3) && SameStairLayout(level12Map),
            "Level11's second native down stair did not use level12's second cached entry.");
        _ = session.Scene();
        Require(HasRecordedStairEntry(session, 9), "Level12's second native up stair does not admit its cached level11 return.");
        var returnedToElevenAfterSecondEntry = session.MovePlayerInput(9);
        Require(returnedToElevenAfterSecondEntry.Area == 11 && session.Data[0x4d1c] == session.Data[level11SecondDown] &&
            session.Data[0x4d1d] == session.Data[level11SecondDown + 1] && SameStairLayout(level11Map),
            "Level12's second up stair did not restore its paired cached level11 entry.");
        _ = session.Scene();
        session.Data[0x4d1c] = session.Data[level11SecondDown]; session.Data[0x4d1d] = session.Data[level11SecondDown + 1];
        Require(HasRecordedStairEntry(session, 10) && session.MovePlayerInput(10).Area == 12,
            "Cached level11 second down stair did not re-enter level12.");
        _ = session.Scene();
        int level12DownFirst = level12 + 12 + 2 * 4;
        int level12DownSecond = level12 + 12 + 3 * 4;
        int level13 = 0x3d86 + 13 * 36;
        int level13Entry = level13 + 12;
        int level13SecondEntry = level13 + 12 + 4;
        int level13DownFirst = level13 + 12 + 2 * 4;
        int level13DownSecond = level13 + 12 + 3 * 4;
        session.Data[0x4d1c] = session.Data[level12DownFirst]; session.Data[0x4d1d] = session.Data[level12DownFirst + 1];
        Require(HasRecordedStairEntry(session, 10), "Level12's first native down stair does not admit level13.");
        Require(session.Supports(10) && levels.CanEnterPlayerRoute(13, 0) && !levels.CanEnterPlayerRoute(13, 2) &&
            levels.CanEnterPlayerRoute(13, ushort.MaxValue), "Level12's down stair and recovered cached random entry must admit level13 without admitting an unrelated explicit entry.");
        byte[] beforeWrongLevel13Route = session.Data.ToArray(); string? wrongLevel13Refusal = null;
        try { levels.RequirePlayerRoute(13, 2); } catch (NotSupportedException error) { wrongLevel13Refusal = error.Message; }
        Require(wrongLevel13Refusal == "Native1050:097a player transition requires a current metadata connection to the requested destination and entry." &&
            beforeWrongLevel13Route.AsSpan().SequenceEqual(session.Data),
            "A non-native level13 entry must refuse before mutation.");
        var reachedThirteen = session.MovePlayerInput(10);
        int level13ArrivalCell = 0xce2 + (session.Data[level13Entry] * 64 + session.Data[level13Entry + 1]) * 3;
        Require(reachedThirteen.Area == 13 && levels.World.Width == session.Data[level13 + 11] && levels.World.Height == session.Data[level13 + 10] &&
            session.Data[0x4d1c] == session.Data[level13Entry] && session.Data[0x4d1d] == session.Data[level13Entry + 1] &&
            session.Data[level13ArrivalCell] == 18 && session.Data[level12DownFirst + 2] == 13 && session.Data[level12DownFirst + 3] == 0 &&
            session.ItemRecords.Values.Any(raw => raw.AsSpan().SequenceEqual(Kind20ItemFactoryRules.Create(2))) && levels.CanEnter(12, 2) &&
            levels.CanEnterPlayerRoute(12, 2) && levels.CanEnterPlayerRoute(12, 3) && !levels.CanEnterPlayerRoute(12, 0) &&
            levels.CanEnter(14, 0), "Level12's native down stair did not construct level13 or expose its recorded level14 route.");
        var level13Exit = new MapPosition(session.Data[level13DownFirst + 1], session.Data[level13DownFirst]);
        ushort[] level13Walk = FindDungeonRoute(session, games[0], level13Exit);
        Require(level13Walk.Length > 0, "Native clock-seeded level13 has no walkable route from its up stair to its first down stair.");
        foreach (ushort action in level13Walk)
        {
            Require(session.Supports(action), $"Level13's native walk is blocked before its first down stair at ({level13Exit.X},{level13Exit.Y}).");
            var step = session.MovePlayerInput(action);
            Require(step.Area == 13, "Level13's public movement left its floor before the recorded down stair.");
        }
        Require(session.Data[0x4d1c] == level13Exit.Y && session.Data[0x4d1d] == level13Exit.X,
            "Public level13 movement did not reach its first recorded down stair.");
        byte[] level13Map = session.Data.Slice(0xce2, 0x3000).ToArray();
        _ = session.Scene();
        Require(session.Supports(10), "Level13's recorded down stair to level14 must be available to player input.");
        byte[] beforeRandomLevel14 = session.Data.ToArray(); string? randomLevel14Refusal = null;
        try { levels.RequirePlayerRoute(14, ushort.MaxValue); } catch (NotSupportedException error) { randomLevel14Refusal = error.Message; }
        Require(randomLevel14Refusal is null &&
            beforeRandomLevel14.AsSpan().SequenceEqual(session.Data),
            "Random level14 construction preflight must succeed without mutation.");
        MapPosition level13Up = new(session.Data[level13Entry + 1], session.Data[level13Entry]);
        ushort[] level13ReturnWalk = FindDungeonRoute(session, games[0], level13Up);
        foreach (ushort action in level13ReturnWalk)
        {
            Require(session.Supports(action), "Level13's native return walk became blocked before its up stair.");
            Require(session.MovePlayerInput(action).Area == 13, "Level13's public return walk left its floor before its up stair.");
        }
        Require(HasRecordedStairEntry(session, 9) && session.Supports(9), "Level13's first native up stair does not admit its cached level12 return.");
        var returnedToTwelve = session.MovePlayerInput(9);
        int level12DownCell = 0xce2 + (session.Data[level12DownFirst] * 64 + session.Data[level12DownFirst + 1]) * 3;
        Require(returnedToTwelve.Area == 12 && session.Data[0x4d1c] == session.Data[level12DownFirst] &&
            session.Data[0x4d1d] == session.Data[level12DownFirst + 1] && session.Data[level12DownCell] == 19 && SameStairLayout(level12Map),
            "Level13's first up stair did not restore cached level12 at its paired down stair.");
        session.Data[0x4d1c] = session.Data[level12DownSecond]; session.Data[0x4d1d] = session.Data[level12DownSecond + 1];
        Require(HasRecordedStairEntry(session, 10), "Level12's second native down stair does not admit cached level13.");
        var reachedThirteenSecond = session.MovePlayerInput(10);
        Require(reachedThirteenSecond.Area == 13 && session.Data[0x4d1c] == session.Data[level13SecondEntry] &&
            session.Data[0x4d1d] == session.Data[level13SecondEntry + 1] && SameStairLayout(level13Map) &&
            session.ItemRecords.Values.Any(raw => raw.AsSpan().SequenceEqual(Kind20ItemFactoryRules.Create(2))),
            "Level12's second down stair did not restore level13 at its matching cached entry.");
        _ = session.Scene();
        int level14 = 0x3d86 + 14 * 36;
        int level14Entry = level14 + 12;
        int level14SecondEntry = level14 + 12 + 4;
        int level14DownFirst = level14 + 12 + 2 * 4;
        int level15 = 0x3d86 + 15 * 36;
        int level15Entry = level15 + 12;
        int level15SecondEntry = level15 + 12 + 4;
        session.Data[0x4d1c] = session.Data[level13DownFirst]; session.Data[0x4d1d] = session.Data[level13DownFirst + 1];
        Require(HasRecordedStairEntry(session, 10), "Level13's first native down stair does not admit level14.");
        var reachedFourteen = session.MovePlayerInput(10);
        int level14ArrivalCell = 0xce2 + (session.Data[level14Entry] * 64 + session.Data[level14Entry + 1]) * 3;
        Require(reachedFourteen.Area == 14 && levels.World.Width == session.Data[level14 + 11] && levels.World.Height == session.Data[level14 + 10] &&
            session.Data[0x4d1c] == session.Data[level14Entry] && session.Data[0x4d1d] == session.Data[level14Entry + 1] &&
            session.Data[level14ArrivalCell] == 18 && session.Data[level13DownFirst + 2] == 14 && session.Data[level13DownFirst + 3] == 0 &&
            session.Data[level14Entry + 2] == 13 && session.Data[level14Entry + 3] == 2 && levels.CanEnter(13, 2) &&
            levels.CanEnter(13, 3) && levels.CanEnterPlayerRoute(13, 2) && levels.CanEnterPlayerRoute(13, 3) &&
            levels.CanEnter(15, 0) && levels.CanEnter(15, 1) && !levels.CanEnterPlayerRoute(16, 0),
            "Level13's first native down stair did not construct level14 with its paired cached return or levels16–20 became enterable.");
        var hiddenTrap = new MapPosition(22, 15);
        var trapApproach = new MapPosition(21, 15);
        int hiddenTrapCell = 0xce2 + (hiddenTrap.Y * 64 + hiddenTrap.X) * 3;
        byte hiddenTrapIndex = session.Data[hiddenTrapCell + 2];
        Require(session.Data[hiddenTrapCell] == 34 && (session.Data[hiddenTrapCell + 1] & 0x10) != 0 &&
            hiddenTrapIndex != 0 && (levels.World.MapObjects[hiddenTrapIndex][4] & 0x7f) == 15,
            "The native-seeded level14 blocker is no longer the hidden native trap15.");
        WalkDungeonRoute(session, games[0], trapApproach, 14, "Level14's approach to trap15");
        Require(session.Data[0x4d1c] == trapApproach.Y && session.Data[0x4d1d] == trapApproach.X,
            "Public level14 movement did not reach the approach to hidden trap15.");
        ushort trapAction = Enumerable.Range(1, 8).Select(value => (ushort)value).Single(action =>
            MovementRules.GetBoundedDestination(action, trapApproach, levels.World.Width, levels.World.Height, 0)!.Value.Position == hiddenTrap);
        Require(session.Supports(trapAction), "Recovered level14 trap15 must be available to player input.");
        var triggeredTrap = session.MovePlayerInput(trapAction);
        Require(triggeredTrap.Area == 14 && session.Data[0x4d1c] == hiddenTrap.Y && session.Data[0x4d1d] == hiddenTrap.X &&
            session.Data[hiddenTrapCell] == 0x24 && (session.Data[hiddenTrapCell + 1] & 0x11) == 0 &&
            session.Data[hiddenTrapCell + 2] == 0 && !levels.World.MapObjects.ContainsKey(hiddenTrapIndex),
            "Public movement did not resolve level14's recovered hidden trap15 into its native floor tile.");
        var level14Down = new MapPosition(session.Data[level14DownFirst + 1], session.Data[level14DownFirst]);
        Require(FindDungeonRoute(session, games[0], level14Down).Length > 0,
            "Native clock-seeded level14 has no walkable route from trap15 to its first down stair.");
        WalkDungeonRoute(session, games[0], level14Down, 14, "Level14's walk to its first down stair");
        Require(session.Data[0x4d1c] == level14Down.Y && session.Data[0x4d1d] == level14Down.X && session.Supports(10),
            "Public level14 movement did not reach the first down stair or admit the recorded level15 transition.");
        byte[] level14Terrain = Enumerable.Range(0, 4096).Select(cell => session.Data[0xce2 + cell * 3]).ToArray();
        _ = session.Scene();
        var reachedFifteenByWalk = session.MovePlayerInput(10);
        int level15ArrivalCell = 0xce2 + (session.Data[level15Entry] * 64 + session.Data[level15Entry + 1]) * 3;
        Require(reachedFifteenByWalk.Area == 15 && levels.World.Width == session.Data[level15 + 11] &&
            levels.World.Height == session.Data[level15 + 10] && session.Data[0x4d1c] == session.Data[level15Entry] &&
            session.Data[0x4d1d] == session.Data[level15Entry + 1] && session.Data[level15ArrivalCell] == 18,
            "Walking level14's first down stair did not enter level15 at its recorded up stair.");
        _ = session.Scene();
        Require(session.Supports(9), "Level15's native up stair did not admit the matching cached level14 return.");
        ResolveStairEncounter(level15ArrivalCell, 9, 15, "level15 up stair after the walked level14 route");
        var returnedFromFifteen = session.MovePlayerInput(9);
        Require(returnedFromFifteen.Area == 14 && session.Data[0x4d1c] == level14Down.Y &&
            session.Data[0x4d1d] == level14Down.X,
            "Level15's first up stair did not return to the walked level14 down stair.");
        Require(Enumerable.Range(0, level14Terrain.Length).All(cell => level14Terrain[cell] == session.Data[0xce2 + cell * 3]),
            "Returning from level15 changed level14's cached terrain after the walked route.");
        MapPosition level14Up = new(session.Data[level14Entry + 1], session.Data[level14Entry]);
        WalkDungeonRoute(session, games[0], level14Up, 14, "Level14's return walk to its first up stair");
        byte[] level14Map = session.Data.Slice(0xce2, 0x3000).ToArray();
        _ = session.Scene();
        RequireWalkedApplicationSave(session, games[0], level14Map, 14, "Walked level14 application save");
        Require(HasRecordedStairEntry(session, 9), "Level14's first native up stair does not admit its cached level13 return.");
        var returnedToThirteen = session.MovePlayerInput(9);
        Require(returnedToThirteen.Area == 13 && session.Data[0x4d1c] == session.Data[level13DownFirst] &&
            session.Data[0x4d1d] == session.Data[level13DownFirst + 1] && SameStairLayout(level13Map),
            "Level14's first up stair did not restore cached level13 at its paired down stair.");
        session.Data[0x4d1c] = session.Data[level13DownSecond]; session.Data[0x4d1d] = session.Data[level13DownSecond + 1];
        Require(HasRecordedStairEntry(session, 10), "Level13's second native down stair does not admit cached level14.");
        var reachedFourteenSecond = session.MovePlayerInput(10);
        Require(reachedFourteenSecond.Area == 14 && session.Data[0x4d1c] == session.Data[level14SecondEntry] &&
            session.Data[0x4d1d] == session.Data[level14SecondEntry + 1] && session.Data[level14SecondEntry + 2] == 13 &&
            session.Data[level14SecondEntry + 3] == 3 && SameStairLayout(level14Map),
            "Level13's second down stair did not restore level14 at its matching cached entry.");
        _ = session.Scene();
        int level14DownSecond = level14 + 12 + 3 * 4;
        session.Data[0x4d1c] = session.Data[level14DownFirst]; session.Data[0x4d1d] = session.Data[level14DownFirst + 1];
        Require(HasRecordedStairEntry(session, 10) && session.Supports(10) && levels.CanEnterPlayerRoute(15, 0),
            "Level14's first native down stair must admit the public level15 route.");
        byte[] beforeInvalidLevel15Input = session.Data.ToArray(); string? randomLevel15Refusal = null, wrongLevel15Refusal = null;
        try { levels.RequirePlayerRoute(15, ushort.MaxValue); } catch (NotSupportedException error) { randomLevel15Refusal = error.Message; }
        try { levels.RequirePlayerRoute(15, 2); } catch (NotSupportedException error) { wrongLevel15Refusal = error.Message; }
        Require(randomLevel15Refusal is null &&
            wrongLevel15Refusal == "Native1050:097a player transition requires a current metadata connection to the requested destination and entry." &&
            beforeInvalidLevel15Input.AsSpan().SequenceEqual(session.Data),
            "Cached random level15 preflight must succeed and unlinked stair entry must refuse without mutation.");
        var reachedFifteen = session.MovePlayerInput(10);
        Require(reachedFifteen.Area == 15 && levels.World.Width == session.Data[level15 + 11] && levels.World.Height == session.Data[level15 + 10] &&
            session.Data[0x4d1c] == session.Data[level15Entry] && session.Data[0x4d1d] == session.Data[level15Entry + 1] &&
            session.Data[level15ArrivalCell] == 18 && session.Data[level14DownFirst + 2] == 15 && session.Data[level14DownFirst + 3] == 0 &&
            session.Data[level15Entry + 2] == 14 && session.Data[level15Entry + 3] == 2 && levels.CanEnter(14, 2) && levels.CanEnter(14, 3) &&
            levels.CanEnter(16, 0) && levels.CanEnter(16, 1) && !levels.CanEnterPlayerRoute(17, 0),
            "Level14's native down stair did not construct level15 with its cached return or the level16/17 route boundary differs.");
        byte[] level15Map = session.Data.Slice(0xce2, 0x3000).ToArray();
        bool OccupiedStair(int cell)
        {
            byte index = session.Data[cell + 2];
            return index != 0 && ItemStore.Word(levels.World.MapObjects[index], 0) != 0;
        }
        void ResolveStairEncounter(int cell, ushort action, ushort area, string stairName)
        {
            for (int attacks = 0; OccupiedStair(cell); attacks++)
            {
                if (attacks == 32) throw new InvalidDataException($"The native {stairName} remained occupied after 32 player attacks.");
                Require(session.Move(action).Area == area, $"The occupied native {stairName} did not resolve its creature encounter in place.");
            }
        }
        void DefeatCreature(ushort handle, string description, ushort area = 17) =>
            DefeatCreatureApproach(session, games[0], handle, description, area);
        void SearchAndCrossLevel20SecretDoor(MapPosition wall, MapPosition approach, string description)
        {
            int cell = 0xce2 + (wall.Y * 64 + wall.X) * 3;
            Require(session.Data[cell] == 0x19, $"{description} is not the hidden wall from the native clock-seeded level20 map.");
            WalkDungeonRoute(session, games[0], approach, 20, $"{description} approach", allowEncounters: true);
            string interrupted = OriginalTextRecovery.Read(games[0], 0x27f); bool revealed = false;
            for (int searches = 0; searches < 24 && !revealed; searches++)
            {
                var search = session.MovePlayerInput(42);
                revealed = session.Data[cell] == 0x10;
                if (revealed || !search.Message.Contains(interrupted, StringComparison.Ordinal)) continue;
                ushort listHandle = ItemStore.Word(session.Data, 0x4eba); byte[] list = sessionItems.Record(listHandle);
                ushort[] nearby = Enumerable.Range(0, ItemStore.Word(list, 0))
                    .Select(index => ItemStore.Word(list, 4 + index * 2))
                    .Where(actor =>
                    {
                        byte[] record = sessionItems.Record(actor);
                        return Math.Max(Math.Abs(record[23] - session.Data[0x4d1d]), Math.Abs(record[22] - session.Data[0x4d1c])) <= 4;
                    }).ToArray();
                if (nearby.Length == 0) throw new InvalidDataException($"{description} search was interrupted without a live nearby creature.");
                foreach (ushort actor in nearby) DefeatCreature(actor, $"{description} search interruption", 20);
                WalkDungeonRoute(session, games[0], approach, 20, $"{description} return to its approach", allowEncounters: true);
            }
            Require(revealed, $"Native search did not reveal {description} within24 attempts.");
            WalkDungeonRoute(session, games[0], wall, 20, $"{description} crossing", allowEncounters: true);
        }
        _ = session.Scene();
        Require(HasRecordedStairEntry(session, 9) && session.Supports(9) && levels.CanEnterPlayerRoute(14, 2),
            "Level15's first native up stair must admit the cached public level14 return.");
        int level15UpStair = 0xce2 + (session.Data[level15Entry] * 64 + session.Data[level15Entry + 1]) * 3;
        ResolveStairEncounter(level15UpStair, 9, 15, "level15 up stair");
        level15Map = session.Data.Slice(0xce2, 0x3000).ToArray();
        Require(HasRecordedStairEntry(session, 9), "Clearing the level15 up stair lost its cached level14 route.");
        var returnedToFourteen = session.MovePlayerInput(9);
        Require(returnedToFourteen.Area == 14 && session.Data[0x4d1c] == session.Data[level14DownFirst] &&
            session.Data[0x4d1d] == session.Data[level14DownFirst + 1] && SameStairLayout(level14Map),
            "Level15's first up stair did not restore cached level14 at its paired down stair.");
        session.Data[0x4d1c] = session.Data[level14DownSecond]; session.Data[0x4d1d] = session.Data[level14DownSecond + 1];
        Require(HasRecordedStairEntry(session, 10), "Level14's second native down stair does not admit cached level15.");
        Require(session.Supports(10) && levels.CanEnterPlayerRoute(15, 1), "Level14's second native down stair must admit its matching public level15 entry.");
        var reachedFifteenSecond = session.MovePlayerInput(10);
        Require(reachedFifteenSecond.Area == 15 && session.Data[0x4d1c] == session.Data[level15SecondEntry] &&
            session.Data[0x4d1d] == session.Data[level15SecondEntry + 1] && session.Data[level15SecondEntry + 2] == 14 &&
            session.Data[level15SecondEntry + 3] == 3 && SameStairLayout(level15Map),
            "Level14's second down stair did not restore level15 at its matching cached entry.");
        _ = session.Scene();
        Require(HasRecordedStairEntry(session, 9) && session.Supports(9) && levels.CanEnterPlayerRoute(14, 3),
            "Level15's second native up stair must admit its matching cached public level14 return.");
        var returnedToFourteenSecond = session.MovePlayerInput(9);
        int level14SecondDownCell = 0xce2 + (session.Data[level14DownSecond] * 64 + session.Data[level14DownSecond + 1]) * 3;
        Require(returnedToFourteenSecond.Area == 14 && session.Data[0x4d1c] == session.Data[level14DownSecond] &&
            session.Data[0x4d1d] == session.Data[level14DownSecond + 1] && session.Data[level14SecondDownCell] == 19 &&
            SameStairLayout(level14Map), "Level15's second up stair did not restore cached level14 at its paired down stair.");

        int level15DownFirst = level15 + 12 + 2 * 4;
        int level15DownSecond = level15 + 12 + 3 * 4;
        int level16 = 0x3d86 + 16 * 36;
        int level16Entry = level16 + 12;
        int level16SecondEntry = level16 + 12 + 4;
        Require(HasRecordedStairEntry(session, 10), "Level14's second native down stair lost its cached level15 route before entering level16.");
        Require(session.MovePlayerInput(10).Area == 15 && SameStairLayout(level15Map), "Level15 cache changed before its level16 route.");
        int level15SecondArrivalCell = 0xce2 + (session.Data[level15SecondEntry] * 64 + session.Data[level15SecondEntry + 1]) * 3;
        ResolveStairEncounter(level15SecondArrivalCell, 9, 15, "level15 second up stair before the floor walk");
        var level15DownFirstPosition = new MapPosition(session.Data[level15DownFirst + 1], session.Data[level15DownFirst]);
        int level15DownFirstCell = 0xce2 + (level15DownFirstPosition.Y * 64 + level15DownFirstPosition.X) * 3;
        WalkDungeonRoute(session, games[0], level15DownFirstPosition, 15, "Level15's walk to its first down stair");
        ResolveStairEncounter(level15DownFirstCell, 10, 15, "level15 first down stair");
        level15Map = session.Data.Slice(0xce2, 0x3000).ToArray();
        RequireWalkedApplicationSave(session, games[0], level15Map, 15, "Walked level15 application save");
        Require(HasRecordedStairEntry(session, 10), "Level15's first native down stair does not admit level16.");
        var reachedSixteen = session.MovePlayerInput(10);
        int level16ArrivalCell = 0xce2 + (session.Data[level16Entry] * 64 + session.Data[level16Entry + 1]) * 3;
        Require(reachedSixteen.Area == 16 && levels.World.Width == session.Data[level16 + 11] && levels.World.Height == session.Data[level16 + 10] &&
            session.Data[0x4d1c] == session.Data[level16Entry] && session.Data[0x4d1d] == session.Data[level16Entry + 1] &&
            session.Data[level16ArrivalCell] == 18 && session.Data[level15DownFirst + 2] == 16 && session.Data[level15DownFirst + 3] == 0 &&
            session.Data[level16Entry + 2] == 15 && session.Data[level16Entry + 3] == 2 && levels.CanEnter(15, 2) && levels.CanEnter(15, 3) &&
            levels.CanEnter(17, 0) && levels.CanEnter(17, 1) && !levels.CanEnterPlayerRoute(18, 0), "Level15's first native down stair did not construct level16 with its paired return or the level17 route boundary differs.");
        byte[] level16Map = session.Data.Slice(0xce2, 0x3000).ToArray();
        _ = session.Scene();
        Require(HasRecordedStairEntry(session, 9), "Level16's first native up stair does not admit its cached level15 return.");
        int level16UpStair = 0xce2 + (session.Data[level16Entry] * 64 + session.Data[level16Entry + 1]) * 3;
        ResolveStairEncounter(level16UpStair, 9, 16, "level16 first up stair");
        level16Map = session.Data.Slice(0xce2, 0x3000).ToArray();
        var returnedToFifteen = session.MovePlayerInput(9);
        Require(returnedToFifteen.Area == 15 && session.Data[0x4d1c] == session.Data[level15DownFirst] &&
            session.Data[0x4d1d] == session.Data[level15DownFirst + 1] && SameStairLayout(level15Map),
            "Level16's first up stair did not restore cached level15 at its paired down stair.");
        session.Data[0x4d1c] = session.Data[level15DownSecond]; session.Data[0x4d1d] = session.Data[level15DownSecond + 1];
        Require(HasRecordedStairEntry(session, 10), "Level15's second native down stair does not admit cached level16.");
        int level15DownSecondCell = 0xce2 + (session.Data[level15DownSecond] * 64 + session.Data[level15DownSecond + 1]) * 3;
        ResolveStairEncounter(level15DownSecondCell, 10, 15, "level15 second down stair");
        level15Map = session.Data.Slice(0xce2, 0x3000).ToArray();
        var reachedSixteenSecond = session.MovePlayerInput(10);
        Require(reachedSixteenSecond.Area == 16 && session.Data[0x4d1c] == session.Data[level16SecondEntry] &&
            session.Data[0x4d1d] == session.Data[level16SecondEntry + 1] && session.Data[level16SecondEntry + 2] == 15 &&
            session.Data[level16SecondEntry + 3] == 3 && SameStairLayout(level16Map),
            "Level15's second down stair did not restore level16 at its matching cached entry.");

        int level16DownFirst = level16 + 12 + 2 * 4;
        int level16DownSecond = level16 + 12 + 3 * 4;
        int level17 = 0x3d86 + 17 * 36;
        int level17Entry = level17 + 12;
        int level17SecondEntry = level17 + 12 + 4;
        int level17DownFirst = level17 + 12 + 2 * 4;
        var level16DownFirstPosition = new MapPosition(session.Data[level16DownFirst + 1], session.Data[level16DownFirst]);
        session.Data[0x4d1c] = (byte)level16DownFirstPosition.Y; session.Data[0x4d1d] = (byte)level16DownFirstPosition.X;
        int level16DownFirstCell = 0xce2 + (level16DownFirstPosition.Y * 64 + level16DownFirstPosition.X) * 3;
        ResolveStairEncounter(level16DownFirstCell, 10, 16, "level16 first down stair");
        level16Map = session.Data.Slice(0xce2, 0x3000).ToArray();
        RequireWalkedApplicationSave(session, games[0], level16Map, 16, "Walked level16 application save");
        Require(HasRecordedStairEntry(session, 10), "Level16's first native down stair does not admit level17.");
        var reachedSeventeen = session.MovePlayerInput(10);
        int level17ArrivalCell = 0xce2 + (session.Data[level17Entry] * 64 + session.Data[level17Entry + 1]) * 3;
        Require(reachedSeventeen.Area == 17 && session.Data[0x4d1c] == session.Data[level17Entry] &&
            session.Data[0x4d1d] == session.Data[level17Entry + 1] && session.Data[level17ArrivalCell] == 18 &&
            session.Data[level16DownFirst + 2] == 17 && session.Data[level16DownFirst + 3] == 0 &&
            session.Data[level17Entry + 2] == 16 && session.Data[level17Entry + 3] == 2 &&
            levels.CanEnter(16, 2) && levels.CanEnter(16, 3) && levels.CanEnter(18, 0) &&
            !levels.CanEnterPlayerRoute(19, 0) && levels.CanEnter(19, ushort.MaxValue),
            "Level16's first native down stair did not construct level17 with its cached return or level19 became enterable.");
        var level17DownFirstPosition = new MapPosition(session.Data[level17DownFirst + 1], session.Data[level17DownFirst]);
        byte[] level17Map = session.Data.Slice(0xce2, 0x3000).ToArray();
        Require(session.Data[level17ArrivalCell] == 18, "Level17 first up stair changed before its scene.");
        _ = session.Scene();
        Require(session.Data[level17ArrivalCell] == 18, "Rendering level17 changed its first up-stair terrain.");
        int level17UpFirstCell = level17ArrivalCell;
        ResolveStairEncounter(level17UpFirstCell, 9, 17, "level17 first up stair");
        Require(session.Data[level17ArrivalCell] == 18, "Clearing the level17 first up-stair encounter changed its terrain.");
        ushort originalPlayerLevel = ItemStore.Word(session.Data, 0x4d04);
        ushort originalHealth = ItemStore.Word(session.Data, 0x4cfc), originalMaximumHealth = ItemStore.Word(session.Data, 0x4cfe);
        uint originalExperience = ItemStore.Read32(session.Data, 0x4d06), originalBestExperience = ItemStore.Read32(session.Data, 0x4d0a);
        // The integration route isolates movement/combat from character progression by preparing survivability directly.
        ItemStore.Put(session.Data, 0x4d04, 29);
        ItemStore.Put(session.Data, 0x4cfc, 30000); ItemStore.Put(session.Data, 0x4cfe, 30000);
        var level17SecretDoor = new MapPosition(53, 49);
        MapPosition? level17SecretDoorApproach = null; int shortestApproach = int.MaxValue;
        for (int y = 48; y <= 50; y++)
        for (int x = 52; x <= 54; x++)
        {
            var candidate = new MapPosition((short)x, (short)y);
            if (candidate == level17SecretDoor) continue;
            try
            {
                int length = FindDungeonRoute(session, games[0], candidate, allowEncounters: true).Length;
                if (length < shortestApproach) { shortestApproach = length; level17SecretDoorApproach = candidate; }
            }
            catch (InvalidDataException) { }
        }
        if (level17SecretDoorApproach is not MapPosition secretDoorApproach)
            throw new InvalidDataException("No supported route reaches a tile adjacent to level17's native secret door.");
        WalkDungeonRoute(session, games[0], secretDoorApproach, 17, "Level17's walk to the secret-door approach", allowEncounters: true);
        int level17SecretDoorCell = 0xce2 + (level17SecretDoor.Y * 64 + level17SecretDoor.X) * 3;
        var interruptedSearch = session.MovePlayerInput(42);
        Require(session.Data[level17SecretDoorCell] == 25 &&
            interruptedSearch.Message.Contains(OriginalTextRecovery.Read(games[0], 0x27f), StringComparison.Ordinal),
            "Creature activity did not interrupt level17's secret-door search while leaving the native wall hidden.");
        ushort actorListHandle = ItemStore.Word(session.Data, 0x4eba);
        byte[] actorList = sessionItems.Record(actorListHandle);
        var nearbyActors = Enumerable.Range(0, ItemStore.Word(actorList, 0))
            .Select(i => ItemStore.Word(actorList, 4 + i * 2))
            .Where(handle =>
            {
                byte[] actor = sessionItems.Record(handle);
                return Math.Max(Math.Abs(actor[23] - session.Data[0x4d1d]), Math.Abs(actor[22] - session.Data[0x4d1c])) <= 3;
            })
            .OrderBy(handle =>
            {
                byte[] actor = sessionItems.Record(handle);
                return Math.Max(Math.Abs(actor[23] - session.Data[0x4d1d]), Math.Abs(actor[22] - session.Data[0x4d1c]));
            }).ToArray();
        foreach (ushort handle in nearbyActors) DefeatCreature(handle, "Level17 secret-door approach encounter");
        WalkDungeonRoute(session, games[0], secretDoorApproach, 17, "Level17's return to the secret-door approach", allowEncounters: true);
        bool secretDoorOpened = false;
        // shortcut: cap ordinary search retries at24 for this seeded route, raise only if a native trace needs more.
        for (int searches = 0; searches < 24 && !secretDoorOpened; searches++)
        {
            var search = session.MovePlayerInput(42);
            if (search.Message.Contains(OriginalTextRecovery.Read(games[0], 0x27f), StringComparison.Ordinal))
            {
                ushort activeListHandle = ItemStore.Word(session.Data, 0x4eba);
                byte[] activeList = sessionItems.Record(activeListHandle);
                // shortcut: chase interrupting actors within4 tiles, extend only when native state identifies a farther actor.
                ushort[] approachingActors = Enumerable.Range(0, ItemStore.Word(activeList, 0))
                    .Select(i => ItemStore.Word(activeList, 4 + i * 2))
                    .Where(handle =>
                    {
                        byte[] actor = sessionItems.Record(handle);
                        return Math.Max(Math.Abs(actor[23] - session.Data[0x4d1d]), Math.Abs(actor[22] - session.Data[0x4d1c])) <= 4;
                    }).ToArray();
                if (approachingActors.Length == 0)
                    throw new InvalidDataException("A creature action interrupted level17 search with no live actor within four tiles.");
                foreach (ushort handle in approachingActors)
                {
                    DefeatCreature(handle, "Level17 approaching search interruption");
                }
                WalkDungeonRoute(session, games[0], secretDoorApproach, 17, "Level17's return to the secret-door approach", allowEncounters: true);
            }
            secretDoorOpened = session.Data[level17SecretDoorCell] == 0x10;
        }
        Require(secretDoorOpened, "Native level17 search did not reveal the secret door within24 uninterrupted attempts.");
        WalkDungeonRoute(session, games[0], level17DownFirstPosition, 17, "Level17's walk through the secret door to its first down stair", allowEncounters: true);
        int secretRouteDownCell = 0xce2 + (session.Data[level17DownFirst] * 64 + session.Data[level17DownFirst + 1]) * 3;
        ResolveStairEncounter(secretRouteDownCell, 10, 17, "level17 first down stair");
        byte[] level17BeforeEighteen = session.Data.Slice(0xce2, 0x3000).ToArray();
        int level18RouteEntry = 0x3d86 + 18 * 36 + 12;
        var enteredEighteenByWalk = session.MovePlayerInput(10);
        int level18RouteArrivalCell = 0xce2 + (session.Data[level18RouteEntry] * 64 + session.Data[level18RouteEntry + 1]) * 3;
        Require(enteredEighteenByWalk.Area == 18 && session.Data[0x4d1c] == session.Data[level18RouteEntry] &&
            session.Data[0x4d1d] == session.Data[level18RouteEntry + 1] && session.Data[level18RouteArrivalCell] == 18,
            "Walking level17's secret-door route did not enter level18 at its recorded up stair.");
        _ = session.Scene();
        ResolveStairEncounter(level18RouteArrivalCell, 9, 18, "level18 up stair after walked entry");
        var returnedFromEighteenByWalk = session.MovePlayerInput(9);
        Require(returnedFromEighteenByWalk.Area == 17 && Position(session) == level17DownFirstPosition && SameStairLayout(level17BeforeEighteen),
            "Level18's public up stair did not restore level17 at the walked down stair.");
        var level17FirstUpPosition = new MapPosition(session.Data[level17Entry + 1], session.Data[level17Entry]);
        WalkDungeonRoute(session, games[0], level17FirstUpPosition, 17, "Level17's return walk from its first down stair", allowEncounters: true);
        ResolveStairEncounter(level17UpFirstCell, 9, 17, "level17 first up stair after the route");
        ItemStore.Put(session.Data, 0x4d04, originalPlayerLevel);
        ItemStore.Put(session.Data, 0x4cfc, originalHealth); ItemStore.Put(session.Data, 0x4cfe, originalMaximumHealth);
        ItemStore.Put32(session.Data, 0x4d06, originalExperience); ItemStore.Put32(session.Data, 0x4d0a, originalBestExperience);
        level17Map = session.Data.Slice(0xce2, 0x3000).ToArray();
        Require(Position(session) == level17FirstUpPosition, "Level17's native return walk did not end on its first up stair.");
        Require(HasRecordedStairEntry(session, 9), "Level17's first native up stair does not admit cached level16.");
        var returnedToSixteen = session.MovePlayerInput(9);
        Require(returnedToSixteen.Area == 16 && session.Data[0x4d1c] == session.Data[level16DownFirst] &&
            session.Data[0x4d1d] == session.Data[level16DownFirst + 1] && SameStairLayout(level16Map),
            "Level17's first up stair did not restore its matching cached level16 entry.");

        session.Data[0x4d1c] = session.Data[level16DownSecond]; session.Data[0x4d1d] = session.Data[level16DownSecond + 1];
        int level16DownSecondCell = 0xce2 + (session.Data[level16DownSecond] * 64 + session.Data[level16DownSecond + 1]) * 3;
        ResolveStairEncounter(level16DownSecondCell, 10, 16, "level16 second down stair");
        level16Map = session.Data.Slice(0xce2, 0x3000).ToArray();
        Require(HasRecordedStairEntry(session, 10), "Level16's second native down stair does not admit cached level17.");
        var reachedSeventeenSecond = session.MovePlayerInput(10);
        int level17SecondArrivalCell = 0xce2 + (session.Data[level17SecondEntry] * 64 + session.Data[level17SecondEntry + 1]) * 3;
        Require(reachedSeventeenSecond.Area == 17 && session.Data[0x4d1c] == session.Data[level17SecondEntry] &&
            session.Data[0x4d1d] == session.Data[level17SecondEntry + 1] && session.Data[level17SecondArrivalCell] == 18 &&
            session.Data[level16DownSecond + 2] == 17 && session.Data[level16DownSecond + 3] == 1 &&
            session.Data[level17SecondEntry + 2] == 16 && session.Data[level17SecondEntry + 3] == 3 && SameStairLayout(level17Map),
            "Level16's second native down stair did not restore level17 at its matching cached entry.");
        _ = session.Scene();
        ResolveStairEncounter(level17SecondArrivalCell, 9, 17, "level17 second up stair");
        level17Map = session.Data.Slice(0xce2, 0x3000).ToArray();
        Require(HasRecordedStairEntry(session, 9), "Level17's second native up stair does not admit cached level16.");
        var returnedToSixteenSecond = session.MovePlayerInput(9);
        Require(returnedToSixteenSecond.Area == 16 && session.Data[0x4d1c] == session.Data[level16DownSecond] &&
            session.Data[0x4d1d] == session.Data[level16DownSecond + 1] && SameStairLayout(level16Map),
            "Level17's second up stair did not restore cached level16 at its paired entry.");

        _ = session.Scene();
        ResolveStairEncounter(level16DownSecondCell, 10, 16, "level16 second down stair re-entry");
        Require(HasRecordedStairEntry(session, 10), "Level16's second native down stair does not restore cached level17.");
        var revisitedSeventeen = session.MovePlayerInput(10);
        Require(revisitedSeventeen.Area == 17 && session.Data[0x4d1c] == session.Data[level17SecondEntry] &&
            session.Data[0x4d1d] == session.Data[level17SecondEntry + 1] && SameStairLayout(level17Map),
            "Level16's second down stair did not restore cached level17 before its level18 route.");
        _ = session.Scene(); level17Map = session.Data.Slice(0xce2, 0x3000).ToArray();
        int level17DownSecond = level17 + 12 + 3 * 4;
        var level17DownSecondPosition = new MapPosition(session.Data[level17DownSecond + 1], session.Data[level17DownSecond]);
        ItemStore.Put(session.Data, 0x4d04, 29);
        ItemStore.Put(session.Data, 0x4cfc, 30000); ItemStore.Put(session.Data, 0x4cfe, 30000);
        uint secondRouteRandom = ItemStore.Read32(session.Data, 0x4eb2);
        uint secondRouteClock = ItemStore.Read32(session.Data, 0x3cfa);
        RevealSecretsUntilRoute(session, games[0], level17DownSecondPosition, 17,
            "Level17's walk from its second up stair to its second down stair");
        Require(Position(session) == level17DownSecondPosition,
            "Level17's second up-to-down route did not reach its second down stair.");
        ItemStore.Put(session.Data, 0x4d04, originalPlayerLevel);
        ItemStore.Put(session.Data, 0x4cfc, originalHealth); ItemStore.Put(session.Data, 0x4cfe, originalMaximumHealth);
        ItemStore.Put32(session.Data, 0x4d06, originalExperience); ItemStore.Put32(session.Data, 0x4d0a, originalBestExperience);
        // Keep the later pinned stair/level20 checks in their original seeded timeline.
        ItemStore.Put32(session.Data, 0x4eb2, secondRouteRandom);
        ItemStore.Put32(session.Data, 0x3cfa, secondRouteClock);
        level17Map = session.Data.Slice(0xce2, 0x3000).ToArray();
        RequireWalkedApplicationSave(session, games[0], level17Map, 17, "Walked level17 application save");
        int level18 = 0x3d86 + 18 * 36;
        int level18Entry = level18 + 12;
        int level18SecondEntry = level18Entry + 4;
        session.Data[0x4d1c] = (byte)level17DownFirstPosition.Y; session.Data[0x4d1d] = (byte)level17DownFirstPosition.X;
        int level17DownFirstCell = 0xce2 + (session.Data[level17DownFirst] * 64 + session.Data[level17DownFirst + 1]) * 3;
        ResolveStairEncounter(level17DownFirstCell, 10, 17, "level17 first down stair");
        level17Map = session.Data.Slice(0xce2, 0x3000).ToArray();
        Require(HasRecordedStairEntry(session, 10), "Level17's first native down stair does not admit level18.");
        var reachedEighteen = session.MovePlayerInput(10);
        int level18ArrivalCell = 0xce2 + (session.Data[level18Entry] * 64 + session.Data[level18Entry + 1]) * 3;
        Require(reachedEighteen.Area == 18 && session.Data[0x4d1c] == session.Data[level18Entry] &&
            session.Data[0x4d1d] == session.Data[level18Entry + 1] && session.Data[level18ArrivalCell] == 18 &&
            session.Data[level17DownFirst + 2] == 18 && session.Data[level17DownFirst + 3] == 0 &&
            session.Data[level18Entry + 2] == 17 && session.Data[level18Entry + 3] == 2 &&
            levels.CanEnter(17, 2) && levels.CanEnter(17, 3) && levels.CanEnter(19, 0) && levels.CanEnter(19, 1) &&
            !levels.CanEnterPlayerRoute(19, 2) && !levels.CanEnterPlayerRoute(20, 0) && levels.CanEnter(19, ushort.MaxValue),
            "Level17's first native down stair did not construct level18 with its cached return or preserve level19-only level20 entry.");
        byte[] level18Map = session.Data.Slice(0xce2, 0x3000).ToArray();
        _ = session.Scene();
        ResolveStairEncounter(level18ArrivalCell, 9, 18, "level18 first up stair");
        level18Map = session.Data.Slice(0xce2, 0x3000).ToArray();
        Require(HasRecordedStairEntry(session, 9), "Level18's first native up stair does not admit cached level17.");
        var returnedToSeventeen = session.MovePlayerInput(9);
        Require(returnedToSeventeen.Area == 17 && session.Data[0x4d1c] == session.Data[level17DownFirst] &&
            session.Data[0x4d1d] == session.Data[level17DownFirst + 1] && SameStairLayout(level17Map),
            "Level18's first up stair did not restore its matching cached level17 entry.");

        session.Data[0x4d1c] = session.Data[level17DownSecond]; session.Data[0x4d1d] = session.Data[level17DownSecond + 1];
        int level17DownSecondCell = 0xce2 + (session.Data[level17DownSecond] * 64 + session.Data[level17DownSecond + 1]) * 3;
        ResolveStairEncounter(level17DownSecondCell, 10, 17, "level17 second down stair");
        level17Map = session.Data.Slice(0xce2, 0x3000).ToArray();
        Require(HasRecordedStairEntry(session, 10), "Level17's second native down stair does not admit cached level18.");
        var reachedEighteenSecond = session.MovePlayerInput(10);
        int level18SecondArrivalCell = 0xce2 + (session.Data[level18SecondEntry] * 64 + session.Data[level18SecondEntry + 1]) * 3;
        Require(reachedEighteenSecond.Area == 18 && session.Data[0x4d1c] == session.Data[level18SecondEntry] &&
            session.Data[0x4d1d] == session.Data[level18SecondEntry + 1] && session.Data[level18SecondArrivalCell] == 18 &&
            session.Data[level17DownSecond + 2] == 18 && session.Data[level17DownSecond + 3] == 1 &&
            session.Data[level18SecondEntry + 2] == 17 && session.Data[level18SecondEntry + 3] == 3 && SameStairLayout(level18Map),
            "Level17's second native down stair did not restore cached level18 at its matching entry.");
        _ = session.Scene();
        ResolveStairEncounter(level18SecondArrivalCell, 9, 18, "level18 second up stair");
        level18Map = session.Data.Slice(0xce2, 0x3000).ToArray();
        Require(HasRecordedStairEntry(session, 9), "Level18's second native up stair does not admit cached level17.");
        var returnedToSeventeenSecond = session.MovePlayerInput(9);
        Require(returnedToSeventeenSecond.Area == 17 && session.Data[0x4d1c] == session.Data[level17DownSecond] &&
            session.Data[0x4d1d] == session.Data[level17DownSecond + 1] && SameStairLayout(level17Map),
            "Level18's second up stair did not restore cached level17 at its paired entry.");

        int level18DownFirst = level18 + 12 + 2 * 4;
        int level18DownSecond = level18 + 12 + 3 * 4;
        int level19 = 0x3d86 + 19 * 36;
        int level19Entry = level19 + 12;
        int level19SecondEntry = level19Entry + 4;
        int level19DownFirst = level19 + 12 + 2 * 4;
        int level19DownSecond = level19 + 12 + 3 * 4;
        int level20 = 0x3d86 + 20 * 36;
        int level20Entry = level20 + 12;
        int level20SecondEntry = level20Entry + 4;
        session.Data[0x4d1c] = session.Data[level17DownFirst]; session.Data[0x4d1d] = session.Data[level17DownFirst + 1];
        Require(HasRecordedStairEntry(session, 10), "Level17's first down stair does not restore cached level18 for its level19 route.");
        var revisitedEighteen = session.MovePlayerInput(10);
        Require(revisitedEighteen.Area == 18 && session.Data[0x4d1c] == session.Data[level18Entry] &&
            session.Data[0x4d1d] == session.Data[level18Entry + 1] && SameStairLayout(level18Map),
            "Level17's first down stair did not restore cached level18 before level19 entry.");
        _ = session.Scene(); level18Map = session.Data.Slice(0xce2, 0x3000).ToArray();

        ItemStore.Put(session.Data, 0x4d04, 29);
        ItemStore.Put(session.Data, 0x4cfc, 30000); ItemStore.Put(session.Data, 0x4cfe, 30000);
        WalkDungeonRoute(session, games[0], new(session.Data[level18DownFirst + 1], session.Data[level18DownFirst]), 18,
            "Level18's walk from its first up stair to its first down stair", allowEncounters: true);
        int level18DownFirstCell = 0xce2 + (session.Data[level18DownFirst] * 64 + session.Data[level18DownFirst + 1]) * 3;
        ResolveStairEncounter(level18DownFirstCell, 10, 18, "level18 first down stair");
        level18Map = session.Data.Slice(0xce2, 0x3000).ToArray();
        RequireWalkedApplicationSave(session, games[0], level18Map, 18, "Walked level18 application save");
        Require(HasRecordedStairEntry(session, 10), "Level18's first native down stair does not admit level19.");
        var reachedNineteen = session.MovePlayerInput(10);
        int level19ArrivalCell = 0xce2 + (session.Data[level19Entry] * 64 + session.Data[level19Entry + 1]) * 3;
        Require(reachedNineteen.Area == 19 && session.Data[0x4d1c] == session.Data[level19Entry] &&
            session.Data[0x4d1d] == session.Data[level19Entry + 1] && session.Data[level19ArrivalCell] == 18 &&
            session.Data[level18DownFirst + 2] == 19 && session.Data[level18DownFirst + 3] == 0 &&
            session.Data[level19Entry + 2] == 18 && session.Data[level19Entry + 3] == 2 &&
            session.Data[level19SecondEntry + 2] == 18 && session.Data[level19SecondEntry + 3] == 3 &&
            session.Data[level19 + 12 + 2 * 4 + 2] == 20 && session.Data[level19 + 12 + 2 * 4 + 3] == 0 &&
            session.Data[level19 + 12 + 3 * 4 + 2] == 20 && session.Data[level19 + 12 + 3 * 4 + 3] == 1 &&
            levels.CanEnter(18, 2) && levels.CanEnter(18, 3) && levels.CanEnter(20, 0) && levels.CanEnter(20, 1) &&
            !levels.CanEnterPlayerRoute(20, 2) && levels.CanEnter(20, ushort.MaxValue),
            "Level18's first down stair did not construct level19 with its native level20 stair links.");
        int level19DownFirstCell = 0xce2 + (session.Data[level19DownFirst] * 64 + session.Data[level19DownFirst + 1]) * 3;
        byte[] level19Map = session.Data.Slice(0xce2, 0x3000).ToArray();
        _ = session.Scene();
        // The route starts with an unequipped level1 character; this check isolates stair connectivity.
        ItemStore.Put(session.Data, 0x4d04, 29);
        ItemStore.Put(session.Data, 0x4cfc, 30000); ItemStore.Put(session.Data, 0x4cfe, 30000);
        ResolveStairEncounter(level19ArrivalCell, 9, 19, "level19 first up stair");
        level19Map = session.Data.Slice(0xce2, 0x3000).ToArray();
        Require(HasRecordedStairEntry(session, 9), "Level19's first native up stair does not admit cached level18.");
        var returnedToEighteen = session.MovePlayerInput(9);
        Require(returnedToEighteen.Area == 18 && session.Data[0x4d1c] == session.Data[level18DownFirst] &&
            session.Data[0x4d1d] == session.Data[level18DownFirst + 1] && SameStairLayout(level18Map),
            "Level19's first up stair did not restore cached level18 at its paired down stair.");

        _ = session.Scene();
        session.Data[0x4d1c] = session.Data[level18DownFirst]; session.Data[0x4d1d] = session.Data[level18DownFirst + 1];
        Require(HasRecordedStairEntry(session, 10), "Level18's first down stair does not restore cached level19.");
        var revisitedNineteen = session.MovePlayerInput(10);
        Require(revisitedNineteen.Area == 19 && session.Data[0x4d1c] == session.Data[level19Entry] &&
            session.Data[0x4d1d] == session.Data[level19Entry + 1] && SameStairLayout(level19Map),
            "Level18's first down stair regenerated cached level19.");
        _ = session.Scene();
        session.Data[0x4d1c] = session.Data[level19SecondEntry]; session.Data[0x4d1d] = session.Data[level19SecondEntry + 1];
        int level19SecondArrivalCell = 0xce2 + (session.Data[level19SecondEntry] * 64 + session.Data[level19SecondEntry + 1]) * 3;
        ResolveStairEncounter(level19SecondArrivalCell, 9, 19, "level19 second up stair");
        level19Map = session.Data.Slice(0xce2, 0x3000).ToArray();
        Require(HasRecordedStairEntry(session, 9), "Level19's second native up stair does not admit cached level18.");
        var returnedToEighteenSecond = session.MovePlayerInput(9);
        Require(returnedToEighteenSecond.Area == 18 && session.Data[0x4d1c] == session.Data[level18DownSecond] &&
            session.Data[0x4d1d] == session.Data[level18DownSecond + 1] && SameStairLayout(level18Map),
            "Level19's second up stair did not restore cached level18 at its paired down stair.");
        _ = session.Scene();
        session.Data[0x4d1c] = session.Data[level18DownSecond]; session.Data[0x4d1d] = session.Data[level18DownSecond + 1];
        Require(HasRecordedStairEntry(session, 10), "Level18's second down stair does not restore cached level19.");
        var revisitedNineteenSecond = session.MovePlayerInput(10);
        Require(revisitedNineteenSecond.Area == 19 && session.Data[0x4d1c] == session.Data[level19SecondEntry] &&
            session.Data[0x4d1d] == session.Data[level19SecondEntry + 1] && SameStairLayout(level19Map),
            "Level18's second down stair regenerated cached level19 at its paired entry.");
        _ = session.Scene();
        var level19DownSecondPosition = new MapPosition(session.Data[level19DownSecond + 1], session.Data[level19DownSecond]);
        uint level19RouteRandom = ItemStore.Read32(session.Data, 0x4eb2);
        uint level19RouteClock = ItemStore.Read32(session.Data, 0x3cfa);
        RevealSecretsUntilRoute(session, games[0], level19DownSecondPosition, 19,
            "Level19's walk from its second up stair to its second down stair");
        Require(Position(session) == level19DownSecondPosition,
            "Level19's second up-to-down route did not reach its second down stair.");
        RequireWalkedApplicationSave(session, games[0], session.Data.Slice(0xce2, 0x3000).ToArray(), 19, "Walked level19 application save");
        // Keep the reverse cache route in its original seeded timeline.
        ItemStore.Put32(session.Data, 0x4eb2, level19RouteRandom);
        ItemStore.Put32(session.Data, 0x3cfa, level19RouteClock);
        Require(session.Data[level20Entry + 2] == 19 && session.Data[level20Entry + 3] == 2 &&
            session.Data[level20SecondEntry + 2] == 19 && session.Data[level20SecondEntry + 3] == 3 &&
            levels.CanEnter(20, 0) && levels.CanEnter(20, 1) && !levels.CanEnterPlayerRoute(20, 2),
            "Level20's native room exits or level19-only entry gate differ.");
        session.Data[0x4d1c] = session.Data[level19DownFirst]; session.Data[0x4d1d] = session.Data[level19DownFirst + 1];
        ResolveStairEncounter(level19DownFirstCell, 10, 19, "level19 first down stair");
        level19Map = session.Data.Slice(0xce2, 0x3000).ToArray();
        Require(HasRecordedStairEntry(session, 10), "Level19's first native down stair does not admit level20.");
        Require(levels.CanEnter(20, 0) && levels.CanEnterPlayerRoute(20, 0) && levels.CanEnterPlayerRoute(20, ushort.MaxValue),
            "Level20's first recorded stair must be available to the player while uncached random entry stays guarded.");
        byte[] level19BeforeRandomTwenty = session.Data.ToArray(); string? randomTwentyRefusal = null, wrongTwentyRefusal = null;
        try { levels.RequirePlayerRoute(20, ushort.MaxValue); } catch (NotSupportedException error) { randomTwentyRefusal = error.Message; }
        try { levels.RequirePlayerRoute(20, 2); } catch (NotSupportedException error) { wrongTwentyRefusal = error.Message; }
        Require(randomTwentyRefusal is null &&
            wrongTwentyRefusal == "Native1050:097a player transition requires a current metadata connection to the requested destination and entry." &&
            level19BeforeRandomTwenty.AsSpan().SequenceEqual(session.Data),
            "Uncached random construction must preflight while wrong-stair level20 entry refuses without mutation.");
        Require(session.Supports(10), "The level19 native down stair to level20 must be available to player input.");
        var reachedTwenty = session.MovePlayerInput(10);
        int level20ArrivalCell = 0xce2 + (session.Data[level20Entry] * 64 + session.Data[level20Entry + 1]) * 3;
        byte[] expectedLevel20Map = ReadClockSeededLevel20Map(games[0]);
        bool reachedExpectedLevel20 = reachedTwenty.Area == 20 && session.Data[0x4d1c] == session.Data[level20Entry] &&
            session.Data[0x4d1d] == session.Data[level20Entry + 1] && session.Data[level20ArrivalCell] == 18 &&
            session.Data[level19DownFirst + 2] == 20 && session.Data[level19DownFirst + 3] == 0 &&
            levels.CanEnter(19, 2) && levels.CanEnter(19, 3) && !levels.CanEnterPlayerRoute(19, 0) &&
            ItemStore.Read32(session.Data, 0x4e48 + 20 * 4) == 0xee803e6f && SameLevelGeometry(expectedLevel20Map);
        string level20Diagnostic = "Level19's first down stair did not construct level20 at its native first up stair.";
        if (!reachedExpectedLevel20)
        {
            var mapDiff = Enumerable.Range(0, 0x3000).Where(offset => expectedLevel20Map[offset] != session.Data[0xce2 + offset] &&
                !(offset % 3 == 2 || offset % 3 == 1 &&
                    (expectedLevel20Map[offset] & 0xfd) == (session.Data[0xce2 + offset] & 0xfd)))
                .Take(20).Select(offset => (offset, expectedLevel20Map[offset], session.Data[0xce2 + offset])).ToArray();
            level20Diagnostic = $"Level19's first down stair failed: area={reachedTwenty.Area}, position={session.Data[0x4d1c]},{session.Data[0x4d1d]}; entry={session.Data[level20Entry]},{session.Data[level20Entry + 1]}; tile={session.Data[level20ArrivalCell]}; link={session.Data[level19DownFirst + 2]},{session.Data[level19DownFirst + 3]}; enter19={levels.CanEnter(19, 2)}/{levels.CanEnter(19, 3)}/{levels.CanEnter(19, 0)}; seed={ItemStore.Read32(session.Data, 0x4e48 + 20 * 4):x8}; mapDiff={string.Join(';', mapDiff)}";
        }
        Require(reachedExpectedLevel20, level20Diagnostic);
        byte[] level20Map = session.Data.Slice(0xce2, 0x3000).ToArray(); _ = session.Scene();
        ResolveStairEncounter(level20ArrivalCell, 9, 20, "level20 first up stair");
        Require(HasRecordedStairEntry(session, 9), "Level20's first native up stair does not admit cached level19.");
        var returnedToNineteen = session.MovePlayerInput(9);
        Require(returnedToNineteen.Area == 19 && session.Data[0x4d1c] == session.Data[level19DownFirst] &&
            session.Data[0x4d1d] == session.Data[level19DownFirst + 1] && SameStairLayout(level19Map),
            "Level20's first up stair did not restore cached level19 at its paired down stair.");
        _ = session.Scene(); session.Data[0x4d1c] = session.Data[level19DownSecond]; session.Data[0x4d1d] = session.Data[level19DownSecond + 1];
        int level19DownSecondCell = 0xce2 + (session.Data[level19DownSecond] * 64 + session.Data[level19DownSecond + 1]) * 3;
        ResolveStairEncounter(level19DownSecondCell, 10, 19, "level19 second down stair");
        Require(HasRecordedStairEntry(session, 10), "Level19's second native down stair does not restore cached level20.");
        var revisitedTwenty = session.Move(10);
        Require(revisitedTwenty.Area == 20 && session.Data[0x4d1c] == session.Data[level20SecondEntry] &&
            session.Data[0x4d1d] == session.Data[level20SecondEntry + 1] && SameStairLayout(level20Map),
            "Level19's second down stair did not restore cached level20 at its second up stair.");
        _ = session.Scene();
        int level20SecondArrivalCell = 0xce2 + (session.Data[level20SecondEntry] * 64 + session.Data[level20SecondEntry + 1]) * 3;
        ResolveStairEncounter(level20SecondArrivalCell, 9, 20, "level20 second up stair");
        Require(HasRecordedStairEntry(session, 9), "Level20's second native up stair does not admit cached level19.");
        var returnedToNineteenSecond = session.MovePlayerInput(9);
        Require(returnedToNineteenSecond.Area == 19 && session.Data[0x4d1c] == session.Data[level19DownSecond] &&
            session.Data[0x4d1d] == session.Data[level19DownSecond + 1] && SameStairLayout(level19Map),
            "Level20's second up stair did not restore cached level19 at its paired down stair.");
        _ = session.Scene();
        session.Data[0x4d1c] = session.Data[level19Entry]; session.Data[0x4d1d] = session.Data[level19Entry + 1];
        ResolveStairEncounter(level19ArrivalCell, 9, 19, "level19 first up stair re-entry");
        Require(HasRecordedStairEntry(session, 9) && session.MovePlayerInput(9).Area == 18 &&
            session.Data[0x4d1c] == session.Data[level18DownFirst] && session.Data[0x4d1d] == session.Data[level18DownFirst + 1] &&
            SameStairLayout(level18Map),
            "Level19 did not return to cached level18 after re-entering through its second down stair.");
        _ = session.Scene();
        session.Data[0x4d1c] = session.Data[level18SecondEntry]; session.Data[0x4d1d] = session.Data[level18SecondEntry + 1];
        ResolveStairEncounter(level18SecondArrivalCell, 9, 18, "level18 second up stair after level19");
        Require(HasRecordedStairEntry(session, 9) && session.MovePlayerInput(9).Area == 17 && SameStairLayout(level17Map),
            "Level18 up stair did not return to cached level17 after the level19 route.");
        _ = session.Scene();

        session.Data[0x4d1c] = session.Data[level17SecondEntry]; session.Data[0x4d1d] = session.Data[level17SecondEntry + 1];
        int level17SecondUpCell = 0xce2 + (session.Data[level17SecondEntry] * 64 + session.Data[level17SecondEntry + 1]) * 3;
        ResolveStairEncounter(level17SecondUpCell, 9, 17, "level17 second up stair");
        Require(HasRecordedStairEntry(session, 9), "Level17's second native up stair does not restore cached level16.");
        var returnedToSixteenAfterEighteen = session.MovePlayerInput(9);
        Require(returnedToSixteenAfterEighteen.Area == 16 && session.Data[0x4d1c] == session.Data[level16DownSecond] &&
            session.Data[0x4d1d] == session.Data[level16DownSecond + 1] && SameStairLayout(level16Map),
            "Level17's second up stair did not restore cached level16 after the level18 route.");

        session.Data[0x4d1c] = session.Data[level16SecondEntry]; session.Data[0x4d1d] = session.Data[level16SecondEntry + 1];
        Require(HasRecordedStairEntry(session, 9), "Level16's second native up stair does not admit its cached level15 return.");
        int level16SecondUpStair = 0xce2 + (session.Data[level16SecondEntry] * 64 + session.Data[level16SecondEntry + 1]) * 3;
        ResolveStairEncounter(level16SecondUpStair, 9, 16, "level16 second up stair");
        level16Map = session.Data.Slice(0xce2, 0x3000).ToArray();
        var returnedToFifteenSecond = session.MovePlayerInput(9);
        Require(returnedToFifteenSecond.Area == 15 && session.Data[0x4d1c] == session.Data[level15DownSecond] &&
            session.Data[0x4d1d] == session.Data[level15DownSecond + 1] && SameStairLayout(level15Map),
            "Level16's second up stair did not restore cached level15 at its paired down stair.");
        session.Data[0x4d1c] = session.Data[level15SecondEntry]; session.Data[0x4d1d] = session.Data[level15SecondEntry + 1];
        Require(HasRecordedStairEntry(session, 9), "Level15's second native up stair does not admit cached level14 after the level16 route.");
        var returnedToFourteenAfterSixteen = session.MovePlayerInput(9);
        Require(returnedToFourteenAfterSixteen.Area == 14 && session.Data[0x4d1c] == session.Data[level14DownSecond] &&
            session.Data[0x4d1d] == session.Data[level14DownSecond + 1] && SameStairLayout(level14Map),
            "Level15's second up stair did not restore cached level14 after the level16 route.");
        Require(Enumerable.Range(17, 4).All(value => !levels.CanEnterPlayerRoute((ushort)value, 0) && levels.CanEnter((ushort)value, ushort.MaxValue)),
            "Cached levels17–20 must admit random arrival without admitting unrelated explicit stair entries from level14.");

        session.Data[0x4d1c] = session.Data[level14SecondEntry]; session.Data[0x4d1d] = session.Data[level14SecondEntry + 1];
        Require(HasRecordedStairEntry(session, 9), "Level14's second native up stair does not admit its cached level13 return.");
        var returnedToThirteenSecond = session.MovePlayerInput(9);
        int level13SecondDownCell = 0xce2 + (session.Data[level13DownSecond] * 64 + session.Data[level13DownSecond + 1]) * 3;
        Require(returnedToThirteenSecond.Area == 13 && session.Data[0x4d1c] == session.Data[level13DownSecond] &&
            session.Data[0x4d1d] == session.Data[level13DownSecond + 1] && session.Data[level13SecondDownCell] == 19 &&
            SameStairLayout(level13Map), "Level14's second up stair did not restore cached level13 at its paired down stair.");
        session.Data[0x4d1c] = session.Data[level13SecondEntry]; session.Data[0x4d1d] = session.Data[level13SecondEntry + 1];
        Require(HasRecordedStairEntry(session, 9) && session.Supports(9), "Level13's second native up stair does not admit its cached public level12 return.");
        var returnedToTwelveSecond = session.MovePlayerInput(9);
        int level12SecondDownCell = 0xce2 + (session.Data[level12DownSecond] * 64 + session.Data[level12DownSecond + 1]) * 3;
        Require(returnedToTwelveSecond.Area == 12 && session.Data[0x4d1c] == session.Data[level12DownSecond] &&
            session.Data[0x4d1d] == session.Data[level12DownSecond + 1] && session.Data[level12SecondDownCell] == 19 && SameStairLayout(level12Map),
            "Level13's second up stair did not restore cached level12 at its paired down stair.");
        session.Data[0x4d1c] = session.Data[level12SecondEntry]; session.Data[0x4d1d] = session.Data[level12SecondEntry + 1];
        Require(HasRecordedStairEntry(session, 9), "Level12's second native up stair does not admit its cached level11 return.");
        var returnedToElevenSecond = session.Move(9);
        Require(returnedToElevenSecond.Area == 11 && session.Data[0x4d1c] == session.Data[level11SecondDown] &&
            session.Data[0x4d1d] == session.Data[level11SecondDown + 1] && SameStairLayout(level11Map),
            "Level12's second up stair did not restore cached level11 at its matching down-stair entry.");
        _ = session.Scene();
        session.Data[0x4d1c] = session.Data[level11SecondEntry]; session.Data[0x4d1d] = session.Data[level11SecondEntry + 1];
        Require(HasRecordedStairEntry(session, 9), "Level11's second native up stair does not admit cached level10.");
        Require(session.Move(9).Area == 10 && session.Data[0x4d1c] == session.Data[level10SecondDown] &&
            session.Data[0x4d1d] == session.Data[level10SecondDown + 1] && SameStairLayout(level10Map),
            "Level11's second up stair did not restore matching cached level10.");
        _ = session.Scene();
        session.Data[0x4d1c] = session.Data[level10Entry]; session.Data[0x4d1d] = session.Data[level10Entry + 1];
        Require(HasRecordedStairEntry(session, 9) && session.Move(9).Area == 9,
            "Level10's native up stair did not restore cached level9 after the level11 route.");
        _ = session.Scene();
        ushort returnFromNine = MoveIntoEvent(session, new(12, 23));
        Require(session.MovePlayerInput(returnFromNine).Area == 8, "Level9 south event did not restore cached floor8.");
        _ = session.Scene();
        ushort southExit = MoveIntoEvent(session, new(12, 39));
        Require(session.MovePlayerInput(southExit).Area == 7, "Level8 south exit did not restore cached floor7.");
        int level7TownReturnCell = 0xce2 + (10 * 64 + 22) * 3;
        int level7TownReturnSecondCell = 0xce2 + (11 * 64 + 22) * 3;
        Require(session.Data[level7TownReturnCell] == 3 && session.Data[level7TownReturnCell + 2] == 0 &&
            session.Data[level7TownReturnSecondCell] == 3 && session.Data[level7TownReturnSecondCell + 2] == 0,
            "Level7 town-return source cells are no longer ordinary floor without objects.");
        var bankSession = RequireWalkedApplicationSave(session, games[0], session.Data.Slice(0xce2, 0x3000).ToArray(), 7,
            "Walked level7 application save with town-return metadata");
        if (Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length: > 0 } endingOutput)
        {
            // Prepare only this public-dialog component; it is not campaign acceptance evidence.
            var bank = bankSession.Scene().Scene.Objects.Single(obj => obj.State[5] >> 2 == 2);
            MapPosition? approach = null;
            for (ushort action = 1; action <= 8 && approach is null; action++)
            {
                var candidate = MovementRules.GetBoundedDestination(action, bank.Position, Levels(bankSession).World.Width, Levels(bankSession).World.Height, 0)!.Value.Position;
                int cell = 0xce2 + (candidate.Y * 64 + candidate.X) * 3;
                if ((bankSession.Data[cell + 1] & 1) != 0 || bankSession.Data[cell + 2] != 0) continue;
                try { _ = FindDungeonRoute(bankSession, games[0], candidate); approach = candidate; }
                catch (InvalidDataException) { }
            }
            Require(approach is not null, "Original town bank has no public approach.");
            WalkDungeonRoute(bankSession, games[0], approach!.Value, 7, "bank component approach");
            string bankPath = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(endingOutput))!, "bank-deposit.sav");
            Directory.CreateDirectory(Path.GetDirectoryName(bankPath)!);
            File.WriteAllBytes(bankPath, bankSession.EncodeApplicationSave());
            // A separate prepared public component, never new-character campaign evidence.
            // bankSession is already a restored clone; leave the composed story session and bank save untouched.
            var junkItems = Items(bankSession);
            byte[] suppliedItemData = ItemDataRecovery.ReadBuilderSegment(games[0]);
            byte[] suppliedSpells = StartingSpellRecovery.ReadTable(games[0]);
            uint junkRandom = ItemStore.Read32(bankSession.Data, 0x4eb2);
            for (int count = 0; count < 2; count++)
            {
                byte[] potion = ConsumableItemFactoryRules.Create(new ShopItemRequest(64, 0, 1,
                    ItemStore.Word(bankSession.Data, 0x4d04)), suppliedItemData, suppliedSpells, ref junkRandom);
                Require(potion[0] == 1 && potion[1] == 0 && (potion[9] & 1) == 0 &&
                    !MerchantIdentificationRules.IsKnown(potion, bankSession.Data), "Prepared junk-store Water must be unknown.");
                ushort potionHandle = junkItems.Allocate(potion);
                Require(junkItems.Append(junkItems.PlayerSlot(13), potionHandle), "Could not append prepared junk-store Water.");
            }
            ItemStore.Put32(bankSession.Data, 0x4eb2, junkRandom);
            var junk = bankSession.Scene().Scene.Objects.Single(obj => obj.State[5] >> 2 == 6);
            MapPosition? junkApproach = null;
            for (ushort action = 1; action <= 8 && junkApproach is null; action++)
            {
                var candidate = MovementRules.GetBoundedDestination(action, junk.Position, Levels(bankSession).World.Width, Levels(bankSession).World.Height, 0)!.Value.Position;
                int cell = 0xce2 + (candidate.Y * 64 + candidate.X) * 3;
                if ((bankSession.Data[cell + 1] & 1) != 0 || bankSession.Data[cell + 2] != 0) continue;
                try { _ = FindDungeonRoute(bankSession, games[0], candidate); junkApproach = candidate; }
                catch (InvalidDataException) { }
            }
            Require(junkApproach is not null, "Original town junk store has no public approach.");
            WalkDungeonRoute(bankSession, games[0], junkApproach!.Value, 7, "junk-store component approach");
            File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(bankPath)!, "junk-store.sav"), bankSession.EncodeApplicationSave());
        }
        Require(!levels.CanEnter(1, 2) && !levels.CanEnter(1, 3), "Unrecovered level7 town-return links became enterable.");
        byte[] beforeTownReturn = session.Data.ToArray(); string? townReturnTwoRefusal = null, townReturnThreeRefusal = null;
        try { levels.RequirePlayerRoute(1, 2); } catch (NotSupportedException error) { townReturnTwoRefusal = error.Message; }
        try { levels.RequirePlayerRoute(1, 3); } catch (NotSupportedException error) { townReturnThreeRefusal = error.Message; }
        Require(townReturnTwoRefusal == "Level7's native town-return activation operation is unrecovered." &&
            townReturnThreeRefusal == "Level7's native town-return activation operation is unrecovered." &&
            session.Data.SequenceEqual(beforeTownReturn),
            "Level7 town-return refusal did not preserve game data.");

        _ = session.Scene();
        Require(session.MovePlayerInput(MoveIntoEvent(session, new(11, 0))).Area == 8, "Level7 did not restore cached level8 for the final level19 route.");
        _ = session.Scene();
        Require(session.MovePlayerInput(MoveIntoEvent(session, new(12, 0))).Area == 9, "Level8 did not restore cached level9 for the final level19 route.");
        _ = session.Scene();
        for (ushort sourceLevel = 9; sourceLevel < 19; sourceLevel++)
        {
            int down = 0x3d86 + sourceLevel * 36 + 12 + 2 * 4;
            var downPosition = new MapPosition(session.Data[down + 1], session.Data[down]);
            session.Data[0x4d1c] = (byte)downPosition.Y; session.Data[0x4d1d] = (byte)downPosition.X;
            int cell = 0xce2 + (downPosition.Y * 64 + downPosition.X) * 3;
            ResolveStairEncounter(cell, 10, sourceLevel, $"level{sourceLevel} first down stair before the final route");
            Require(HasRecordedStairEntry(session, 10) && session.Supports(10),
                $"Level{sourceLevel}'s first down stair did not admit the final public route.");
            Require(session.MovePlayerInput(10).Area == sourceLevel + 1,
                $"Level{sourceLevel}'s first down stair did not enter level{sourceLevel + 1}.");
            _ = session.Scene();
        }

        var level19FirstUpPosition = new MapPosition(session.Data[level19Entry + 1], session.Data[level19Entry]);
        var level19FirstDownPosition = new MapPosition(session.Data[level19DownFirst + 1], session.Data[level19DownFirst]);
        ResolveStairEncounter(level19ArrivalCell, 9, 19, "level19 first up stair before walked route");
        WalkDungeonRoute(session, games[0], level19FirstDownPosition, 19, "Level19's walk to its first down stair", allowEncounters: true);
        ResolveStairEncounter(level19DownFirstCell, 10, 19, "level19 first down stair after walked arrival");
        Require(HasRecordedStairEntry(session, 10) && levels.CanEnter(20, 0) && levels.CanEnterPlayerRoute(20, 0),
            "Level19's walked first down stair does not admit the native level20 route.");
        var enteredTwentyByWalk = session.MovePlayerInput(10);
        Require(enteredTwentyByWalk.Area == 20 && session.Data[0x4d1c] == session.Data[level20Entry] &&
            session.Data[0x4d1d] == session.Data[level20Entry + 1],
            "Walking level19's first down stair did not enter level20 at its native first up stair.");
        _ = session.Scene();
        int level20WalkArrivalCell = 0xce2 + (session.Data[level20Entry] * 64 + session.Data[level20Entry + 1]) * 3;
        ResolveStairEncounter(level20WalkArrivalCell, 9, 20, "level20 first up stair after walked entry");
        var level20SecondUpPosition = new MapPosition(session.Data[level20SecondEntry + 1], session.Data[level20SecondEntry]);
        WalkDungeonRoute(session, games[0], level20SecondUpPosition, 20, "Level20's walk to its second up stair", allowEncounters: true);
        int level20SecondWalkArrivalCell = 0xce2 + (session.Data[level20SecondEntry] * 64 + session.Data[level20SecondEntry + 1]) * 3;
        ResolveStairEncounter(level20SecondWalkArrivalCell, 9, 20, "level20 second up stair after walked route");
        var returnedToNineteenByWalk = session.MovePlayerInput(9);
        var level19SecondDownPosition = new MapPosition(session.Data[level19DownSecond + 1], session.Data[level19DownSecond]);
        Require(returnedToNineteenByWalk.Area == 19 && Position(session) == level19SecondDownPosition &&
            HasRecordedStairEntry(session, 10),
            "Level20's second up stair did not restore level19 at its paired down stair.");
        WalkDungeonRoute(session, games[0], level19FirstUpPosition, 19, "Level19's return walk from its first down stair", allowEncounters: true);
        ResolveStairEncounter(level19ArrivalCell, 9, 19, "level19 first up stair after walked return");

        WalkDungeonRoute(session, games[0], level19FirstDownPosition, 19, "Level19's final walk to Hrungnir's level", allowEncounters: true);
        Require(HasRecordedStairEntry(session, 10) && session.MovePlayerInput(10).Area == 20 &&
            ItemStore.Read32(session.Data, 0x4e48 + 20 * 4) == 0xee803e6f,
            "The final level19 stair did not restore the clock-seeded level20 cache.");
        _ = session.Scene();
        ushort level20ActorsHandle = ItemStore.Word(session.Data, 0x4eba); byte[] level20Actors = sessionItems.Record(level20ActorsHandle);
        ushort[] hrungnir = Enumerable.Range(0, ItemStore.Word(level20Actors, 0))
            .Select(index => ItemStore.Word(level20Actors, 4 + index * 2))
            .Where(handle => sessionItems.Record(handle)[1] == 74).ToArray();
        Require(hrungnir.Length == 1 && Position(session) == new MapPosition(session.Data[level20Entry + 1], session.Data[level20Entry]),
            "The native clock-seeded level20 entry or unique Hrungnir record changed.");
        SearchAndCrossLevel20SecretDoor(new(24, 10), new(23, 9), "level20 secret wall one");
        SearchAndCrossLevel20SecretDoor(new(43, 16), new(44, 15), "level20 secret wall two");
        SearchAndCrossLevel20SecretDoor(new(13, 32), new(14, 32), "level20 secret wall three");
        var level20Door = new MapPosition(8, 47);
        WalkDungeonRoute(session, games[0], level20Door, 20, "Level20's native closed door", allowEncounters: true);
        int level20DoorCell = 0xce2 + (level20Door.Y * 64 + level20Door.X) * 3;
        Require(session.Data[level20DoorCell] == 17, "Level20's recorded closed door did not open through player movement.");
        var hrungnirRecord = sessionItems.Record(hrungnir[0]);
        var hrungnirPosition = new MapPosition(hrungnirRecord[23], hrungnirRecord[22]);
        var hrungnirStoryPages = new List<ushort>();
        int approaches = 0;
        for (int attacks = 0; sessionItems.Records.ContainsKey(hrungnir[0]);)
        {
            if (attacks == 64) throw new InvalidDataException("Hrungnir survived64 adjacent player attacks.");
            while (session.Snapshot().Story is { Id: 7 or 8 } pendingPage)
            { hrungnirStoryPages.Add(pendingPage.Id); session.CloseStory(); }
            hrungnirRecord = sessionItems.Record(hrungnir[0]);
            hrungnirPosition = new(hrungnirRecord[23], hrungnirRecord[22]);
            ushort attack = Enumerable.Range(1, 8).Select(value => (ushort)value)
                .FirstOrDefault(value => MovementRules.GetBoundedDestination(value, Position(session), levels.World.Width, levels.World.Height, 0)?.Position == hrungnirPosition);
            if (attack == 0)
            {
                // Native turn timing can move Hrungnir before the recorded approach tile is reached.
                Require(approaches++ < 512, "The live Hrungnir approach did not converge.");
                ushort approach = FindDungeonRoute(session, games[0], hrungnirPosition, allowEncounters: true)[0];
                Require(session.MovePlayerInput(approach).Area == 20, "The live Hrungnir approach left level20.");
                continue;
            }
            attacks++;
            var encounter = session.MovePlayerInput(attack);
            Require(encounter.Area == 20, "The native Hrungnir encounter left level20.");
            while (encounter.Story is { Id: 7 or 8 } pendingPage)
            { hrungnirStoryPages.Add(pendingPage.Id); encounter = session.CloseStory(); }
        }
        Require(hrungnirStoryPages.Contains(7) && hrungnirStoryPages.Contains(8),
            $"The public session did not present and dismiss Hrungnir's native story pages7–8 during combat: {string.Join(',', hrungnirStoryPages)}.");
        Require(session.Snapshot().Story is { Id: 10 }, "The native Hrungnir defeat page10 was not presented.");
        Require(session.CloseStory().Story is { Id: 11 } && session.CloseStory().Story is null,
            "The native Hrungnir defeat page10–11 sequence did not close in order.");
        WalkDungeonRoute(session, games[0], hrungnirPosition, 20, "Level20's walk to Hrungnir's dropped amulet", allowEncounters: true);
        var floorLoot = session.Pickup();
        ushort bag = Items(session).PlayerSlot(13);
        ushort amulet = Items(session).Contents(bag).Single(handle =>
        {
            byte[] item = sessionItems.Record(handle);
            return item[0] == 5 && item[1] == 10;
        });
        var carriedAmulet = floorLoot.Bag.Single(item => item.Handle == amulet);
        Require(floorLoot.Ground.All(item => item.Handle != amulet) && !carriedAmulet.CanUse,
            $"Hrungnir's unique floor amulet was not collected as a bag item requiring an original Use-menu transfer: ground={floorLoot.Ground.Length}, canUse={!carriedAmulet.CanUse}, record={Convert.ToHexStringLower(sessionItems.Record(amulet))}.");
        var loadedLevel20 = RequireWalkedApplicationSave(session, games[0], session.Data.Slice(0xce2, 0x3000).ToArray(), 20,
            "Walked level20 application save");
        // Native saves omit position, so this test sets the restored session on level20's first up stair before one ordinary move.
        var level20RestorePosition = new MapPosition(loadedLevel20.Data[level20Entry + 1], loadedLevel20.Data[level20Entry]);
        loadedLevel20.Data[0x4d1c] = (byte)level20RestorePosition.Y; loadedLevel20.Data[0x4d1d] = (byte)level20RestorePosition.X;
        OpeningSnapshot? postLoadStep = null;
        for (ushort action = 1; action <= 8; action++)
        {
            if (!loadedLevel20.Supports(action)) continue;
            var candidate = loadedLevel20.MovePlayerInput(action);
            if (candidate.Area == 20 && Position(loadedLevel20) != level20RestorePosition)
            {
                postLoadStep = candidate; break;
            }
        }
        Require(postLoadStep is not null,
            $"Walking after a level20 save load did not move on the restored floor (from={level20RestorePosition}, to={Position(loadedLevel20)}, message={postLoadStep?.Message}).");
        Require(UseOriginalItem(session, amulet).Story is { Id: 12 }, "The recovered amulet did not open native story page12.");
        Require(session.CloseStory().Story is { Id: 13 } && session.CloseStory().Story is { Id: 14 } && session.CloseStory().Story is null,
            "The amulet's native page12–14 sequence did not close in order.");
        byte[] preparedEndingSave = session.EncodeApplicationSave();
        string? preparedEndingPath = Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH");
        if (!string.IsNullOrWhiteSpace(preparedEndingPath))
        {
            string fullPath = Path.GetFullPath(preparedEndingPath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
            File.WriteAllBytes(fullPath, preparedEndingSave);
        }
        var restoredPreparedEnding = OpeningGameSession.RestoreApplicationSave(games[0], preparedEndingSave,
            0x12345678, timeProvider: sessionClock, animationTimeProvider: sessionClock);
        var preparedSnapshot = session.Snapshot(); var restoredSnapshot = restoredPreparedEnding.Snapshot();
        Require(preparedSnapshot.Area == 20 && restoredSnapshot.Area == 20 &&
            preparedSnapshot.Bag.Select(item => (item.Name, item.Price)).SequenceEqual(
                restoredSnapshot.Bag.Select(item => (item.Name, item.Price))) &&
            session.Scene().Scene.Cells.SequenceEqual(restoredPreparedEnding.Scene().Scene.Cells),
            "The composed pre-ending save did not restore area20, inventory and map state.");
        Require(UseOriginalItem(session, amulet).Story is { Id: 15 }, "The second amulet activation did not open native story page15.");
        var ending = session.CloseStory();
        Require(ending.Ending is { Phase: "save" }, "Closing page15 did not enter the native Save As ending phase.");
        byte[] completedPartOneSave = session.EncodeApplicationSave();
        RecoveredEpisodeTwoStartWorld importedWorld = EpisodeTwoPartOneImportRecovery.Create(games[0], games[1], completedPartOneSave);
        var importedSession = new EpisodeTwoStartSession(games[1], importedWorld,
            importedPartOne: true, showPartOneStory: true);
        EpisodeTwoSessionSnapshot importedSnapshot = importedSession.Snapshot();
        Require(importedSnapshot.Level == 0 && importedSnapshot.Story is { Page: 1 } &&
                importedSession.AdvanceStory().Story is null && importedSession.Snapshot().Level == 0 &&
                importedWorld.Player.Data[0x4FCE] == 1 && importedWorld.Player.Data[0x4E35] == 1,
            "The Part One Save As state did not import into the playable C2 story state.");
        var winner = session.ResolvePartOneEnding(1);
        Require(winner.Ending is null && session.Data[0x4eb6] == 4 &&
            ReadDeathText(session.Data).Contains("A Total Winner", StringComparison.Ordinal),
            "Native Save As success did not complete Part One's winner state.");
        Console.WriteLine($"PASS composed Episode I ending: page15 -> save -> A Total Winner; pre-ending save {preparedEndingSave.Length} bytes SHA-256 {Convert.ToHexStringLower(SHA256.HashData(preparedEndingSave))}.");

        var parchmentSession = new OpeningGameSession(games[0], [45, 45, 45, 45]);
        var parchmentLevels = Levels(parchmentSession); var parchmentItems = Items(parchmentSession);
        ushort otherParchment = parchmentItems.Allocate(Kind20ItemFactoryRules.Create(2));
        ushort parchment = parchmentItems.Allocate(Kind20ItemFactoryRules.Create(1));
        if (!parchmentItems.Append(parchmentItems.PlayerSlot(13), otherParchment) ||
            !parchmentItems.Append(parchmentItems.PlayerSlot(13), parchment))
            throw new InvalidDataException("Could not set up the native town-entry parchment cases.");
        ushort loadBeforePrompt = ItemStore.Word(parchmentSession.Data, 0x4d18);
        Require(parchmentLevels.CanEnter(1, 0), "Opening session did not admit the recovered town-entry parchment path.");
        parchmentLevels.Enter(1, 0);
        var prompt = parchmentSession.Snapshot().Story;
        short nativeLoadChange = unchecked((short)(parchmentPrompt.GetProperty("loadAfterPrompt").GetUInt16() -
            parchmentPrompt.GetProperty("loadBeforePrompt").GetUInt16()));
        Require(prompt is { Id: 0x36a } && prompt.Title == OriginalTextRecovery.Read(games[0], 0x157) &&
            prompt.Text == OriginalTextRecovery.Read(games[0], 0x36a) && parchmentSession.Data[0x96] == 1 &&
            (parchmentSession.Data[0x4eb7] & 0x88) == 0x80 && parchmentSession.Data[0x4d30] == 0 &&
            parchmentSession.Data[0x3d94 + 36] != 21 && !parchmentItems.Records.ContainsKey(parchment) &&
            unchecked((short)(ItemStore.Word(parchmentSession.Data, 0x4d18) - loadBeforePrompt)) == nativeLoadChange &&
            parchmentItems.Records.TryGetValue(otherParchment, out var otherRecord) && otherRecord.AsSpan().SequenceEqual(Kind20ItemFactoryRules.Create(2)) &&
            parchmentLevels.PlayerCarries(20, 2) && !parchmentLevels.PlayerCarries(20, 1),
            "Town entry did not suspend at native36A after consumption and before page/redirect flags.");
        var pageTwo = parchmentSession.CloseStory().Story;
        Require(pageTwo is { Id: 2 } && pageTwo.Text == StoryTextRecovery.Read(games[0], 2, false) &&
            (parchmentSession.Data[0x4eb7] & 0x88) == 8 && parchmentSession.Data[0x4d30] == 1 &&
            parchmentSession.Data[0x3d94 + 36] == 21,
            "Town acknowledgement did not commit native flags/redirect and open page2 afterward.");

        var guardedWorld = OpeningGameRecovery.Create(games[0], [45, 45, 45, 45]);
        var guardedItems = new ItemStore(guardedWorld, games[0]); var guardedLevels = new LevelWorld(guardedWorld, guardedItems, games[0]);
        ushort guardedParchment = guardedItems.Allocate(Kind20ItemFactoryRules.Create(1));
        if (!guardedItems.Append(guardedItems.PlayerSlot(13), guardedParchment))
            throw new InvalidDataException("Could not set up the callback-less parchment refusal case.");
        byte[] before = guardedWorld.Player.Data.ToArray();
        var recordsBefore = guardedItems.Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        string? refusal = null;
        try { guardedLevels.RequireCanEnter(1, 0); } catch (NotSupportedException error) { refusal = error.Message; }
        Require(refusal == "Town entry with the kind20/subtype1 parchment requires its native prompt and page2 presentation." &&
            guardedWorld.Player.Data.SequenceEqual(before) && guardedItems.Records.Count == recordsBefore.Count &&
            recordsBefore.All(pair => guardedItems.Records.TryGetValue(pair.Key, out var raw) && raw.AsSpan().SequenceEqual(pair.Value)),
            "Callback-less town parchment entry did not refuse before changing game or inventory state.");
        Console.WriteLine("PASS managed Part One victory and handoff: public input traverses levels14–20, defeats Hrungnir, activates the amulet through pages12–15, completes Save As, encodes the resulting C1 save, imports it into C2 and closes the native page1 introduction; the composed C1 route has no single native end-to-end trace.");
    }

    static bool HasRecordedStairEntry(OpeningGameSession session, ushort action)
    {
        Span<byte> data = session.Data;
        int level = ItemStore.Word(data, 0x96), y = data[0x4d1c], x = data[0x4d1d];
        int cell = 0xce2 + (y * 64 + x) * 3;
        if (data[cell] != (action == 9 ? 18 : 19)) return false;
        int metadata = 0x3d86 + level * 36 + 12;
        for (int index = 0; index < 6; index++)
        {
            int offset = metadata + index * 4;
            if (data[offset] == y && data[offset + 1] == x)
                return Levels(session).CanEnter(data[offset + 2], data[offset + 3]);
        }
        return false;
    }

    static byte[] ReadClockSeededLevel20Map(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/dungeon-level20-clock-constructor-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress); using var oracle = JsonDocument.Parse(gzip);
        if (oracle.RootElement.GetProperty("sourceSha256").GetString() != image.Sha256)
            throw new InvalidDataException("Clocked level20 map fixture source mismatch.");
        var trace = oracle.RootElement.GetProperty("traces").EnumerateArray().Single();
        byte[] data = Convert.FromHexString(trace.GetProperty("after").GetProperty("data").GetString()!);
        if (trace.GetProperty("level").GetUInt16() != 20 || trace.GetProperty("seed").GetUInt32() != 0xee803e6f || ItemStore.Word(data, 0x4c60) != 0)
            throw new InvalidDataException("Clocked level20 map fixture case changed.");
        return data.AsSpan(0xce2, 0x3000).ToArray();
    }

    static string ReadDeathText(ReadOnlySpan<byte> data)
    {
        int end = data.Slice(0x4d8e, 80).IndexOf((byte)0);
        return System.Text.Encoding.Latin1.GetString(data.Slice(0x4d8e, end < 0 ? 80 : end));
    }

    static ushort MoveIntoEvent(OpeningGameSession session, MapPosition target)
    {
        int width = ItemStore.Word(session.Data, 0x482), height = ItemStore.Word(session.Data, 0x480);
        int minY = Math.Max(0, target.Y - 1), maxY = Math.Min(height - 1, target.Y + 1);
        int minX = Math.Max(0, target.X - 1), maxX = Math.Min(width - 1, target.X + 1);
        for (int y = minY; y <= maxY; y++)
        for (int x = minX; x <= maxX; x++)
        {
            if (x == target.X && y == target.Y) continue;
            int originOffset = 0xce2 + (y * 64 + x) * 3;
            if ((session.Data[originOffset + 1] & 1) != 0 || session.Data[originOffset + 2] != 0) continue;
            var origin = new MapPosition((short)x, (short)y);
            for (ushort action = 1; action <= 8; action++)
            {
                if (MovementRules.GetBoundedDestination(action, origin, (short)width, (short)height, 0)?.Position != target) continue;
                session.Data[0x4d1c] = (byte)y; session.Data[0x4d1d] = (byte)x;
                session.Data[0x4d1e] = (byte)y; session.Data[0x4d1f] = (byte)x;
                if (session.Supports(action)) return action;
            }
        }
        throw new InvalidDataException($"No supported movement reaches event at ({target.X},{target.Y}).");
    }

    static void DefeatCreatureApproach(OpeningGameSession session, NeImage image, ushort handle, string description, ushort area)
    {
        var itemStore = Items(session);
        // shortcut: cap target replans at64, raise only if a native-backed route needs more.
        for (int steps = 0; itemStore.Records.ContainsKey(handle); steps++)
        {
            if (steps == 64) throw new InvalidDataException($"{description} survived 64 player approaches.");
            byte[] actor = itemStore.Record(handle);
            // Replan after each turn: the actor can leave its former tile, including a hidden wall.
            ushort action = FindDungeonRoute(session, image, new(actor[23], actor[22]), allowEncounters: true)[0];
            Require(session.MovePlayerInput(action).Area == area, $"{description} left its expected area.");
            if (area == 20) while (session.Snapshot().Story is { Id: 7 or 8 }) session.CloseStory();
        }
    }

    static void RevealSecretsUntilRoute(OpeningGameSession session, NeImage image, MapPosition target, ushort area, string description)
    {
        var attempted = new HashSet<MapPosition>();
        for (int pass = 0; pass < 8; pass++)
        {
            try
            {
                if (FindDungeonRoute(session, image, target, true).Length > 0)
                {
                    WalkDungeonRoute(session, image, target, area, description, allowEncounters: true);
                    return;
                }
            }
            catch (InvalidDataException) { }
            var levels = Levels(session); var data = session.Data;
            var candidates = new List<(MapPosition Wall, MapPosition Approach, int Distance)>();
            for (int cell = 0; cell < 4096; cell++)
            {
                int offset = 0xce2 + cell * 3;
                if (data[offset] != 25) continue;
                var wall = new MapPosition((short)(cell % 64), (short)(cell / 64));
                if (attempted.Contains(wall)) continue;
                foreach (var approach in new[] { new MapPosition((short)(wall.X + 1), wall.Y), new MapPosition((short)(wall.X - 1), wall.Y),
                    new MapPosition(wall.X, (short)(wall.Y + 1)), new MapPosition(wall.X, (short)(wall.Y - 1)) })
                {
                    if (approach.X < 0 || approach.X >= levels.World.Width || approach.Y < 0 || approach.Y >= levels.World.Height) continue;
                    try { _ = FindDungeonRoute(session, image, approach, true); }
                    catch (InvalidDataException) { continue; }
                    candidates.Add((wall, approach, Math.Abs(wall.X - target.X) + Math.Abs(wall.Y - target.Y)));
                    break;
                }
            }
            if (candidates.Count == 0) break;
            foreach (var candidate in candidates.OrderBy(entry => entry.Distance))
            {
                WalkDungeonRoute(session, image, candidate.Approach, area, description + " secret-door approach", allowEncounters: true);
                int wallCell = 0xce2 + (candidate.Wall.Y * 64 + candidate.Wall.X) * 3;
                for (int searches = 0; searches < 24 && data[wallCell] == 25; searches++)
                {
                    var search = session.MovePlayerInput(42);
                    if (search.Message.Contains(OriginalTextRecovery.Read(image, 0x27f), StringComparison.Ordinal))
                    {
                        ushort activeListHandle = ItemStore.Word(data, 0x4eba); byte[] activeList = Items(session).Record(activeListHandle);
                        var items = Items(session); byte playerX = data[0x4d1d], playerY = data[0x4d1c];
                        ushort[] approaching = Enumerable.Range(0, ItemStore.Word(activeList, 0))
                            .Select(index => ItemStore.Word(activeList, 4 + index * 2))
                            .Where(handle => {
                                byte[] actor = items.Record(handle);
                                return Math.Max(Math.Abs(actor[23] - playerX), Math.Abs(actor[22] - playerY)) <= 4;
                            }).ToArray();
                        if (approaching.Length == 0) throw new InvalidDataException(description + " search interrupted without a nearby actor.");
                        foreach (ushort handle in approaching) DefeatCreatureApproach(session, image, handle, description + " secret-door search", area);
                        WalkDungeonRoute(session, image, candidate.Approach, area, description + " search return", allowEncounters: true);
                    }
                }
                if (data[wallCell] == 25) { attempted.Add(candidate.Wall); continue; }
                if (TryWalkDungeonRoute(session, image, target, area, description)) return;
            }
        }
        throw new InvalidDataException(description + " has no route after searching reachable secret walls.");
    }

    static bool TryWalkDungeonRoute(OpeningGameSession session, NeImage image, MapPosition target, ushort area, string description)
    {
        try { if (FindDungeonRoute(session, image, target, true).Length == 0) return false; }
        catch (InvalidDataException) { return false; }
        WalkDungeonRoute(session, image, target, area, description, allowEncounters: true);
        return true;
    }

    static ushort[] FindDungeonRoute(OpeningGameSession session, NeImage image, MapPosition target, bool allowEncounters = false)
    {
        var levels = Levels(session); var world = levels.World;
        var graphics = image.Data(image.Segments[20]);
        var definitions = Enumerable.Range(0, 256).Select(i => graphics[0x10e + i * 4]).ToArray();
        var categories = Enumerable.Range(0, 256).Select(i => graphics[0x10f + i * 4]).ToArray();
        var data = session.Data;
        var start = new MapPosition(data[0x4d1d], data[0x4d1c]);
        var previous = new Dictionary<MapPosition, (MapPosition Position, ushort Action)> { [start] = (start, 0) };
        var pending = new Queue<MapPosition>(); pending.Enqueue(start);
        while (pending.Count != 0 && !previous.ContainsKey(target))
        {
            var origin = pending.Dequeue(); int originCell = 0xce2 + (origin.Y * 64 + origin.X) * 3;
            for (ushort action = 1; action <= 8; action++)
            {
                var destination = MovementRules.GetBoundedDestination(action, origin, world.Width, world.Height, 0)!.Value.Position;
                if (previous.ContainsKey(destination)) continue;
                int cell = 0xce2 + (destination.Y * 64 + destination.X) * 3; byte index = data[cell + 2];
                byte[]? mapObject = index == 0 ? null : world.MapObjects[index];
                ushort? occupant = mapObject is null ? null : ItemStore.Word(mapObject, 0);
                bool supportedTrap = allowEncounters && categories[data[cell]] == 11 && levels.SupportsTrap(index, destination);
                bool encounter = allowEncounters && occupant is > 0;
                if ((!allowEncounters && occupant is > 0 && destination != target) ||
                    mapObject is not null && mapObject[5] >> 2 != 0 && !supportedTrap && !encounter ||
                    categories[data[cell]] == 11 && !supportedTrap && !encounter) continue;
                var step = PlayerStepRules.Evaluate(action, origin, world.Width, world.Height, data[cell], data[cell + 1], index,
                    occupant, mapObject is null ? null : ItemStore.Word(mapObject, 2), data[originCell + 1], 0,
                    ItemStore.Word(data, 0x332), ItemStore.Word(data, 0xb2), definitions, categories, data.Slice(0x4037, 256));
                if (step.Route != PlayerStepRoute.Commit &&
                    !(step.Route == PlayerStepRoute.Encounter && occupant is > 0 && (allowEncounters || destination == target))) continue;
                previous.Add(destination, (origin, action)); pending.Enqueue(destination);
            }
        }
        if (!previous.ContainsKey(target))
            throw new InvalidDataException($"No supported movement route from ({start.X},{start.Y}) to ({target.X},{target.Y}) on level{data[0x96]} ({previous.Count} reachable cells).");
        var result = new List<ushort>();
        for (var position = target; position != start; position = previous[position].Position) result.Add(previous[position].Action);
        result.Reverse(); return result.ToArray();
    }

    static void WalkDungeonRoute(OpeningGameSession session, NeImage image, MapPosition target, ushort area, string description, bool allowEncounters = false)
    {
        for (int steps = 0; Position(session) != target; steps++)
        {
            if (area == 20) while (session.Snapshot().Story is { Id: 7 or 8 }) session.CloseStory();
            Require(steps < 512, $"{description} did not converge.");
            ushort action = FindDungeonRoute(session, image, target, allowEncounters)[0];
            var origin = Position(session);
            var destination = MovementRules.GetBoundedDestination(action, origin, Levels(session).World.Width, Levels(session).World.Height, 0)!.Value.Position;
            int destinationCell = 0xce2 + (destination.Y * 64 + destination.X) * 3; byte destinationIndex = session.Data[destinationCell + 2];
            bool encounter = destinationIndex != 0 && ItemStore.Word(Levels(session).World.MapObjects[destinationIndex], 0) != 0;
            Require(session.Supports(action), $"{description} became blocked from ({origin.X},{origin.Y}) toward ({destination.X},{destination.Y}); tile={session.Data[destinationCell]}, flags={session.Data[destinationCell + 1]:x2}, object={destinationIndex}, story={session.Snapshot().Story?.Id}, phase={session.Data[0x4eb6]}, health={ItemStore.Word(session.Data, 0x4cfc)}.");
            var step = session.MovePlayerInput(action);
            if (area == 20) while (step.Story is { Id: 7 or 8 }) step = session.CloseStory();
            bool shopOpened = step.Merchant is not null;
            if (shopOpened) step = session.CloseMerchant();
            var actual = Position(session);
            if (shopOpened && actual == origin)
                throw new InvalidDataException($"{description}: closing shop7 returned from ({destination.X},{destination.Y}) to ({origin.X},{origin.Y}).");
            if (step.Area == area && actual == origin)
            {
                byte index = session.Data[destinationCell + 2];
                if (index != 0 && Levels(session).World.MapObjects.TryGetValue(index, out var targetObject) && ItemStore.Word(targetObject, 0) != 0) continue;
                if (allowEncounters && encounter) continue;
            }
            Require(step.Area == area && actual == destination,
                $"{description}: action {action} from ({origin.X},{origin.Y}) stopped at ({actual.X},{actual.Y}) instead of ({destination.X},{destination.Y}) on area {step.Area}.");
        }
    }

    static OpeningGameSession RequireWalkedApplicationSave(OpeningGameSession session, NeImage image, byte[] expectedMap, ushort area, string description)
    {
        OpeningSnapshot state = session.Snapshot();
        var levels = Levels(session);
        var cacheField = typeof(LevelWorld).GetField("cache", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var cache = (Dictionary<ushort, byte[]>)cacheField.GetValue(levels)!;
        bool hadCachedPayload = cache.TryGetValue(area, out byte[]? priorPayload);
        int cacheHandleOffset = 0x3d8c + area * 36;
        ushort priorHandle = ItemStore.Word(session.Data, cacheHandleOffset);
        var nextHandleField = typeof(LevelWorld).GetField("nextCacheHandle", BindingFlags.Instance | BindingFlags.NonPublic)!;
        ushort priorNextHandle = (ushort)nextHandleField.GetValue(levels)!;
        byte[] encoded;
        try
        {
            encoded = session.EncodeApplicationSave();
        }
        finally
        {
            // EncodeApplicationSave reserves a cache handle in the live session. A coverage check must not
            // consume a handle that later stair transitions would otherwise allocate.
            if (hadCachedPayload) cache[area] = priorPayload!;
            else cache.Remove(area);
            ItemStore.Put(session.Data, cacheHandleOffset, priorHandle);
            nextHandleField.SetValue(levels, priorNextHandle);
        }
        var restored = OpeningGameSession.RestoreApplicationSave(image, encoded, 0x12345678);
        var restoredAgain = OpeningGameSession.RestoreApplicationSave(image, restored.EncodeApplicationSave(), 0x12345678);
        bool Matches(OpeningSnapshot loaded) => loaded.Area == area && loaded.Clock == state.Clock &&
            loaded.Health == state.Health && loaded.MaximumHealth == state.MaximumHealth &&
            loaded.Mana == state.Mana && loaded.MaximumMana == state.MaximumMana &&
            loaded.Level == state.Level && loaded.Wallet == state.Wallet && loaded.Bank == state.Bank &&
            loaded.Female == state.Female && loaded.Calendar.SequenceEqual(state.Calendar) &&
            loaded.Attributes.SequenceEqual(state.Attributes) && loaded.Spells.SequenceEqual(state.Spells) &&
            loaded.Bag.Select(item => (item.Name, item.Price, item.CanEquip, item.CanSell, item.CanUse))
                .SequenceEqual(state.Bag.Select(item => (item.Name, item.Price, item.CanEquip, item.CanSell, item.CanUse))) &&
            loaded.Equipment.Select(item => (item.Label, item.Name, item.CanRemove))
                .SequenceEqual(state.Equipment.Select(item => (item.Label, item.Name, item.CanRemove)));
        Require(Matches(restored.Snapshot()) && restored.Data.Slice(0xce2, 0x3000).SequenceEqual(expectedMap) &&
            Matches(restoredAgain.Snapshot()) && restoredAgain.Data.Slice(0xce2, 0x3000).SequenceEqual(expectedMap),
            $"{description} did not restore its player state and current map through load and re-save.");
        return restoredAgain;
    }

    static LevelWorld Levels(OpeningGameSession session) => (LevelWorld)typeof(OpeningGameSession)
        .GetField("levels", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
    static MapPosition Position(OpeningGameSession session) => new(session.Data[0x4d1d], session.Data[0x4d1c]);
    static ItemStore Items(OpeningGameSession session) => (ItemStore)typeof(OpeningGameSession)
        .GetField("items", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
    static void Require(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
}
