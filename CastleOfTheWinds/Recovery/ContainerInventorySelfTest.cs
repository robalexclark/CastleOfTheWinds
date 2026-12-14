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
        CheckGroundWindowSaveExit(image);
        Console.WriteLine("PASS public container navigation, ordinary extraction, special story and pending quantity cancellation.");
    }
    static void CheckGroundWindowSaveExit(NeImage image)
    {
        ItemStore Store(OpeningGameSession value) => (ItemStore)typeof(OpeningGameSession).GetField("items", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(value)!;
        LevelWorld Levels(OpeningGameSession value) => (LevelWorld)typeof(OpeningGameSession).GetField("levels", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(value)!;
        var session = new OpeningGameSession(image, [45, 45, 45, 45], timeProvider: new Clock());
        var levels = Levels(session); levels.Enter(1, 0); levels.Enter(0, 0); // Retain a genuine original area1 cache.
        var store = Store(session); uint random = 91; byte[] definitions = ItemDataRecovery.ReadBuilderSegment(image);
        ushort NewContainer() => store.Allocate(ContainerFactoryRules.CreateEmpty(new(64, 3, 16, 1), definitions, ref random));
        ushort bag = store.PlayerSlot(13), carried = NewContainer(), ground = NewContainer();
        ushort weapon = store.Allocate(WeaponFactoryRules.Create(new(64, 1, 6, 1), definitions, ref random));
        Require(store.Append(ground, weapon, false) && store.Append(bag, carried, false) && store.Append(bag, ground, false), "Ground save preparation failed.");
        session.Drop(ground); session.OpenContainer(carried); store.Record(ground)[8] |= 8;
        byte[] prepared = session.EncodeApplicationSave();
        string? path = Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH");
        if (!string.IsNullOrWhiteSpace(path)) File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, "container-ground-windows.sav"), prepared);
        session.OpenContainer(ground); Require(session.Snapshot().Story?.Id == 6, "Ground child skipped its first-open event."); session.CloseStory();
        var caches = (Dictionary<ushort, byte[]>)typeof(LevelWorld).GetField("cache", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(levels)!;
        byte[] retainedCache = caches[1]; caches.Remove(1);
        byte[] before = session.Data.ToArray(); var views = session.InventoryWindows.Views.ToArray();
        var records = store.Records.ToDictionary(pair => pair.Key, pair => (Original: pair.Value, Bytes: pair.Value.ToArray()));
        string cacheState = System.Text.Json.JsonSerializer.Serialize(session.StepCachePayloads);
        try { session.EncodeApplicationSave(); throw new InvalidDataException("Unresolved cache was admitted."); }
        catch (InvalidDataException error) when (error.Message.Contains("unresolved", StringComparison.Ordinal)) { }
        Require(session.Data.SequenceEqual(before) && session.InventoryWindows.Views.SequenceEqual(views) &&
            session.Snapshot().Container?.Handle == ground && session.Snapshot().Story is null &&
            System.Text.Json.JsonSerializer.Serialize(session.StepCachePayloads) == cacheState &&
            records.All(pair => ReferenceEquals(store.Record(pair.Key), pair.Value.Original) && store.Record(pair.Key).SequenceEqual(pair.Value.Bytes)),
            "Failed save did not restore ground/carried rows, IDs, original arrays, caches, story and RNG.");
        caches[1] = retainedCache; // Supply the missing original payload; same data/records/selection are retried.
        byte[] saved = session.EncodeApplicationSave();
        Require(session.Snapshot().Container is null && session.InventoryWindows.Views.Any(view => view.Owner == carried && !view.Ground) &&
            !session.InventoryWindows.Views.Any(view => view.Owner == ground && !view.Ground) && store.Contents(ground).Single() == weapon &&
            (store.Record(ground)[8] & 8) == 0 && session.Snapshot().Ground.Any(item => item.Handle == ground) &&
            session.Data.Slice(0x3cfa, 4).SequenceEqual(before.AsSpan(0x3cfa, 4)) && session.Data.Slice(0x4eb2, 4).SequenceEqual(before.AsSpan(0x4eb2, 4)),
            "Normal save exit picked up/freed ground items, lost a carried sibling or changed time/RNG/seen flag.");
        var restored = OpeningGameSession.RestoreApplicationSave(image, saved, timeProvider: new Clock());
        var restoredStore = Store(restored); ushort restoredGround = restored.Snapshot().Ground.Single(item => item.CanOpen).Handle;
        restored.OpenContainer(restoredGround); ushort restoredWeapon = restored.Snapshot().Container!.Items.Single().Handle;
        restored.TakeFromContainer(restoredWeapon);
        Require(restored.Snapshot().Container is null && restoredStore.Contents(restoredGround).Length == 0 && restored.Snapshot().Bag.Any(item => item.Handle == restoredWeapon),
            "Ground extraction did not exit its still-floor-owned child after the timed caller returned.");
        restored.OpenContainer(restoredGround); restored.Pickup();
        Require(restored.Snapshot().Container?.Handle == restoredGround && restored.InventoryWindows.Views.Any(view => !view.Ground && view.Owner == restoredGround) &&
            restored.Snapshot().Bag.Any(item => item.Handle == restoredGround), "Pickup did not retain the now-player-root window.");
        _ = restored.EncodeApplicationSave();
        var transition = OpeningGameSession.RestoreApplicationSave(image, saved, timeProvider: new Clock());
        ushort oldGround = transition.Snapshot().Ground.Single(item => item.CanOpen).Handle;
        transition.OpenContainer(oldGround); Levels(transition).Enter(1, 0);
        Require(!transition.InventoryWindows.Views.Any(view => !view.Ground && view.Owner == oldGround) && transition.Snapshot().Container is null,
            "Old-floor child window survived release of its owner records.");
        _ = transition.EncodeApplicationSave();
        var targeted = OpeningGameSession.RestoreApplicationSave(image, saved, timeProvider: new Clock());
        var targetStore = Store(targeted); ushort targetGround = targeted.Snapshot().Ground.Single(item => item.CanOpen).Handle;
        byte[] targetItem = ConsumableItemFactoryRules.Create(new(64, 2, 1, 0), definitions, targeted.Data.Slice(0x63a, 432), ref random);
        Array.Resize(ref targetItem, 22); targetItem[10] = 0x11;
        ItemStore.Put(targetItem, 12, 0x1069); ItemStore.Put(targetItem, 16, 3);
        ushort source = targetStore.Allocate(targetItem); Require(targetStore.InsertPlayer(7, source), "Ground target source could not be held.");
        targeted.OpenContainer(targetGround); uint targetClock = targeted.Snapshot().Clock, targetRandom = ItemStore.Read32(targeted.Data, 0x4eb2);
        var pending = targeted.UseSelection(7);
        Require(pending.Casting is { Phase: "target", SpellIndex: 3 } && ItemStore.Word(targeted.Data, 0x32a) != 0 && ItemStore.Word(targeted.Data, 0x32e) == 100 &&
            pending.Clock == targetClock && ItemStore.Read32(targeted.Data, 0x4eb2) == targetRandom && pending.Container is null &&
            !targeted.InventoryWindows.Views.Any(view => !view.Ground && view.Owner == targetGround) &&
            pending.Ground.Any(item => item.Handle == targetGround),
            "Deferred target setup did not exit its ground view before032a while retaining deferred time and items.");
        targeted.CancelTarget(pending.Casting!.Id);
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
        Require(restored.Snapshot().OtherContainers!.Select(pane => pane.Handle).SequenceEqual(new[] { restoredLeft, restoredChild }),
            "Inactive container panes did not follow restored window order.");
        restored.OpenContainer(restoredChild);
        Require(restored.InventoryWindows.Views.Count == 4 && restored.Snapshot().OtherContainers!.Last().Handle == restoredRight,
            "Focusing the nested pane duplicated a window or hid its sibling.");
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
        shop.Drop(handle);
        foreach (ushort retainedShop in new ushort[] { 0, 7 })
        {
            ItemStore.Put(shop.Data, 0x5ae, retainedShop);
            Require(shop.Data[0x4eb6] == 1 && !shop.Snapshot().Ground.Single(item => item.Handle == handle).CanOpen,
                "Native ground-container shop restriction was replaced with a phase-only capability.");
            byte[] refused = shop.Data.ToArray();
            try { shop.OpenContainer(handle); throw new InvalidDataException("Retained shop index admitted ground-container opening."); }
            catch (ArgumentException) { }
            Require(shop.Data.SequenceEqual(refused) && shop.Snapshot().Container is null, "Refused ground opening changed state.");
        }
        ItemStore.Put(shop.Data, 0x5ae, ushort.MaxValue);
        Require(shop.Snapshot().Ground.Single(item => item.Handle == handle).CanOpen && shop.OpenContainer(handle).Container?.Handle == handle,
            "Ordinary ground-container opening was lost with the stock capability correction.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
    sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(1993, 8, 7, 14, 22, 9, TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
