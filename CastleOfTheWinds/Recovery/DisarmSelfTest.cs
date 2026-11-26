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
            foreach (byte effectKind in new byte[] { 13, 14, 16, 17, 18, 19, 20, 21 })
            {
                trap[4] = effectKind; session.Data[cell + 1] |= 0x11;
                File.WriteAllBytes(Path.Combine(directory, $"trap-effect-{effectKind}.sav"), session.EncodeApplicationSave());
            }
            trap[4] = originalKind; session.Data[cell + 1] = originalFlags;
        }
        byte[] selectorSource = session.EncodeApplicationSave();
        foreach (bool playerQueue in new[] { false, true })
        foreach (ushort selector in new ushort[] { 10, 17 })
        foreach (bool select in new[] { false, true })
        {
            var candidate = OpeningGameSession.RestoreApplicationSave(games[0], selectorSource, timeProvider: new FixedClock());
            foreach (int current in new[] { 0x4e1e, 0x4de0 }) candidate.Data.Slice(current, 10).Clear();
            ItemStore.Put(candidate.Data, 0x4ce6, 0); ItemStore.Put(candidate.Data, 0x4154, 0);
            int effect = playerQueue ? 0x4e1e : 0x4de0;
            ItemStore.Put(candidate.Data, effect, 1); ItemStore.Put(candidate.Data, effect + 2, 105); ItemStore.Put(candidate.Data, effect + 4, selector);
            new byte[] { 11,4,9 }.CopyTo(candidate.Data.Slice(0x4c56, 3));
            ushort weapon = ItemStore.Word(candidate.ItemRecords[ItemStore.Word(candidate.Data, 0x4dea)], 43 + 2 * 5);
            byte[] item = candidate.ItemRecords[weapon];
            item[9] = selector == 10 ? (byte)(item[9] & 254) : (byte)((item[9] & 248) | 5);
            if (!select && Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length: > 0 } output)
                File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(output))!, $"disarm-selector-{(playerQueue ? "player" : "world")}-{selector}.sav"), candidate.EncodeApplicationSave());
            if (!playerQueue && selector == 17 && !select)
            {
                var alias = OpeningGameSession.RestoreApplicationSave(games[0], candidate.EncodeApplicationSave(), timeProvider: new FixedClock());
                Require(ItemStore.Word(alias.Data, effect + 4) == 16, "Native saved-world parameter normalization changed.");
                alias.BeginDisarm(target.X, target.Y);
                var finishedAlias = alias.ResolveDisarm(target.X, target.Y);
                while (finishedAlias.SpellChoice is { } learned) finishedAlias = alias.ChooseSpell(learned.Choices[0].Index);
                Require(finishedAlias.Casting is null && ItemStore.Word(alias.Data, 0x32a) == 0,
                    "Disarm cleared its native mode but left a nonmodal timed spell target in the public view.");
                Require(alias.MovePlayerInput(40).Clock == finishedAlias.Clock + 50, "Completed Disarm blocked the next ordinary input.");
            }
            candidate.BeginDisarm(target.X, target.Y);
            var paused = candidate.ResolveDisarm(target.X, target.Y);
            Require(paused.Casting is { Phase: "item-selection" } && ItemStore.Word(candidate.Data, 0x32a) == 0x35 && candidate.Data[cell] == session.Data[cell],
                "Disarm ran its roll or target cleanup while scheduler selection was pending.");
            var choice = paused.Casting!;
            var targets = selector == 10 ? paused.IdentifyTargets : paused.RemoveCurseTargets;
            var resolved = selector == 10 ? candidate.SelectIdentifyItem(choice.Id, select ? targets![0].Handle : null) : candidate.SelectRemoveCurseItem(choice.Id, select ? targets![0].Handle : null);
            while (resolved.SpellChoice is { } learned) resolved = candidate.ChooseSpell(learned.Choices[0].Index);
            Require(resolved.Casting is null && ItemStore.Word(candidate.Data, 0x32a) == 0 && candidate.Data[cell] == cleared,
                "Disarm did not resume its original roll, XP and mode cleanup after selection.");
        }
        var retry = OpeningGameSession.RestoreApplicationSave(games[0], selectorSource, timeProvider: new FixedClock());
        ItemStore.Put(retry.Data, 0x4d04, 1);
        ItemStore.Put32(retry.Data, 0x4d06, ExperienceRules.Threshold(2, ItemStore.Word(retry.Data, 0x4c60), ItemStore.Word(retry.Data, 0xae)) - 1);
        ItemStore.Put(retry.Data, 0x32c, 80);
        retry.BeginDisarm(target.X, target.Y);
        string beforeRetry = JsonSerializer.Serialize(TurnStepDriver.ExportState(retry));
        var pendingXp = retry.ResolveDisarm(target.X, target.Y);
        Require(pendingXp.SpellChoice is not null, "Disarm rollback input did not reach success XP.");
        bool lateRefused = false; string lateError = "";
        try { while (retry.Snapshot().SpellChoice is { } nextChoice) retry.ChooseSpell(nextChoice.Choices[0].Index); }
        catch (NotSupportedException error) { lateError = error.Message; lateRefused = error.Message.Contains("Queued action", StringComparison.Ordinal); }
        Require(lateRefused && JsonSerializer.Serialize(TurnStepDriver.ExportState(retry)) == beforeRetry,
            $"Late queued-operation refusal failed whole Disarm rollback across success XP: refused={lateRefused}, error={lateError}, same={JsonSerializer.Serialize(TurnStepDriver.ExportState(retry)) == beforeRetry}.");
        var pending = session.BeginDisarm(target.X, target.Y);
        Require(pending.Disarm == new DisarmTargetView(target.X,target.Y) && pending.Clock == clock, "Disarm did not retain its native target without spending time.");
        byte[] before = session.Data.ToArray();
        bool rejected = false;
        try { session.MovePlayerInput(1); } catch (NotSupportedException) { rejected = true; }
        Require(rejected && before.AsSpan().SequenceEqual(session.Data), "Pending Disarm allowed a mutating unrelated command.");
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
