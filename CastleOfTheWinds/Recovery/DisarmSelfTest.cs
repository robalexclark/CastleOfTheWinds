using System.Text.Json;
using System.IO.Compression;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class DisarmSelfTest
{
    sealed class FixedClock : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
        public override DateTimeOffset GetUtcNow() => new(1993, 8, 7, 14, 22, 9, TimeSpan.Zero);
    }
    public static void Run(NeImage[] games)
    {
        for (int terrain = 0; terrain < 256; terrain++)
            Require(DisarmTrapRules.ClearedTerrain((byte)terrain) == (terrain == 0x22 ? 1 : terrain == 0x3d ? 2 : 3),
                "Post-scheduler terrain fallback differs from1040:0dee.");
        Require(DisarmTrapRules.Succeeds(-3, 1, 0, 0) == false && DisarmTrapRules.Succeeds(-3, 0, 0, 99),
            "Signed Dexterity division or unsigned chance wrap changed.");
        Require(DisarmTrapRules.Experience(255) == unchecked((uint)-6), "Native signed XP award changed.");

        string pathToSource = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../CastleOfTheWinds/evidence/ghidra/fixed-campaign-dungeons-episode-1.json.gz"));
        using var file = File.OpenRead(pathToSource); using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var document = JsonDocument.Parse(gzip);
        var trace = document.RootElement.GetProperty("cases").EnumerateArray().First(c => c.GetProperty("level").GetUInt16() == 8);
        byte[] data = Convert.FromHexString(trace.GetProperty("afterFull").GetString()!);
        var records = trace.GetProperty("records").EnumerateObject().ToDictionary(p => ushort.Parse(p.Name),p => Convert.FromHexString(p.Value.GetString()!));
        var objects = new Dictionary<byte,byte[]>(); var handles = new Dictionary<byte,ushort>();
        for (int index=1;index<256;index++)
        {
            ushort handle = ItemStore.Word(data,0x4960+index*2);
            if (handle==0) continue;
            objects.Add((byte)index,records[handle]); handles.Add((byte)index,handle); records.Remove(handle);
        }
        ushort free = ItemStore.Word(data,0x4960); byte[] freeRecord = free==0 ? new byte[8] : records[free];
        if (free!=0) records.Remove(free);
        // Constructor fixture ends before the ordinary phase1 input host is entered.
        data[0x4eb6]=1; ItemStore.Put(data,0x5ae,ushort.MaxValue);
        var player = new RecoveredStartingPlayer(data,ItemStore.Word(data,0x4dea),records,[]);
        var source = new RecoveredOpeningGame(player,(short)ItemStore.Word(data,0x482),(short)ItemStore.Word(data,0x480),objects);
        var session = new OpeningGameSession(games[0],source,false,new FixedClock(),null,handles,trace.GetProperty("nextHandle").GetUInt16());
        session.RestoreFreeObjectRecord(freeRecord);
        var target = Enumerable.Range(0, source.Width * source.Height)
            .Select(i => new MapPosition((short)(i % source.Width), (short)(i / source.Width)))
            .First(p => DisarmTrapRules.IsTrap(session.Data[0xce2 + (p.Y*64+p.X)*3]) && p.X > 0);
        int cell = 0xce2 + (target.Y * 64 + target.X) * 3;
        // Prepared component at an original fixed-floor trap, not a campaign route or runtime fixture.
        session.Data[0x4d1d] = (byte)(target.X - 1); session.Data[0x4d1c] = (byte)target.Y;
        ItemStore.Put32(session.Data, 0x4eb2, 1);
        uint clock = session.Snapshot().Clock, xp = ItemStore.Read32(session.Data, 0x4d06);
        byte kind = (byte)(session.MapObject(session.Data[cell+2])[4] & 0x7f);
        byte cleared = DisarmTrapRules.ClearedTerrain(session.Data[cell]);
        if (Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length: > 0 } path)
        {
            string directory = Path.GetDirectoryName(Path.GetFullPath(path))!;
            Directory.CreateDirectory(directory);
            File.WriteAllBytes(Path.Combine(directory, "disarm-trap.sav"), session.EncodeApplicationSave());
            Span<byte> trap = session.MapObject(session.Data[cell + 2]);
            byte originalKind = trap[4], originalFlags = session.Data[cell + 1];
            foreach (byte effectKind in new byte[] { 13, 14, 18 })
            {
                trap[4] = effectKind; session.Data[cell + 1] |= 0x11;
                File.WriteAllBytes(Path.Combine(directory, $"trap-effect-{effectKind}.sav"), session.EncodeApplicationSave());
            }
            trap[4] = originalKind; session.Data[cell + 1] = originalFlags;
        }
        var pending = session.BeginDisarm(target.X, target.Y);
        Require(pending.Disarm == new DisarmTargetView(target.X,target.Y) && pending.Clock == clock, "Disarm did not retain its native target without spending time.");
        byte[] before = session.Data.ToArray();
        foreach (Action refused in new Action[] { () => session.MovePlayerInput(1), () => session.EncodeApplicationSave() })
        {
            bool rejected = false; try { refused(); } catch (NotSupportedException) { rejected = true; }
            Require(rejected && before.AsSpan().SequenceEqual(session.Data), "Pending Disarm allowed a mutating unrelated command.");
        }
        var cancelled = session.CancelDisarm();
        Require(cancelled.Disarm is null && cancelled.Clock == clock && ItemStore.Word(session.Data,0x830)==ushort.MaxValue,
            "Cancel did not preserve time and clear the native target state.");
        session.BeginDisarm(target.X,target.Y);
        var completed = session.ResolveDisarm(target.X,target.Y);
        Require(completed.Disarm is null && completed.Clock == clock + 600 && session.Data[cell] == cleared,
            "Whole Disarm failed to spend time and clear the original trap.");
        Require(ItemStore.Read32(session.Data,0x4d06) == xp + DisarmTrapRules.Experience(session.Data[0x33c+kind]), "Disarm XP differs.");
        byte[] save = session.EncodeApplicationSave();
        var restored = OpeningGameSession.RestoreApplicationSave(games[0],save,timeProvider:new FixedClock());
        Require(restored.Snapshot().Clock==completed.Clock && restored.Data[cell]==cleared && ItemStore.Read32(restored.Data,0x4d06)==ItemStore.Read32(session.Data,0x4d06),
            "Save/load restored the disarmed trap or lost time/XP.");
        Console.WriteLine("PASS Disarm target/cancel/atomic pending, original fixed-floor trap, native arithmetic and persistent map/XP.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
