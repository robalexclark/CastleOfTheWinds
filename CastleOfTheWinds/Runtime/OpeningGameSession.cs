using System.Buffers.Binary;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

public sealed record SpellOptionView(int Index, string Name);
public sealed record SpellChoiceView(ushort Level, SpellOptionView[] Choices);
public sealed record StoryView(ushort Id, string Text);
public sealed record SpellView(int Index, string Name, int ManaCost);
public sealed record ItemView(ushort Handle, string Name, uint Price, bool CanEquip = false, bool CanSell = false);
public sealed record GearView(ushort Slot, string Label, ushort Handle, string Name, bool CanRemove);
public sealed record MerchantView(ushort Type, string Name, ItemView[] Stock);

public sealed record OpeningSnapshot(short X, short Y, short Health, short MaximumHealth, short Mana, short MaximumMana,
    ushort Level, uint Clock, int[] Calendar, int[] Attributes, bool Female, string Message, uint Wallet, uint Bank, MerchantView? Merchant, ItemView[] Bag, SpellView[] Spells, GearView[] Equipment, ushort Area, StoryView? Story, SpellChoiceView? SpellChoice, string? DeathReason, ItemView[] Ground);

public sealed class OpeningGameSession
{
    readonly LevelWorld levels;
    readonly LiveSceneGraphics liveGraphics;
    RecoveredOpeningGame world => levels.World;
    readonly byte[] definitions, categories, markers;
    readonly bool female;
    readonly NeImage image;
    readonly ItemStore items;
    readonly byte[] itemDefinitions;
    readonly ushort[] titleIds;
    readonly object gate = new();
    StoryView? story;
    void RequireInput()
    {
        if (world.Player.Data[0x4eb6] == 4) throw new NotSupportedException("This character has died.");
        if (story is not null) throw new NotSupportedException("Close the story window before continuing.");
        if (levels.HasSpellChoice) throw new NotSupportedException("Choose a spell before continuing.");
    }
    internal ReadOnlySpan<byte> Data => world.Player.Data;
    internal IReadOnlyDictionary<ushort, byte[]> ItemRecords => items.Records;
    internal ReadOnlySpan<byte> MapObject(byte index) => world.MapObjects[index];
    Span<byte> Map => world.Player.Data.AsSpan(0xce2, world.Height * 64 * 3);
    MapPosition Position => new(world.Player.Data[0x4d1d], world.Player.Data[0x4d1c]);
    ushort Word(int offset) => BinaryPrimitives.ReadUInt16LittleEndian(Data[offset..]);

    public OpeningGameSession(NeImage image, byte[] attributes, bool female = false, int startingSpell = 0, uint randomSeed = 0)
    {
        if ((uint)startingSpell >= 6) throw new ArgumentOutOfRangeException(nameof(startingSpell));
        this.image = image;
        var initial = OpeningGameRecovery.Create(image, attributes); this.female = female;
        items = new(initial, image); levels = new(initial, items, image); liveGraphics = new(image); items.CreditAdmittedQuantity(0, 1500);
        ItemStore.Put32(world.Player.Data, 0x4eb2, randomSeed);
        itemDefinitions = ItemDataRecovery.ReadBuilderSegment(image); titleIds = ShopDataRecovery.ReadTitleIds(image);
        var learned = StartingSpellRecovery.ReadLearnedSlots(image);
        StartingSpellRules.Learn(world.Player.Data.AsSpan(0x63a, 432), learned, startingSpell, Word(0x4d04));
        for (int i = 0; i < learned.Length; i++) BinaryPrimitives.WriteInt16LittleEndian(world.Player.Data.AsSpan(0x81c + i * 2), learned[i]);
        world.Player.Data[0x4d22] = female ? (byte)1 : (byte)0;
        world.Player.Data[0x4eb6] = 1;
        var graphics = image.Data(image.Segments[20]);
        definitions = Enumerable.Range(0, 256).Select(i => graphics[0x10e + i * 4]).ToArray();
        categories = Enumerable.Range(0, 256).Select(i => graphics[0x10f + i * 4]).ToArray();
        markers = Enumerable.Range(0, 256).Select(i => graphics[0x10d + i * 4]).ToArray();
        if (Word(0x3d88) != 0 || Word(0x4eba) != 0 || Word(0x504) != 0 || Word(0x506) != 0)
            throw new InvalidDataException("Opening session requires its recovered empty entity/effect state.");
    }

    bool TryConnection(MapPosition position, out ushort destination, out ushort entry)
    {
        for (int i = 0; i < 6; i++)
        {
            int offset = 0x3d86 + Word(0x96) * 36 + 12 + i * 4;
            if (Data[offset] == position.Y && Data[offset + 1] == position.X)
            { destination = Data[offset + 2]; entry = Data[offset + 3]; return true; }
        }
        destination = entry = 0; return false;
    }
    public bool Supports(ushort action)
    {
        if (story is not null || levels.HasSpellChoice || world.Player.Data[0x4eb6] == 4 || action is < 1 or > 8) return false;
        var target = MovementRules.GetBoundedDestination(action, Position, world.Width, world.Height, 0)!.Value.Position;
        int offset = (target.Y * 64 + target.X) * 3;
        byte index = Map[offset + 2];
        if (index != 0 && BinaryPrimitives.ReadUInt16LittleEndian(world.MapObjects[index]) != 0)
            return items.Record(BinaryPrimitives.ReadUInt16LittleEndian(world.MapObjects[index]))[1] is 6 or 7 or 51;
        if ((Map[offset + 1] & 1) == 0) return true;
        if (index != 0 && world.MapObjects[index][5] >> 2 == 7)
            return TryConnection(target, out ushort destination, out ushort entry) && levels.CanEnter(destination, entry);
        if (index != 0 && world.MapObjects[index][5] >> 2 == 9 && Word(0x96) == 1 && ItemStore.Word(world.MapObjects[index], 6) == 1) return true;
        // shortcut: other merchants and campaign events need their complete item/interaction paths.
        return categories[Map[offset]] != 11 && index != 0 && (world.MapObjects[index][5] >> 2 == 3 ||
            world.MapObjects[index][5] >> 2 is 8 or 13 or 14);
    }

    public OpeningSnapshot Move(ushort action)
    {
        lock (gate)
        {
            RequireInput();
            if (action is < 1 or > 8) throw new ArgumentOutOfRangeException(nameof(action));
            if (Word(0x5ae) != 0xffff) throw new NotSupportedException("Close the merchant before moving.");
            if (!Supports(action)) throw new NotSupportedException("This tile's story, shop, trap or encounter interaction is still being reconstructed.");
            levels.ClearMessages();
            var origin = Position;
            var target = MovementRules.GetBoundedDestination(action, origin, world.Width, world.Height, 0)!.Value.Position;
            int offset = (target.Y * 64 + target.X) * 3; byte index = Map[offset + 2];
            byte[]? obj = index == 0 ? null : world.MapObjects[index];
            var plan = PlayerStepRules.Evaluate(action, origin, world.Width, world.Height, Map[offset], Map[offset + 1], index,
                obj is null ? null : BinaryPrimitives.ReadUInt16LittleEndian(obj), obj is null ? null : BinaryPrimitives.ReadUInt16LittleEndian(obj.AsSpan(2)),
                Map[(origin.Y * 64 + origin.X) * 3 + 1], 0, Word(0x332), Word(0xb2), definitions, categories, Data.Slice(0x4037, 256));
            if (plan.Route == PlayerStepRoute.Encounter) { levels.BumpAndAdvance(index); return SnapshotCore(""); }
            var movement = PlayerMovementRules.Complete(plan, origin, action, Word(0x4d18), Word(0x4d16), Word(0x4d14));
            Map[offset] = plan.Terrain;
            if (movement.Previous is MapPosition previous)
            {
                world.Player.Data[0x4d1c] = (byte)movement.Current.Y; world.Player.Data[0x4d1d] = (byte)movement.Current.X;
                world.Player.Data[0x4d1e] = (byte)previous.Y; world.Player.Data[0x4d1f] = (byte)previous.X;
            }
            string message = plan.Route == PlayerStepRoute.Stopped ? "That way is blocked." : "";
            foreach (var request in movement.Requests)
            {
                if (request.Kind == MovementRequestKind.RevealRoom) RoomRevealRules.Reveal(Map, world.Width, world.Height, movement.Current, markers, definitions);
                else if (request.Kind == MovementRequestKind.MarkNearby) VisibilityRules.MarkNearby(Map, world.Width, world.Height, movement.Current, Word(0x4d20));
                else if (request.Kind == MovementRequestKind.TileEvent)
                {
                    BinaryPrimitives.WriteUInt16LittleEndian(world.Player.Data.AsSpan(0x330), 0);
                    if (obj![5] >> 2 == 3) EnterMerchant(obj);
                    else if (obj[5] >> 2 == 7)
                    {
                        if (!TryConnection(target, out ushort destination, out ushort entry)) throw new InvalidDataException("Unresolved area connection.");
                        levels.Enter(destination, entry);
                    }
                    else if (obj[5] >> 2 == 9)
                    {
                        string text = StoryTextRecovery.Read(image, ItemStore.Word(obj, 6), female);
                        ushort id = StoryEventRules.Begin(obj, Map.Slice(offset, 3), world.Player.Data.AsSpan(0x4d2e, 16));
                        story = new(id, text);
                        if (levels.RemoveIfEmpty(index)) Map[offset + 2] = 0;
                    }
                    else if (MapMessageRules.Visit(obj) is ushort text) message = OriginalTextRecovery.Read(image, text);
                }
                else if (request.Kind == MovementRequestKind.Schedule) Advance(request.First);
            }
            if (Word(0x5ae) != 0xffff) { world.Player.Data[0x4eb6] = 2; }
            return SnapshotCore(message);
        }
    }

    void Advance(ushort elapsed) { levels.ClearMessages(); levels.AdvanceTurns(elapsed); }
    public RecoveredSceneGraphics Scene()
    {
        lock (gate) return Word(0x96) switch
        {
            0 => SceneGraphicsRecovery.Read(image),
            1 => SceneGraphicsRecovery.ReadFirstArea(image),
            _ => liveGraphics.Read(world, items)
        };
    }
    void EnterMerchant(byte[] mapObject)
    {
        uint random = ItemStore.Read32(Data, 0x4eb2);
        ushort Create(ShopItemRequest request) => items.Allocate(PlainItemFactoryRules.Create(request, itemDefinitions, ref random));
        ushort CreateStock(ushort shop) => ShopStockRules.Create(shop, Word(0x96), ShopDataRecovery.ReadCounts(image, shop), ShopDataRecovery.ReadFixedItems(image),
            ref random, items.CreateContainer, Create, handle => items.Record(handle)[9] |= 1, (container, item) => items.Append(container, item));
        void Restock(ushort shop)
        {
            ushort container = Word(0x52e + shop * 14); var stock = items.Contents(container).ToList();
            ShopStockRules.Restock(shop, Word(0x96), ItemStore.Read32(Data, 0x3cfa), ItemStore.Read32(Data, 0x524 + shop * 14), container, stock, ShopDataRecovery.ReadCounts(image, shop),
                ref random, Create, handle => items.Record(handle)[9] |= 1,
                (destination, item) => { if (!items.Append(destination, item)) return false; stock.Add(item); return true; },
                handle => { items.Remove(container, handle); items.Free(handle); });
        }
        ShopEntryRules.Enter(0, world.Player.Data, mapObject, titleIds, CreateStock, Restock,
            id => items.Allocate(System.Text.Encoding.Latin1.GetBytes(OriginalTextRecovery.Read(image, id) + "\0")),
            _ => throw new NotSupportedException("Blocked merchant entry is not enabled in the empty opening world."), (_, _, _, _) => { });
        ItemStore.Put32(world.Player.Data, 0x4eb2, random);
    }
    uint BuyPrice(ushort handle) => MerchantPricingRules.Buy(ItemStore.Read32(items.Record(handle), 2),
        unchecked((short)Word(0x528)), Word(0x4c60), Word(0xaa));
    public OpeningSnapshot Buy(ushort handle)
    {
        lock (gate)
        {
            RequireInput();
            if (Word(0x5ae) != 0 || !items.Contents(Word(0x52e)).Contains(handle)) throw new ArgumentException("Select an item currently offered by this merchant.", nameof(handle));
            uint price = BuyPrice(handle); var wallet = items.Wallet();
            if (unchecked(CurrencyRules.WalletTotal(wallet) + wallet.Bank) < price) return SnapshotCore(OriginalTextRecovery.Read(image, 599));
            // Validate the payment domain before changing ownership; the original caller also checks funds first.
            if (price != 0 && !CurrencyRules.TryPay(wallet, price, out _)) throw new InvalidOperationException("Payment preflight disagrees with affordability.");
            ushort stock = Word(0x52e); items.Remove(stock, handle);
            bool purchased = items.Append(items.PlayerSlot(13), handle);
            if (!purchased)
            {
                if (!items.Append(stock, handle, false)) throw new InvalidDataException("Original merchant restoration failed.");
            }
            else if (price != 0 && !items.Pay(price)) throw new InvalidDataException("Admitted purchase lost its funds.");
            // Mode-two knowledge updates have no effect on kinds6..11; bag purchases do not activate equipment.
            Advance(ActionCostRules.ScaleRatio(100, Word(0x4d16), Word(0x4d14)));
            return SnapshotCore(purchased ? "Added to your bag." : "Your bag cannot hold that item.");
        }
    }
    bool CanSell(ushort handle)
    {
        var item = items.Record(handle);
        return item[0] is >= 6 and <= 11 && (item[9] & 1) != 0 && (item[9] & 6) != 4 && ItemStore.Read32(item, 2) != 0;
    }
    uint SellPrice(ushort handle) => MerchantPricingRules.Sell(items.Record(handle), itemDefinitions, Data, 0, Word(0x4c60), Word(0xb0));
    public OpeningSnapshot Sell(ushort handle)
    {
        lock (gate)
        {
            RequireInput();
            ushort bag = items.PlayerSlot(13);
            if (Word(0x5ae) != 0 || !items.Contents(bag).Contains(handle)) throw new ArgumentException("Select an item in your bag while this merchant is open.", nameof(handle));
            if (!CanSell(handle))
                throw new NotSupportedException("This item's full sale/identification path is still being reconstructed.");
            uint price = SellPrice(handle); var credits = CurrencyRules.PlanSaleCredit(price);
            ushort stock = Word(0x52e); items.Remove(bag, handle);
            bool sold = items.Append(stock, handle);
            if (!sold)
            {
                if (!items.Append(bag, handle, false)) throw new InvalidDataException("Original sale restoration failed.");
            }
            var creditMessages = new List<string>();
            if (sold) foreach (var credit in credits)
            {
                var ids = items.CreditQuantity(credit.DenominationIndex, credit.Quantity);
                for (int i = 0; i < ids.Length; i++)
                {
                    string text = OriginalTextRecovery.Read(image, ids[i]);
                    // Only the original starting purse and pack are exposed by this session.
                    if (ids[i] is 0x2be or 0x2bd) text += i == 0 ? OriginalTextRecovery.Read(image, 0x278) :
                        OriginalTextRecovery.Read(image, 0x42).Replace("%i", OriginalTextRecovery.Read(image, 0x1b1), StringComparison.Ordinal);
                    creditMessages.Add(text);
                }
            }
            Advance(ActionCostRules.ScaleRatio(100, Word(0x4d16), Word(0x4d14)));
            return SnapshotCore(!sold ? "The merchant cannot hold that item." : creditMessages.Count == 0 ? "Sold to the merchant." :
                "Sold to the merchant. " + string.Join(" ", creditMessages));
        }
    }
    static readonly (ushort Slot, string Label)[] GearSlots = [(0, "Armor"), (1, "Bracers"), (2, "Weapon"), (5, "Shield"), (6, "Gauntlets"), (12, "Helmet")];
    static ushort GearSlot(byte kind) => kind switch { 7 => 0, 10 => 1, 6 => 2, 8 => 5, 11 => 6, 9 => 12, _ => throw new NotSupportedException("This equipment kind is still being reconstructed.") };
    bool CanEquip(ushort handle)
    {
        var item = items.Record(handle); if (item[0] is < 6 or > 11) return false; ushort slot = GearSlot(item[0]);
        return items.PlayerSlot(slot) == 0 && EquipmentRules.SupportsPlain(slot, item, true);
    }
    public OpeningSnapshot Equip(ushort handle)
    {
        lock (gate)
        {
            RequireInput();
            ushort bag = items.PlayerSlot(13);
            if (!items.Contents(bag).Contains(handle)) throw new ArgumentException("Select equipment currently in your bag.", nameof(handle));
            var item = items.Record(handle); ushort slot = GearSlot(item[0]);
            if (items.PlayerSlot(slot) != 0) throw new ArgumentException("Remove the equipped item from that slot first.");
            if (!EquipmentRules.SupportsPlain(slot, item, true)) throw new NotSupportedException("This item's additional effects are still being reconstructed.");
            items.Remove(bag, handle); bool equipped = items.InsertPlayer(slot, handle);
            if (equipped) EquipmentRules.ApplyPlain(slot, item, world.Player.Data, true);
            else if (!items.Append(bag, handle, false)) throw new InvalidDataException("Equipment restoration failed.");
            Advance(ActionCostRules.ScaleRatio(100, Word(0x4d16), Word(0x4d14)));
            return SnapshotCore(equipped ? "Equipped." : "That equipment cannot be placed in the slot.");
        }
    }
    public OpeningSnapshot Unequip(ushort slot)
    {
        lock (gate)
        {
            RequireInput();
            if (!GearSlots.Any(entry => entry.Slot == slot)) throw new ArgumentOutOfRangeException(nameof(slot));
            ushort handle = items.PlayerSlot(slot);
            if (handle == 0) throw new ArgumentException("That equipment slot is empty.");
            var item = items.Record(handle);
            if (EquipmentRules.CannotRemove(slot, item)) throw new NotSupportedException("The equipped item cannot be removed.");
            if (!EquipmentRules.SupportsPlain(slot, item, false)) throw new NotSupportedException("This item's removal effects are still being reconstructed.");
            items.Remove(items.PlayerHandle, handle); bool removed = items.Append(items.PlayerSlot(13), handle);
            if (removed) EquipmentRules.ApplyPlain(slot, item, world.Player.Data, false);
            else if (!items.InsertPlayer(slot, handle)) throw new InvalidDataException("Equipment restoration failed.");
            Advance(ActionCostRules.ScaleRatio(100, Word(0x4d16), Word(0x4d14)));
            return SnapshotCore(removed ? "Moved to your bag." : "Your bag cannot hold that equipment.");
        }
    }
    public OpeningSnapshot Pickup()
    {
        lock (gate)
        {
            RequireInput();
            if (Word(0x5ae) != 0xffff) throw new NotSupportedException("Close the merchant before getting floor items.");
            levels.PickupFloor(); return SnapshotCore("");
        }
    }
    public OpeningSnapshot CloseMerchant()
    {
        lock (gate)
        {
            RequireInput();
            if (Word(0x5ae) != 0) throw new ArgumentException("No supported merchant is open.");
            byte index = Map[(Position.Y * 64 + Position.X) * 3 + 2];
            ShopEntryRules.Close(world.Player.Data, world.MapObjects[index]);
            world.Player.Data[0x4eb6] = 1;
            ushort action = Word(0x32c); ItemStore.Put(world.Player.Data, 0x32c, 0);
            return action is >= 1 and <= 8 ? Move(action) : SnapshotCore("");
        }
    }
    public OpeningSnapshot CloseStory()
    {
        lock (gate)
        {
            if (story is null) throw new ArgumentException("No story window is open.");
            story = null; return SnapshotCore("");
        }
    }
    public OpeningSnapshot ChooseSpell(int index)
    {
        lock (gate)
        {
            if (story is not null) throw new NotSupportedException("Close the story window before continuing.");
            if (!levels.HasSpellChoice) throw new ArgumentException("No spell choice is pending.");
            levels.ChooseLevelUpSpell(index);
            return SnapshotCore("");
        }
    }
    public OpeningSnapshot Snapshot() { lock (gate) return SnapshotCore(""); }
    string ItemName(ushort handle) => items.Record(handle)[0] == 18 ? QuantityNameRecovery.ReadBaseName(image, items.Record(handle)) : EquipmentNameRecovery.ReadBaseName(image, items.Record(handle));
    OpeningSnapshot SnapshotCore(string message)
    {
        message = string.Join("\r\n", (message.Length == 0 ? Array.Empty<string>() : new[] { message }).Concat(levels.Messages));
        string? deathReason = world.Player.Data[0x4eb6] == 4 ? System.Text.Encoding.Latin1.GetString(Data.Slice(0x4d8e, 80)).Split('\0')[0] : null;
        var wallet = items.Wallet();
        byte floorIndex = Map[(Position.Y * 64 + Position.X) * 3 + 2];
        ushort floor = floorIndex == 0 ? (ushort)0 : ItemStore.Word(world.MapObjects[floorIndex], 2);
        var ground = floor == 0 ? Array.Empty<ItemView>() : items.Contents(floor).Select(handle => new ItemView(handle, ItemName(handle), 0)).ToArray();
        MerchantView? merchant = Word(0x5ae) == 0 ? new(0, OriginalTextRecovery.Read(image, titleIds[0]),
            items.Contents(Word(0x52e)).Select(handle => new ItemView(handle, EquipmentNameRecovery.ReadBaseName(image, items.Record(handle)), BuyPrice(handle))).ToArray()) : null;
        return new(Position.X, Position.Y, unchecked((short)Word(0x4cfc)), unchecked((short)Word(0x4cfe)), unchecked((short)Word(0x4d00)), unchecked((short)Word(0x4d02)),
            Word(0x4d04), ItemStore.Read32(Data, 0x3cfa), Data.Slice(0x4c52, 7).ToArray().Select(value => (int)value).ToArray(), Data.Slice(0x4cec, 4).ToArray().Select(value => (int)value).ToArray(), female, message,
            CurrencyRules.WalletTotal(wallet), wallet.Bank, merchant, items.Contents(items.PlayerSlot(13)).Select(handle => new ItemView(handle, ItemName(handle), merchant is null || !CanSell(handle) ? 0 : SellPrice(handle), CanEquip(handle), CanSell(handle))).ToArray(),
            Enumerable.Range(0, 36).Where(index => world.Player.Data[0x63a + index * 12 + 4] is not (254 or 255))
                .Select(index => new SpellView(index, OriginalTextRecovery.Read(image, Word(0x63a + index * 12)), (sbyte)world.Player.Data[0x63a + index * 12 + 4])).ToArray(),
            GearSlots.Select(entry =>
            {
                ushort handle = items.PlayerSlot(entry.Slot);
                return new GearView(entry.Slot, entry.Label, handle, handle == 0 ? "Empty" : EquipmentNameRecovery.ReadBaseName(image, items.Record(handle)),
                    handle != 0 && !EquipmentRules.CannotRemove(entry.Slot, items.Record(handle)) && EquipmentRules.SupportsPlain(entry.Slot, items.Record(handle), false));
            }).ToArray(), Word(0x96), story, levels.HasSpellChoice ? new(levels.PendingSpellLevel,
                levels.PendingSpellChoices.Select(index => new SpellOptionView(index, OriginalTextRecovery.Read(image, Word(0x63a + index * 12)))).ToArray()) : null, deathReason, ground);
    }
}
