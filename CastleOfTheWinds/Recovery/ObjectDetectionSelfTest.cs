using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class ObjectDetectionSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/object-detection-episode-1.json.gz"));
        using var file = File.OpenRead(path); using var input = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(input); int count = 0;
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            byte[] map = Convert.FromHexString(trace.GetProperty("before").GetString()!);
            ushort[] contents = trace.GetProperty("contents").EnumerateArray().Select(value => value.GetUInt16()).ToArray();
            ObjectDetectionRules.Reveal(map, trace.GetProperty("width").GetInt32(), trace.GetProperty("height").GetInt32(), contents);
            if (!map.SequenceEqual(Convert.FromHexString(trace.GetProperty("after").GetString()!))) throw new InvalidDataException($"Object detection case{count} flags/terrain/padding differ from native.");
            if (!trace.GetProperty("texts").EnumerateArray().Select(text => text.GetString()!).SequenceEqual(new[] { OriginalTextRecovery.Read(games[0], 0x379) }))
                throw new InvalidDataException("Original Detect Objects message changed.");
            count++;
        }
        byte[] guarded = new byte[192];
        foreach (var (width, height, slots) in new[] { (-1, 1, 256), (65, 1, 256), (1, -1, 256), (1, 65, 256), (1, 2, 256), (1, 1, 255) })
        {
            bool rejected = false; try { ObjectDetectionRules.Reveal(guarded, width, height, new ushort[slots]); } catch (ArgumentException) { rejected = true; }
            if (!rejected || guarded.Any(value => value != 0)) throw new InvalidDataException("Invalid detection map partially mutated data.");
        }
        var world = OpeningGameRecovery.Create(games[0], [45, 45, 45, 45]);
        var items = new ItemStore(world, games[0]); byte[] data = world.Player.Data;
        ItemStore.Put(data, 0x0480, 1); ItemStore.Put(data, 0x0482, 1);
        data[0xce2 + 2] = 1; var floorObject = new byte[8]; ItemStore.Put(floorObject, 2, 0x1234);
        ushort objectHandle = items.Allocate(floorObject); ItemStore.Put(data, 0x4962, objectHandle);
        ItemStore.Put(data, 0x4e1e, 1); ItemStore.Put(data, 0x4e20, 92);
        ItemStore.Put(data, 0x4e22, 0x1234); ItemStore.Put(data, 0x4e24, 0xabcd); ItemStore.Put(data, 0x4e26, 0x5678);
        string expectedMessage = OriginalTextRecovery.Read(games[0], 0x379);
        string[] expiry = PlayerExpiryQueue.Advance(data, items, games[0], 1);
        if (expiry.Length != 1 || expiry[0] != expectedMessage || (data[0xce2 + 1] & 2) == 0 || ItemStore.Word(data, 0x4e1e) != 0)
            throw new InvalidDataException("Object-detection timer expiry did not reveal floor contents and emit the native message.");
        data[0xce2 + 1] &= 0xfd; ItemStore.Put(data, 0x4154, 0);
        ItemStore.Put(data, 0x4de0, 1); ItemStore.Put(data, 0x4de2, 0x5c);
        byte[] guardedWorldEffect = data.ToArray(); bool refusedWorldEffect = false;
        try { WorldEffectQueue.Advance(data, items, games[0], 1, 100); }
        catch (NotSupportedException error) when (error.Message == "World object reveal requires an active level handler.") { refusedWorldEffect = true; }
        if (!refusedWorldEffect || !data.SequenceEqual(guardedWorldEffect)) throw new InvalidDataException("World object reveal without a level handler did not refuse atomically.");
        byte[] unsupportedSummon = data.ToArray();
        ItemStore.Put(data, 0x4de0, 1); ItemStore.Put(data, 0x4de2, 0x7c); ItemStore.Put(data, 0x4de4, 0);
        ItemStore.Put(data, 0x4de6, 4); ItemStore.Put(data, 0x4de8, 0);
        byte[] invalidSpeciesState = data.ToArray(); bool refusedMissingTemplate = false;
        try { WorldEffectQueue.RequireSupported(data, items, games[0]); }
        catch (NotSupportedException error) when (error.Message == "World effect 0x7c has an unrecovered species/group selector.") { refusedMissingTemplate = true; }
        if (!refusedMissingTemplate || !data.SequenceEqual(invalidSpeciesState) || unsupportedSummon.AsSpan(0x4de0, 10).SequenceEqual(data.AsSpan(0x4de0, 10)))
            throw new InvalidDataException("World effect 0x7c with a missing template did not refuse during preflight without mutation.");
        unsupportedSummon.CopyTo(data, 0);
        var activeWorld = world with { Width = 1, Height = 1, MapObjects = new Dictionary<byte, byte[]> { [1] = floorObject } };
        var levels = new LevelWorld(activeWorld, items, games[0], new Dictionary<byte, ushort> { [1] = objectHandle });
        uint randomBeforeWorldEffect = ItemStore.Read32(data, 0x4eb2);
        levels.AdvanceWorldEffects(1, 100);
        if (!levels.Messages.SequenceEqual(new[] { expectedMessage }) || (data[0xce2 + 1] & 2) == 0 || ItemStore.Word(data, 0x4de0) != 0 ||
            ItemStore.Read32(data, 0x4eb2) != randomBeforeWorldEffect)
            throw new InvalidDataException("World effect type0x5c did not reveal floor contents and emit the native message without consuming gameplay RNG.");
        byte[] definitions = games[0].Data(games[0].Segments[20]);
        int trapTile = Enumerable.Range(0, 256).First(tile => definitions[0x10f + tile * 4] == 11);
        ItemStore.Put(data, 0x0480, 12); data[0xce2 + 11 * 3] = (byte)trapTile;
        ItemStore.Put(data, 0x4d1c, 0); ItemStore.Put(data, 0x4d1d, 0); ItemStore.Put32(data, 0x4eb2, 0x12345678);
        ItemStore.Put(data, 0x4e1e, 1); ItemStore.Put(data, 0x4e20, 95);
        ItemStore.Put(data, 0x4e22, 0x9876); ItemStore.Put(data, 0x4e24, 0xabcd); ItemStore.Put(data, 0x4e26, 0x5678);
        byte[] expectedMap = data.AsSpan(0xce2, 64 * 3).ToArray(); uint expectedRandom = ObjectDetectionRules.RevealTraps(expectedMap,
            12, 1, definitions, new(0, 0), 0x12345678);
        string[] trapExpiry = PlayerExpiryQueue.Advance(data, items, games[0], 1);
        if (trapExpiry.Length != 1 || trapExpiry[0] != OriginalTextRecovery.Read(games[0], 0x37a) ||
            !data.AsSpan(0xce2, 64 * 3).SequenceEqual(expectedMap) || ItemStore.Read32(data, 0x4eb2) != expectedRandom || ItemStore.Word(data, 0x4e1e) != 0)
            throw new InvalidDataException("Trap-detection timer expiry did not reveal traps, advance native RNG and emit the native message.");
        if (count != 64) throw new InvalidDataException("Object detection cases missing.");
        Console.WriteLine($"PASS object detection: {count} native bounded/empty-map cases, floor-presence flags, untouched terrain/padding and original text; invalid bounds reject before mutation.");
    }
}
