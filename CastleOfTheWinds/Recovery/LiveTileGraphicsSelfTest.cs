using System.Text.Json;
using CastleOfTheWinds.Runtime;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class LiveTileGraphicsSelfTest
{
    public static void Run(NeImage[] games)
    {
        RunFixture(games, "live-tile-graphics-episode-1.json.gz", false);
        RunFixture(games, "live-scene-graphics-episode-1.json.gz", true);
        RunFixture(games, "dungeon-scene-graphics-episode-1.json.gz", true);
        RunStatefulSymbolFixture(games);
        RunFixedDungeonSceneFixture(games);
    }
    static void RunFixture(NeImage[] games, string filename, bool fullScene)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra", filename));
        using var file = File.OpenRead(path); using var input = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(input); var renderer = new LiveTileGraphics(games[0]); var sceneRenderer = new LiveSceneGraphics(games[0]); int count = 0, level6Cases = 0, level10Cases = 0, level11Cases = 0, level12Cases = 0, level13Cases = 0, level14Cases = 0, level15Cases = 0, level16Cases = 0, level17Cases = 0, level18Cases = 0, level19Cases = 0, level20Cases = 0;
        if (oracle.RootElement.GetProperty("sourceSha256").GetString() != games[0].Sha256) throw new InvalidDataException("Graphics fixture source mismatch.");
        ushort playerHandle = OpeningGameRecovery.Create(games[0], [45, 45, 45, 45]).Player.InventoryHandle;
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            if (trace.TryGetProperty("level", out var level) && level.GetUInt16() == 6) level6Cases++;
            if (trace.TryGetProperty("level", out level) && level.GetUInt16() == 10) level10Cases++;
            if (trace.TryGetProperty("level", out level) && level.GetUInt16() == 11) level11Cases++;
            if (trace.TryGetProperty("level", out level) && level.GetUInt16() == 12) level12Cases++;
            if (trace.TryGetProperty("level", out level) && level.GetUInt16() == 13) level13Cases++;
            if (trace.TryGetProperty("level", out level) && level.GetUInt16() == 14) level14Cases++;
            if (trace.TryGetProperty("level", out level) && level.GetUInt16() == 15) level15Cases++;
            if (trace.TryGetProperty("level", out level) && level.GetUInt16() == 16) level16Cases++;
            if (trace.TryGetProperty("level", out level) && level.GetUInt16() == 17) level17Cases++;
            if (trace.TryGetProperty("level", out level) && level.GetUInt16() == 18) level18Cases++;
            if (trace.TryGetProperty("level", out level) && level.GetUInt16() == 19) level19Cases++;
            if (trace.TryGetProperty("level", out level) && level.GetUInt16() == 20) level20Cases++;
            var before = trace.GetProperty("before"); byte[] data = Convert.FromHexString(before.GetProperty("data").GetString()!);
            var records = before.GetProperty("records").EnumerateObject().ToDictionary(pair => ushort.Parse(pair.Name), pair => Convert.FromHexString(pair.Value.GetString()!));
            var objects = new Dictionary<byte, byte[]>();
            for (int index = 1; index < 256; index++)
            {
                ushort handle = ItemStore.Word(data, 0x4960 + index * 2);
                if (handle != 0) { objects.Add((byte)index, records[handle]); records.Remove(handle); }
            }
            var player = new RecoveredStartingPlayer(data, playerHandle, records, []);
            var world = new RecoveredOpeningGame(player, (short)ItemStore.Word(data, 0x482), (short)ItemStore.Word(data, 0x480), objects);
            var items = new ItemStore(world, games[0]); byte[] savedData = data.ToArray();
            var frame = fullScene ? sceneRenderer.Read(world, items) : null;
            if (frame is not null && (oracle.RootElement.GetProperty("fogStockObject").GetInt32() != 0 || frame.Brushes.Single(brush => brush.Id == 0).Color != "#ffffff"))
                throw new InvalidDataException("Fog brush differs from original stock-white initialization.");
            var draws = fullScene ? frame!.Operations : renderer.Read(world, items, new(trace.GetProperty("x").GetInt16(), trace.GetProperty("y").GetInt16()), trace.GetProperty("flags").GetUInt16());
            var expected = trace.GetProperty("operations").EnumerateArray().Select(ReadDraw).ToArray();
            if (!draws.SequenceEqual(expected)) throw new InvalidDataException($"Live tile case{count} composition differs from native.");
            var expectedActors = fullScene ? trace.GetProperty("actors").EnumerateObject().ToDictionary(pair => ushort.Parse(pair.Name), pair => Convert.FromHexString(pair.Value.GetString()!)) :
                new Dictionary<ushort, byte[]> { [trace.GetProperty("actor").GetUInt16()] = Convert.FromHexString(trace.GetProperty("entity").GetString()!) };
            if (expectedActors.Any(pair => !items.Record(pair.Key).SequenceEqual(pair.Value)) || !data.SequenceEqual(savedData))
                throw new InvalidDataException("Rendering changed creature-seen state or raw world differently from native.");
            foreach (var pair in items.Records)
                if (!expectedActors.ContainsKey(pair.Key) && !pair.Value.SequenceEqual(Convert.FromHexString(before.GetProperty("records").GetProperty(pair.Key.ToString(System.Globalization.CultureInfo.InvariantCulture)).GetString()!)))
                    throw new InvalidDataException("Tile rendering changed a non-actor heap record.");
            foreach (var pair in world.MapObjects)
            {
                ushort handle = ItemStore.Word(data, 0x4960 + pair.Key * 2);
                if (!pair.Value.SequenceEqual(Convert.FromHexString(before.GetProperty("records").GetProperty(handle.ToString(System.Globalization.CultureInfo.InvariantCulture)).GetString()!)))
                    throw new InvalidDataException("Tile rendering changed a map object.");
            }
            if (fullScene && count == 0)
            {
                var entry = world.MapObjects.First(); var frozen = frame!.Scene.Objects.Single(obj => obj.Index == entry.Key); byte[] saved = frozen.State.ToArray();
                entry.Value[4] ^= 1;
                if (!frozen.State.SequenceEqual(saved)) throw new InvalidDataException("Published scene metadata aliases mutable world objects.");
                entry.Value[4] ^= 1;
            }
            if (count == 0)
            {
                ushort actor = expectedActors.Keys.First();
                ItemStore.Put(data, 0x5b4, 1); byte[] guarded = data.ToArray(); byte[] savedEntity = items.Record(actor).ToArray();
                // Native05b4 is brush-origin state, not an unsupported monochrome mode.
                // Preserve the original input as a successful read-only CPU projection.
                if (fullScene) sceneRenderer.Read(world,items,applyGameplay:false);
                else renderer.Read(world,items,new(trace.GetProperty("x").GetInt16(),trace.GetProperty("y").GetInt16()),applyGameplay:false);
                if (!data.SequenceEqual(guarded) || !items.Record(actor).SequenceEqual(savedEntity)) throw new InvalidDataException("Read-only brush-cache projection changed gameplay.");
                ItemStore.Put(data,0x5b4,0); ItemStore.Put(data,0x5b2,1); guarded=data.ToArray();
                byte[] entity=items.Record(actor); bool rejected=false;
                try { renderer.Read(world,items,new(entity[23],entity[22]),flags:4); } catch(NotSupportedException) { rejected=true; }
                if (!rejected || !data.SequenceEqual(guarded) || !items.Record(actor).SequenceEqual(savedEntity)) throw new InvalidDataException("Unsupported symbolic map rendering mutated world or seen state.");
            }
            count++;
        }
        int expectedCount = filename == "live-tile-graphics-episode-1.json.gz" ? 864 : filename == "live-scene-graphics-episode-1.json.gz" ? 40 : 288;
        if (count != expectedCount || filename == "dungeon-scene-graphics-episode-1.json.gz" && (level6Cases != 16 || level10Cases != 16 || level11Cases != 16 || level12Cases != 16 || level13Cases != 16 || level14Cases != 16 || level15Cases != 16 || level16Cases != 16 || level17Cases != 16 || level18Cases != 16 || level19Cases != 16 || level20Cases != 16))
            throw new InvalidDataException("Graphics fixture cases missing.");
        Console.WriteLine($"PASS live {(fullScene ? "scene" : "tile")} graphics: {count} native terrain/item/actor compositions match draw order, mirroring, flags and creature-seen mutation{(level6Cases == 0 ? "" : $", including {level6Cases} level6, {level10Cases} level10, {level11Cases} level11, {level12Cases} level12, {level13Cases} level13, {level14Cases} level14, {level15Cases} level15, {level16Cases} level16, {level17Cases} level17, {level18Cases} level18, {level19Cases} level19 and {level20Cases} level20 constructor cases")}.");
    }
    static void RunStatefulSymbolFixture(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/fixed-campaign-dungeon-symbols-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip); var root = oracle.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != games[0].Sha256) throw new InvalidDataException("Fixed dungeon symbol fixture source mismatch.");
        int count = 0; var symbols = new HashSet<string>(StringComparer.Ordinal);
        foreach (var trace in root.GetProperty("traces").EnumerateArray())
        {
            string glyph = trace.GetProperty("glyph").GetString()!; symbols.Add(glyph);
            var position = trace.GetProperty("position").EnumerateArray().Select(value => value.GetInt32()).ToArray();
            var actual = SceneGraphicsRecovery.ReadStatefulSymbol(checked((byte)glyph[0]), position[0] * 32, position[1] * 32);
            var expected = trace.GetProperty("operations").EnumerateArray().Select(ReadDraw).ToArray();
            if (!actual.SequenceEqual(expected)) throw new InvalidDataException($"Native stateful terrain symbol {glyph} operations differ.");
            byte tile = trace.GetProperty("tile").GetByte(), flags = trace.GetProperty("flags").GetByte();
            var cell = new SceneCell(tile, flags, 0); byte[] code = games[0].Data(games[0].Segments[20]);
            var tileDraws = SceneGraphicsRecovery.ReadTerrainTile(games[0], cell, trace.GetProperty("level").GetUInt16());
            var expectedTile = new[] { new SceneDraw(1, (ushort)code[0x10d + tile * 4], 0, 0, 32, 32) }
                .Concat(SceneGraphicsRecovery.ReadStatefulSymbol(checked((byte)glyph[0]), 0, 0));
            if (!tileDraws.SequenceEqual(expectedTile)) throw new InvalidDataException($"Fixed dungeon terrain symbol {glyph} did not compose over its native base brush.");
            var frame = SceneGraphicsRecovery.Package(games[0], new(1, 1, default, [cell], [], []), tileDraws, []);
            foreach (ushort brushId in tileDraws.Where(draw => draw.Kind == 1).Select(draw => draw.ResourceId).Distinct())
            {
                var brush = frame.Brushes.Single(candidate => candidate.Id == brushId);
                if (brush.BitmapResourceId is ushort bitmap && frame.Assets.Single(asset => asset.Kind == 1 && asset.ResourceId == brushId).ResourceIndex !=
                    games[0].Resources.FindIndex(resource => resource.Type == "bitmap" && resource.Name == bitmap.ToString(System.Globalization.CultureInfo.InvariantCulture)))
                    throw new InvalidDataException($"Fixed dungeon symbol brush {brushId} does not publish its native pattern bitmap.");
            }
            if (trace.GetProperty("redrawFlag").GetInt32() != 1) throw new InvalidDataException("Native stateful terrain symbol redraw flag changed.");
            count++;
        }
        if (count != 7 || !symbols.SetEquals(["%", "0", "2", "4", "6"]))
            throw new InvalidDataException("Fixed dungeon symbol fixture must cover all five native symbols.");
        foreach (var (tile, glyph, brushId, bitmap) in new (byte, byte, ushort, ushort)[]
                 { (144, (byte)'!', 20, 120), (146, (byte)'#', 21, 121), (150, (byte)'\'', 23, 123) })
        {
            var cell = new SceneCell(tile, 2, 0);
            var draws = SceneGraphicsRecovery.ReadTerrainTile(games[0], cell, 2);
            var expected = new[] { new SceneDraw(1, 4, 0, 0, 32, 32) }
                .Concat(SceneGraphicsRecovery.ReadStatefulSymbol(glyph, 0, 0));
            if (!draws.SequenceEqual(expected)) throw new InvalidDataException("Stateful terrain composition changed.");
            var frame = SceneGraphicsRecovery.Package(games[0], new(1, 1, default, [cell], [], []), draws, []);
            if (frame.Brushes.Single(brush => brush.Id == brushId).BitmapResourceId != bitmap)
                throw new InvalidDataException("Stateful terrain pattern resource changed.");
        }
        Console.WriteLine($"PASS fixed dungeon graphics: {count} native stateful symbol calls match ordered brush fills, pattern origins and strokes.");
    }
    static void RunFixedDungeonSceneFixture(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/fixed-campaign-dungeon-scene-graphics-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip); var root = oracle.RootElement; var image = games[0];
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 || root.GetProperty("fogStockObject").GetInt32() != 0)
            throw new InvalidDataException("Fixed dungeon scene fixture source or fog brush differs.");
        var renderer = new LiveSceneGraphics(image); var levels = new HashSet<ushort>(); var fullSeeds = new HashSet<(ushort Level, uint Seed)>(); int count = 0, buildingCases = 0;
        foreach (var trace in root.GetProperty("traces").EnumerateArray())
        {
            ushort level = trace.GetProperty("level").GetUInt16(); levels.Add(level);
            if (trace.GetProperty("redrawFlag").GetUInt16() > 1) throw new InvalidDataException("Fixed-scene redraw flag is outside the native stateful-symbol values.");
            if (trace.GetProperty("mode").GetString() == "all") fullSeeds.Add((level, trace.GetProperty("seed").GetUInt32()));
            byte[] data = Convert.FromHexString(trace.GetProperty("before").GetProperty("data").GetString()!);
            var records = trace.GetProperty("before").GetProperty("records").EnumerateObject()
                .ToDictionary(pair => ushort.Parse(pair.Name), pair => Convert.FromHexString(pair.Value.GetString()!));
            var objects = new Dictionary<byte, byte[]>();
            for (int index = 1; index < 256; index++)
            {
                ushort handle = ItemStore.Word(data, 0x4960 + index * 2);
                if (handle != 0) { objects.Add((byte)index, records[handle]); records.Remove(handle); }
            }
            var player = new RecoveredStartingPlayer(data, ItemStore.Word(data, 0x4dea), records, []);
            var world = new RecoveredOpeningGame(player, (short)ItemStore.Word(data, 0x482), (short)ItemStore.Word(data, 0x480), objects);
            var items = new ItemStore(world, image); byte[] savedData = data.ToArray();
            var frame = renderer.Read(world, items);
            if (frame.Brushes.Single(brush => brush.Id == 0).Color != "#ffffff")
                throw new InvalidDataException("Fixed dungeon fog brush differs from native stock-white initialization.");
            var actual = trace.GetProperty("operations").EnumerateArray().Select(ReadDraw).ToArray();
            if (!frame.Operations.SequenceEqual(actual))
            {
                int mismatch = 0; while (mismatch < frame.Operations.Count && mismatch < actual.Length && frame.Operations[mismatch] == actual[mismatch]) mismatch++;
                string got = mismatch < frame.Operations.Count ? frame.Operations[mismatch].ToString()! : "end";
                string expected = mismatch < actual.Length ? actual[mismatch].ToString()! : "end";
                throw new InvalidDataException($"Fixed dungeon level {level} {trace.GetProperty("mode").GetString()} scene differs at operation {mismatch}/{frame.Operations.Count}/{actual.Length}: {got} vs {expected}.");
            }
            var actors = trace.GetProperty("actors").EnumerateObject().ToDictionary(pair => ushort.Parse(pair.Name), pair => Convert.FromHexString(pair.Value.GetString()!));
            foreach (var pair in actors)
                if (!items.Record(pair.Key).SequenceEqual(pair.Value)) throw new InvalidDataException("Fixed dungeon actor seen state differs from native.");
            foreach (var pair in items.Records)
                if (!actors.ContainsKey(pair.Key) && !pair.Value.SequenceEqual(Convert.FromHexString(trace.GetProperty("before").GetProperty("records").GetProperty(pair.Key.ToString(System.Globalization.CultureInfo.InvariantCulture)).GetString()!)))
                    throw new InvalidDataException("Fixed dungeon scene changed a non-actor heap record.");
            foreach (var pair in world.MapObjects)
            {
                ushort handle = ItemStore.Word(data, 0x4960 + pair.Key * 2);
                if (!pair.Value.SequenceEqual(Convert.FromHexString(trace.GetProperty("before").GetProperty("records").GetProperty(handle.ToString(System.Globalization.CultureInfo.InvariantCulture)).GetString()!)))
                    throw new InvalidDataException("Fixed dungeon scene changed a map object.");
            }
            if (!data.SequenceEqual(savedData)) throw new InvalidDataException("Fixed dungeon scene changed raw world data.");
            if (count == 0)
            {
                ItemStore.Put(data, 0x5b4, 1); byte[] guardedData = data.ToArray();
                var guardedRecords = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
                renderer.Read(world, items, applyGameplay: false);
                if (!data.SequenceEqual(guardedData) || guardedRecords.Any(pair => !items.Record(pair.Key).SequenceEqual(pair.Value)))
                    throw new InvalidDataException("Readonly fixed-dungeon projection changed brush-origin state or heap records.");
            }
            if (level == 7 && trace.GetProperty("mode").GetString() == "anchor-tips") buildingCases++;
            count++;
        }
        if (count != 41 || fullSeeds.Count != 32 || !levels.SetEquals(new ushort[] { 7, 8, 9, 21 }) || buildingCases != 1)
            throw new InvalidDataException("Fixed dungeon scene fixture must cover all32 constructor seeds, levels7-9/21 and a partial level7 building reveal.");
        Console.WriteLine($"PASS fixed dungeon scenes: {count} native full-scene frames match all32 constructor seeds plus fog, symbols and level7 buildings.");
    }
    static SceneDraw ReadDraw(JsonElement row) => new(row[0].GetByte(), row[1].GetUInt16(), row[2].GetInt16(), row[3].GetInt16(),
        row[4].GetInt16(), row[5].GetInt16(), row[6].GetBoolean(), row.GetArrayLength() > 7 ? row[7].GetInt16() : (short)0,
        row.GetArrayLength() > 8 ? row[8].GetInt16() : (short)0);
}
