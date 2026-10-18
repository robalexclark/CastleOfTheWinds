using System.Text.Json;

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
        Console.WriteLine("PASS special-room tables:23 definitions, six fixed descriptor tables and14 header/grid copies match native.");
    }
}
