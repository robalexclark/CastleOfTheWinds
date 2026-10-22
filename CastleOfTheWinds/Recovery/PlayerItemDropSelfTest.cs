using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class PlayerItemDropSelfTest
{
    public static void Run(NeImage[] games)
    {
        string fixture = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/player-two-handed-sword-episode-1.json.gz"));
        using var file = File.OpenRead(fixture); using var input = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(input); var root = oracle.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != games[0].Sha256) throw new InvalidDataException("Player item-drop fixture source mismatch.");
        int cases = 0;
        foreach (var trace in root.GetProperty("itemDrops").EnumerateArray())
        {
            var before = trace.GetProperty("before"); byte[] data = Convert.FromHexString(before.GetProperty("data").GetString()!);
            var records = before.GetProperty("records").EnumerateObject().ToDictionary(pair => ushort.Parse(pair.Name), pair => Convert.FromHexString(pair.Value.GetString()!));
            var objects = new Dictionary<byte, byte[]>(); var handles = new Dictionary<byte, ushort>();
            for (int index = 1; index < 256; index++)
            {
                ushort handle = ItemStore.Word(data, 0x4960 + index * 2);
                if (handle == 0) continue;
                handles.Add((byte)index, handle); objects.Add((byte)index, records[handle]); records.Remove(handle);
            }
            ushort playerHandle = ItemStore.Word(data, 0x4dea);
            var player = new RecoveredStartingPlayer(data, playerHandle, records, []);
            var world = new RecoveredOpeningGame(player, (short)ItemStore.Word(data, 0x482), (short)ItemStore.Word(data, 0x480), objects);
            var items = new ItemStore(world, games[0], before.GetProperty("nextHandle").GetUInt16());
            var levels = new LevelWorld(world, items, games[0], handles);
            ushort source = trace.GetProperty("source").GetUInt16(), item = trace.GetProperty("item").GetUInt16();
            if (!levels.CanDropInventoryItemAtPlayer())
                throw new InvalidDataException($"Player item-drop case{cases} rejected its native floor destination.");
            items.Remove(source, item);
            if (!levels.DropInventoryItemAtPlayer(item) || items.Contents(source).Contains(item))
                throw new InvalidDataException($"Player item-drop case{cases} did not transfer its native bag item.");
            ushort elapsed = ActionCostRules.ScaleRatio(trace.GetProperty("actionUnits").GetUInt16(), ItemStore.Word(data, 0x4d16), ItemStore.Word(data, 0x4d14));
            if (elapsed != trace.GetProperty("elapsed").GetUInt16()) throw new InvalidDataException("Player item-drop action time differs from native.");
            levels.ClearMessages(); levels.AdvanceTurns(elapsed);
            var after = trace.GetProperty("after"); byte[] expected = Convert.FromHexString(after.GetProperty("data").GetString()!);
            foreach (var (offset, length) in new (int, int)[] { (0xce2, 0x3000), (0x4960, 512), (0x3cfa, 4), (0x4c52, 7), (0x4cfc, 18), (0x4d18, 2), (0x4eb2, 4), (0x4eb6, 2) })
                if (!data.AsSpan(offset, length).SequenceEqual(expected.AsSpan(offset, length))) throw new InvalidDataException($"Player item-drop case{cases} data{offset:x} differs from native.");
            if (items.NextHandle != after.GetProperty("nextHandle").GetUInt16()) throw new InvalidDataException("Player item-drop allocation position differs from native.");
            var actual = items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key]))).ToDictionary(pair => pair.Key, pair => pair.Value);
            if (levels.FreeObjectHandle != 0) actual.Add(levels.FreeObjectHandle, new byte[8]);
            var expectedRecords = after.GetProperty("records");
            if (actual.Count != expectedRecords.EnumerateObject().Count()) throw new InvalidDataException("Player item-drop heap ownership count differs from native.");
            foreach (var pair in expectedRecords.EnumerateObject())
                if (!actual.TryGetValue(ushort.Parse(pair.Name), out var raw) || !raw.SequenceEqual(Convert.FromHexString(pair.Value.GetString()!)))
                    throw new InvalidDataException($"Player item-drop record{pair.Name} differs from native.");
            var texts = trace.GetProperty("texts").EnumerateArray().Select(value => value.GetString()!).ToArray();
            if (!levels.Messages.SequenceEqual(texts)) throw new InvalidDataException("Player item-drop messages differ from native.");
            cases++;
        }

        var session = new OpeningGameSession(games[0], [45, 45, 45, 45]);
        var gear = session.Snapshot().Equipment.Single(entry => entry.Slot == 2 && entry.Handle != 0);
        var snapshot = session.Unequip(gear.Slot); ushort selected = gear.Handle;
        ushort actionCost = ActionCostRules.ScaleRatio(100, ItemStore.Word(session.Data, 0x4d16), ItemStore.Word(session.Data, 0x4d14));
        byte[] guardedData = session.Data.ToArray(); var guardedRecords = session.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        bool invalidRefused = false;
        try { session.Drop(0xffff); } catch (ArgumentException) { invalidRefused = true; }
        if (!invalidRefused || !guardedData.SequenceEqual(session.Data) || guardedRecords.Count != session.ItemRecords.Count ||
            guardedRecords.Any(pair => !session.ItemRecords.TryGetValue(pair.Key, out var raw) || !raw.SequenceEqual(pair.Value)))
            throw new InvalidDataException("Invalid player item-drop selection did not refuse before mutation.");
        var dropped = session.Drop(selected);
        if (dropped.Bag.Any(entry => entry.Handle == selected) || !dropped.Ground.Any(entry => entry.Handle == selected) ||
            !session.ItemRecords.ContainsKey(selected) || unchecked(dropped.Clock - snapshot.Clock) != actionCost)
            throw new InvalidDataException("Opening session did not drop the selected item, retain its heap record and spend one native action.");
        Console.WriteLine($"PASS player item drop: {cases} native empty/existing-floor transfers match map, records, scheduler, messages and 100-unit action time; invalid handles refuse atomically.");
    }
}
