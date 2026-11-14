using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class OpeningIdentifySelfTest
{
    const string ResultHash = "ac6c5c607f1c61eb934b0a44021c90146d573d40a9a63096337476484f931e9a";

    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/identify-spell-cast-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != games[0].Sha256 || root.GetProperty("resultSha256").GetString() != ResultHash)
            throw new InvalidDataException("Episode I Identify fixture identity changed.");
        JsonElement trace = root.GetProperty("traces")[0];
        JsonElement setup = trace.GetProperty("setup");
        foreach (string key in new[] { "castSlice", "dispatcherSlice", "identifySlice", "knowledgeSlice", "nameSlice", "menuRefreshSlice" })
        {
            JsonElement slice = setup.GetProperty(key); byte[] code = games[0].Data(games[0].Segments[slice.GetProperty("segment").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            if (Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) != slice.GetProperty("sha256").GetString())
                throw new InvalidDataException($"Episode I Identify native {key} slice changed.");
        }

        var (world, handles) = Restore(trace.GetProperty("before"));
        var items = new ItemStore(world, games[0]); var levels = new LevelWorld(world, items, games[0], handles);
        ushort handle = setup.GetProperty("selectedHandle").GetUInt16();
        if (!levels.BeginIdentifySpell(handle, true) || !levels.Messages.SequenceEqual(Array.Empty<string>()))
            throw new InvalidDataException("Episode I Identify direct native dispatch differed.");
        Compare(trace.GetProperty("after"), world, items, levels);

        (world, handles) = Restore(trace.GetProperty("before"));
        var session = new OpeningGameSession(games[0], world, false, null, null, handles);
        OpeningSnapshot before = session.Snapshot();
        if (before.Spells.Single(spell => spell.Index == 10) is not { Name: "Identify", ManaCost: 3, CanCast: true } ||
            before.IdentifyTargets is not [{ Handle: var target }] || target != handle)
            throw new InvalidDataException($"Episode I Identify view differs: spell={before.Spells.Single(spell => spell.Index == 10)}, targets={string.Join(',', before.IdentifyTargets?.Select(item => $"{item.Handle:x4}:{item.Name}") ?? [])}, expected={handle:x4}.");
        OpeningSnapshot result = session.CastSpell(10, handle);
        if (result.Message != "Normal Dagger" || result.Clock != before.Clock + 600 || result.Mana != before.Mana - 3 ||
            !session.ItemRecords.TryGetValue(handle, out byte[]? identified) || (identified[9] & 1) == 0)
            throw new InvalidDataException("Episode I Identify session result differs from native.");
        items = new ItemStore(world, games[0]); levels = new LevelWorld(world, items, games[0], handles);
        Compare(trace.GetProperty("after"), world, items, levels);

        (world, handles) = Restore(trace.GetProperty("before")); session = new OpeningGameSession(games[0], world, false, null, null, handles);
        OpeningSnapshot selection = session.CastSpell(10);
        if (selection.Casting is not { Phase: "item-selection" } modal || selection.Clock != before.Clock + 600 || selection.Mana != before.Mana - 3)
            throw new InvalidDataException("Identify selection did not follow native mana/time charging.");
        byte[] unchanged = session.Data.ToArray(); bool refused = false;
        try { _ = session.SelectIdentifyItem(modal.Id, 0x1234); } catch (ArgumentException) { refused = true; }
        if (!refused || !session.Data.SequenceEqual(unchanged) || session.Snapshot().Casting?.Id != modal.Id)
            throw new InvalidDataException("Invalid Identify selection changed the pending modal or gameplay.");
        OpeningSnapshot cancelled = session.SelectIdentifyItem(modal.Id, null);
        if (cancelled.Casting is not null || cancelled.Clock != selection.Clock || cancelled.Mana != selection.Mana || (session.ItemRecords[handle][9] & 1) != 0)
            throw new InvalidDataException("Identify cancel refunded costs or changed the target.");
        (world, handles) = Restore(trace.GetProperty("before")); session = new OpeningGameSession(games[0], world, false, null, null, handles);
        unchanged = session.Data.ToArray(); refused = false;
        try { _ = session.CastSpell(10, 0x1234); } catch (ArgumentException) { refused = true; }
        if (!refused || !session.Data.SequenceEqual(unchanged)) throw new InvalidDataException("Episode I Identify with an uncarried handle did not refuse before mutation.");
        Console.WriteLine("PASS Episode I Identify: native target identification/name, charged selection/cancel and atomic invalid-target refusal.");
        CheckRemoveCurse(games[0]);
    }

    static void CheckRemoveCurse(NeImage image)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/remove-curse-spell-cast-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip); JsonElement root = fixture.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != image.Sha256 ||
            root.GetProperty("resultSha256").GetString() != "2c4fc12bd8bcb7d551b3d3e031090a624633f52ecf3d2a57a3faca5ad7c5f83e")
            throw new InvalidDataException("Episode I Remove Curse fixture identity changed.");
        JsonElement trace = root.GetProperty("traces")[0], setup = trace.GetProperty("setup");
        foreach (string key in new[] { "castSlice", "dispatcherSlice", "effectSlice" })
        {
            JsonElement slice = setup.GetProperty(key); byte[] code = image.Data(image.Segments[slice.GetProperty("segment").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            if (Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) != slice.GetProperty("sha256").GetString())
                throw new InvalidDataException($"Episode I Remove Curse native {key} slice changed.");
        }
        ushort handle = setup.GetProperty("selectedHandle").GetUInt16();
        (RecoveredOpeningGame world, Dictionary<byte, ushort> handles) = Restore(trace.GetProperty("before"));
        var items = new ItemStore(world, image); var levels = new LevelWorld(world, items, image, handles);
        if (!levels.BeginRemoveCurseSpell(handle, true)) throw new InvalidDataException("Episode I Remove Curse direct native dispatch differed.");
        Compare(trace.GetProperty("after"), world, items, levels);

        (world, handles) = Restore(trace.GetProperty("before"));
        var session = new OpeningGameSession(image, world, false, null, null, handles);
        OpeningSnapshot before = session.Snapshot();
        if (before.Spells.Single(spell => spell.Index == 17) is not { Name: "Remove Curse", ManaCost: 4, CanCast: true } ||
            before.RemoveCurseTargets is not [{ Handle: var target }] || target != handle)
            throw new InvalidDataException("Episode I Remove Curse spell or target view differs from native.");
        byte[] unchanged = session.Data.ToArray();
        bool refused = false;
        try { _ = session.CastSpell(17); } catch (ArgumentException) { refused = true; }
        if (!refused || !session.Data.SequenceEqual(unchanged)) throw new InvalidDataException("Episode I Remove Curse without a selected target mutated state.");
        OpeningSnapshot result = session.CastSpell(17, handle);
        if (result.Message.Length != 0 || result.Clock != before.Clock + 600 || result.Mana != before.Mana - 4 ||
            !session.ItemRecords.TryGetValue(handle, out byte[]? cursed) || (cursed[9] & 7) != 7)
            throw new InvalidDataException("Episode I Remove Curse session result differs from native.");
        items = new ItemStore(world, image); levels = new LevelWorld(world, items, image, handles);
        Compare(trace.GetProperty("after"), world, items, levels);
        Console.WriteLine("PASS Episode I Remove Curse: native selector mode25, curse flag update, 4 mana, 600 time and full data/heap replay.");
    }

    static (RecoveredOpeningGame World, Dictionary<byte, ushort> Handles) Restore(JsonElement state)
    {
        byte[] data = Convert.FromHexString(state.GetProperty("data").GetString()!);
        var records = state.GetProperty("records").EnumerateObject().ToDictionary(pair => ushort.Parse(pair.Name), pair => Convert.FromHexString(pair.Value.GetString()!));
        var objects = new Dictionary<byte, byte[]>(); var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index < 256; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4960 + index * 2);
            if (handle != 0) { objects.Add((byte)index, records[handle]); handles.Add((byte)index, handle); records.Remove(handle); }
        }
        var player = new RecoveredStartingPlayer(data, ItemStore.Word(data, 0x4dea), records, []);
        return (new(player, (short)ItemStore.Word(data, 0x482), (short)ItemStore.Word(data, 0x480), objects), handles);
    }

    static void Compare(JsonElement state, RecoveredOpeningGame world, ItemStore items, LevelWorld levels)
    {
        byte[] expected = Convert.FromHexString(state.GetProperty("data").GetString()!);
        foreach (var (offset, length) in new (int, int)[] { (0x96, 2), (0x32a, 8), (0xce2, 0x3000), (0x4960, 512), (0x3cfa, 4), (0x4c52, 7), (0x4ce8, 0xf6), (0x4eb2, 10) })
            if (!world.Player.Data.AsSpan(offset, length).SequenceEqual(expected.AsSpan(offset, length)))
                throw new InvalidDataException($"Episode I Identify data at {offset:x} differs from native.");
        var actual = items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, world.MapObjects[pair.Key]))).ToDictionary(pair => pair.Key, pair => pair.Value);
        if (levels.FreeObjectHandle != 0) actual.Add(levels.FreeObjectHandle, new byte[8]);
        var expectedRecords = state.GetProperty("records");
        if (actual.Count != expectedRecords.EnumerateObject().Count()) throw new InvalidDataException("Episode I Identify heap count differs from native.");
        foreach (JsonProperty pair in expectedRecords.EnumerateObject())
            if (!actual.TryGetValue(ushort.Parse(pair.Name), out byte[]? raw) || !raw.SequenceEqual(Convert.FromHexString(pair.Value.GetString()!)))
                throw new InvalidDataException($"Episode I Identify heap record {pair.Name} differs from native.");
    }
}
