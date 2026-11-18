using System.Reflection;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class ContainerInventorySelfTest
{
    public static void Run(NeImage[] games)
    {
        var image = games[0];
        var session = new OpeningGameSession(image, [45, 45, 45, 45], timeProvider: new Clock());
        var store = (ItemStore)typeof(OpeningGameSession).GetField("items", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        byte[] definitions = ItemDataRecovery.ReadBuilderSegment(image); uint random = 123;
        ushort Container() => store.Allocate(ContainerFactoryRules.CreateEmpty(new(64, 3, 16, 1), definitions, ref random));
        ushort chest = Container(), nested = Container();
        ushort weapon = store.Allocate(WeaponFactoryRules.Create(new(64, 1, 6, 1), definitions, ref random));
        ushort bag = store.PlayerSlot(13);
        Require(store.Append(nested, weapon, false) && store.Append(chest, nested, false) && store.Append(bag, chest, false), "Prepared nested inventory could not be composed.");
        string? path = Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH");
        if (!string.IsNullOrWhiteSpace(path)) File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, "container-inventory.sav"), session.EncodeApplicationSave());
        uint beforeRandom = ItemStore.Read32(session.Data, 0x4eb2), clock = session.Snapshot().Clock;
        store.Record(chest)[8] |= 8;
        byte[] beforeHiddenOpen = session.Data.ToArray();
        try { session.OpenContainer(nested); throw new InvalidDataException("Deep container opening bypassed its parent."); }
        catch (ArgumentException) { }
        Require(session.Data.SequenceEqual(beforeHiddenOpen) && (store.Record(chest)[8] & 8) != 0 && session.Snapshot().Story is null && session.Snapshot().Container is null,
            "Rejected deep opening changed the parent event or navigation.");
        Require(session.OpenContainer(chest).Container is { Handle: var opened } && opened == chest, "Carried container did not open.");
        Require(session.Snapshot().Story?.Id == 6 && (store.Record(chest)[8] & 8) == 0, "Opening the visible parent skipped its story event.");
        int bagWindow = Enumerable.Range(0, ItemStore.Word(session.Data, 0x4cbc)).Single(index => ItemStore.Word(session.Data, 0x4b60 + index * 17 + 15) == bag);
        Require(ItemStore.Word(session.Data, 0x4914) == bagWindow, "New child creation incorrectly activated its own native row.");
        session.CloseStory();
        Require(session.OpenContainer(nested).Container?.ParentHandle == chest, "Nested container lost its parent.");
        Require(session.OpenContainer(nested).Container?.ParentHandle == chest, "Reusing an open container lost its parent.");
        Require(session.BackContainer().Container?.Handle == chest, "Back did not restore the parent container.");
        session.OpenContainer(nested);
        Require(session.Snapshot().Clock == clock && ItemStore.Read32(session.Data, 0x4eb2) == beforeRandom, "Browsing changed time or RNG.");
        int sourceWindow = Enumerable.Range(0, ItemStore.Word(session.Data, 0x4cbc)).Single(index => ItemStore.Word(session.Data, 0x4b60 + index * 17 + 15) == nested);
        Require(!session.Snapshot().Bag.Any(item => item.Handle == weapon), "Nested weapon leaked into the direct bag view.");
        var taken = session.TakeFromContainer(weapon);
        Require(taken.Bag.Any(item => item.Handle == weapon) && !store.Contents(nested).Contains(weapon) && taken.Clock == clock + 100,
            "Container extraction did not transfer ownership and charge100.");
        Require(ItemStore.Word(session.Data, 0x4b60 + sourceWindow * 17 + 13) == ushort.MaxValue,
            "Empty source view retained a selected row after its pre-time transfer tail.");
        Require(session.CloseContainer().Container is null, "Container did not close.");
        ushort remote = Container();
        try { session.OpenContainer(remote); throw new InvalidDataException("Unowned container was exposed."); }
        catch (ArgumentException) { }
        store.Record(chest)[8] |= 8;
        var reused = session.OpenContainer(chest);
        Require(reused.Story is null && (store.Record(chest)[8] & 8) != 0,
            "Existing-owner activation reissued a native child-creation story event.");
        session.CloseContainer();
        var special = session.OpenContainer(chest);
        Require(special.Story?.Id == 6 && session.Data[0x4d34] == 1 && (store.Record(chest)[8] & 8) == 0, "Special container did not open story page6.");
        Require(session.CloseStory().Story is null, "Container story page did not close.");
        Require(session.Snapshot().Container?.Handle == chest, "Story closure lost the open container.");
        store.Remove(bag, weapon); Require(store.Append(chest, weapon, false), "Quantity preparation failed.");
        ushort quantity = store.Allocate(QuantityItemRules.Create(1, 7));
        Require(store.Append(chest, quantity, false), "Quantity item could not be placed in its container.");
        byte[] savedRecord = store.Record(chest).ToArray(); uint quantityClock = session.Snapshot().Clock;
        var pending = session.TakeFromContainer(quantity);
        Require(pending.QuantitySelection is { Maximum: 7 } && store.Record(chest).SequenceEqual(savedRecord) &&
            pending.Clock == quantityClock && pending.Container?.Handle == chest, "Quantity entry moved its item or lost the open view.");
        var cancelled = session.ResolveQuantitySelection(null);
        Require(cancelled.QuantitySelection is null && store.Record(chest).SequenceEqual(savedRecord) && cancelled.Clock == quantityClock,
            "Quantity Cancel changed ownership or time.");
        store.Remove(chest, quantity); store.FreeInventory(quantity);
        ItemStore.Put32(store.Record(bag), 20, 0); ItemStore.Put32(store.Record(bag), 24, 0);
        uint failedClock = session.Snapshot().Clock;
        session.TakeFromContainer(nested);
        Require(store.Contents(chest).SequenceEqual(new[] { weapon, nested }) && session.Snapshot().Clock == failedClock + 100,
            "Failed variable-container transfer did not restore at the end and charge100.");
        CheckMerchantContainerCapabilities(image);
        CheckSavedSiblingWindows(image);
        CheckRestoredTransferRows(image);
        CheckNinthWindow(image);
        Console.WriteLine("PASS public container navigation, ordinary extraction, special story and pending quantity cancellation.");
    }
    static void CheckNinthWindow(NeImage image)
    {
        var session = new OpeningGameSession(image, [45, 45, 45, 45], timeProvider: new Clock());
        var store = (ItemStore)typeof(OpeningGameSession).GetField("items", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        uint random = 81; ushort bag = store.PlayerSlot(13);
        ushort child = store.Allocate(ContainerFactoryRules.CreateEmpty(new(64, 3, 16, 1), ItemDataRecovery.ReadBuilderSegment(image), ref random));
        Require(store.Append(bag, child, false), "Ninth-window child preparation failed.");
        // Original format permits duplicate sibling owners; the requested child is not open.
        typeof(OpeningGameSession).GetMethod("RestoreInventoryWindows", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(session,
            [new NativeInventoryWindows(640, 400, Enumerable.Range(0, 8).Select(_ => new NativeInventoryWindow(0, 0, 80, 80, bag, false)).ToArray())]);
        store.Record(child)[8] |= 8;
        // Actual mouse caller begins with the source row and slot selected.
        ItemStore.Put(session.Data, 0x4914, 0);
        ItemStore.Put(session.Data, 0x4b60 + 13, checked((ushort)Array.IndexOf(store.Contents(bag), child)));
        byte[] data = session.Data.ToArray(); var views = session.InventoryWindows;
        var result = session.OpenContainer(child);
        Require(result.Message == OriginalTextRecovery.Read(image, 0x404) && result.Story is null &&
            session.Data.SequenceEqual(data) && session.InventoryWindows.Views.SequenceEqual(views.Views) && (store.Record(child)[8] & 8) != 0,
            "Ninth open changed native rows, time/RNG or first-open event instead of its original404 warning.");
        Require(session.OpenContainer(bag).Container?.Handle == bag && session.InventoryWindows.Views.Count == 8,
            "Existing-owner activation incorrectly used the ninth-window capacity warning.");
    }
    static void CheckRestoredTransferRows(NeImage image)
    {
        var session = new OpeningGameSession(image, [45, 45, 45, 45], timeProvider: new Clock());
        ItemStore Store(OpeningGameSession value) => (ItemStore)typeof(OpeningGameSession).GetField("items", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(value)!;
        var store = Store(session); uint random = 73; byte[] definitions = ItemDataRecovery.ReadBuilderSegment(image);
        ushort bag = store.PlayerSlot(13), chest = store.Allocate(ContainerFactoryRules.CreateEmpty(new(64, 3, 16, 1), definitions, ref random));
        foreach (ushort item in store.Contents(bag).Where(handle => handle != 0).ToArray())
        { store.Remove(bag, item); Require(store.Append(chest, item, false), "Restored transfer setup did not fit."); }
        Require(store.InsertPlayer(7, chest), "Restored transfer container could not be held.");
        ushort weapon = store.Allocate(WeaponFactoryRules.Create(new(64, 1, 6, 1), definitions, ref random));
        Require(store.Append(bag, weapon, false), "Restored transfer item could not be inserted.");
        typeof(OpeningGameSession).GetMethod("RestoreInventoryWindows", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(session,
            [new NativeInventoryWindows(640, 400, [new(0, 0, 320, 200, bag, false), new(320, 0, 320, 200, 0, true), new(0, 200, 640, 200, chest, false)])]);
        byte[] transferSave = session.EncodeApplicationSave();
        string? preparedPath = Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH");
        if (!string.IsNullOrWhiteSpace(preparedPath)) File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(preparedPath))!, "container-window-transfers.sav"), transferSave);
        session = OpeningGameSession.RestoreApplicationSave(image, transferSave, timeProvider: new Clock());
        store = Store(session); bag = store.PlayerSlot(13); chest = store.PlayerSlot(7); weapon = store.Contents(bag).Single();
        uint clock = session.Snapshot().Clock;
        session.TransferItem(weapon, "hand"); // Held-container icon destination; source bag becomes empty.
        Require(ItemStore.Word(session.Data, 0x4b60 + 13) == ushort.MaxValue && store.Contents(bag).Length == 0 && session.Snapshot().Clock == clock + 100,
            "Restored transfer left an empty source selected or changed icon time.");
        session.OpenContainer(chest); session.TakeFromContainer(weapon);
        Require(store.Contents(bag).Single() == weapon, "Restored held-container extraction lost its item.");
        clock = session.Snapshot().Clock; session.Drop(weapon);
        Require(ItemStore.Word(session.Data, 0x4b60 + 13) == ushort.MaxValue && ItemStore.Word(session.Data, 0x4b60 + 17 + 13) == 0 &&
            ItemStore.Word(session.Data, 0x4b60 + 17 + 15) == 0 && session.Snapshot().Ground.Any(item => item.Handle == weapon) && session.Snapshot().Clock == clock + 100,
            "Restored drop did not preserve pre-time source clamp and phase1 ground selection.");
    }
    static void CheckSavedSiblingWindows(NeImage image)
    {
        var session = new OpeningGameSession(image, [45, 45, 45, 45], timeProvider: new Clock());
        ItemStore Store(OpeningGameSession value) => (ItemStore)typeof(OpeningGameSession).GetField("items", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(value)!;
        var store = Store(session); uint random = 42;
        byte[] definitions = ItemDataRecovery.ReadBuilderSegment(image);
        ushort NewContainer() => store.Allocate(ContainerFactoryRules.CreateEmpty(new(64, 3, 16, 1), definitions, ref random));
        ushort bag = store.PlayerSlot(13), left = NewContainer(), child = NewContainer(), right = NewContainer();
        ushort groundItem = store.Allocate(WeaponFactoryRules.Create(new(64, 1, 6, 1), definitions, ref random));
        Require(store.Append(bag, groundItem, false), "Ground window item preparation failed.");
        session.Drop(groundItem);
        Require(store.Append(left, child, false) && store.Append(bag, left, false) && store.Append(bag, right, false), "Sibling save preparation failed.");
        typeof(OpeningGameSession).GetMethod("RestoreInventoryWindows", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(session,
            [new NativeInventoryWindows(640, 400, [new(0, 0, 320, 200, left, false), new(320, 0, 320, 200, child, false), new(0, 200, 640, 200, right, false), new(0, 0, 80, 80, 0, true)])]);
        byte[] save = session.EncodeApplicationSave();
        string? path = Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH");
        if (!string.IsNullOrWhiteSpace(path)) File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, "container-windows.sav"), save);
        var restored = OpeningGameSession.RestoreApplicationSave(image, save, timeProvider: new Clock());
        var restoredStore = Store(restored);
        ushort restoredBag = restoredStore.PlayerSlot(13);
        ushort restoredLeft = restoredStore.Contents(restoredBag)[^2], restoredRight = restoredStore.Contents(restoredBag)[^1];
        ushort restoredChild = restoredStore.Contents(restoredLeft).Single();
        Require(restored.Snapshot().Ground.Length != 0 && restored.Data[0x4eb6] == 1 &&
            ItemStore.Word(restored.Data, 0x4b60 + 3 * 17 + 15) == 0 && ItemStore.Word(restored.Data, 0x4b60 + 3 * 17 + 13) == 0,
            "Populated ground reconstruction did not preserve native refresh-then-exit owner/selection.");
        Require(restored.InventoryWindows.Views.Count == 4 && restored.InventoryWindows.Views[1].Owner == restoredChild && restored.InventoryWindows.Views[3].Ground,
            "Restored sibling identities or symbolic ground window were lost.");
        Require(restored.Snapshot().Container is { Handle: var active, ParentHandle: var parent } && active == restoredRight && parent == restoredBag,
            "Sibling windows were interpreted as a navigation stack.");
        ushort[] identities = Enumerable.Range(0, 4).Select(index => ItemStore.Word(restored.Data, 0x4b60 + index * 17)).ToArray();
        restored.OpenContainer(restoredLeft); restored.OpenContainer(restoredChild);
        Require(restored.Snapshot().Container?.ParentHandle == restoredLeft, "Restored child lost its actual parent.");
        restored.CloseContainer();
        Require(restored.InventoryWindows.Views.Count == 3 && ItemStore.Word(restored.Data, 0x4b60 + 17) == identities[2] &&
            restored.InventoryWindows.Views[1].Owner == restoredRight && ItemStore.Word(restored.Data, 0x4914) == 0,
            "Closing one sibling changed another window identity or native focused-close index.");
        // A failed public operation must preserve both presentation descriptors and native logical rows.
        byte[] before = restored.Data.ToArray(); var windows = restored.InventoryWindows;
        try { restored.OpenContainer(0); throw new InvalidDataException("Invalid container was admitted."); } catch (ArgumentException) { }
        Require(restored.Data.SequenceEqual(before) && restored.InventoryWindows.Views.SequenceEqual(windows.Views), "Rejected opening changed restored windows.");
        // Logical HWND identity wraps without using0 or colliding with a live sibling.
        typeof(OpeningGameSession).GetField("nextInventoryWindowId", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(restored, ushort.MaxValue);
        ushort extra = restoredStore.Allocate(ContainerFactoryRules.CreateEmpty(new(64, 3, 16, 1), definitions, ref random));
        Require(restoredStore.Append(restoredBag, extra, false), "Window identity wrap preparation failed.");
        restored.OpenContainer(extra);
        Require(ItemStore.Word(restored.Data, 0x4b60 + 3 * 17) == ushort.MaxValue, "Last nonzero logical identity was not allocated.");
        restored.CloseContainer(); restored.OpenContainer(extra);
        ushort wrapped = ItemStore.Word(restored.Data, 0x4b60 + 3 * 17);
        Require(wrapped != 0 && !new[] { identities[0], identities[2], identities[3] }.Contains(wrapped), "Logical identity wrap collided with a retained sibling.");
        restored.CloseContainer();
        // Inventory reordering changes the serialized path, not the live view identity or geometry.
        restoredStore.Remove(restoredBag, restoredLeft); Require(restoredStore.Append(restoredBag, restoredLeft, false), "Reorder failed.");
        var reordered = OpeningGameSession.RestoreApplicationSave(image, restored.EncodeApplicationSave(), timeProvider: new Clock());
        Require(reordered.InventoryWindows.Views.Count == 3 && reordered.InventoryWindows.Views[0].Width == 320 &&
            reordered.InventoryWindows.Views[1].Width == 640, "Reordered ownership did not round-trip retained sibling geometry.");
    }
    static void CheckMerchantContainerCapabilities(NeImage image)
    {
        var shop = new OpeningGameSession(image, [45, 45, 45, 45], timeProvider: new Clock());
        shop.MovePlayerInput(3); shop.MovePlayerInput(3);
        var snapshot = shop.MovePlayerInput(4);
        var store = (ItemStore)typeof(OpeningGameSession).GetField("items", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(shop)!;
        var containers = snapshot.Merchant!.Stock.Where(item => (store.Record(item.Handle)[9] & 128) != 0).ToArray();
        Require(containers.Length != 0 && snapshot.Ground.Where(item => containers.Any(stock => stock.Handle == item.Handle)).All(item => !item.CanOpen),
            "Merchant-owned containers advertise an inaccessible Open action.");
        ushort handle = containers.OrderBy(item => item.Price).First().Handle;
        byte[] before = shop.Data.ToArray();
        try { shop.OpenContainer(handle); throw new InvalidDataException("Unpurchased stock container opened."); }
        catch (ArgumentException) { }
        Require(shop.Data.SequenceEqual(before), "Rejected stock opening changed gameplay state.");
        shop.Buy(handle);
        var purchased = shop.ResolvePurchase(true);
        Require(purchased.Bag.Single(item => item.Handle == handle).CanOpen && shop.OpenContainer(handle).Container?.Handle == handle,
            "Purchasing a stock container did not enable ordinary carried-container opening.");
        shop.CloseContainer(); shop.CloseMerchant(); shop.MovePlayerInput(7);
        Require(shop.Drop(handle).Ground.Single(item => item.Handle == handle).CanOpen && shop.OpenContainer(handle).Container?.Handle == handle,
            "Ordinary ground-container opening was lost with the stock capability correction.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
    sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(1993, 8, 7, 14, 22, 9, TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
