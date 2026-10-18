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
    }
    static void RunFixture(NeImage[] games, string filename, bool fullScene)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra", filename));
        using var file = File.OpenRead(path); using var input = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(input); var renderer = new LiveTileGraphics(games[0]); var sceneRenderer = new LiveSceneGraphics(games[0]); int count = 0;
        if (oracle.RootElement.GetProperty("sourceSha256").GetString() != games[0].Sha256) throw new InvalidDataException("Graphics fixture source mismatch.");
        ushort playerHandle = OpeningGameRecovery.Create(games[0], [45, 45, 45, 45]).Player.InventoryHandle;
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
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
            var expected = trace.GetProperty("operations").EnumerateArray().Select(row => new SceneDraw(row[0].GetByte(), row[1].GetUInt16(), row[2].GetInt16(), row[3].GetInt16(), row[4].GetInt16(), row[5].GetInt16(), row[6].GetBoolean())).ToArray();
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
                bool rejected = false;
                try { if (fullScene) sceneRenderer.Read(world, items); else renderer.Read(world, items, new(trace.GetProperty("x").GetInt16(), trace.GetProperty("y").GetInt16())); } catch (NotSupportedException) { rejected = true; }
                if (!rejected || !data.SequenceEqual(guarded) || !items.Record(actor).SequenceEqual(savedEntity)) throw new InvalidDataException("Unsupported rendering mutated world or seen state.");
            }
            count++;
        }
        int expectedCount = filename == "live-tile-graphics-episode-1.json.gz" ? 864 : filename == "live-scene-graphics-episode-1.json.gz" ? 40 : 96;
        if (count != expectedCount) throw new InvalidDataException("Graphics fixture cases missing.");
        Console.WriteLine($"PASS live {(fullScene ? "scene" : "tile")} graphics: {count} native terrain/item/actor compositions match draw order, mirroring, flags and creature-seen mutation.");
    }
}
