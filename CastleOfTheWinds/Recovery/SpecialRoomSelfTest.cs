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
        if (count != 18) throw new InvalidDataException("Special-room definitions missing.");
        count = 0;
        foreach (var native in oracle.RootElement.GetProperty("shapes").EnumerateArray())
        {
            if (!SpecialRoomRecovery.ReadShape(games[0], count++).SequenceEqual(Convert.FromHexString(native.GetString()!))) throw new InvalidDataException("Special-room shape differs from native.");
        }
        if (count != 14) throw new InvalidDataException("Special-room shapes missing.");
        Console.WriteLine("PASS special-room tables:18 complete native definitions and14 header/grid copies, original signed ports and tile bytes preserved.");
    }
}
