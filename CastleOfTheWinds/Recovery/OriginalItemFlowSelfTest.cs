using System.Reflection;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;
namespace CastleOfTheWinds.Recovery;

public static class OriginalItemFlowSelfTest
{
    public static void Run(NeImage[] games)
    {
        var session = new OpeningGameSession(games[0], [45,45,45,45], timeProvider: new Clock());
        var items = (ItemStore)typeof(OpeningGameSession).GetField("items", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        uint random = 0;
        byte[] water = ConsumableItemFactoryRules.Create(new(64,0,1,0), ItemDataRecovery.ReadBuilderSegment(games[0]), session.Data.Slice(0x63a,432), ref random);
        ushort handle = items.Allocate(water);
        Require(items.Append(items.PlayerSlot(13), handle), "Water did not enter the bag.");
        var initial = session.Snapshot(); byte[] before = session.Data.ToArray();
        Require(!initial.Bag.Single(item=>item.Handle==handle).CanUse && initial.UseMenu!.All(item=>item.Handle!=handle), "Bag advertised a native Use-menu selection.");
        try { session.Use(handle); throw new InvalidDataException("Direct bag Use was accepted."); } catch(ArgumentException) { }
        Require(session.Data.SequenceEqual(before), "Rejected bag Use changed gameplay.");
        var held = session.TransferItem(handle, "hand");
        Require(held.Equipment.Single(item=>item.Slot==7).Handle==handle && held.Clock==initial.Clock+100 &&
            held.UseMenu!.Single(item=>item.Handle==handle) is { SelectionIndex:7, Enabled:true }, "Bag-to-hand did not create the native selection/time.");
        var returned = session.TransferItem(handle,"bag");
        Require(returned.Clock==held.Clock+50 && returned.Equipment.Single(item=>item.Slot==7).Handle==0 && returned.UseMenu!.All(item=>item.Handle!=handle), "Hand-to-bag icon timing or eligibility differs.");
        held=session.TransferItem(handle,"hand");
        var used=session.UseSelection(7);
        Require(!items.Records.ContainsKey(handle) && used.Equipment.Single(item=>item.Slot==7).Handle==0, "Native fixed7 Use did not consume its actual source item.");
        // Native0614 must reject before the public caller removes/reorders or charges time.
        ushort weapon=items.PlayerSlot(2); items.Record(weapon)[1]=17;
        byte[] shield=EffectItemFactoryRules.Create(new(65,1,8,1),ItemDataRecovery.ReadBuilderSegment(games[0]),ref random);
        ushort shieldHandle=items.Allocate(shield);Require(items.Append(items.PlayerSlot(13),shieldHandle),"Shield setup failed.");
        before=session.Data.ToArray();ushort[] order=items.Contents(items.PlayerSlot(13));
        var rejected=session.Equip(shieldHandle);
        Require(rejected.Message==OriginalTextRecovery.Read(games[0],0x2dc) && session.Data.SequenceEqual(before) &&
            items.Contents(items.PlayerSlot(13)).SequenceEqual(order) && !rejected.Bag.Single(item=>item.Handle==shieldHandle).CanEquip,
            "Two-handed/shield preflight changed state/order/time or advertised an illegal equip.");
        CheckCooldownAlias(games[0]);
        CheckSavedWater(games[0]);
        Console.WriteLine("PASS original item flow: bag Use rejected, explicit fixed7 transfers/menu/consumption, bag-icon reverse cost and zero-time equipment eligibility.");
    }
    static void CheckSavedWater(NeImage image)
    {
        var session=new OpeningGameSession(image,[45,45,45,45],timeProvider:new Clock());
        var items=(ItemStore)typeof(OpeningGameSession).GetField("items",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(session)!;
        uint random=0;byte[] water=ConsumableItemFactoryRules.Create(new(64,0,1,0),ItemDataRecovery.ReadBuilderSegment(image),session.Data.Slice(0x63a,432),ref random);
        ushort handle=items.Allocate(water);Require(items.Append(items.PlayerSlot(13),handle),"Saved Water setup failed.");
        var restored=OpeningGameSession.RestoreApplicationSave(image,session.EncodeApplicationSave(),timeProvider:new Clock());
        var carried=restored.Snapshot().Bag.Single(item=>restored.ItemRecords[item.Handle][0]==1&&restored.ItemRecords[item.Handle][1]==0);
        Require(restored.ItemRecords[carried.Handle][10]==0&&restored.ItemRecords[carried.Handle].Length==22,"Native save restore did not expose count0/capacity0 minimum22 format.");
        var held=restored.TransferItem(carried.Handle,"hand");var used=restored.UseSelection(7);
        Require(!restored.ItemRecords.ContainsKey(carried.Handle)&&used.Clock>held.Clock&&used.Equipment.Single(item=>item.Slot==7).Handle==0,"Restored Water did not consume through its actual fixed7 selection.");
        // No-effect native1522 ignores unused capacity bytes; they are not a captured profile.
        Array.Resize(ref water,32);water[10]=0x20;water.AsSpan(12).Fill(0x5a);
        handle=items.Allocate(water);Require(items.Append(items.PlayerSlot(13),handle),"Spare-capacity Water setup failed.");
        session.TransferItem(handle,"hand");session.UseSelection(7);
        Require(!items.Records.ContainsKey(handle),"Inactive effect capacity was treated as gameplay data for Water.");
    }
    static void CheckCooldownAlias(NeImage image)
    {
        var session=new OpeningGameSession(image,[45,45,45,45],timeProvider:new Clock());
        var items=(ItemStore)typeof(OpeningGameSession).GetField("items",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(session)!;
        var definitions=ItemDataRecovery.ReadBuilderSegment(image);uint random=0;
        // Native allocations are actual handles, not guessed alias bytes. Choose an allocation
        // order whose parent low nibble makes073e scan beyond the child logical allocation.
        while((items.NextHandle&15)<4)items.Allocate(ConsumableItemFactoryRules.Create(new(64,0,1,0),definitions,session.Data.Slice(0x63a,432),ref random));
        ushort belt=items.Allocate(ContainerFactoryRules.CreateEmpty(new(65,1,15,1),definitions,ref random));
        Require(items.InsertPlayer(4,belt),"Alias test belt setup failed.");
        byte[] child=ContainerFactoryRules.CreateEmpty(new(65,1,16,1),definitions,ref random);child[9]&=254;
        ushort handle=items.Allocate(child);Require(items.Insert(belt,0,handle),"Alias test child setup failed.");
        Require(12+(items.Record(handle)[10]&15)*10>items.Record(handle).Length,"Alias case did not cross its logical allocation.");
        byte[] before=session.Data.ToArray();var records=items.Records.ToDictionary(pair=>pair.Key,pair=>pair.Value.ToArray());
        void Check(Action operation)
        {
            try {operation();throw new InvalidDataException("Unrecovered073e heap alias was admitted.");}
            catch(NotSupportedException error){Require(error.Message.Contains("1028:073e",StringComparison.Ordinal),"Alias refusal did not name its native operation.");}
            Require(session.Data.SequenceEqual(before)&&items.Records.Count==records.Count&&records.All(pair=>items.Record(pair.Key).SequenceEqual(pair.Value)),"Alias refusal changed gameplay or records.");
        }
        Check(()=>session.UseSelection(15));Check(()=>session.Snapshot());
    }
    static void Require(bool value,string message){if(!value)throw new InvalidDataException(message);}
    sealed class Clock:TimeProvider { public override DateTimeOffset GetUtcNow()=>new(1993,8,7,14,22,9,TimeSpan.Zero); public override TimeZoneInfo LocalTimeZone=>TimeZoneInfo.Utc; }
}
