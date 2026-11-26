using System.Text.Json;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class SpecialRoomSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/special-room-definitions-episode-1.json"));
        using var oracle = JsonDocument.Parse(File.ReadAllText(path)); int count = 0;
        foreach (var native in oracle.RootElement.GetProperty("definitions").EnumerateArray())
        {
            if (!SpecialRoomRecovery.ReadDefinition(games[0], count++).SequenceEqual(Convert.FromHexString(native.GetString()!))) throw new InvalidDataException("Special-room definition differs from native.");
        }
        if (count != 23) throw new InvalidDataException("Special-room definitions missing.");
        count = 0;
        foreach (var native in oracle.RootElement.GetProperty("shapes").EnumerateArray())
        {
            if (!SpecialRoomRecovery.ReadShape(games[0], count++).SequenceEqual(Convert.FromHexString(native.GetString()!))) throw new InvalidDataException("Special-room shape differs from native.");
        }
        if (count != 14) throw new InvalidDataException("Special-room shapes missing.");
        var fixedTables = oracle.RootElement.GetProperty("fixedRoomTables");
        var expectedTables = fixedTables.EnumerateObject().ToDictionary(native => int.Parse(native.Name), native => Convert.FromHexString(native.Value.GetString()!));
        int[] expectedLevels = [6, 10, 13, 15, 17, 20];
        if (!expectedTables.Keys.Order().SequenceEqual(expectedLevels)) throw new InvalidDataException("Unexpected fixed-room descriptor levels.");
        for (int level = 3; level <= 20; level++)
        {
            byte[] expected = expectedTables.GetValueOrDefault(level) ?? [];
            if (!SpecialRoomRecovery.ReadFixedRoomTable(games[0], level).SequenceEqual(expected)) throw new InvalidDataException("Fixed-room descriptor table differs from native.");
        }
        byte[] blocked = new byte[65536];
        ItemStore.Put(blocked, 0x96, 3); ItemStore.Put(blocked, 0x480, 64); ItemStore.Put(blocked, 0x482, 64);
        for (int index = 1; index < 256; index++) ItemStore.Put(blocked, 0x4960 + index * 2, (ushort)(index * 2));
        foreach (bool deferredTable in new[] { false, true })
        {
            if (deferredTable) blocked.AsSpan(0x4960, 512).Clear();
            byte[] before = blocked.ToArray(); uint random = 0x12345678;
            bool refused = false;
            try
            {
                _ = SpecialRoomBuilder.TryPlace(games[0], blocked, true, 20, 0,
                    () => throw new InvalidDataException("Exhausted special room reached its allocator."),
                    (_, _) => throw new InvalidDataException("Exhausted special room reached corridor traps."), ref random);
            }
            catch (NotSupportedException error) { refused = error.Message.Contains("1088:0000", StringComparison.Ordinal); }
            if (!refused || random != 0x12345678 || !blocked.AsSpan().SequenceEqual(before))
                throw new InvalidDataException("Special-room slot exhaustion did not refuse before publishing state.");
        }
        byte[] emptyBefore = blocked.ToArray(); uint emptyRandom = 0x12345678;
        bool missingFloor = false;
        try
        {
            _ = SpecialRoomBuilder.TryPlace(games[0], blocked, false, 0, 255,
                () => throw new InvalidDataException("No-floor room reached its allocator."),
                (_, _) => throw new InvalidDataException("No-floor room reached corridor traps."), ref emptyRandom);
        }
        catch (NotSupportedException error) { missingFloor = error.Message.Contains("1050:16ea", StringComparison.Ordinal); }
        if (!missingFloor || emptyRandom != 0x12345678 || !blocked.AsSpan().SequenceEqual(emptyBefore))
            throw new InvalidDataException("No-floor special room did not refuse before publishing state.");
        Console.WriteLine("PASS special-room tables:23 definitions, six fixed descriptor tables and14 header/grid copies match native.");
    }
}
