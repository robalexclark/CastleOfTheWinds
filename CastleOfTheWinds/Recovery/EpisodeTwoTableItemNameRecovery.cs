using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

internal static class EpisodeTwoTableItemNameRecovery
{
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
    static readonly string[] PotionNames = [
        "Distillation of Water", "Potion of Levitation", "Elixir of Heal Minor Wounds", "Potion of Blindness",
        "Draught of Detect Monsters", "Draught of Detect Objects", "Potion of Confusion", "Potion of Banishing Fear",
        "Draught of Detect Traps", "Potion of True Sight", "Elixir of Heal Medium Wounds", "Elixir of Neutralize Poison",
        "Essence of Lesser Restore Mana", "Distillation of Invisibility", "Distillation of Heroism", "Elixir of Speed",
        "Elixir of Heal Major Wounds", "Distillation of Greater Restore Mana", "Distillation of Resist Fire",
        "Distillation of Resist Cold", "Distillation of Resist Lightning", "Distillation of Resist Acid",
        "Distillation of Resist Fear", "Essence of Restore Strength", "Essence of Restore Intelligence",
        "Essence of Restore Constitution", "Essence of Restore Dexterity", "Elixir of Healing",
        "Essence of Restore All Mana", "Essence of Restoration", "Distillation of Red Dragon Blood",
        "Distillation of White Dragon Blood", "Distillation of Blue Dragon Blood", "Distillation of Black Dragon Blood",
        "Potion of Lose Strength", "Potion of Lose Intelligence", "Potion of Lose Constitution", "Potion of Lose Dexterity",
        "Draught of Gain Strength", "Draught of Gain Intelligence", "Draught of Gain Constitution",
        "Draught of Gain Dexterity", "Draught of Gain Level"];
    static readonly string[] ScrollNames = [
        "Blank Scroll", "Scroll of Summon Monster", "Scroll of Magic Arrow", "Scroll of Shield",
        "Scroll of Heal Minor Wounds", "Scroll of Phase Door", "Scroll of Detect Objects", "Scroll of Detect Monsters",
        "Scroll of Detect Traps", "Scroll of Rune of Return", "Scroll of Levitation", "Scroll of Identify",
        "Scroll of Create Traps", "Scroll of Cold Bolt", "Scroll of Neutralize Poison", "Scroll of Clairvoyance",
        "Scroll of Teleport", "Scroll of Map Quadrant", "Scroll of Lightning Bolt", "Scroll of Fire Bolt",
        "Scroll of Cold Ball", "Scroll of Sleep Monster", "Scroll of Slow Monster", "Scroll of Sleep",
        "Scroll of Resist Fire", "Scroll of Resist Cold", "Scroll of Resist Lightning", "Scroll of Resist Acid",
        "Scroll of Resist Fear", "Scroll of Haste Monster", "Scroll of Heal Medium Wounds", "Scroll of Remove Curse",
        "Scroll of Ball Lightning", "Scroll of Teleport Away", "Scroll of Clone Monster", "Scroll of Fireball",
        "Scroll of Transmogrify Monster", "Scroll of Map Level"];
    static readonly string[] SpellNames = [
        "Heal Minor Wounds", "Detect Objects", "Light", "Magic Arrow", "Phase Door", "Shield", "Clairvoyance",
        "Cold Bolt", "Detect Monsters", "Detect Traps", "Identify", "Levitation", "Neutralize Poison", "Cold Ball",
        "Heal Medium Wounds", "Fire Bolt", "Lightning Bolt", "Remove Curse", "Resist Fire", "Resist Cold",
        "Resist Lightning", "Resist Acid", "Resist Fear", "Sleep Monster", "Slow Monster", "Teleport", "Rune of Return",
        "Heal Major Wounds", "Fireball", "Ball Lightning", "Healing", "Transmogrify Monster", "Create Traps",
        "Haste Monster", "Teleport Away", "Clone Monster"];
    static readonly string[] AmuletNames = [
        "Necklace of Adornment", "Amulet of burden", "Charm of Resist Fire", "Pendant of Resist Cold",
        "Brooch of Resist Lightning", "Medallion of Resist Acid", "Talisman of Resist Fear",
        "Scarab of Resist Drain Life", "Talisman of Resist Confusion", "Amulet of Activation", "Amulet of Kings"];
    static readonly string[] RingNames = ["Ring of Adornment", "Ring of Protection", "Ring of Strength", "Ring of Intelligence",
        "Ring of Constitution", "Ring of Dexterity", "Ring of Invisibility"];
    static readonly string[] BeltNames = ["Broken Belt", "2 Slot Belt", "3 Slot Belt", "4 Slot Belt", "Utility Belt", "Wand Quiver Belt"];
    static readonly string[] BootNames = ["Broken Boots", "Normal Leather Boots", "Normal Boots of Levitation", "Normal 7 League Boots",
        "Normal Boots of Displacement", "Normal Boots of Slowness", "Normal Boots of Speed", "Normal Boots of Stealth",
        "Normal Boots of Heroism", "Normal Boots of Invisibility"];
    static readonly string[] CloakNames = ["Ripped Cloak", "Wool Cloak", "Cape of Protection", "Cloak of True Sight",
        "Cloak of Displacement", "Cloak of Stealth", "Cloak of Skill", "Cloak of Invisibility"];
    static readonly string[] ContainerNames = ["Broken Pack", "Small Pack", "Small Bag", "Medium Pack", "Medium Bag",
        "Small Chest", "Large Pack", "Large Bag", "Medium Chest", "Large Chest", "Small Pack Of Holding",
        "Medium Pack Of Holding", "Large Pack Of Holding", "Purse"];
    static readonly string[] WandNames = ["", "Light", "Magic Arrow", "Detect Objects", "Detect Monsters", "Detect Traps",
        "Create Traps", "Summon Monster", "Sleep Monster", "Cold Bolt", "Lightning Bolt", "Slow Monster", "Haste Monster",
        "Teleport Away", "Fire Bolt", "Clone Monster", "Cold Ball", "Transmogrify Monster", "Ball Lightning", "Fireball"];
    static readonly string[] StaffNames = ["", "Heal Medium Wounds", "Identify", "Summon Undead", "Rune of Return",
        "Heal Major Wounds", "Healing"];
    static readonly string[] QuantityStaffNames = [
        "583 g.p. worth of %s", "574 pieces of %s", "575 pieces of %s", "576 pieces of %s", "577 pieces of %s",
        "578 pieces of %s", "579 g.p. worth of %s", "1311300 g.p. worth of %s", "581 g.p. worth of %s", "582 g.p. worth of %s"];
    static readonly byte[] CapturedParchmentGetItem = Convert.FromHexString("14000000000000000000000000000000000000000000");

    public static bool IsSupported(ReadOnlySpan<byte> item) => IsSupported(item, ReadOnlySpan<byte>.Empty);

    public static bool IsSupported(ReadOnlySpan<byte> item, ReadOnlySpan<byte> data) => IsSupported(item, data, false);

    public static bool IsTableNameSupported(ReadOnlySpan<byte> item, ReadOnlySpan<byte> data) => IsSupported(item, data, true);

    public static bool IsGetNameSupported(ReadOnlySpan<byte> item, ReadOnlySpan<byte> data) =>
        item.SequenceEqual(CapturedParchmentGetItem) || IsSupported(item, data, true);

    static bool IsSupported(ReadOnlySpan<byte> item, ReadOnlySpan<byte> data, bool tableNameMode) =>
        item.Length >= 12 && (tableNameMode || ItemStore.Word(item, 6) == 0) && (item[0] switch
        {
            1 => item.Length >= 22 && item[1] < PotionNames.Length,
            2 => item.Length >= 22 && (item[1] == 1 ? IsSupportedSpellbook(item, data) : item[1] < 39),
            3 => item.Length >= 16 && item[1] < WandNames.Length,
            4 => item.Length >= 16 && item[1] < 17,
            5 => item.Length >= 22 && item[1] < AmuletNames.Length,
            6 => item.Length >= 10 && (item[9] & 0x80) == 0 && item[1] < 18,
            7 => item.Length >= 10 && (item[9] & 0x80) == 0 && item[1] < 11,
            8 => item.Length >= 10 && (item[9] & 0x80) == 0 && item[1] < 14,
            9 => item.Length >= 10 && (item[9] & 0x80) == 0 && item[1] < 9,
            10 => item.Length >= 10 && (item[9] & 0x80) == 0 && item[1] < 3,
            11 => item.Length >= 10 && (item[9] & 0x80) == 0 && item[1] < 7,
            12 => item.Length >= 22 && item[1] < CloakNames.Length,
            13 => item[1] < RingNames.Length,
            14 => item[1] < BootNames.Length,
            15 => item[1] < BeltNames.Length,
            16 => item.Length >= 22 && item[1] < ContainerNames.Length,
            17 => item.Length >= 22 && item[1] == 0,
            19 => item.Length >= 22 && item[1] <= 1,
            _ => false
        });

    public static bool IsCapturedAmulet(ReadOnlySpan<byte> item) =>
        item.Length >= 22 && item[0] == 5 && item[1] == 10 && ItemStore.Word(item, 6) == 0 && item[9] == 0x03;

    static bool IsSupportedSpellbook(ReadOnlySpan<byte> item, ReadOnlySpan<byte> data)
    {
        uint spell = ItemStore.Read32(item, 16);
        if (spell >= SpellNames.Length) return false;
        int offset = 0x55C + (int)spell * 12;
        return (item[9] & 1) != 0 || data.Length > offset;
    }

    public static string ReadName(NeImage image, ReadOnlySpan<byte> item)
        => ReadName(image, item, ReadOnlySpan<byte>.Empty);

    public static string ReadName(NeImage image, ReadOnlySpan<byte> item, ReadOnlySpan<byte> data) =>
        ReadName(image, item, data, false);

    public static string ReadTableName(NeImage image, ReadOnlySpan<byte> item, ReadOnlySpan<byte> data) =>
        ReadName(image, item, data, true);

    public static string ReadGetName(NeImage image, ReadOnlySpan<byte> item, ReadOnlySpan<byte> data, ItemStore items)
    {
        if (!IsGetNameSupported(item, data)) throw new ArgumentException("Expected a supported C2 Get item name.", nameof(item));
        ushort handle = ItemStore.Word(item, 6);
        if (handle == 0 || item[0] is < 1 or > 16) return ReadName(image, item, data, true);
        byte[] record = items.Record(handle);
        int end = Array.IndexOf(record, (byte)0);
        if (end < 0) throw new InvalidDataException("C2 custom item name is not terminated.");
        return System.Text.Encoding.Latin1.GetString(record, 0, end);
    }

    static string ReadName(NeImage image, ReadOnlySpan<byte> item, ReadOnlySpan<byte> data, bool tableNameMode)
    {
        if (image.Sha256 != SourceHash) throw new InvalidDataException("C2 item names require the supplied Episode Two executable.");
        if (item.Length >= 10 && item[0] is 17 or 19 or 20)
        {
            string fixedName = item[0] switch
            {
                17 => "Food",
                19 => (item[9] & 1) != 0 ? "An elemental portal" : "A magical device",
                20 => "A scrap of parchment",
                _ => throw new ArgumentException("Expected a C2 fixed-name item.", nameof(item))
            };
            string qualityPrefix = (item[9] & 1) == 0 ? "" : (item[9] & 6) switch
            {
                0 => "",
                2 => "Enchanted ",
                4 => "Cursed ",
                6 => "Uncursed ",
                _ => throw new InvalidDataException("C2 fixed-item name flag mask is invalid.")
            };
            return qualityPrefix + fixedName;
        }
        if (EquipmentNameRecovery.IsSupported(image, item)) return EquipmentNameRecovery.ReadBaseName(image, item);
        if (!IsSupported(item, data, tableNameMode)) throw new ArgumentException("Expected a supported C2 item name and subtype.", nameof(item));
        if (item[0] == 1)
        {
            if ((item[9] & 1) == 0 && !EpisodeTwoItemKnowledgeRules.IsKnown(data, 1, item[1])) return "A Potion";
            string potionPrefix = (item[9] & 6) switch { 0 or 2 => "", 4 => "Cursed ", 6 => "Uncursed ", _ => throw new InvalidDataException("C2 potion-name flag mask is invalid.") };
            return potionPrefix + PotionNames[item[1]];
        }
        if (item[0] == 2)
        {
            if (item[1] == 1)
            {
                uint spell = ItemStore.Read32(item, 16);
                int knowledgeOffset = 0x55C + checked((int)spell * 12);
                if ((item[9] & 1) == 0 && data.Length > knowledgeOffset && data[knowledgeOffset] == 0xFF)
                    return "A Book of Spells";
                return "Spell Book: " + SpellNames[checked((int)spell)];
            }
            if ((item[9] & 1) == 0 && !EpisodeTwoItemKnowledgeRules.IsKnown(data, 2, item[1])) return "A Scroll";
            return ScrollNames[item[1] == 0 ? 0 : item[1] - 1];
        }
        if (item[0] is 3 or 4)
        {
            if ((item[9] & 1) == 0) return item[0] == 3 ? "Wand" : "Staff";
            string chargedPrefix = (item[9] & 6) switch
            {
                0 or 2 => "",
                4 => "Cursed ",
                6 => "Uncursed ",
                _ => throw new InvalidDataException("C2 charged-item flag mask is invalid.")
            };
            if (item[1] == 0) return chargedPrefix + (item[0] == 3 ? "Dead Wand" : "A Dead Staff");
            if (item[0] == 4 && item[1] >= StaffNames.Length)
                return chargedPrefix + QuantityStaffNames[item[1] - StaffNames.Length];
            string effectName = (item[0] == 3 ? WandNames : StaffNames)[item[1]];
            int charges = ItemStore.Word(item, 14) >> 2;
            return chargedPrefix + (item[0] == 3 ? "Wand" : "Staff") + " of " + effectName + " " + charges +
                (charges == 1 ? " charge" : " charges");
        }
        if (item[0] is 12 or 16)
        {
            string[] named = item[0] == 12 ? CloakNames : ContainerNames;
            if ((item[9] & 1) == 0) return item[0] == 12 ? "A Cloak" : named[item[1]];
            string containerPrefix = (item[9] & 6) switch
            {
                0 => "",
                2 => "Enchanted ",
                4 => "Cursed ",
                6 => "Uncursed ",
                _ => throw new InvalidDataException("C2 container-name flag mask is invalid.")
            };
            return containerPrefix + named[item[1]];
        }
        string[] names = item[0] switch { 5 => AmuletNames, 13 => RingNames, 14 => BootNames, 15 => BeltNames, _ => throw new ArgumentException(nameof(item)) };
        if (item[0] == 13 && (item[9] & 1) == 0) return "A Ring";
        if (item[0] == 5 && (item[9] & 1) == 0) return "An Amulet";
        if (item[0] == 14 && (item[9] & 1) == 0) return "Boots";
        string prefix = (item[9] & 1) == 0 ? "" : (item[9] & 6) switch
        {
            0 => "",
            2 => "Enchanted ",
            4 => "Cursed ",
            6 => "Uncursed ",
            _ => throw new InvalidDataException("C2 item-name flag mask is invalid.")
        };
        string name = names[item[1]];
        if (item[0] == 14 && ((item[9] & 7) is 3 or 5 or 7) && name.StartsWith("Normal ", StringComparison.Ordinal))
            name = name["Normal ".Length..];
        return prefix + name;
    }

    internal static string ReadSpellName(NeImage image, int index)
    {
        if (image.Sha256 != SourceHash || (uint)index >= SpellNames.Length)
            throw new ArgumentOutOfRangeException(nameof(index), "Expected a recovered C2 spell name.");
        return SpellNames[index];
    }
}
