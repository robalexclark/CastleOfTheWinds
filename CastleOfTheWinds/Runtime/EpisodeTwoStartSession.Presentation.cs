using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

public sealed partial class EpisodeTwoStartSession
{
    byte[]? merchantTitles;

    public static EpisodeTwoStartSession Load(NeImage image, byte[] save) =>
        new(image, EpisodeTwoApplicationSaveRecovery.CreateCold(image, save), importedPartOne: false,
            showPartOneStory: false, movementAllowed: true, coldStartConnector: true);

    public byte[] Save() => EncodeApplicationSave();

    public ItemDetails GetItemDetails(ushort handle)
    {
        lock (gate) return ItemDetails.Read(new ItemStore(world, image), handle);
    }

    public ItemKind GetItemKind(ushort handle)
    {
        lock (gate)
        {
            var record = world.Player.Items[handle];
            return new(record[0], record[1]);
        }
    }

    // Check the incoming weapon before spending a turn putting the current one away.
    public bool CanWieldWeapon(ushort handle)
    {
        lock (gate)
        {
            var items = new ItemStore(world, image);
            var item = items.Record(handle);
            return item[0] == 6 && (item[1] != 17 || items.PlayerSlot(5) == 0) &&
                CanApplyEquipmentEffects(world.Player.Data, 2, item, true, items);
        }
    }

    public EpisodeTwoItemUseResult EquipPack(ushort handle)
    {
        lock (gate)
        {
            RequireNoPendingLevelUpChoice();
            var staged = CloneWorld(world);
            var items = new ItemStore(staged, image);
            var data = staged.Player.Data;
            RequireEquipmentAction(data, items);
            string message = items.EquipPack(handle);
            string[] events = AdvanceEquipmentTime(data, staged, items, 100);
            world = WithRetainedMapRecords(staged, items);
            return new(ReadState(), [message, .. events]);
        }
    }

    public EpisodeTwoItemUseResult TransferBeltItem(ushort handle, ushort? slot)
    {
        lock (gate)
        {
            RequireNoPendingLevelUpChoice();
            var staged = CloneWorld(world);
            var items = new ItemStore(staged, image);
            RequireEquipmentAction(staged.Player.Data, items);
            ushort belt = items.PlayerSlot(4), pack = items.PlayerSlot(13);
            if (belt == 0 || items.Record(belt)[0] != 15)
                throw new ArgumentException("Equip a belt first.");
            ushort source = handle != 0 && items.PlayerSlot(7) == handle
                ? items.PlayerHandle : CarriedContainer(items, handle);
            if (slot is ushort index)
            {
                var slots = items.Contents(belt);
                if (index >= slots.Length || slots[index] != 0)
                    return new(ReadState(), ["Choose an empty belt slot."]);
            }
            else if (source != belt || pack == 0)
                throw new ArgumentException("Select a belt item and equip a pack first.");

            items.Remove(source, handle);
            if (slot.HasValue ? !items.Insert(belt, slot.Value, handle) : !items.Append(pack, handle))
                return new(ReadState(), [slot.HasValue ? "That item won't fit on your belt." : "No room in your pack."]);
            string[] events = AdvanceEquipmentTime(staged.Player.Data, staged, items, 100);
            world = WithRetainedMapRecords(staged, items);
            return new(ReadState(), [slot.HasValue ? "Stored on your belt." : "Returned to your pack.", .. events]);
        }
    }

    public InventoryView ReadInventory()
    {
        lock (gate)
        {
            var items = new ItemStore(world, image);
            return InventoryView.Read(items, Snapshot().Stats.Name, h => DescribeItem(items.Record(h), world.Player.Data));
        }
    }

    public TacticalView ResolveTurn()
    {
        lock (gate)
        {
            var s = Snapshot();
            var cells = new TerrainView[s.Width * s.Height];
            var actors = new List<ActorView>();
            var items = new ItemStore(world, image);
            byte[] data = world.Player.Data, creatures = image.Data(image.Segments[15]);
            string Describe(ushort handle) => DescribeItem(items.Record(handle), data);
            for (short y = 0; y < s.Height; y++)
                for (short x = 0; x < s.Width; x++)
                {
                    int offset = 0xcf2 + (y * 64 + x) * 3;
                    byte tile = data[offset];
                    bool explored = (data[offset + 1] & 2) != 0;
                    int i = y * s.Width + x;
                    cells[i] = new(tile, explored, (tileDefinitions[tile] & 64) != 0,
                        TerrainRules.CanEnter(2, tile, tileDefinitions[tile], data[0x411f + tile], data[offset + 2]));
                    if (data[offset + 2] == 0 || !world.MapObjects.TryGetValue(data[offset + 2], out var record)) continue;
                    if (tileCategories[tile] == 11)
                        cells[i] = cells[i] with { Trap = TrapView.Read(image, data, data[offset + 1], tileCategories[tile], record[4], actTwo: true) };
                    int shop = EpisodeTwoPlayerMovementRules.MarketShop(data, offset, world.MapObjects);
                    if (explored && shop >= 0)
                    {
                        // Before the first visit the title and stock have not been allocated yet.
                        var shopName = world.Player.Items.TryGetValue(Word(data, 0x42a + shop * 14 + 10), out var title)
                            ? System.Text.Encoding.Latin1.GetString(title).TrimEnd('\0')
                            : OriginalTextRecovery.Read(image, Word(merchantTitles ??= image.Data(image.Segments[14]), 0x70 + shop * 2));
                        cells[i] = cells[i] with { Site = shopName, Enterable = true };
                    }
                    if (explored && shop < 0 && Word(record, 2) != 0)
                        cells[i] = cells[i] with { Loot = GroundStack.Read(items, Word(record, 2), Describe) };
                    if (s.Level < 2 || Word(record, 0) == 0 || !world.Player.Items.TryGetValue(Word(record, 0), out var actor)) continue;
                    byte species = actor[1];
                    if (!EpisodeTwoEntityGraphicsRules.IsVisible(data, new(x, y), species, creatures, terrainDefinitions, mapMode: true)) continue;
                    ushort name = (ushort)(Word(creatures, 0xc32 + species * 2) & 0x3fff);
                    actors.Add(new(x, y, species, OriginalTextRecovery.Read(image, name),
                        Word(record, 0), Word(actor, 2), Word(actor, 4)));
                }
            var spells = s.Spells.Select(a => new SpellView(a.Index, a.Name, a.ManaCost, a.CanCast)).ToArray();
            var equipment = s.Equipment ?? [];
            if (s.FreeHand is { } held)
                equipment = [.. equipment, new GearView(7, "Free hand", held.Handle, held.Name, CanEquipmentAction(data))];
            var belt = TacticalView.ReadBelt(items, Describe);
            var uses = new List<UseMenuView>();
            for (int i = 0; i < belt.Length; i++)
                if (belt[i] is { } item && CanUseItem(items.Record(item.Handle)))
                    uses.Add(new((ushort)(15 + i), item.Handle, item.Name, true));
            var state = new OpeningSnapshot(s.X, s.Y, s.Health, s.MaximumHealth, s.Mana, s.MaximumMana,
                s.CharacterLevel, s.Clock, [], s.Attributes.Select(a => (int)a).ToArray(), data[0x4e28] != 0, s.Sign ?? "",
                s.Wallet, s.Bank, s.Merchant is { } m ? new(m.Type, m.Name, m.Stock) : null,
                s.Bag, spells, equipment, s.Level, s.Story is { } story ? new(story.Page, story.Text, story.Title) : null,
                s.LevelUpChoices is { Length: > 0 } choices ? new(s.CharacterLevel, choices.Select(a => new SpellOptionView(a.Index, a.Name)).ToArray()) : null,
                s.DeathReason, s.Ground, IdentifyTargets: s.IdentifyTargets, RemoveCurseTargets: s.RemoveCurseTargets,
                Casting: s.Targeting == null ? null : new(Guid.Empty, "target", 0, s.X, s.Y, [], SpellIndex: Word(data, 0x074E)),
                UseMenu: uses.ToArray(),
                SpellShortcuts: spells.Take(10).Select(a => a.Index).ToArray());
            return new(state, s.Width, s.Height, cells, actors.ToArray(),
                belt,
                ExperienceView.Read(s.Experience, s.CharacterLevel, Word(data, 0x4d66), Word(data, 0xae)),
                PlayerEffects.Read(data, items, actTwo: true));
        }
    }
}
