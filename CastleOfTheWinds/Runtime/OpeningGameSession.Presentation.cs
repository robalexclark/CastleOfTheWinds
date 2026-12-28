using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

public readonly record struct TerrainView(byte Id, bool Explored, bool Wall, bool Enterable,
    string? Site = null, GroundStack? Loot = null, TrapView? Trap = null);

public readonly record struct TrapView(byte Kind, byte Icon, string Name)
{
    // The original Examine and terrain painters use separate text and icon tables.
    internal static TrapView? Read(NeImage image, ReadOnlySpan<byte> data, byte flags, byte category, byte packed, bool actTwo)
    {
        if (category != 11 || (flags & 0x12) != 2) return null;
        int kind = packed & 0x7f;
        if (kind == 0) return null;
        if (kind > 23) return new((byte)kind, 0, "Unknown trap");
        ushort text = ItemStore.Word(data, (actTwo ? 0x34c : 0x444) + 2 * kind);
        return new((byte)kind, data[(actTwo ? 0x516 : 0x5f2) + kind], OriginalTextRecovery.Read(image, text));
    }
}
public readonly record struct ActorView(int X, int Y, byte Species, string Name,
    ushort Handle, ushort Health, ushort MaximumHealth);
public readonly record struct ItemDetails(uint Weight, uint Bulk, bool Identified,
    int? MinimumDamage, int? MaximumDamage, int? Armor, ContainerCapacity? Capacity)
{
    internal static ItemDetails Read(ItemStore items, ushort handle)
    {
        byte[] record = items.Record(handle);
        var load = items.Contribution(handle);
        bool known = (record[9] & 1) != 0;
        int? minimum = null, maximum = null, armor = null;
        // Only identified, immediate equip effects. Conditional bonuses depend on the opponent.
        if (known && record[0] is >= 5 and <= 14 && (record[8] & 1) != 0)
            for (int i = 0; i < (record[10] & 15); i++)
            {
                int at = 12 + i * 10;
                ushort flags = ItemStore.Word(record, at);
                if ((flags & 0x8400) != 0x400) continue;
                int value = (short)ItemStore.Word(record, at + 4);
                if ((flags & 0x3ff) is 3 or 56) armor = (armor ?? 0) + value;
                if ((flags & 0x3ff) != 13 || record[0] != 6) continue;
                int count = ItemStore.Word(record, at + 6);
                minimum = Math.Max(1, count + value);
                maximum = Math.Max(1, count * ItemStore.Word(record, at + 8) + value);
            }
        return new(load.Weight, load.Word10, known, minimum, maximum, armor,
            record[0] is 15 or 16 && (record[9] & 128) != 0 ? items.Capacity(handle) : null);
    }
}
public readonly record struct ItemKind(byte Kind, byte Variant)
{
    public bool IsPack => Kind == 16 && Variant is 1 or 3 or 6 or 10 or 11 or 12;
}
public readonly record struct GroundStack(ItemKind Icon, int Count, string Name)
{
    internal static GroundStack? Read(ItemStore items, ushort floor, Func<ushort, string> describe)
    {
        if (floor == 0) return null;
        var contents = items.Contents(floor);
        if (contents.Length == 0) return null;
        var top = items.Record(contents[0]);
        string name;
        try { name = describe(contents[0]); }
        catch (NotSupportedException) { name = "Item"; }
        return new(new(top[0], top[1]), contents.Length, name);
    }
}
public readonly record struct ExperienceView(uint Total, uint Start, uint? Next)
{
    public double Fraction => Next is uint target && target > Start
        ? Math.Clamp(((double)Total - Start) / (target - Start), 0, 1) : 1;

    internal static ExperienceView Read(uint total, ushort level, ushort pricingLevel, ushort difficulty) =>
        new(total, level > 1 ? ExperienceRules.Threshold((ushort)(level - 1), pricingLevel, difficulty) : 0,
            level < 29 ? ExperienceRules.Threshold(level, pricingLevel, difficulty) : null);
}
public readonly record struct PlayerEffects(bool Poisoned, bool Shielded, bool Levitating,
    bool Invisible, bool TrueSight, bool DetectMonsters)
{
    internal static PlayerEffects Read(ReadOnlySpan<byte> data, ItemStore items, bool actTwo)
    {
        bool poisoned = TimedDamageQueue.ContainsType(data, items, actTwo ? (ushort)0x40c : TimedDamageQueue.SlowPointer, TimedDamageQueue.Damage32)
            || TimedDamageQueue.ContainsType(data, items, actTwo ? (ushort)0x40e : TimedDamageQueue.FastPointer, TimedDamageQueue.Damage32);
        int active = actTwo ? 0x4f1e : 0x4e1e;
        bool shield = ItemStore.Word(data, active) != 0 && ItemStore.Word(data, active + 2) == 3 &&
            ItemStore.Word(data, active + 4) == 0xfffa;
        ushort pending = ItemStore.Word(data, actTwo ? 0x4dec : 0x4ce6);
        if (!shield && pending != 0)
            shield = TimedEffectRules.Read(items.Record(pending)).Any(e => e.Type == 3 && e.Parameter == 0xfffa);
        int first = actTwo ? 0x4a34 : 0x492e;
        return new(poisoned, shield, (short)ItemStore.Word(data, first) > 0, (short)ItemStore.Word(data, first + 14) > 0,
            (short)ItemStore.Word(data, first + 18) > 0, (short)ItemStore.Word(data, first + 20) > 0);
    }
}
public sealed record TacticalView(OpeningSnapshot State, int Width, int Height, TerrainView[] Cells,
    ActorView[] Actors, ItemView?[] Belt, ExperienceView Experience, PlayerEffects Effects)
{
    internal static ItemView?[] ReadBelt(ItemStore items, Func<ushort, string> name)
    {
        ushort belt = items.PlayerSlot(4);
        if (belt == 0 || items.Record(belt)[0] != 15) return [];
        return items.Contents(belt).Select(h => h == 0 ? null : new ItemView(h, name(h), 0)).ToArray();
    }
}

public sealed record InventoryView(string Name, ContainerCapacity Carried, string? PackName, ContainerCapacity? Pack, ContainerCapacity? Belt)
{
    internal static InventoryView Read(ItemStore items, string name, Func<ushort, string> describe)
    {
        ushort pack = items.PlayerSlot(13), belt = items.PlayerSlot(4);
        return new(name, items.Capacity(items.PlayerHandle), pack == 0 ? null : describe(pack),
            pack == 0 ? null : items.Capacity(pack),
            belt == 0 || items.Record(belt)[0] != 15 ? null : items.Capacity(belt));
    }
}

public sealed partial class OpeningGameSession
{
    // Check the incoming weapon before spending a turn putting the current one away.
    public bool CanWieldWeapon(ushort handle)
    {
        lock (gate)
        {
            var item = items.Record(handle);
            return item[0] == 6 && (item[1] != 17 || items.PlayerSlot(5) == 0) &&
                EquipmentRules.SupportsPlain(2, item, true, PlayerExpiryQueue.SupportsEquipmentEffect, PlayerExpiryQueue.SupportsEquipmentImmediate);
        }
    }

    public bool EquippedWeaponFitsPack()
    {
        lock (gate)
        {
            ushort pack = items.PlayerSlot(13), weapon = items.PlayerSlot(2);
            // Only the pack gains weight and bulk. The player already carries this weapon.
            return weapon == 0 || pack != 0 && items.Admission(pack, weapon).FailedContainer != pack;
        }
    }

    public OpeningSnapshot EquipPack(ushort handle)
    {
        lock (gate) return AtomicCommand(() =>
        {
            RequireInput();
            levels.ClearMessages();
            string message = items.EquipPack(handle);
            Advance(ActionCostRules.ScaleRatio(100, Word(0x4d16), Word(0x4d14)), inventoryTransfer: true);
            return SnapshotCore(message);
        });
    }

    public InventoryView ReadInventory()
    {
        lock (gate) return InventoryView.Read(items, CharacterName, ItemName);
    }

    public static OpeningGameSession NewCharacter(NeImage image, string name, byte[] attributes, bool female, int spell, int difficulty, uint seed)
    {
        if (difficulty is < 0 or > 3) throw new ArgumentOutOfRangeException(nameof(difficulty));
        var session = new OpeningGameSession(image, attributes, female, spell, seed);
        ItemStore.Put(session.Data, 0x4c60, (ushort)difficulty);
        session.OpenCharacterDetails();
        session.ResolveCharacterDetails(name);
        return session;
    }

    public static OpeningGameSession Load(NeImage image, ReadOnlySpan<byte> save, uint randomSeed,
        ReadOnlySpan<ushort> additionalSpells = default)
    {
        var session = RestoreApplicationSave(image, save, randomSeed);
        foreach (ushort spell in additionalSpells)
            WorldEffectQueue.LearnSpell(session.world.Player.Data, image, spell, session.levels.AppendMessage);
        return session;
    }

    public OpeningSnapshot Step(int action) => MovePlayerInput(checked((ushort)action));
    public byte[] Save() => EncodeApplicationSave();

    // Native painting can finish pending game actions. Both clients process it once at
    // the command boundary and draw the returned data for as many frames as needed.
    internal (RecoveredSceneGraphics Graphics, OpeningSnapshot State) ResolveScene()
    {
        lock (gate) return (Scene(), Snapshot());
    }

    public TacticalView ResolveTurn()
    {
        lock (gate)
        {
            var (graphics, state) = ResolveScene();
            var scene = graphics.Scene;
            var terrain = scene.Cells.Select(cell => new TerrainView(cell.Terrain,
                (cell.Flags & 2) != 0, (definitions[cell.Terrain] & 64) != 0,
                TerrainRules.CanEnter(1, cell.Terrain, definitions[cell.Terrain], Data[0x4037 + cell.Terrain], cell.ObjectIndex))).ToArray();
            for (int i = 0; i < terrain.Length; i++)
            {
                var c = scene.Cells[i];
                if (!terrain[i].Explored || c.ObjectIndex == 0) continue;
                var obj = MapObject(c.ObjectIndex);
                int type = obj[5] >> 2;
                int shop = type switch { 1 => 2, 3 => 0, 4 => 1, 6 => 3, >= 15 and <= 18 => type - 11, _ => -1 };
                string? site = shop >= 0 ? OriginalTextRecovery.Read(image, titleIds[shop]) :
                    type switch { 5 => "Temple", 7 or 19 => "Passage", _ => null };
                terrain[i] = terrain[i] with { Site = site,
                    Trap = TrapView.Read(image, Data, c.Flags, categories[c.Terrain], obj[4], actTwo: false),
                    Loot = shop < 0 ? GroundStack.Read(items, ItemStore.Word(obj, 2), ItemName) : null };
            }
            return new(state, scene.Width, scene.Height, terrain, VisibleActors().ToArray(), TacticalView.ReadBelt(items, ItemName),
                ExperienceView.Read(ItemStore.Read32(Data, 0x4d06), state.Level, Word(0x4c60), Word(0xae)),
                PlayerEffects.Read(Data, items, actTwo: false));
        }
    }

    // A vacant generic slot can accept a book, but Equip without a requested slot needs a preferred position.
    public bool CanAutoEquip(ItemView item) => item.EquipmentSlots is { Length: > 0 } slots &&
        GearSlotsFor(GetItemKind(item.Handle).Kind).Any(slots.Contains);

    // Spell selectors can expose belt and container items between map updates.
    public ItemDetails GetItemDetails(ushort handle)
    {
        lock (gate) return ItemDetails.Read(items, handle);
    }

    public ItemKind GetItemKind(ushort handle)
    {
        lock (gate)
        {
            var item = items.Record(handle);
            return new(item[0], item[1]);
        }
    }

    IEnumerable<ActorView> VisibleActors()
    {
        if (Word(0x4eba) == 0) yield break;
        var tiles = new LiveTileGraphics(image);
        byte[] list = items.Record(Word(0x4eba));
        for (int i = 0; i < ItemStore.Word(list, 0); i++)
        {
            ushort handle = ItemStore.Word(list, 4 + i * 2);
            var actor = items.Record(handle);
            if (tiles.IsVisible(world.Player.Data, new(actor[23], actor[22]), actor))
                yield return new(actor[23], actor[22], actor[1], EntityDataRecovery.ReadName(image, actor[1]),
                    handle, ItemStore.Word(actor, 2), ItemStore.Word(actor, 4));
        }
    }
}
