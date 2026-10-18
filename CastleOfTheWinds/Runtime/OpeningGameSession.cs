using System.Buffers.Binary;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

public sealed record SpellOptionView(int Index, string Name);
public sealed record SpellChoiceView(ushort Level, SpellOptionView[] Choices);
public sealed record StoryView(ushort Id, string Text);
public sealed record SpellView(int Index, string Name, int ManaCost, bool CanCast = false);
public sealed record SpellPixelView(short X, short Y, string Color);
public sealed record SpellArcView(short X, short Y, int Radius);
public sealed record ProjectileView(int ResourceIndex, short X, short Y);
public sealed record CastingView(Guid Id, string Phase, int Sequence, short X, short Y, SpellPixelView[] Points, string? Title = null, string? Text = null, int SpellIndex = 0, SpellArcView[]? Arcs = null, bool Appearing = false, ProjectileView? Projectile = null);
public sealed record ItemView(ushort Handle, string Name, uint Price, bool CanEquip = false, bool CanSell = false);
public sealed record GearView(ushort Slot, string Label, ushort Handle, string Name, bool CanRemove);
public sealed record MerchantView(ushort Type, string Name, ItemView[] Stock);

public sealed record OpeningSnapshot(short X, short Y, short Health, short MaximumHealth, short Mana, short MaximumMana,
    ushort Level, uint Clock, int[] Calendar, int[] Attributes, bool Female, string Message, uint Wallet, uint Bank, MerchantView? Merchant, ItemView[] Bag, SpellView[] Spells, GearView[] Equipment, ushort Area, StoryView? Story, SpellChoiceView? SpellChoice, string? DeathReason, ItemView[] Ground, CastingView? Casting = null);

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
    readonly TimeProvider timeProvider;
    CastingView? casting;
    Action? finishCast;
    ProjectileAnimation? projectile;
    int animationStart;
    Guid? completedCast;
    int completedSequence;
    Guid? completedTargetCast;
    MapPosition? completedTargetPosition;
    int AnimationClock()
    {
        var now = timeProvider.GetLocalNow();
        return ((now.Hour * 60 + now.Minute) * 60 + now.Second) * 100 + now.Millisecond / 10;
    }
    void RequireInput()
    {
        if (casting is not null) throw new NotSupportedException("Finish casting before continuing.");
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

    public OpeningGameSession(NeImage image, byte[] attributes, bool female = false, int startingSpell = 0, uint randomSeed = 0, TimeProvider? timeProvider = null)
    {
        if ((uint)startingSpell >= 6) throw new ArgumentOutOfRangeException(nameof(startingSpell));
        this.image = image; this.timeProvider = timeProvider ?? TimeProvider.System;
        var initial = OpeningGameRecovery.Create(image, attributes); this.female = female;
        items = new(initial, image); levels = new(initial, items, image, readLocalClock: () => this.timeProvider.GetLocalNow().DateTime); liveGraphics = new(image); items.CreditAdmittedQuantity(0, 1500);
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
    // Native1040:0000 actions9/10 read the stair gate from the player's own cell before connection lookup.
    StairEntry EvaluateStair(ushort action)
    {
        int offset = (Position.Y * 64 + Position.X) * 3;
        byte index = Map[offset + 2];
        ushort? occupant = index == 0 ? null : BinaryPrimitives.ReadUInt16LittleEndian(world.MapObjects[index]);
        return MovementEntryRules.EvaluateStair(action, Map[offset], Word(0x332), occupant);
    }
    public bool Supports(ushort action)
    {
        if (casting is not null || story is not null || levels.HasSpellChoice || world.Player.Data[0x4eb6] == 4 || action is < 1 or > 10) return false;
        if (action is 9 or 10)
        {
            var stair = EvaluateStair(action);
            return stair.Route is MovementEntryRoute.Terrain or MovementEntryRoute.Stopped &&
                (stair.Route == MovementEntryRoute.Stopped || TryConnection(Position, out ushort stairDestination, out ushort stairEntry) && levels.CanEnter(stairDestination, stairEntry));
        }
        var target = MovementRules.GetBoundedDestination(action, Position, world.Width, world.Height, 0)!.Value.Position;
        int offset = (target.Y * 64 + target.X) * 3;
        byte index = Map[offset + 2];
        if (index != 0 && BinaryPrimitives.ReadUInt16LittleEndian(world.MapObjects[index]) != 0)
            return items.Record(BinaryPrimitives.ReadUInt16LittleEndian(world.MapObjects[index]))[1] is 6 or 7 or 51;
        if ((Map[offset + 1] & 1) == 0) return true;
        if (categories[Map[offset]] == 11) return levels.SupportsTrap(index, target);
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
            if (action is < 1 or > 10) throw new ArgumentOutOfRangeException(nameof(action));
            if (Word(0x5ae) != 0xffff) throw new NotSupportedException("Close the merchant before moving.");
            if (action is 9 or 10) return UseStair(action);
            if (!Supports(action))
            {
                var failedTarget = MovementRules.GetBoundedDestination(action, Position, world.Width, world.Height, 0)!.Value.Position;
                if (categories[Map[(failedTarget.Y * 64 + failedTarget.X) * 3]] == 11)
                    throw new NotSupportedException("This trap or its destination is not recovered for generated levels 3–5.");
                throw new NotSupportedException("This tile's story, shop or encounter interaction is still being reconstructed.");
            }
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
                    if (categories[Map[offset]] == 11) message = string.Join("\r\n", levels.TriggerTrap(index));
                    else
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
                }
                else if (request.Kind == MovementRequestKind.Schedule) Advance(request.First);
            }
            if (Word(0x5ae) != 0xffff) { world.Player.Data[0x4eb6] = 2; }
            return SnapshotCore(message);
        }
    }

    // Native1040:0000 actions9/10: gate, connection lookup, accompanying-actor detachment, then1050:0494.
    OpeningSnapshot UseStair(ushort action)
    {
        levels.ClearMessages();
        var stair = EvaluateStair(action);
        if (stair.Route == MovementEntryRoute.Stopped) return SnapshotCore(OriginalTextRecovery.Read(image, stair.MessageId));
        if (stair.Route == MovementEntryRoute.Encounter)
            throw new NotSupportedException("An occupied stair's encounter path is still being reconstructed.");
        if (!TryConnection(Position, out ushort destination, out ushort entry)) throw new InvalidDataException("Unresolved stair connection.");
        ushort companion = levels.DetachStairCompanion(action == 9);
        levels.Enter(destination, entry, companion);
        return SnapshotCore("");
    }

    void Advance(ushort elapsed) { levels.ClearMessages(); levels.AdvanceTurns(elapsed); }
    public RecoveredSceneGraphics Scene()
    {
        lock (gate) return Word(0x96) switch
        {
            0 or 1 => SceneGraphicsRecovery.ReadFixedWorld(image, world),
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
    public OpeningSnapshot CastSpell(int index)
    {
        lock (gate)
        {
            RequireInput();
            if ((uint)index >= 36) throw new ArgumentOutOfRangeException(nameof(index));
            if (world.Player.Data[0x63e + index * 12] >= 0xfe) throw new ArgumentException("This spell is not learned.");
            if (index is not (0 or 1 or 2 or 3 or 4 or 5)) throw new NotSupportedException("This spell needs additional casting integration.");
            if (Word(0x5ae) != 0xffff) throw new NotSupportedException("Leave the merchant before casting.");
            Guid castId = Guid.NewGuid();
            if (unchecked((short)Word(0x4d00)) < unchecked((sbyte)world.Player.Data[0x63e + index * 12]))
            {
                casting = new(castId, "confirmation", 0, Position.X, Position.Y, [],
                    OriginalTextRecovery.Read(image, 0x3f4), OriginalTextRecovery.Read(image, 0x3f5), index);
            }
            else BeginCasting(castId, index, false);
            return SnapshotCore("");
        }
    }
    public OpeningSnapshot ConfirmCast(Guid castId, bool proceed)
    {
        lock (gate)
        {
            if (casting is not { Phase: "confirmation" } pending || pending.Id != castId)
                throw new ArgumentException("No matching casting confirmation is pending.");
            casting = null;
            try { BeginCasting(castId, pending.SpellIndex, proceed); }
            catch { casting = pending; throw; }
            return SnapshotCore("");
        }
    }
    void BeginCasting(Guid castId, int index, bool proceed)
    {
        void Animate(Action finish)
        {
            finishCast = finish; animationStart = AnimationClock();
            casting = new(castId, "animation", 0, Position.X, Position.Y, [], SpellIndex: index);
            NextCastingFrame();
        }
        if (index is 2 or 3)
        {
            if (index == 2 ? levels.BeginLightSpell(proceed) : levels.BeginMagicArrowSpell(proceed))
                casting = new(castId, "target", 0, Position.X, Position.Y, [], Text: OriginalTextRecovery.Read(image, 0x206), SpellIndex: index);
        }
        else if (index == 0) levels.BeginHealingSpell(proceed, Animate);
        else if (index == 1) levels.BeginDetectSpell(proceed, Animate);
        else if (index == 4) levels.BeginPhaseDoorSpell(proceed, finish => Phase(false, finish), finish => Phase(true, finish));
        else levels.BeginShieldSpell(proceed, Animate);
        void Phase(bool appearing, Action finish)
        {
            finishCast = finish; animationStart = AnimationClock();
            casting = new(castId, "animation", appearing ? 16 : 0, Position.X, Position.Y, [], SpellIndex: 4, Appearing: appearing);
            NextCastingFrame();
        }
    }
    void NextCastingFrame()
    {
        if (casting!.SpellIndex == 3)
        {
            var pixel = projectile!.Pixels[casting.Sequence];
            casting = casting with { Projectile = new(Images.GroupIconIndex(image, projectile.Icon), pixel.X, pixel.Y) }; return;
        }
        if (casting!.SpellIndex == 4)
        {
            casting = casting with { Points = PhaseDoorAnimationRules.Batch(casting.Sequence % 16, (short)(Position.X * 32), (short)(Position.Y * 32))
                .Select(point => new SpellPixelView(point.X, point.Y, "")).ToArray() };
            return;
        }
        if (casting!.SpellIndex == 1)
        {
            casting = casting with { Points = [], Arcs = ObjectDetectionRules.AnimationRadii(casting.Sequence)
                .Select(radius => new SpellArcView(unchecked((short)(Position.X * 32 + 16)), unchecked((short)(Position.Y * 32 + 16)), radius)).ToArray() };
            return;
        }
        uint random = ItemStore.Read32(world.Player.Data, 0x4eb2);
        var points = SpellAnimationRules.Batch(casting!.SpellIndex == 0, unchecked((short)(Position.X * 32)), unchecked((short)(Position.Y * 32)), ref random);
        byte[] code = image.Data(image.Segments[21]);
        casting = casting! with { Points = points.Select(point =>
        {
            uint color = casting.SpellIndex == 5 ? 0x00ffffff : ItemStore.Read32(code, 0x2641 + point.PaletteIndex * 4);
            return new SpellPixelView(point.X, point.Y, $"#{color & 255:x2}{(color >> 8) & 255:x2}{(color >> 16) & 255:x2}");
        }).ToArray() };
        ItemStore.Put32(world.Player.Data, 0x4eb2, random);
    }
    public OpeningSnapshot TargetSpell(Guid castId, int x, int y)
    {
        lock (gate)
        {
            if ((uint)x >= world.Width || (uint)y >= world.Height) throw new ArgumentOutOfRangeException(nameof(x), "Choose a tile inside the map.");
            var target = new MapPosition((short)x, (short)y);
            if ((casting is null || casting is { Phase: "animation", SpellIndex: 3 } active && active.Id == castId) && completedTargetCast == castId && completedTargetPosition == target) return SnapshotCore("");
            if (casting is not { Phase: "target", SpellIndex: 2 or 3 } pending || pending.Id != castId)
                throw new ArgumentException("No matching spell target is pending.");
            if (pending.SpellIndex == 2) { levels.CompleteLightTarget(target); casting = null; }
            else
            {
                casting = null;
                try
                {
                    levels.CompleteMagicArrowTarget(target, (animation, finish) =>
                    {
                        projectile = animation; finishCast = finish;
                        casting = new(castId, "animation", 0, Position.X, Position.Y, [], SpellIndex: 3); NextCastingFrame();
                    });
                }
                catch { casting = pending; throw; }
            }
            completedTargetCast = castId; completedTargetPosition = target;
            return SnapshotCore("");
        }
    }
    public OpeningSnapshot CancelTarget(Guid castId)
    {
        lock (gate)
        {
            if (casting is null && completedTargetCast == castId && completedTargetPosition is null) return SnapshotCore("");
            if (casting is not { Phase: "target", SpellIndex: 2 or 3 } pending || pending.Id != castId)
                throw new ArgumentException("No matching spell target is pending.");
            if (pending.SpellIndex == 2) levels.CancelLightTarget(); else levels.CancelMagicArrowTarget(); casting = null; completedTargetCast = castId; completedTargetPosition = null;
            return SnapshotCore("");
        }
    }
    public async Task<OpeningSnapshot> AdvanceCastAsync(Guid castId, int sequence)
    {
        ushort delay; int waitingFrom = 0;
        lock (gate)
        {
            if (casting is not { Phase: "animation", SpellIndex: 1 or 3 or 4 } pending || pending.Id != castId || pending.Sequence != sequence)
                return AdvanceCast(castId, sequence);
            delay = pending.SpellIndex == 3 ? (ushort)10 : pending.SpellIndex == 4 ? (ushort)1 : ObjectDetectionRules.AnimationWait(animationStart, AnimationClock(), sequence);
            if (delay != 0) waitingFrom = AnimationClock();
        }
        while (delay != 0)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(Math.Min((int)delay, 14) * 10), timeProvider, CancellationToken.None);
            lock (gate) if (!ObjectDetectionRules.Waiting(waitingFrom, AnimationClock(), delay)) break;
        }
        return AdvanceCast(castId, sequence);
    }
    public OpeningSnapshot AdvanceCast(Guid castId, int sequence)
    {
        lock (gate)
        {
            if (casting is null && completedCast == castId && completedSequence == sequence) return SnapshotCore("");
            if (casting is not { Phase: "animation" } pending || pending.Id != castId)
                throw new ArgumentException("No matching spell animation is pending.");
            if (pending.Sequence > 0 && sequence == pending.Sequence - 1) return SnapshotCore("");
            if (sequence != pending.Sequence) throw new ArgumentException("This animation frame is out of order.");
            if (pending.SpellIndex == 3 ? pending.Sequence + 1 < projectile!.Pixels.Length : pending.SpellIndex == 4 ? pending.Sequence % 16 < 15 : pending.SpellIndex == 1 ? pending.Sequence < 11 : SpellAnimationRules.Continue(animationStart, AnimationClock()))
            {
                casting = pending with { Sequence = pending.Sequence + 1 }; NextCastingFrame();
            }
            else
            {
                var finish = finishCast!; finishCast = null; casting = null; finish();
                if (casting is null) { completedCast = castId; completedSequence = sequence; }
            }
            return SnapshotCore("");
        }
    }
    public OpeningSnapshot Snapshot() { lock (gate) return SnapshotCore(""); }
    string ItemName(ushort handle)
    {
        var item = items.Record(handle);
        return item[0] switch
        {
            >= 6 and <= 11 => EquipmentNameRecovery.ReadBaseName(image, item),
            1 or 2 or 3 or 4 or 5 or (>= 12 and <= 16) => TableItemNameRecovery.ReadBaseName(image, item, Data),
            17 or 19 or 20 => FixedItemNameRecovery.ReadBaseName(image, item),
            18 => QuantityNameRecovery.ReadBaseName(image, item),
            _ => throw new NotSupportedException($"Item naming is not recovered for kind {item[0]}.")
        };
    }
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
                .Select(index => new SpellView(index, OriginalTextRecovery.Read(image, Word(0x63a + index * 12)), (sbyte)world.Player.Data[0x63a + index * 12 + 4], index is >= 0 and <= 5 && casting is null && story is null && !levels.HasSpellChoice && deathReason is null && merchant is null)).ToArray(),
            GearSlots.Select(entry =>
            {
                ushort handle = items.PlayerSlot(entry.Slot);
                return new GearView(entry.Slot, entry.Label, handle, handle == 0 ? "Empty" : EquipmentNameRecovery.ReadBaseName(image, items.Record(handle)),
                    handle != 0 && !EquipmentRules.CannotRemove(entry.Slot, items.Record(handle)) && EquipmentRules.SupportsPlain(entry.Slot, items.Record(handle), false));
            }).ToArray(), Word(0x96), story, levels.HasSpellChoice ? new(levels.PendingSpellLevel,
                levels.PendingSpellChoices.Select(index => new SpellOptionView(index, OriginalTextRecovery.Read(image, Word(0x63a + index * 12)))).ToArray()) : null, deathReason, ground, casting);
    }
}
