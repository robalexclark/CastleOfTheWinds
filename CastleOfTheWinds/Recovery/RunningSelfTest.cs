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
                // Preserve the former Create Traps refusal as a supported Run input.
                ItemStore.Put(session.Data,0x4de0,1); ItemStore.Put(session.Data,0x4de2,105); ItemStore.Put(session.Data,0x4de4,32);
                uint runClock = ItemStore.Read32(session.Data, 0x3cfa);
                _ = session.Run(3);
                Require(ItemStore.Read32(session.Data, 0x3cfa) > runClock && session.Data[0x4d1d] > 5,
                    "Run with Create Traps did not make progress through the corridor.");
                session = new OpeningGameSession(image, [45,45,45,45], timeProvider:new Clock());
                session.Data.Slice(0xce2,64*64*3).Clear(); session.Data[0x4d1c]=5; session.Data[0x4d1d]=5;
                for (int x=1;x<=10;x++) { session.Data[0xce2+(5*64+x)*3]=2; session.Data[0xce3+(5*64+x)*3]=6; }
                ItemStore.Put(session.Data,0x4de0,1); ItemStore.Put(session.Data,0x4de2,105); ItemStore.Put(session.Data,0x4de4,36);
                string before=System.Text.Json.JsonSerializer.Serialize(TurnStepDriver.ExportState(session));
                try { session.Run(3);throw new InvalidDataException("Run admitted an unrecovered world spell callback."); } catch(NotSupportedException) { }
                Require(System.Text.Json.JsonSerializer.Serialize(TurnStepDriver.ExportState(session))==before,"Run refusal failed whole-command rollback.");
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

    static void WritePublicPaintComponents(NeImage image)
    {
        string? ending=Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH");
        if (string.IsNullOrWhiteSpace(ending)) return;
        string directory=Path.GetDirectoryName(Path.GetFullPath(ending))!;
        string source=Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../..","CastleOfTheWinds/evidence/ghidra/entity-manticore-episode-1.json.gz"));
        using var file=File.OpenRead(source);
        using var gzip=new System.IO.Compression.GZipStream(file,System.IO.Compression.CompressionMode.Decompress);
        using var json=System.Text.Json.JsonDocument.Parse(gzip);
        var trace=json.RootElement.GetProperty("traces")[0];
        var before=trace.GetProperty("before"); ushort actor=trace.GetProperty("actor").GetUInt16();
        byte[] graphics=image.Data(image.Segments[20]);
        Require(TerrainRules.CanEnter(1,2,graphics[0x10e+2*4],0,0) && (graphics[0x10e]&64)!=0,
            "Prepared public paint floor/opaque wall differs from original terrain definitions.");
        foreach (string name in new[]{"public-paint-scroll","public-paint-manticore","public-paint-manticore-pending","public-paint-reinvalidated"})
        {
            byte[] data=Convert.FromHexString(before.GetProperty("data").GetString()!);
            var records=before.GetProperty("records").EnumerateObject().ToDictionary(pair=>ushort.Parse(pair.Name),pair=>Convert.FromHexString(pair.Value.GetString()!));
            var objects=new Dictionary<byte,byte[]>();var handles=new Dictionary<byte,ushort>();
            for(int index=1;index<256;index++)
            {
                ushort handle=ItemStore.Word(data,0x4960+index*2);
                if(handle==0)continue;
                if(!records.Remove(handle,out var record)||record.Length!=8)throw new InvalidDataException("Prepared paint map-object ownership is unresolved.");
                objects.Add((byte)index,record);handles.Add((byte)index,handle);
            }
            ushort free=ItemStore.Word(data,0x4960);byte[] freeRecord=new byte[8];
            if(free!=0 && (!records.Remove(free,out freeRecord!)||freeRecord.Length!=8))throw new InvalidDataException("Prepared paint free-object record is unresolved.");
            ItemStore.Put(data,0x5ae,ushort.MaxValue);
            // This component trace supplies only its active area2 arena, not inactive cache payloads.
            // Keep route metadata; omit inactive cache ownership rather than inventing persisted floors.
            for(int level=0;level<22;level++)
                if(level!=ItemStore.Word(data,0x96)) { ItemStore.Put(data,0x3d8c+level*36,0);ItemStore.Put(data,0x3d8e+level*36,0); }

            void Floor(int x,int y) { int cell=0xce2+(y*64+x)*3;data[cell]=2;data[cell+1]=6;data[cell+2]=0; }
            if(name=="public-paint-scroll")
            {
                Require(ItemStore.Word(data,0x482)==48 && ItemStore.Word(data,0x480)==40 && ItemStore.Word(data,0x96)==2,
                    "Prepared public scrolling source must remain the original48x40 area2.");
                records.Remove(actor);records.Remove(ItemStore.Word(data,0x4eba));
                ItemStore.Put(data,0x4eba,0);data.AsSpan(0x4960,512).Clear();objects.Clear();handles.Clear();freeRecord=new byte[8];
                data.AsSpan(0xce2,64*64*3).Clear();data[0x4d1c]=5;data[0x4d1d]=5;
                for(int x=1;x<=40;x++)Floor(x,5);
            }
            else if(name=="public-paint-manticore-pending")
            {
                Floor(20,19);Floor(21,19); // Declared clear ray from caster19,19 through the setup origin.
            }
            else if(name=="public-paint-reinvalidated")
            {
                data[0x4d1c]=20;data[0x4d1d]=20;
                Floor(20,20);Floor(21,20);Floor(21,19);
                int wall=0xce2+(19*64+20)*3;data[wall]=0;data[wall+1]=6;data[wall+2]=0;
                ItemStore.Put32(records[actor],14,unchecked(ItemStore.Read32(data,0x3cfa)+1000));
            }
            var world=new RecoveredOpeningGame(new(data,ItemStore.Word(data,0x4dea),records,[]),
                (short)ItemStore.Word(data,0x482),(short)ItemStore.Word(data,0x480),objects);
            var session=new OpeningGameSession(image,world,false,new Clock(),null,handles,before.GetProperty("nextHandle").GetUInt16());
            session.RestoreFreeObjectRecord(freeRecord);
            // No Scene here: the public load operation establishes its own real paint lifetime.
            byte[] save=session.EncodeApplicationSave();
            if(name=="public-paint-manticore-pending")
            {
                // Derive the setup delay from actual loaded factors, rather than assuming the imported component cost.
                // Read the deterministic load result without taking a gameplay action or altering this source session.
                var loaded=OpeningGameSession.RestoreApplicationSave(image,save,timeProvider:new Clock());
                ushort cost=ActionCostRules.ScaleRatio(ActionCostRules.ScalePercent(50,ItemStore.Word(loaded.Data,0x4d18)),
                    ItemStore.Word(loaded.Data,0x4d16),ItemStore.Word(loaded.Data,0x4d14));
                ItemStore.Put32(session.ItemRecords[actor],14,unchecked(ItemStore.Read32(data,0x3cfa)+cost+1u));
                save=session.EncodeApplicationSave();
                Console.WriteLine($"Prepared pending-paint procedure: East cost{cost}, then Wait40; deadline originalClock+cost+1.");
            }
            File.WriteAllBytes(Path.Combine(directory,name+".sav"),save);
        }
    }
    static void CheckPaintHostExport(NeImage image)
    {
        var session=new OpeningGameSession(image,[45,45,45,45],timeProvider:new Clock());
        int[] client=[0,0,192,384]; int[][] dirty=[[0,0,32,32]];
        session.ConfigurePaintHost(client,dirty,virtualResources:true);
        object exported=TurnStepDriver.ExportState(session);
        string captured=System.Text.Json.JsonSerializer.Serialize(exported);
        client[2]=1;dirty[0][0]=99;
        Require(System.Text.Json.JsonSerializer.Serialize(TurnStepDriver.ExportState(session))==captured,
            "Declared paint context retained mutable caller arrays.");
        session.DevelopmentPaintHost.Invalidate([32,32,64,64]);
        Require(System.Text.Json.JsonSerializer.Serialize(exported)==captured,
            "Development state did not retain its immutable coherent paint snapshot.");
        using var json=System.Text.Json.JsonDocument.Parse(captured);
        var host=json.RootElement.GetProperty("paintHost");
        Require(host.GetProperty("virtualResources").GetBoolean() && host.GetProperty("clientRect")[2].GetInt32()==192 &&
            host.GetProperty("dirtyRects").GetArrayLength()==1 && session.PaintEvents.Count==0,
            "Public paint export lost context or accumulated a production event trace.");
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
        CheckPaintHostExport(games[0]);
        WritePublicPaintComponents(games[0]);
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
