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
        session.CloseStory();
        Require(session.OpenContainer(nested).Container?.ParentHandle == chest, "Nested container lost its parent.");
        Require(session.OpenContainer(nested).Container?.ParentHandle == chest, "Reusing an open container lost its parent.");
        Require(session.BackContainer().Container?.Handle == chest, "Back did not restore the parent container.");
        session.OpenContainer(nested);
        Require(session.Snapshot().Clock == clock && ItemStore.Read32(session.Data, 0x4eb2) == beforeRandom, "Browsing changed time or RNG.");
        Require(!session.Snapshot().Bag.Any(item => item.Handle == weapon), "Nested weapon leaked into the direct bag view.");
        var taken = session.TakeFromContainer(weapon);
        Require(taken.Bag.Any(item => item.Handle == weapon) && !store.Contents(nested).Contains(weapon) && taken.Clock == clock + 100,
            "Container extraction did not transfer ownership and charge100.");
        Require(session.CloseContainer().Container is null, "Container did not close.");
        ushort remote = Container();
        try { session.OpenContainer(remote); throw new InvalidDataException("Unowned container was exposed."); }
        catch (ArgumentException) { }
        store.Record(chest)[8] |= 8;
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
        Console.WriteLine("PASS public container navigation, ordinary extraction, special story and pending quantity cancellation.");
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
