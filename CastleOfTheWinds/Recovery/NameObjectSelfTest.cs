using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class NameObjectSelfTest
{
    public static void Run(NeImage[] games)
    {
        var world = OpeningGameRecovery.Create(games[0], [45, 45, 45, 45]);
        var items = new ItemStore(world, games[0]);
        ushort handle = Enumerable.Range(0, 15).Select(slot => items.PlayerSlot(slot)).First(value => value != 0);
        ushort old = items.Allocate(System.Text.Encoding.Latin1.GetBytes("Old\0"));
        ItemStore.Put(items.Record(handle), 6, old);
        ushort next = items.NextHandle;
        bool freedBeforeAllocation = false;
        items.FreeObserver = freed => freedBeforeAllocation = freed == old && items.NextHandle == next;
        items.Rename(handle, "Old");
        Require(freedBeforeAllocation && !items.Records.ContainsKey(old) && ItemStore.Word(items.Record(handle), 6) != old,
            "Unchanged OK must free the original name before allocating its replacement.");
        items.FreeObserver = null;
        ushort firstName = ItemStore.Word(items.Record(handle), 6);
        Require((firstName & 255) != 0 && (firstName >> 8) != 0, "Name provenance test needs nonzero handle bytes.");
        ushort other = items.Allocate(new byte[22]);
        items.Rename(other, "Prefix" + (char)(firstName & 255) + (char)(firstName >> 8));
        var checkpoint = items.Checkpoint();
        items.Rename(other, "Temporary"); items.Restore(checkpoint);
        ushort mapHandle = items.ReserveHandle(); var mapObject = new byte[8];
        ItemStore.Put(mapObject, 6, firstName); items.RetainMapObject(mapHandle, mapObject);
        checkpoint = items.Checkpoint(); items.Free(mapHandle); items.Restore(checkpoint);
        items.Resize(mapHandle, 22);
        Require(items.HasSharedName(handle), "Resizing must discard the retained map-object provenance.");
        items.Restore(checkpoint);
        items.Rename(handle, "New");
        ushort sharedName = ItemStore.Word(items.Record(handle), 6);
        ushort alias = items.Allocate(new byte[22]); ItemStore.Put(items.Record(alias), 6, sharedName);
        try { items.Rename(handle, "Unsafe"); throw new InvalidOperationException("Shared name replacement was admitted."); }
        catch (NotSupportedException) { }
        Require(ItemStore.Word(items.Record(handle), 6) == sharedName && items.Records.ContainsKey(sharedName),
            "Shared name refusal changed the original allocation.");
        var title = ShopDataRecovery.ReadTitleIds(games[0]).Select(id => OriginalTextRecovery.Read(games[0], id))
            .Select(text => (Text: text, Bytes: System.Text.Encoding.Latin1.GetBytes(text)))
            .First(value => value.Bytes.Length >= 8 && (value.Bytes[6] & 1) == 0 &&
                (value.Bytes[6] | value.Bytes[7] << 8) > world.Player.Items.Keys.Max());
        ushort coincident = (ushort)(title.Bytes[6] | title.Bytes[7] << 8);
        var titled = new ItemStore(OpeningGameRecovery.Create(games[0], [45, 45, 45, 45]), games[0], coincident);
        ushort namedItem = Enumerable.Range(0, 15).Select(slot => titled.PlayerSlot(slot)).First(value => value != 0);
        ushort coincidentName = titled.AllocateText("Old");
        ItemStore.Put(titled.Record(namedItem), 6, coincidentName);
        ushort titleHandle = titled.AllocateText(title.Text);
        Require(ItemStore.Word(titled.Record(titleHandle), 6) == coincidentName, "Shop title did not exercise the alias collision.");
        titled.Rename(namedItem, "New");
        Require(!titled.Records.ContainsKey(coincidentName) && titled.Records.ContainsKey(titleHandle),
            "An unrelated shop title prevented an item rename.");
        var session = new OpeningGameSession(games[0], [45, 45, 45, 45], timeProvider: new OpeningCastingSelfTest.CastingClock());
        var before = session.Snapshot();
        ushort selected = before.Equipment.First(item => item.CanName).Handle;
        session.BeginNameObject(selected);
        Require(!session.Supports(1) && !session.Supports(9), "Naming dialog advertised movement or stairs.");
        byte[] pending = session.Data.ToArray();
        foreach (Action action in new Action[] { () => session.Move(1), () => session.EncodeApplicationSave(), () => session.ResolveNameObject("\u0100") })
        {
            try { action(); throw new InvalidOperationException("Pending naming accepted invalid command."); }
            catch (NotSupportedException) { }
            catch (ArgumentException) { }
            Require(session.Data.SequenceEqual(pending) && session.Snapshot().NameObject is not null, "Refusal changed pending naming state.");
        }
        var cancelled = session.ResolveNameObject(null);
        Require(cancelled.NameObject is null && cancelled.Clock == before.Clock,
            "Cancellation failed to close without spending time.");
        var gear = session.Snapshot().Equipment.First(item => item.CanName);
        var store = (ItemStore)typeof(OpeningGameSession).GetField("items", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(session)!;
        uint random = 123;
        ushort weapon = store.Allocate(CastleOfTheWinds.Game.WeaponFactoryRules.Create(new(64, 1, 6, 1), ItemDataRecovery.ReadBuilderSegment(games[0]), ref random));
        Require(store.Append(store.PlayerSlot(13), weapon, false), "Shared-name save test could not add a carried weapon.");
        session.BeginNameObject(gear.Handle);
        session.ResolveNameObject("Shared");
        ushort shared = ItemStore.Word(session.ItemRecords[gear.Handle], 6);
        ItemStore.Put(session.ItemRecords[weapon], 6, shared);
        session.BeginNameObject(gear.Handle);
        try { session.ResolveNameObject("Changed"); throw new InvalidOperationException("Shared rename was admitted."); }
        catch (NotSupportedException) { }
        session.ResolveNameObject(null);
        var reloaded = OpeningGameSession.RestoreApplicationSave(games[0], session.EncodeApplicationSave(), timeProvider: new OpeningCastingSelfTest.CastingClock());
        ushort first = reloaded.Snapshot().Equipment.Single(item => item.Slot == gear.Slot).Handle;
        ushort second = reloaded.Snapshot().Bag.Single(item => item.CanName).Handle;
        ushort firstShared = ItemStore.Word(reloaded.ItemRecords[first], 6), secondShared = ItemStore.Word(reloaded.ItemRecords[second], 6);
        Require(firstShared != 0 && secondShared != 0 && firstShared != secondShared &&
            reloaded.ItemRecords[firstShared].SequenceEqual(reloaded.ItemRecords[secondShared]), "Save reload did not restore independent copies of shared names.");
        reloaded.BeginNameObject(first);
        reloaded.ResolveNameObject("Changed");
        Require(ItemStore.Word(reloaded.ItemRecords[second], 6) == secondShared && reloaded.ItemRecords.ContainsKey(secondShared),
            "Renaming after save reload changed the other item name.");
        Console.WriteLine("PASS naming: free-before-allocation, atomic modal refusals and shared-name save recovery.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
