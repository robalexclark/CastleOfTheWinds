using System.Reflection;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;
namespace CastleOfTheWinds.Recovery;

public static class OriginalItemFlowSelfTest
{
    static void CheckSharedNameConsumption(NeImage image)
    {
        var session = new OpeningGameSession(image, [45,45,45,45], timeProvider: new Clock());
        var items = (ItemStore)typeof(OpeningGameSession).GetField("items", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        uint random = ItemStore.Read32(session.Data, 0x4eb2);
        byte[] item = ConsumableItemFactoryRules.Create(new(64,24,2,0), ItemDataRecovery.ReadBuilderSegment(image), session.Data.Slice(0x63a,432), ref random);
        ItemStore.Put32(session.Data, 0x4eb2, random);
        ushort name = items.AllocateText("Shared"), first = items.Allocate(item), second = items.Allocate(item.ToArray());
        ItemStore.Put(items.Record(first), 6, name); ItemStore.Put(items.Record(second), 6, name);
        Require(items.InsertPlayer(7, first) && items.Append(items.PlayerSlot(13), second), "Shared-name setup failed.");
        string before = System.Text.Json.JsonSerializer.Serialize(TurnStepDriver.ExportState(session));
        bool refused = false;
        try { session.UseSelection(7); }
        catch (NotSupportedException error) when (error.Message.Contains("1068:0066")) { refused = true; }
        Require(refused && before == System.Text.Json.JsonSerializer.Serialize(TurnStepDriver.ExportState(session)),
            "Shared-name consumption did not refuse atomically.");
        _ = session.EncodeApplicationSave();
        ItemStore.Put(items.Record(second), 6, 0);
        session.UseSelection(7);
        Require(!session.ItemRecords.ContainsKey(first) && !session.ItemRecords.ContainsKey(name) && session.ItemRecords.ContainsKey(second),
            "An unshared named item was not consumed normally.");
        _ = session.EncodeApplicationSave();
    }

    static void CheckSleepScroll(NeImage image)
    {
        var session = new OpeningGameSession(image, [45,45,45,45], timeProvider: new Clock());
        var items = (ItemStore)typeof(OpeningGameSession).GetField("items", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        uint random = ItemStore.Read32(session.Data, 0x4eb2);
        byte[] item = ConsumableItemFactoryRules.Create(new(64,24,2,0), ItemDataRecovery.ReadBuilderSegment(image), session.Data.Slice(0x63a,432), ref random);
        ItemStore.Put32(session.Data, 0x4eb2, random);
        ushort handle = items.Allocate(item); Require(items.InsertPlayer(7, handle), "Sleep scroll hand setup failed.");
        Require(session.Snapshot().UseMenu!.Single(entry => entry.Handle == handle).Enabled, "Original sleep scroll was not eligible for Use.");
        ItemStore.Put(session.Data, 0x330, 1);
        string repeated = System.Text.Json.JsonSerializer.Serialize(TurnStepDriver.ExportState(session));
        bool repeatRefused = false;
        try { session.UseSelection(7); }
        catch (NotSupportedException error) when (error.Message.Contains("1058:0ff6")) { repeatRefused = true; }
        Require(repeatRefused && repeated == System.Text.Json.JsonSerializer.Serialize(TurnStepDriver.ExportState(session)),
            "Unrecovered nonmovement repeat continuation did not refuse the whole item command atomically.");
        ItemStore.Put(session.Data, 0x330, 0);
        if (Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length: > 0 } output)
        {
            string directory = Path.GetDirectoryName(Path.GetFullPath(output))!; Directory.CreateDirectory(directory);
            File.WriteAllBytes(Path.Combine(directory, "sleep-scroll.sav"), session.EncodeApplicationSave());
        }
        uint before = session.Snapshot().Clock;
        var used = session.UseSelection(7);
        Require(used.Clock == before + 700 && used.Casting is null && used.Message.Contains(OriginalTextRecovery.Read(image, 0x33c)) &&
            !session.ItemRecords.ContainsKey(handle) && ItemStore.Word(session.Data, 0x32c) == 0 && ItemStore.Word(session.Data, 0x32e) == 0,
            "Sleep scroll did not consume, spend ordinary time then queued time, and clear its action.");
        byte[] delayedItem = item.ToArray();
        ItemStore.Put(delayedItem, 12, 0x908f); ItemStore.Put(delayedItem, 14, 8);
        ushort delayedHandle = items.Allocate(delayedItem);
        Require(items.InsertPlayer(7, delayedHandle), "Scheduled sleep hand setup failed.");
        if (Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length: > 0 } delayedOutput)
            File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(delayedOutput))!, "delayed-sleep.sav"), session.EncodeApplicationSave());
        session.UseSelection(7);
        Require(!session.ItemRecords.ContainsKey(delayedHandle) && ItemStore.Word(session.Data, 0x4e20) == 143 &&
            ItemStore.Word(session.Data, 0x4e1e) > 0, "Scheduled sleep did not retain its consumed item's callback.");
        var restored = OpeningGameSession.RestoreApplicationSave(image, session.EncodeApplicationSave(), timeProvider: new Clock());
        uint pendingClock = restored.Snapshot().Clock;
        for (int waits = 0; waits < 30 && ItemStore.Word(restored.Data, 0x4e1e) != 0; waits++)
        {
            pendingClock = restored.Snapshot().Clock;
            restored.MovePlayerInput(40);
        }
        Require(ItemStore.Word(restored.Data, 0x4e1e) == 0 && ItemStore.Word(restored.Data, 0x32c) == 0 &&
            restored.Snapshot().Clock == pendingClock + 650, "Saved scheduled sleep did not complete its queued time after reload.");
    }
    static void CheckEquipmentUse(NeImage image)
    {
        foreach (uint seed in new uint[] { 0x9e3779b9, 0x3c6ef372 })
        {
            var session = new OpeningGameSession(image, [45,45,45,45], timeProvider: new Clock());
            var items = (ItemStore)typeof(OpeningGameSession).GetField("items", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
            uint random = seed;
            byte[] item = WeaponFactoryRules.Create(new(68,1,6,25), ItemDataRecovery.ReadBuilderSegment(image), ref random);
            ItemStore.Put32(session.Data, 0x4eb2, random); ItemStore.Put(session.Data, 0xb6, 0);
            ushort handle = items.Allocate(item); Require(items.InsertPlayer(7, handle), "Weapon Use hand setup failed.");
            Require((item[8] & 4) != 0 && session.SupportsBagComposition(handle), "Factory active weapon lost recovered descriptor eligibility.");
            if (Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length: > 0 } output)
            {
                string directory = Path.GetDirectoryName(Path.GetFullPath(output))!; Directory.CreateDirectory(directory);
                File.WriteAllBytes(Path.Combine(directory, $"active-weapon-{seed:x}.sav"), session.EncodeApplicationSave());
            }
            uint before = session.Snapshot().Clock;
            var used = session.UseSelection(7);
            Require(used.Clock == before + 100 && used.Casting is null && session.ItemRecords.ContainsKey(handle) &&
                !used.UseMenu!.Single(entry => entry.Handle == handle).Enabled,
                "Active weapon did not retain itself, charge ordinary time and start cooldown.");
            string frozen = System.Text.Json.JsonSerializer.Serialize(TurnStepDriver.ExportState(session));
            try { session.UseSelection(7); throw new InvalidDataException("Weapon cooldown was ignored."); }
            catch (ArgumentException) { }
            Require(frozen == System.Text.Json.JsonSerializer.Serialize(TurnStepDriver.ExportState(session)), "Disabled weapon Use changed gameplay.");
        }
    }
    static void CheckFreeHand(NeImage image)
    {
        var session = new OpeningGameSession(image, [45,45,45,45], timeProvider: new Clock());
        var items = (ItemStore)typeof(OpeningGameSession).GetField("items", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        uint random = 0;
        var water = ConsumableItemFactoryRules.Create(new(64,0,1,0), ItemDataRecovery.ReadBuilderSegment(image), session.Data.Slice(0x63a,432), ref random);
        ushort handle = items.Allocate(water);
        Require(items.Append(items.PlayerSlot(13), handle), "Free Hand source setup failed.");
        var dropped = session.Drop(handle);
        uint rng = ItemStore.Read32(session.Data, 0x4eb2);
        var taken = session.TakeFloorItemToFreeHand();
        Require(taken.Clock == dropped.Clock && ItemStore.Read32(session.Data, 0x4eb2) == rng &&
            taken.Equipment.Single(slot=>slot.Slot==7).Handle == handle && taken.Ground!.Length == 0 &&
            taken.UseMenu!.Any(entry=>entry.Handle==handle), "Free Hand changed time/RNG or lost inventory/menu ownership.");
        var empty = session.TakeFloorItemToFreeHand();
        Require(empty.Clock == taken.Clock && empty.Message == OriginalTextRecovery.Read(image, 0x1dc), "Empty floor precedence differs from occupied hand.");
        var restored = OpeningGameSession.RestoreApplicationSave(image, session.EncodeApplicationSave(), timeProvider:new Clock());
        Require(restored.Snapshot().Equipment.Single(slot=>slot.Slot==7).Name == taken.Equipment.Single(slot=>slot.Slot==7).Name,
            "Free Hand item did not survive application save.");
    }

    static void CheckQueuedWaterChoice(NeImage image)
    {
        var session = new OpeningGameSession(image, [45,45,45,45], timeProvider:new Clock());
        var items = (ItemStore)typeof(OpeningGameSession).GetField("items", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        session.Data.Slice(0xce2,64*64*3).Clear(); session.Data[0x4d1c]=5; session.Data[0x4d1d]=5;
        for (int x=1;x<=10;x++) { session.Data[0xce2+(5*64+x)*3]=2; session.Data[0xce3+(5*64+x)*3]=6; }
        uint random=0;
        byte[] item=ConsumableItemFactoryRules.Create(new(64,0,1,0),ItemDataRecovery.ReadBuilderSegment(image),session.Data.Slice(0x63a,432),ref random);
        ushort handle=items.Allocate(item); Require(items.InsertPlayer(7,handle),"Queued Water hand setup failed.");
        new byte[] {11,4,9}.CopyTo(session.Data.Slice(0x4c56,3));
        ItemStore.Put(session.Data,0x4de0,1); ItemStore.Put(session.Data,0x4de2,103);
        ItemStore.Put(session.Data,0x32c,45);
        string? path=Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH");
        if (!string.IsNullOrWhiteSpace(path))
            File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!,"item-queued-experience.sav"),session.EncodeApplicationSave());
        var pending=session.UseSelection(7);
        Require(pending.SpellChoice is not null && pending.X==5 && ItemStore.Word(session.Data,0x32c)==45,
            "Item scheduler choice consumed its queued movement before resumption.");
        var complete=session.ChooseSpell(pending.SpellChoice!.Choices[0].Index);
        Require(complete.SpellChoice is null && complete.X==6 && ItemStore.Word(session.Data,0x32c)==0 && !session.ItemRecords.ContainsKey(handle),
            "Item scheduler choice did not resume its queued command exactly once.");
        var restored=OpeningGameSession.RestoreApplicationSave(image,session.EncodeApplicationSave(),timeProvider:new Clock());
        Require(restored.Snapshot().X==6 && restored.Snapshot().Level==complete.Level,"Queued item completion did not survive save/load.");
    }

    public static void Run(NeImage[] games)
    {
        CheckStoryDescriptorModalBoundary(games[0]);
        CheckFreeHand(games[0]);
        CheckSharedNameConsumption(games[0]);
        CheckSleepScroll(games[0]);
        CheckEquipmentUse(games[0]);
        CheckQueuedWaterChoice(games[0]);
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
        byte[] beforeSameHand=session.Data.ToArray();
        var sameHand=session.TransferItem(handle,"hand");
        Require(sameHand.Clock==held.Clock && session.Data.SequenceEqual(beforeSameHand) &&
            session.LastTransferTail is { ReachedUiTail:false, FromHand:true } current && current.Handle==handle &&
            current.SourceOwner==items.PlayerHandle && current.SourceCount==ItemStore.Word(items.Record(items.PlayerHandle),36),
            "Same-session early transfer reused a previous successful UI-tail outcome.");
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
            items.Contents(items.PlayerSlot(13)).SequenceEqual(order) &&
            !rejected.Bag.Single(item=>item.Handle==shieldHandle).EquipmentSlots!.Contains((ushort)5),
            "Two-handed/shield preflight changed state/order/time or advertised the illegal shield slot.");
        CheckTransferSelection();
        CheckCooldownAlias(games[0]);
        CheckKindFiveDefaultNoop(games[0]);
        CheckKindFiveAtomicity(games[0]);
        CheckConsumableAtomicity(games[0]);
        CheckOrderedLearning(games[0]);
        CheckOrderedDetection(games[0]);
        CheckOrderedPhaseDoorFrames(games[0]);
        CheckKindFiveCommandBoundary(games[0]);
        CheckSavedWater(games[0]);
        Console.WriteLine("PASS original item flow: bag Use rejected, explicit fixed7 transfers/menu/consumption, bag-icon reverse cost and zero-time equipment eligibility.");
    }
    sealed class FrameClock : TimeProvider
    {
        int reads;
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch.AddSeconds(reads++);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
    static OpeningSnapshot UseRendered(OpeningGameSession session, ushort selection)
    {
        var result=session.UseSelection(selection);
        for(int frame=0;result.Casting is {Phase:"animation",SpellIndex:0 or 1 or 4 or 5 or 9 or 25} pending&&frame<512;frame++)
            result=session.AdvanceCast(pending.Id,pending.Sequence);
        return result;
    }
    static void CheckTransferSelection()
    {
        byte[] data = new byte[65536];
        void Put(int offset, ushort value) => ItemStore.Put(data, offset, value);
        void Check(ushort selected, ushort count, ushort owner, ushort expected)
        {
            Put(0x4cbc,2); Put(0x4914,0); Put(0x4b6d,selected); Put(0x4b6f,owner); Put(0x4b7e,65535);
            InventoryTransferSelectionRules.Apply(data,true,false,false,true,count);
            Require(ItemStore.Word(data,0x4b6d)==expected && ItemStore.Word(data,0x4914)==1 && ItemStore.Word(data,0x4b7e)==0,
                "Native pre-time source selection, signed comparison or destination-list activation differs.");
        }
        Check(2,2,100,1); Check(65535,2,100,65535); Check(1,4,100,1); // fixed capacity, including an empty slot
        Check(0,0,100,65535); Check(1,4,0,65535);
        Put(0x4914,65535); Put(0x4b6d,3); byte[] before=(byte[])data.Clone();
        InventoryTransferSelectionRules.Apply(data,false,true,false,false,15);
        Require(data.SequenceEqual(before),"Early transfer rejection changed selection.");
        InventoryTransferSelectionRules.Apply(data,true,true,true,false,15);
        Require(data.SequenceEqual(before),"Bag-icon destination activated an object list.");
        Put(0x4914,7); before=(byte[])data.Clone();
        try { InventoryTransferSelectionRules.Apply(data,true,false,false,true,2); throw new InvalidDataException("Undeclared source row accepted."); }
        catch(ArgumentException) { }
        Require(data.SequenceEqual(before),"Rejected selection context mutated data.");
    }

    static void CheckConsumableAtomicity(NeImage image)
    {
        foreach (ushort[] words in new ushort[][] { [0x1064,0x13fe], [0x1064,0x1069], [0x1069,0x1069], [0x1064,0x9069], [0x9069,0x1064] })
        {
            var session=new OpeningGameSession(image,[45,45,45,45],timeProvider:new Clock(),animationTimeProvider:new FrameClock());
            var items=(ItemStore)typeof(OpeningGameSession).GetField("items",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(session)!;
            uint random=0; byte[] item=ConsumableItemFactoryRules.Create(new(64,2,1,0),ItemDataRecovery.ReadBuilderSegment(image),session.Data.Slice(0x63a,432),ref random);
            Array.Resize(ref item,32);item[10]=0x22;
            byte[] healing = item.AsSpan(12,10).ToArray();
            for (int i=0;i<2;i++)
            {
                healing.CopyTo(item,12+i*10); ItemStore.Put(item,12+i*10,words[i]);
                if (words[i]==0x1069) ItemStore.Put(item,16+i*10,words[0]==0x1069&&i==0 ? (ushort)3 : (ushort)10);
                if (words[i]==0x9069) { ItemStore.Put(item,14+i*10,120); ItemStore.Put(item,16+i*10,0xffff); }
            }
            ushort handle=items.Allocate(item);Require(items.InsertPlayer(7,handle),"Consumable hand setup failed.");
            var cacheOwner=(LevelWorld)typeof(OpeningGameSession).GetField("levels",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(session)!;
            cacheOwner.Enter(1,0); cacheOwner.Enter(0,0); _=session.EncodeApplicationSave();
            Require(((Dictionary<ushort,byte[]>)typeof(LevelWorld).GetField("cache",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(cacheOwner)!).ContainsKey(1),
                "Consumable refusal needs a real inactive cache payload.");
            ItemStore.Put(session.Data,0x4cfc,1); // Earlier healing must actually change gameplay before a late refusal.
            Require(session.SupportsBagComposition(handle) && session.Snapshot().UseMenu!.Single(entry=>entry.Handle==handle).Enabled,
                "Mixed recovered/unrecovered descriptor lost native menu eligibility or bypassed shared classification.");
            if (words.Contains((ushort)0x13fe)) { Require(UseRendered(session,7).Casting is null && !session.ItemRecords.ContainsKey(handle),"Native default no-op did not preserve earlier healing/consumption."); continue; }
            if (!words.Contains((ushort)0x9069))
            {
                var identified = UseRendered(session, 7);
                Require(identified.Casting is { Phase: "item-selection" }, "Original mixed descriptor input did not reach Identify.");
                var completed = session.SelectIdentifyItem(identified.Casting!.Id, null);
                Require(!session.ItemRecords.ContainsKey(handle) && ItemStore.Word(session.Data, 0x4c28) == 0,
                    "Cancelling mixed Identify did not finish source consumption.");
                if (words[0] == 0x1069)
                {
                    Require(completed.Casting is { Phase: "target", SpellIndex: 3 }, "Identify lost the preceding nonmodal target.");
                    session.CancelTarget(completed.Casting!.Id);
                }
                else Require(completed.Casting is null, "Identify left a completed item command pending.");
                continue;
            }
            byte[] before=session.Data.ToArray();var refs=items.Records.ToDictionary(p=>p.Key,p=>p.Value);var records=refs.ToDictionary(p=>p.Key,p=>p.Value.ToArray());
            ushort allocator=session.NextHandle;string caches=System.Text.Json.JsonSerializer.Serialize(session.StepCachePayloads);
            int draws=0;var old=OriginalRandomRules.Trace;OriginalRandomRules.Trace=(_,_,_)=>draws++;
            try { try {UseRendered(session,7);throw new InvalidDataException("Unknown executed descriptor was admitted.");}
                catch(NotSupportedException error){Require(error.Message.Contains(words.Contains((ushort)0x9069) ? "1080:0332" : "1080:070a",StringComparison.Ordinal),"Consumable refusal did not name its operation.");}}
            finally{OriginalRandomRules.Trace=old;}
            Require(session.Data.SequenceEqual(before)&&items.Records.Count==records.Count&&records.All(p=>items.Record(p.Key).SequenceEqual(p.Value)&&ReferenceEquals(items.Record(p.Key),refs[p.Key]))&&session.NextHandle==allocator&&
                System.Text.Json.JsonSerializer.Serialize(session.StepCachePayloads)==caches&&session.Snapshot().Story is null&&session.Snapshot().Casting is null&&draws==0,"Late consumable refusal leaked state, cache, allocator, original record identity or RNG.");
        }
    }
    static void CheckOrderedLearning(NeImage image)
    {
        var direct=new OpeningGameSession(image,[45,45,45,45],timeProvider:new Clock());
        byte[] directData=direct.Data.ToArray();byte[] directBefore=directData.ToArray();int directMessages=0;
        try { WorldEffectQueue.LearnSpell(directData, image, 36, _=>directMessages++);throw new InvalidDataException("Unrecovered spell-table alias was admitted."); }
        catch (NotSupportedException error) { Require(error.Message.Contains("10a8:0000"),"Alias refusal lost its native operation."); }
        Require(directData.SequenceEqual(directBefore)&&directMessages==0,"Direct learning alias refusal mutated state/messages.");
        var delayed = new OpeningGameSession(image, [45,45,45,45], timeProvider: new Clock());
        var delayedItems = (ItemStore)typeof(OpeningGameSession).GetField("items", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(delayed)!;
        uint factoryRandom = 0;
        byte[] delayedItem = ConsumableItemFactoryRules.Create(new(64,1,1,0), ItemDataRecovery.ReadBuilderSegment(image), delayed.Data.Slice(0x63a,432), ref factoryRandom);
        Array.Resize(ref delayedItem,32); delayedItem[10] = 0x21;
        ItemStore.Put(delayedItem,12,0x9068); ItemStore.Put(delayedItem,14,8); ItemStore.Put(delayedItem,16,17);
        ushort delayedHandle = delayedItems.Allocate(delayedItem);
        Require(delayedItems.InsertPlayer(7,delayedHandle), "Delayed learning source setup failed.");
        delayed.Data[0x63a+17*12+4] = 255;
        if (Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length: > 0 } delayedOutput)
            File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(delayedOutput))!, "delayed-learning.sav"), delayed.EncodeApplicationSave());
        delayed.UseSelection(7);
        Require(!delayed.ItemRecords.ContainsKey(delayedHandle) && delayed.Data[0x63a+17*12+4] == 255 &&
            ItemStore.Word(delayed.Data,0x4e20) == 104 && ItemStore.Word(delayed.Data,0x4e1e) > 0,
            "Scheduled learning must consume its source while retaining an unexpired callback.");
        var delayedReload = OpeningGameSession.RestoreApplicationSave(image, delayed.EncodeApplicationSave(), timeProvider: new Clock());
        for (int waits=0; waits<30 && ItemStore.Word(delayedReload.Data,0x4e1e)!=0; waits++) delayedReload.MovePlayerInput(40);
        Require(ItemStore.Word(delayedReload.Data,0x4e1e)==0 && delayedReload.Data[0x63a+17*12+4]!=255,
            "Saved scheduled learning did not execute through ordinary Wait after reload.");
        var delayedTarget = new OpeningGameSession(image, [45,45,45,45], timeProvider: new Clock());
        var targetItems = (ItemStore)typeof(OpeningGameSession).GetField("items", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(delayedTarget)!;
        byte[] targetItem = delayedItem.ToArray();
        ItemStore.Put(targetItem,12,0x9069); ItemStore.Put(targetItem,16,3);
        ushort targetHandle = targetItems.Allocate(targetItem); Require(targetItems.InsertPlayer(7,targetHandle), "Scheduled target source setup failed.");
        if (Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length: > 0 } targetOutput)
            File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(targetOutput))!, "scheduled-target-item.sav"), delayedTarget.EncodeApplicationSave());
        delayedTarget.UseSelection(7);
        Require(ItemStore.Word(delayedTarget.Data,0x4e20)==105 && ItemStore.Word(delayedTarget.Data,0x4e22)==3 && ItemStore.Word(delayedTarget.Data,0x4e1e)>0,
            "Scheduled target was not retained after item use.");
        var targetReload = OpeningGameSession.RestoreApplicationSave(image, delayedTarget.EncodeApplicationSave(), timeProvider: new Clock());
        OpeningSnapshot targetResult = targetReload.Snapshot();
        for (int waits=0; waits<30 && targetResult.Casting is null; waits++) targetResult=targetReload.MovePlayerInput(40);
        Require(targetResult.Casting is { Phase:"target", SpellIndex:3 }, "Saved scheduled target did not open after Wait.");
        Require(targetReload.CancelTarget(targetResult.Casting!.Id).Casting is null, "Saved scheduled target did not cancel.");
        foreach (ushort index in new ushort[] { 10, 17 })
        {
            var source = new OpeningGameSession(image, [45,45,45,45], timeProvider: new Clock());
            var sourceItems = (ItemStore)typeof(OpeningGameSession).GetField("items", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(source)!;
            ushort weapon = source.Snapshot().Equipment.Single(slot => slot.Slot == 2).Handle;
            byte[] weaponRecord = sourceItems.Record(weapon);
            weaponRecord[9] = index == 10 ? (byte)(weaponRecord[9] & 0xfe) : (byte)((weaponRecord[9] & 0xf8) | 5);
            byte[] selectorItem = targetItem.ToArray(); ItemStore.Put(selectorItem,16,index);
            ushort sourceHandle = sourceItems.Allocate(selectorItem); Require(sourceItems.InsertPlayer(7,sourceHandle), "Scheduled selector source setup failed.");
            if (Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length: > 0 } selectorOutput)
                File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(selectorOutput))!, $"scheduled-selector-{index}.sav"), source.EncodeApplicationSave());
            source.UseSelection(7);
            var restored = OpeningGameSession.RestoreApplicationSave(image, source.EncodeApplicationSave(), timeProvider: new Clock());
            OpeningSnapshot selection = restored.Snapshot();
            for (int waits=0; waits<30 && selection.Casting is null; waits++) selection=restored.MovePlayerInput(40);
            Require(selection.Casting is { Phase:"item-selection" } && selection.Casting.SpellIndex==index, "Saved scheduled item selector did not open.");
            var completed = index == 10 ? restored.SelectIdentifyItem(selection.Casting!.Id,null) : restored.SelectRemoveCurseItem(selection.Casting!.Id,null);
            Require(completed.Casting is null, "Saved scheduled item selector did not cancel.");
        }
        foreach (ushort callback in new ushort[] { 104, 126 })
        foreach (byte kind in new byte[] { 1, 2 })
        foreach (ushort followingProducer in new ushort[] { 0, 1, 5, 4, 25, 143, 144, 0x8069, 0x9069 })
        foreach (ushort scheduledIndex in followingProducer == 0x9069 ? new ushort[] { 32, 31, 36 } : new ushort[] { 0 })
        {
            bool lateUnsupported=followingProducer==0x9069 && scheduledIndex==36;
            bool scheduled=followingProducer is 0x8069 or 0x9069;
            var session = new OpeningGameSession(image, [45,45,45,45], timeProvider: new Clock());
            var items = (ItemStore)typeof(OpeningGameSession).GetField("items", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
            uint random = 0;
            byte[] item = ConsumableItemFactoryRules.Create(new(64,kind,kind == 1 ? (byte)2 : (byte)1,0),
                ItemDataRecovery.ReadBuilderSegment(image),session.Data.Slice(0x63a,432),ref random);
            Array.Resize(ref item,42); item[10]=0x32; item[8]=0x54;
            ItemStore.Put32(item,2,0x89abcdef);
            ItemStore.Put(item,6,items.Allocate(System.Text.Encoding.Latin1.GetBytes("Uncatalogued learning item\0")));
            ItemStore.Put(item,12,(ushort)(0x1000|callback));ItemStore.Put(item,14,0);ItemStore.Put(item,16,17);ItemStore.Put(item,18,0x9876);ItemStore.Put(item,20,0xabcd);
            ItemStore.Put(item,22,followingProducer is 143 or 144 or 0x8069 or 0x9069 ? (ushort)(0x1000|followingProducer) : followingProducer!=0 ? (ushort)0x1069 : (ushort)0x1065);
            ItemStore.Put(item,24,scheduled?(ushort)120:(ushort)0);ItemStore.Put(item,26,followingProducer==0x9069?scheduledIndex:followingProducer is 143 or 144 or 0x8069 ? (ushort)0 : followingProducer==0 ? (ushort)1 : followingProducer);ItemStore.Put(item,28,0);ItemStore.Put(item,30,0);
            ushort handle=items.Allocate(item);Require(items.InsertPlayer(7,handle),"Learning source setup failed.");
            ItemStore.Put(session.Data,0xb6,0);session.Data[0x63a+17*12+4]=255;
            _=session.EncodeApplicationSave();
            Require(session.Snapshot().UseMenu!.Single(entry=>entry.Handle==handle).Enabled,"Property learning was hidden by a factory admission.");
            byte[] before=session.Data.ToArray();var refs=items.Records.ToDictionary(p=>p.Key,p=>p.Value);
            var records=refs.ToDictionary(p=>p.Key,p=>p.Value.ToArray());ushort next=session.NextHandle;
            string caches=System.Text.Json.JsonSerializer.Serialize(session.StepCachePayloads);
            int draws=0;var old=OriginalRandomRules.Trace;OriginalRandomRules.Trace=(_,_,_)=>draws++;
            try
            {
                if (lateUnsupported)
                {
                    try { session.UseSelection(7);throw new InvalidDataException("Unrecovered scheduled1080:0332 producer was admitted."); }
                    catch (NotSupportedException error) { Require(error.Message.Contains("1080:0332"),"Late refusal did not name its native operation."); }
                    Require(session.Data.SequenceEqual(before) && session.NextHandle==next && session.Snapshot().Casting is null && session.Snapshot().Story is null &&
                        items.Records.Count==records.Count && records.All(p=>items.Records[p.Key].SequenceEqual(p.Value) && ReferenceEquals(items.Records[p.Key],refs[p.Key])) &&
                        caches==System.Text.Json.JsonSerializer.Serialize(session.StepCachePayloads) && draws==0,
                        "Late unsupported producer leaked learning/menu/heap/cache/presentation or RNG.");
                }
                else
                {
                    var result=session.UseSelection(7);
                    Require((callback==104 ? session.Data[0x63a+17*12+4]!=255 : ItemStore.Word(session.Data,0x4e20)==127 && ItemStore.Word(session.Data,0x508)==1) && !session.ItemRecords.ContainsKey(handle) &&
                        ItemStore.Word(session.Data,0x4c28)==0 && result.Casting is null && (followingProducer is 4 or 25 ? draws>(callback==104 ? 0 : 1) : draws==(callback==104 ? 0 : 1)),
                        "Ordered shared callback did not apply, consume and finish once.");
                }
            }
            finally { OriginalRandomRules.Trace=old; }
        }
    }

    static void CheckOrderedPhaseDoorFrames(NeImage image)
    {
        foreach(ushort tail in new ushort[]{0,25,143,144,0x8069,0x9069})
        foreach(ushort scheduledIndex in tail == 0x9069 ? new ushort[]{32,31,36} : new ushort[]{0})
        {
            bool fail=tail==0x9069 && scheduledIndex==36;
            bool scheduled=tail is 0x8069 or 0x9069;
            var session=new OpeningGameSession(image,[45,45,45,45],timeProvider:new Clock());
            var items=(ItemStore)typeof(OpeningGameSession).GetField("items",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(session)!;
            uint random=0;byte[] item=ConsumableItemFactoryRules.Create(new(64,2,1,0),ItemDataRecovery.ReadBuilderSegment(image),session.Data.Slice(0x63a,432),ref random);
            Array.Resize(ref item,32);item[10]=0x22;
            ItemStore.Put(item,12,0x1069);ItemStore.Put(item,16,4);ItemStore.Put(item,18,0xffff);ItemStore.Put(item,20,0xabcd);
            ItemStore.Put(item,24,scheduled?(ushort)120:(ushort)0);ItemStore.Put(item,22,tail is 143 or 144 or 0x8069 or 0x9069?(ushort)(0x1000|tail):tail==25?(ushort)0x1069:(ushort)0x1003);ItemStore.Put(item,26,tail==0x9069?scheduledIndex:tail is 143 or 144 or 0x8069?(ushort)0:tail==25?(ushort)25:(ushort)1);
            ushort handle=items.Allocate(item);Require(items.InsertPlayer(7,handle),"Phase Door hand preparation failed.");
            ItemStore.Put(session.Data,0xb6,1);_=session.EncodeApplicationSave();
            byte[] before=session.Data.ToArray();var refs=items.Records.ToDictionary(p=>p.Key,p=>p.Value);var bytes=refs.ToDictionary(p=>p.Key,p=>p.Value.ToArray());
            string caches=System.Text.Json.JsonSerializer.Serialize(session.StepCachePayloads);ushort next=session.NextHandle;int emitted=0;
            var old=OriginalRandomRules.Trace;OriginalRandomRules.Trace=(_,_,_)=>emitted++;
            try
            {
                var result=session.UseSelection(7);Guid id=result.Casting!.Id;
                Require(result.Casting is {SpellIndex:4,Sequence:0,Appearing:false} && ItemStore.Word(session.Data,0x4c28)==handle,
                    "Phase Door did not publish its disappearance while retaining the source.");
                for(int frame=0;frame<15;frame++)result=session.AdvanceCast(id,result.Casting!.Sequence);
                Require(session.Data.Slice(0x4d1c,2).SequenceEqual(before.AsSpan(0x4d1c,2)) && session.Data.Slice(0x4eb2,4).SequenceEqual(before.AsSpan(0x4eb2,4)) && emitted==0,
                    "Phase Door consumed destination RNG before its first3854 returned.");
                result=session.AdvanceCast(id,15);
                Require(result.Casting is {Sequence:16,Appearing:true} && !session.Data.Slice(0x4d1c,2).SequenceEqual(before.AsSpan(0x4d1c,2)) &&
                    ItemStore.Word(session.Data,0x4c28)==handle && session.Data.Slice(0x3cfa,4).SequenceEqual(before.AsSpan(0x3cfa,4)) && emitted==0,
                    "Phase Door did not relocate between animations or leaked time/RNG listener output.");
                string advanced=System.Text.Json.JsonSerializer.Serialize(TurnStepDriver.ExportState(session));
                Require(session.AdvanceCast(id,15).Casting!.Sequence==16 && advanced==System.Text.Json.JsonSerializer.Serialize(TurnStepDriver.ExportState(session)),
                    "Repeated disappearance completion advanced the destination twice.");
                bool refused=false;Guid finalId=id;int finalSequence=31;
                try {for(int frame=16;result.Casting is {Phase:"animation"} pending&&frame<96;frame++){finalId=pending.Id;finalSequence=pending.Sequence;result=session.AdvanceCast(pending.Id,pending.Sequence);}}
                catch(NotSupportedException error) when(error.Message.Contains("1080:0332",StringComparison.Ordinal)){refused=true;}
                if(fail)Require(refused&&session.Data.SequenceEqual(before)&&session.NextHandle==next&&session.Snapshot().Casting is null&&emitted==0&&
                    caches==System.Text.Json.JsonSerializer.Serialize(session.StepCachePayloads)&&items.Records.Count==bytes.Count&&
                    bytes.All(p=>items.Records[p.Key].SequenceEqual(p.Value)&&ReferenceEquals(refs[p.Key],items.Records[p.Key])),
                    "Late Phase Door continuation failure did not restore command-start arrays/map/cache/RNG/casting.");
                else
                {
                    Require(!refused&&result.Casting is null&&!session.ItemRecords.ContainsKey(handle)&&ItemStore.Word(session.Data,0x4c28)==0&&emitted>0,
                        "Phase Door did not finish the ordered descriptors and consume once.");
                    advanced=System.Text.Json.JsonSerializer.Serialize(TurnStepDriver.ExportState(session));int draws=emitted;
                    _=session.AdvanceCast(finalId,finalSequence);
                    Require(advanced==System.Text.Json.JsonSerializer.Serialize(TurnStepDriver.ExportState(session))&&emitted==draws,
                        "Repeated final Phase Door frame advanced time or RNG.");
                }
            }
            finally {OriginalRandomRules.Trace=old;}
        }
    }
    static void CheckOrderedDetection(NeImage image)
    {
        foreach(ushort producer in new ushort[]{9,8,11,5,18,19,20,21,22})
        foreach(ushort tail in new ushort[]{0,5,4,25,143,144,0x8069,0x9069})
        foreach(ushort scheduledIndex in tail == 0x9069 ? new ushort[]{32,31,36} : new ushort[]{0})
        {
            bool fail=tail==0x9069 && scheduledIndex==36;
            bool scheduled=tail is 0x8069 or 0x9069;
            var session=new OpeningGameSession(image,[45,45,45,45],timeProvider:new Clock(),animationTimeProvider:new FrameClock());
            var items=(ItemStore)typeof(OpeningGameSession).GetField("items",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(session)!;
            uint random=0;byte[] item=ConsumableItemFactoryRules.Create(new(64,2,1,0),ItemDataRecovery.ReadBuilderSegment(image),session.Data.Slice(0x63a,432),ref random);
            Array.Resize(ref item,32);item[10]=0x22;
            ItemStore.Put(item,12,0x1069);ItemStore.Put(item,16,producer);ItemStore.Put(item,18,0xffff);ItemStore.Put(item,20,0x9876);
            ItemStore.Put(item,24,scheduled?(ushort)120:(ushort)0);ItemStore.Put(item,22,tail is 143 or 144 or 0x8069 or 0x9069?(ushort)(0x1000|tail):tail!=0?(ushort)0x1069:(ushort)0x1065);ItemStore.Put(item,26,tail==0x9069?scheduledIndex:tail is 143 or 144 or 0x8069?(ushort)0:tail);
            ushort handle=items.Allocate(item);Require(items.InsertPlayer(7,handle),"Detection hand setup failed.");
            byte[] definitions=image.Data(image.Segments[20]);byte trap=(byte)Enumerable.Range(0,256).First(i=>definitions[0x10f+i*4]==11);
            int width=ItemStore.Word(session.Data,0x480),height=ItemStore.Word(session.Data,0x482);
            session.Data[0xce2+((height-1)*64+width-1)*3]=trap;
            ItemStore.Put(session.Data,0xb6,1);_=session.EncodeApplicationSave();
            byte[] before=session.Data.ToArray();var refs=items.Records.ToDictionary(p=>p.Key,p=>p.Value);var bytes=refs.ToDictionary(p=>p.Key,p=>p.Value.ToArray());
            string caches=System.Text.Json.JsonSerializer.Serialize(session.StepCachePayloads);ushort next=session.NextHandle;
            int draws=0;var old=OriginalRandomRules.Trace;OriginalRandomRules.Trace=(_,_,_)=>draws++;
            try
            {
                OpeningSnapshot? result=null;bool refused=false;
                try
                {
                    result=session.UseSelection(7);
                    if(producer!=11)Require(result.Casting is {Phase:"animation"} && result.Casting.SpellIndex==(producer==9?9:producer==8?1:producer==5?5:0) && ItemStore.Word(session.Data,0x4c28)==handle && draws==0,
                        "Detection did not retain synchronous source ownership before callback return.");
                    else Require(tail==5 ? result.Casting is {Phase:"animation",SpellIndex:5} : tail==4 ? result.Casting is {Phase:"animation",SpellIndex:4} : tail==25 ? result.Casting is {Phase:"animation",SpellIndex:25} : result.Casting is null,"Levitation mode0 unexpectedly opened an animation.");
                    for(int frame=0;result.Casting is {Phase:"animation"} pending&&frame<64;frame++)result=session.AdvanceCast(pending.Id,pending.Sequence);
                }
                catch(NotSupportedException error) when(error.Message.Contains("1080:0332",StringComparison.Ordinal)){refused=true;}
                if(fail)Require(refused && session.Data.SequenceEqual(before) && session.NextHandle==next && draws==0 && session.Snapshot().Casting is null &&
                    items.Records.Count==bytes.Count && bytes.All(p=>items.Records[p.Key].SequenceEqual(p.Value)&&ReferenceEquals(items.Records[p.Key],refs[p.Key])) &&
                    caches==System.Text.Json.JsonSerializer.Serialize(session.StepCachePayloads),"Late detection refusal leaked map/RNG/source arrays/cache or presentation.");
                else Require(!refused&&result!.Casting is null&&!session.ItemRecords.ContainsKey(handle)&&(producer==9||producer==5||producer>=18||tail is 4 or 5 or 25?draws>0:draws==0)&&ItemStore.Word(session.Data,0x4c28)==0,
                    "Detection callback did not publish trap RNG and finish once.");
            }
            finally{OriginalRandomRules.Trace=old;}
        }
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
    static void CheckKindFiveCommandBoundary(NeImage image)
    {
        var session=new OpeningGameSession(image,[45,45,45,45],timeProvider:new Clock());
        var items=(ItemStore)typeof(OpeningGameSession).GetField("items",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(session)!;
        var levels=(LevelWorld)typeof(OpeningGameSession).GetField("levels",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(session)!;
        uint random=0;byte[] item=EffectItemFactoryRules.Create(new(6,10,5,8),ItemDataRecovery.ReadBuilderSegment(image),ref random);
        ushort handle=items.Allocate(item);Require(items.InsertPlayer(7,handle),"Command-boundary hand setup failed.");
        levels.Enter(1,0); levels.Enter(0,0); _ = session.EncodeApplicationSave();
        Require(((Dictionary<ushort,byte[]>)typeof(LevelWorld).GetField("cache",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(levels)!).ContainsKey(1),
            "Command-boundary test requires a real inactive cache payload.");
        ItemStore.Put(session.Data,0x32c,0x1234);
        byte[] before=session.Data.ToArray();var records=items.Records.ToDictionary(p=>p.Key,p=>p.Value.ToArray());
        ushort allocator=session.NextHandle;string caches=System.Text.Json.JsonSerializer.Serialize(session.StepCachePayloads);
        var previousTrace=OriginalRandomRules.Trace;int draws=0;OriginalRandomRules.Trace=(_,_,_)=>draws++;
        try
        {
            try {session.UseSelection(7);throw new InvalidDataException("Unrecovered item epilogue action was admitted.");}
            catch(NotSupportedException error){Require(error.Message.Contains("Queued action",StringComparison.Ordinal),"Late queue refusal did not name its operation.");}
        }
        finally {OriginalRandomRules.Trace=previousTrace;}
        Require(session.Data.SequenceEqual(before)&&items.Records.Count==records.Count&&records.All(p=>items.Record(p.Key).SequenceEqual(p.Value))&&
            session.NextHandle==allocator&&System.Text.Json.JsonSerializer.Serialize(session.StepCachePayloads)==caches&&
            session.Snapshot().Story is null&&!levels.IsItemCommandInput&&draws==0,"Late item epilogue refusal leaked state, RNG or deferral depth.");
        ItemStore.Put(session.Data,0x32c,0x39);ItemStore.Put(session.Data,0x32e,10);ItemStore.Put(session.Data,0x330,1);
        before=session.Data.ToArray();
        try {session.UseSelection(7);throw new InvalidDataException("Unrecovered repeat-control continuation was admitted.");}
        catch(NotSupportedException error){Require(error.Message.Contains("1058:0ff6",StringComparison.Ordinal),"Repeat refusal did not name its native operation.");}
        Require(session.Data.SequenceEqual(before)&&records.All(p=>items.Record(p.Key).SequenceEqual(p.Value))&&!levels.IsItemCommandInput&&session.Snapshot().Story is null,"Repeat-control refusal leaked the item command.");
        ItemStore.Put(session.Data,0x330,0);ItemStore.Put(session.Data,0x32e,0);
        ItemStore.Put(session.Data,0x32c,0);uint clock=ItemStore.Read32(session.Data,0x3cfa);
        Require(session.UseSelection(7).Clock==clock+50&&!levels.IsItemCommandInput,"Item epilogue retry repeated time or retained deferral.");
        before=session.Data.ToArray();
        try {session.MovePlayerInput(3);throw new InvalidDataException("Public movement bypassed the open story.");}
        catch(NotSupportedException error){Require(error.Message.Contains("story",StringComparison.Ordinal),"Public story lock changed.");}
        Require(session.Data.SequenceEqual(before),"Rejected public story input changed gameplay.");
        while(session.Snapshot().Story is not null)session.CloseStory();
        // A world-expiry level-up pauses the50 action. Its queued input must run
        // after choosing a spell, exactly once, while the modeless story is open.
        StartingSpellRecovery.ReadTable(image).AsSpan().CopyTo(session.Data.Slice(0x63a));
        for(int i=0;i<10;i++)ItemStore.Put(session.Data,0x81c+i*2,ushort.MaxValue);
        ItemStore.Put(session.Data,0x81a,0);ItemStore.Put(session.Data,0x4d04,1);ItemStore.Put32(session.Data,0x4d06,0);
        session.Data[0x4c56]=11;session.Data[0x4c57]=4;session.Data[0x4c58]=9;
        ItemStore.Put(session.Data,0x4de0,1);ItemStore.Put(session.Data,0x4de2,0x67);
        ItemStore.Put(item,12,0x10a6);ItemStore.Put(item,16,0);ItemStore.Put(item,18,1);ItemStore.Put(item,20,0);
        var start=session.Snapshot();
        const ushort action=0x39;
        ItemStore.Put(session.Data,0x32c,action);ItemStore.Put(session.Data,0x32e,10);
        if(Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is {Length:>0} storyOutput)
            File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(storyOutput))!,"story-owned-experience.sav"),session.EncodeApplicationSave());
        var pending=session.UseSelection(7);
        Require(pending.SpellChoice is not null&&pending.X==start.X&&pending.Y==start.Y&&ItemStore.Word(session.Data,0x32c)==action&&!levels.IsItemCommandInput,"Level-up pause prematurely dispatched the item epilogue.");
        var textWindows=pending.StoryWindows!;
        Require(textWindows.Length!=0&&!pending.StoryMainEnabled,"Pending XP lost its modeless text owner.");
        byte[] modalData=session.Data.ToArray();
        try {session.CloseStoryText(textWindows[0].Id,true);throw new InvalidDataException("Text input bypassed the owning spell-choice modal.");}
        catch(NotSupportedException){}
        Require(session.Data.SequenceEqual(modalData)&&ItemStore.Word(session.Data,0x32c)==action,"Rejected text input changed the pending choice or its queued caller.");
        var resumed=session.ChooseSpell(pending.SpellChoice!.Choices[0].Index);
        Require(resumed.StoryWindows!.SequenceEqual(textWindows)&&!resumed.StoryMainEnabled,"Choosing a spell closed or advanced its modeless text owner.");
        Require(resumed.SpellChoice is null&&ItemStore.Word(session.Data,0x32c)==0&&resumed.Clock==start.Clock+60&&ItemStore.Word(session.Data,0x32e)==0&&!levels.IsItemCommandInput,"Level-up resume did not finish the queued item input once.");
        byte[] complete=session.Data.ToArray();
        try {session.ChooseSpell(0);throw new InvalidDataException("Finished item continuation resumed twice.");}catch(ArgumentException){}
        Require(session.Data.SequenceEqual(complete),"Repeated spell choice changed a finished item command.");
    }

    static void CheckStoryDescriptorModalBoundary(NeImage image)
    {
        foreach (ushort effect in new ushort[] { 103, 105 })
        foreach (ushort parameter in effect == 103 ? new ushort[] { 0 } : new ushort[] { 10, 17 })
        {
            var session = new OpeningGameSession(image, [45,45,45,45], timeProvider:new Clock());
            var items = (ItemStore)typeof(OpeningGameSession).GetField("items", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
            uint random = 0;
            byte[] template = EffectItemFactoryRules.Create(new(6,10,5,8), ItemDataRecovery.ReadBuilderSegment(image), ref random);
            byte[] item = new byte[42]; template.AsSpan(0,12).CopyTo(item); item[10] = 0x33;
            ItemStore.Put(item,12,0x10a6); ItemStore.Put(item,18,1);
            ItemStore.Put(item,22,(ushort)(0x1000 | effect)); ItemStore.Put(item,26,parameter);
            ItemStore.Put(item,32,0x10a6); ItemStore.Put(item,38,1);
            ushort handle = items.Allocate(item); Require(items.InsertPlayer(7,handle), "Story/modal item setup failed.");
            uint clock = session.Snapshot().Clock;
            if (Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH") is { Length:>0 } output)
                File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(output))!, $"story-descriptor-modal-{(effect == 103 ? 103 : parameter)}.sav"), session.EncodeApplicationSave());
            var pending = session.UseSelection(7);
            Require(pending.StoryWindows is [{ Page:12, Remaining:3 }] && !pending.StoryMainEnabled &&
                pending.Clock == clock && ItemStore.Word(session.Data,0x4c28) == handle && ItemStore.Word(item,12) == 0x1091,
                "Story callback was not published before the following modal, or the item tail ran early.");
            var owner = pending.StoryWindows![0];
            string checkpoint = System.Text.Json.JsonSerializer.Serialize(TurnStepDriver.ExportState(session));
            try { session.CloseStoryText(owner.Id,true); throw new InvalidDataException("Story text bypassed its descriptor modal."); }
            catch (NotSupportedException) { }
            Require(checkpoint == System.Text.Json.JsonSerializer.Serialize(TurnStepDriver.ExportState(session)) &&
                session.Snapshot().StoryWindows!.Single() == owner, "Rejected text input changed the suspended item.");
            OpeningSnapshot finished;
            if (effect == 103)
            {
                Require(pending.SpellChoice is not null, "Immediate XP did not suspend for the original spell choice.");
                finished = session.ChooseSpell(pending.SpellChoice!.Choices[0].Index);
            }
            else
            {
                Require(pending.Casting is { Phase:"item-selection" }, "Following descriptor did not suspend for resource131.");
                finished = parameter == 10 ? session.SelectIdentifyItem(pending.Casting!.Id,null) : session.SelectRemoveCurseItem(pending.Casting!.Id,null);
            }
            Require(finished.SpellChoice is null && finished.Casting is null && finished.Clock == clock+50 &&
                finished.StoryWindows is [{Page:12,Remaining:3},{Page:12,Remaining:3}] && finished.StoryWindows[0] == owner &&
                !finished.StoryMainEnabled && ItemStore.Word(session.Data,0x4c28) == 0,
                "Modal return duplicated a story, lost its owner or failed the exactly-once item tail.");
        }
        var rollback = new OpeningGameSession(image, [45,45,45,45], timeProvider:new Clock());
        var store = (ItemStore)typeof(OpeningGameSession).GetField("items", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(rollback)!;
        uint state = 0;
        byte[] source = new byte[42]; EffectItemFactoryRules.Create(new(6,10,5,8), ItemDataRecovery.ReadBuilderSegment(image), ref state).AsSpan(0,12).CopyTo(source);
        source[10] = 0x33; ItemStore.Put(source,12,0x10a6); ItemStore.Put(source,18,1);
        ItemStore.Put(source,22,0x1067); ItemStore.Put(source,32,0x90a6); ItemStore.Put(source,38,1);
        ushort sourceHandle = store.Allocate(source); Require(store.InsertPlayer(7,sourceHandle), "Late story refusal setup failed.");
        string before = System.Text.Json.JsonSerializer.Serialize(TurnStepDriver.ExportState(rollback));
        var paused = rollback.UseSelection(7);
        Require(paused.StoryWindows!.Length == 1 && paused.SpellChoice is not null, "Late refusal did not reach its real modal boundary.");
        try { rollback.ChooseSpell(paused.SpellChoice!.Choices[0].Index); throw new InvalidDataException("Unknown descriptor after a modal was admitted."); }
        catch (NotSupportedException error) { Require(error.Message.Contains("1080:0332",StringComparison.Ordinal), "Late refusal named another operation."); }
        Require(System.Text.Json.JsonSerializer.Serialize(TurnStepDriver.ExportState(rollback)) == before &&
            rollback.Snapshot().StoryWindows!.Length == 0 && rollback.Snapshot().SpellChoice is null && ReferenceEquals(source,store.Record(sourceHandle)),
            "Late callback refusal leaked the earlier story, modal, source mutation or scheduler state.");
    }

    static void CheckKindFiveDefaultNoop(NeImage image)
    {
        var session = new OpeningGameSession(image,[45,45,45,45],timeProvider:new Clock());
        var items=(ItemStore)typeof(OpeningGameSession).GetField("items",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(session)!;
        uint random=0;byte[] item=EffectItemFactoryRules.Create(new(6,10,5,8),ItemDataRecovery.ReadBuilderSegment(image),ref random);
        item[8]|=0x20;ItemStore.Put(item,14,7);ItemStore.Put32(item,18,0);ItemStore.Put(item,22,0x13fe);
        ushort handle=items.Allocate(item);Require(items.InsertPlayer(7,handle),"Default-noop hand setup failed.");
        Require(session.UseSelection(7).Story?.Id==12&&ItemStore.Word(item,12)==0x1091&&ItemStore.Word(item,14)==3,
            "Original executed default no-op did not retain the preceding callback/one charge debit.");
    }

    static void CheckKindFiveAtomicity(NeImage image)
    {
        var session=new OpeningGameSession(image,[45,45,45,45],timeProvider:new Clock());
        var items=(ItemStore)typeof(OpeningGameSession).GetField("items",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(session)!;
        uint random=0;
        byte[] item=EffectItemFactoryRules.Create(new(6,10,5,8),ItemDataRecovery.ReadBuilderSegment(image),ref random);
        ushort handle=items.Allocate(item);Require(items.InsertPlayer(7,handle),"Kind5 test hand setup failed.");
        ItemStore.Put(item,12,(ushort)(ItemStore.Word(item,12)|0x4000));
        ItemStore.Put32(item,18,ItemStore.Read32(session.Data,0x3cfa)+1);
        byte[] before=session.Data.ToArray(),original=item.ToArray();
        Require(session.Snapshot().UseMenu!.Single(entry=>entry.Handle==handle).Enabled==false,"Future cooldown was enabled.");
        try {session.UseSelection(7);throw new InvalidDataException("Future cooldown selection was admitted.");}catch(ArgumentException){}
        Require(session.Data.SequenceEqual(before)&&item.SequenceEqual(original),"Future cooldown refusal changed state.");
        ItemStore.Put(item,12,0x10a6);ItemStore.Put32(item,18,0);
        item[8] |= 0x20; ItemStore.Put(item,14,7);
        // The first callback would rewrite the first descriptor; a later unknown
        // operation must not publish that mutation, a story or scheduler draws.
        ItemStore.Put(item,22,0x1069);
        // Preserve the SAME former105/1 input as a positive on an identical fresh session.
        var accepted=new OpeningGameSession(image,[45,45,45,45],timeProvider:new Clock());
        var acceptedItems=(ItemStore)typeof(OpeningGameSession).GetField("items",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(accepted)!;
        ushort acceptedHandle=acceptedItems.Allocate(item.ToArray());Require(acceptedHandle==handle&&acceptedItems.InsertPlayer(7,acceptedHandle),"Equivalent kind5 detection setup changed handles.");
        session.Data.CopyTo(accepted.Data);
        Require(UseRendered(accepted,7).Story?.Id==12&&ItemStore.Word(acceptedItems.Record(acceptedHandle),14)==3,
            "Original kind5→105/1 input did not complete its recovered detection callback.");
        ItemStore.Put(item,26,5);
        // Retain the former Shield refusal as a gameplay/source-lifecycle positive;
        // intermediate modeless-page/particle presentation remains ledgered as partial.
        var shield=new OpeningGameSession(image,[45,45,45,45],timeProvider:new Clock(),animationTimeProvider:new FrameClock());
        var shieldItems=(ItemStore)typeof(OpeningGameSession).GetField("items",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(shield)!;
        ushort shieldHandle=shieldItems.Allocate(item.ToArray());Require(shieldHandle==handle&&shieldItems.InsertPlayer(7,shieldHandle),"Equivalent kind5 Shield setup changed handles.");
        session.Data.CopyTo(shield.Data);
        ushort defense=ItemStore.Word(shield.Data,0x4d0e);
        Require(UseRendered(shield,7).Story?.Id==12&&ItemStore.Word(shieldItems.Record(shieldHandle),14)==3&&
            ItemStore.Word(shield.Data,0x4d0e)==unchecked((ushort)(defense+6)),"Former kind5 Shield input lost source/counter completion.");
        ItemStore.Put(item,26,4);
        var phase=new OpeningGameSession(image,[45,45,45,45],timeProvider:new Clock());
        var phaseItems=(ItemStore)typeof(OpeningGameSession).GetField("items",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(phase)!;
        ushort phaseHandle=phaseItems.Allocate(item.ToArray());Require(phaseHandle==handle&&phaseItems.InsertPlayer(7,phaseHandle),"Equivalent kind5 Phase Door setup changed handles.");
        session.Data.CopyTo(phase.Data);var oldPosition=(phase.Snapshot().X,phase.Snapshot().Y);
        Require(UseRendered(phase,7).Story?.Id==12&&(phase.Snapshot().X,phase.Snapshot().Y)!=oldPosition&&ItemStore.Word(phaseItems.Record(phaseHandle),14)==3,
            "Former kind5 Phase Door input lost source/relocation completion.");
        ItemStore.Put(item,26,25); // Preserve the former Teleport refusal as a completed kind5 continuation.
        var teleport=new OpeningGameSession(image,[45,45,45,45],timeProvider:new Clock());
        var teleportItems=(ItemStore)typeof(OpeningGameSession).GetField("items",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(teleport)!;
        ushort teleportHandle=teleportItems.Allocate(item.ToArray());Require(teleportHandle==handle&&teleportItems.InsertPlayer(7,teleportHandle),"Equivalent kind5 Teleport setup changed handles.");
        session.Data.CopyTo(teleport.Data);var teleportOrigin=(teleport.Snapshot().X,teleport.Snapshot().Y);
        Require(UseRendered(teleport,7).Story?.Id==12&&(teleport.Snapshot().X,teleport.Snapshot().Y)!=teleportOrigin&&ItemStore.Word(teleportItems.Record(teleportHandle),14)==3,
            "Former kind5 Teleport input lost source/relocation completion.");
        ItemStore.Put(item,22,0x108f);ItemStore.Put(item,26,0);
        var sleep=new OpeningGameSession(image,[45,45,45,45],timeProvider:new Clock());
        var sleepItems=(ItemStore)typeof(OpeningGameSession).GetField("items",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(sleep)!;
        ushort sleepHandle=sleepItems.Allocate(item.ToArray());Require(sleepHandle==handle&&sleepItems.InsertPlayer(7,sleepHandle),"Equivalent kind5 sleep setup changed handles.");
        session.Data.CopyTo(sleep.Data);
        Require(UseRendered(sleep,7).Story?.Id==12&&ItemStore.Word(sleepItems.Record(sleepHandle),14)==3,
            "Former kind5 sleep refusal did not finish its source and queued time.");
        ItemStore.Put(item,22,0x1090);
        var noOp=new OpeningGameSession(image,[45,45,45,45],timeProvider:new Clock());
        var noOpItems=(ItemStore)typeof(OpeningGameSession).GetField("items",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(noOp)!;
        ushort noOpHandle=noOpItems.Allocate(item.ToArray());Require(noOpHandle==handle&&noOpItems.InsertPlayer(7,noOpHandle),"Equivalent kind5 no-op setup changed handles.");
        session.Data.CopyTo(noOp.Data);
        Require(UseRendered(noOp,7).Story?.Id==12,"Native144 no-op did not finish its source story.");
        ItemStore.Put(item,22,0x9069);ItemStore.Put(item,24,120);
        var healing=new OpeningGameSession(image,[45,45,45,45],timeProvider:new Clock());
        var healingItems=(ItemStore)typeof(OpeningGameSession).GetField("items",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(healing)!;
        ushort healingHandle=healingItems.Allocate(item.ToArray());Require(healingHandle==handle&&healingItems.InsertPlayer(7,healingHandle),"Equivalent kind5 delayed-healing setup changed handles.");
        session.Data.CopyTo(healing.Data);
        Require(UseRendered(healing,7).Story?.Id==12&&ItemStore.Word(healing.Data,0x4e20)==105&&ItemStore.Word(healing.Data,0x4e22)==0&&
            ItemStore.Word(healingItems.Record(healingHandle),14)==3,"Kind5 delayed healing lost its source/queue completion.");
        ItemStore.Put(item,26,32);
        var traps=new OpeningGameSession(image,[45,45,45,45],timeProvider:new Clock());
        var trapItems=(ItemStore)typeof(OpeningGameSession).GetField("items",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(traps)!;
        ushort trapHandle=trapItems.Allocate(item.ToArray());Require(trapHandle==handle&&trapItems.InsertPlayer(7,trapHandle),"Equivalent kind5 delayed-trap setup changed handles.");
        session.Data.CopyTo(traps.Data);
        Require(UseRendered(traps,7).Story?.Id==12&&ItemStore.Word(trapItems.Record(trapHandle),14)==3,"Kind5 delayed traps lost its source/queue completion.");
        ItemStore.Put(item,26,31);
        var target=new OpeningGameSession(image,[45,45,45,45],timeProvider:new Clock());
        var targetItems=(ItemStore)typeof(OpeningGameSession).GetField("items",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(target)!;
        ushort targetHandle=targetItems.Allocate(item.ToArray());Require(targetHandle==handle&&targetItems.InsertPlayer(7,targetHandle),"Equivalent kind5 delayed-target setup changed handles.");
        session.Data.CopyTo(target.Data);
        Require(UseRendered(target,7).Story?.Id==12&&ItemStore.Word(targetItems.Record(targetHandle),14)==3,"Kind5 delayed target lost its source/queue completion.");
        ItemStore.Put(item,26,36); // Spell-table alias beyond the shipped table remains unrecovered.
        before=session.Data.ToArray();original=item.ToArray();
        try {session.UseSelection(7);throw new InvalidDataException("Late kind5 operation was admitted.");}catch(NotSupportedException error)
        {Require(error.Message.Contains("1080:0332",StringComparison.Ordinal),"Late refusal did not name its operation.");}
        Require(session.Data.SequenceEqual(before)&&item.SequenceEqual(original)&&session.Snapshot().Story is null,"Late refusal published state or story.");
        Require(ReferenceEquals(item,items.Record(handle)),"Rollback replaced the original item array.");
        ItemStore.Put(item,22,0); // ordinary retry on the same source record
        Require(session.UseSelection(7).Story?.Id==12&&ItemStore.Word(item,12)==0x1091&&ItemStore.Word(item,14)==3,"Retry lost the live item or repeated a failed charge continuation.");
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
