using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class RunningSelfTest
{
    static void CheckRunning(NeImage image)
    {
        foreach (bool experience in new[] { false, true })
        {
            var session = new OpeningGameSession(image, [45,45,45,45], timeProvider:new Clock());
            session.Data.Slice(0xce2,64*64*3).Clear();
            session.Data[0x4d1c]=5; session.Data[0x4d1d]=5;
            for (int x=1;x<=10;x++) { session.Data[0xce2+(5*64+x)*3]=2; session.Data[0xce3+(5*64+x)*3]=6; }
            if (experience)
            {
                new byte[] { 11,4,9 }.CopyTo(session.Data.Slice(0x4c56,3));
                ItemStore.Put(session.Data,0x4de0,1);ItemStore.Put(session.Data,0x4de2,103);
            }
            string? endingPath=Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH");
            if (!string.IsNullOrWhiteSpace(endingPath))
                File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(endingPath))!, experience ? "running-experience.sav" : "running-corridor.sav"),session.EncodeApplicationSave());
            if (!experience)
            {
                // A valid queued modal producer whose owning world-callback continuation remains unrecovered.
                ItemStore.Put(session.Data,0x4de0,1); ItemStore.Put(session.Data,0x4de2,105); ItemStore.Put(session.Data,0x4de4,10);
                string before=System.Text.Json.JsonSerializer.Serialize(TurnStepDriver.ExportState(session));
                try { session.Run(3);throw new InvalidDataException("Run admitted unrecovered world Identify continuation."); } catch(NotSupportedException) { }
                Require(System.Text.Json.JsonSerializer.Serialize(TurnStepDriver.ExportState(session))==before,"Late Run refusal failed whole-command rollback.");
                session.Data.Slice(0x4de0,10).Clear();
            }
            {
                ItemStore.Put(session.Data,0x495e,6);ItemStore.Put(session.Data,0x4dde,6);ItemStore.Put(session.Data,0x33a,3);
                var importedItems=session.ItemRecords.ToDictionary(pair=>pair.Key,pair=>pair.Value.ToArray());
                var importedWorld=new RecoveredOpeningGame(new(session.Data.ToArray(),ItemStore.Word(session.Data,0x4dea),importedItems,[]),
                    (short)ItemStore.Word(session.Data,0x482),(short)ItemStore.Word(session.Data,0x480),session.ObjectHandles.Keys.ToDictionary(index=>index,index=>session.MapObject(index).ToArray()));
                var unknown=new OpeningGameSession(image,importedWorld,false,new Clock(),null,session.ObjectHandles,session.NextHandle);
                string before=System.Text.Json.JsonSerializer.Serialize(TurnStepDriver.ExportState(unknown));
                try
                {
                    var raw=unknown.Run(3);
                    while(raw.SpellChoice is not null) raw=unknown.ChooseSpell(raw.SpellChoice.Choices[0].Index);
                    throw new InvalidDataException("Unknown native paint host was silently assumed quiescent.");
                }
                catch(NotSupportedException error) { Require(error.Message.Contains("Native10a0:03aa"),"Unknown-host refusal lost the native paint address."); }
                Require(System.Text.Json.JsonSerializer.Serialize(TurnStepDriver.ExportState(unknown))==before,"Unknown-host scrolling refusal failed whole-command rollback.");
                session.ConfigurePaintHost([0,0,6*32,ItemStore.Word(session.Data,0x4d68)*32],[],virtualResources:true);
            }
            var result=session.Run(3);
            if (experience)
            {
                Require(result.SpellChoice is not null,"Run lost native XP suspension.");
                byte[] pending=session.Data.ToArray();
                try { session.Run(3);throw new InvalidDataException("Pending Run accepted another Run."); } catch(NotSupportedException) { }
                try { session.EncodeApplicationSave();throw new InvalidDataException("Pending Run was serialized."); } catch(NotSupportedException) { }
                try { session.ChooseSpell(999);throw new InvalidDataException("Run accepted invalid XP choice."); } catch(ArgumentException) { }
                Require(session.Data.SequenceEqual(pending),"Rejected pending Run input changed gameplay.");
                while(result.SpellChoice is not null) result=session.ChooseSpell(result.SpellChoice.Choices[0].Index);
            }
            Require(result.X==10 && result.Y==5 && ItemStore.Word(session.Data,0x330)==0,
                "Run returned before the original wall stop or replayed a suspended step.");
            var restored=OpeningGameSession.RestoreApplicationSave(image,session.EncodeApplicationSave(),timeProvider:new Clock());
            Require(restored.Snapshot().X==result.X && restored.Snapshot().Clock==result.Clock,"Completed Run persistence differs.");
        }
    }

    static void CheckNonNormalScene(NeImage image)
    {
        foreach (byte phase in new byte[] { 2,4 })
        {
            var session=new OpeningGameSession(image,[45,45,45,45],timeProvider:new Clock());
            session.Data[0x4eb6]=phase; session.Data.Slice(0x4104,32).Fill(0xaa);
            string before=System.Text.Json.JsonSerializer.Serialize(TurnStepDriver.ExportState(session));
            string dirty=System.Text.Json.JsonSerializer.Serialize(session.PaintPendingRegions);
            _=session.Scene();
            Require(before==System.Text.Json.JsonSerializer.Serialize(TurnStepDriver.ExportState(session)),"Non-normal Scene executed gameplay paint.");
            Require(dirty==System.Text.Json.JsonSerializer.Serialize(session.PaintPendingRegions),"Non-normal Scene lost pending dirty regions.");
        }
    }

    public static void Run(NeImage[] games)
    {
        CheckRunning(games[0]);
        CheckNonNormalScene(games[0]);
        var dispatcher = games[0].Data(games[0].Segments[8]);
        var graphics = games[0].Data(games[0].Segments[20]);
        Require(Hash(dispatcher.AsSpan(0x27f, 0x2e2 - 0x27f)) == "1b2a3f9923b67cffe720f7833f905abf816c8d6a585e3c347b6fa66d1fac0ccf", "Running dispatcher source changed.");
        Require(Hash(dispatcher.AsSpan(0x3c2, 0x444 - 0x3c2)) == "6352ce8f262ae9588293028ec3f8dc778f3540216475dcc4cdc62ab8ddef9205", "Running interest helper source changed.");
        Require(Hash(graphics.AsSpan(0x2210, 0x2235 - 0x2210)) == "1c06d1e57e4bcfe2a64547def9cfa828bf52cc9024f33bfe46365df266979cd1", "Category helper source changed.");
        byte[] categories = Enumerable.Range(0, 132).Select(i => graphics[0x10f + i * 4]).ToArray();
        Require(Hash(categories) == "5a8bca797ec00fe14f11fff7cf78d8f3539335806efa843a00918977a90030e6", "Category table changed.");
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> output = stackalloc byte[3];
        int cases = 0;
        for (int terrain = 0; terrain < 132; terrain++)
        foreach (byte flags in new byte[] { 0, 16, 32, 48, 255 })
        foreach (byte originFlags in new byte[] { 0, 32 })
        foreach (ushort repeat in new ushort[] { 0, 1, 65535 })
        foreach (ushort mode in new ushort[] { 0, 7 })
        foreach (ushort option in new ushort[] { 0, 1 })
        foreach (ushort? obj in new ushort?[] { null, 0, 1, 65535 })
        {
            var result = RunningRules.Evaluate((byte)terrain, categories[terrain], flags, originFlags, repeat, mode, option, obj);
            output[0] = result.CommitAllowed ? (byte)1 : (byte)0;
            BinaryPrimitives.WriteUInt16LittleEndian(output[1..], result.Repeat);
            hash.AppendData(output);
            cases++;
        }
        Require(cases == 63360 && Convert.ToHexStringLower(hash.GetHashAndReset()) == "afdc178ecaad5c2cb0a19fa83154fc9e4180ccf909a5613973fab4a284d8eb2d", "Running rules differ from native instructions.");
        Console.WriteLine("PASS episode-one running gates: 63,360 cases match original dispatcher and helpers.");
    }
    static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    sealed class Clock:TimeProvider { public override DateTimeOffset GetUtcNow()=>new(1993,8,7,14,22,9,TimeSpan.Zero); public override TimeZoneInfo LocalTimeZone=>TimeZoneInfo.Utc; }
}
