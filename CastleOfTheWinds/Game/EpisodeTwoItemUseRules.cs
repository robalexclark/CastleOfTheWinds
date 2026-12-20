using System.Buffers.Binary;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Game;

public static class EpisodeTwoItemUseRules
{
    // shortcut: exact captured item records only, broaden when additional native item-use cases are recovered.
    static readonly byte[] DetectMonstersPotion = Convert.FromHexString(
        "0104e80300000000540232005d907800ffff000000005d10000001000000000000000000000000000000");
    static readonly byte[] DetectMonstersScroll = Convert.FromHexString(
        "0208e803000000005402110069100000080000000000");
    static readonly byte[] DistillationOfWater = Convert.FromHexString(
        "01000000000000005000100000000000000000000000");
    static readonly byte[] DetectObjectsPotion = Convert.FromHexString(
        "0105e80300000000540211005c100000010000000000");
    static readonly byte[] PhaseDoorScroll = Convert.FromHexString(
        "02065802000000005402110069100000040000000000");
    static readonly byte[] ShieldScroll = Convert.FromHexString(
        "02049001000000005402110069100000050000000000");
    static readonly byte[] TeleportScroll = Convert.FromHexString(
        "02100000000000005402110069100000060000000000");
    static readonly byte[] DetectObjectsScroll = Convert.FromHexString(
        "0207e80300000000540211005c100000000000000000");
    static readonly byte[] DetectTrapsScroll = Convert.FromHexString(
        "0209e803000000005402110069100000090000000000");
    static readonly byte[] DetectTrapsPotion = Convert.FromHexString(
        "0108e80300000000540211005f100000010000000000");
    static readonly byte[] MapQuadrantScroll = Convert.FromHexString(
        "0212080700000000540211003a100000010000000000");
    static readonly byte[] MapLevelScroll = Convert.FromHexString(
        "0226c40900000000540211003a100000020000000000");
    static readonly byte[] SpellLearningBook = Convert.FromHexString(
        "02019001000000005402110068100000010000000000");
    static readonly byte[] LevitationPotion = Convert.FromHexString(
        "0101900100000000540232003e907800ffff000000003e10000001000000000000000000000000000000");
    static readonly byte[] LevitationScroll = Convert.FromHexString(
        "020b90010000000054021100691000000b0000000000");
    static readonly byte[] Type102Potion = Convert.FromHexString(
        "01039001000000005402320066907800ffff000000006610000001000000000000000000000000000000");
    static readonly byte[] TrueSightPotion = Convert.FromHexString(
        "0109d007000000005402320049907800ffff000000004910000001000000000000000000000000000000");
    static readonly byte[] SpeedPotion = Convert.FromHexString(
        "010fd00700000000540232003c907800ceff000000003c10000032000000000000000000000000000000");
    static readonly byte[][] ResistancePotions =
    [
        Convert.FromHexString("0112dc05000000005402320023907800ffff000000002310000001000000000000000000000000000000"),
        Convert.FromHexString("0113dc05000000005402320024907800ffff000000002410000001000000000000000000000000000000"),
        Convert.FromHexString("0114dc05000000005402320025907800ffff000000002510000001000000000000000000000000000000"),
        Convert.FromHexString("0115dc05000000005402320026907800ffff000000002610000001000000000000000000000000000000"),
        Convert.FromHexString("0116dc05000000005402320027907800ffff000000002710000001000000000000000000000000000000")
    ];
    static readonly byte[] HealMinorWoundsPotion = Convert.FromHexString(
        "01029001000000005402110064100000140008000000");
    static readonly byte[] HealMediumWoundsPotion = Convert.FromHexString(
        "010a2003000000005402110064100000280010000000");
    static readonly byte[] NoEffectHealMinorPotion = Convert.FromHexString(
        "010200000000000000013200000028000000000000006910000009000000000000000000000000000000");
    static readonly byte[][] RestoreAttributePotions =
    [
        Convert.FromHexString("0117a00f00000000540211006e100000010000000000"),
        Convert.FromHexString("0118a00f00000000540211006f100000010000000000"),
        Convert.FromHexString("0119a00f000000005402110070100000010000000000"),
        Convert.FromHexString("011aa00f000000005402110071100000010000000000")
    ];
    static readonly byte[][] AttributeChangePotions =
    [
        Convert.FromHexString("01220000000000005402110004100000fcff04000000"),
        Convert.FromHexString("01230000000000005402110005100000fcff04000000"),
        Convert.FromHexString("01240000000000005402110006100000fcff04000000"),
        Convert.FromHexString("01250000000000005402110007100000fcff04000000"),
        Convert.FromHexString("0126204e000000005402110004100000040001000000"),
        Convert.FromHexString("0127204e000000005402110005100000040001000000"),
        Convert.FromHexString("0128204e000000005402110006100000040001000000"),
        Convert.FromHexString("0129204e000000005402110007100000040001000000")
    ];

    public const string NoEffectMessage = "Nothing happens...";
    internal const string NeutralizePoisonMessage = "Your body feels purged of toxins";
    internal const string LevitationExpiredMessage = "You float gently to the ground";
    internal const string SlowExpiredMessage = "You feel faster";
    internal const string DetectMonstersExpiredMessage = "You can no longer sense monsters";
    internal const string ShieldExpiredMessage = "You feel less protected!";
    internal const string FireResistanceExpiredMessage = "You feel less resistant to Fire!";
    internal const string ColdResistanceExpiredMessage = "You feel less resistant to Cold!";
    internal const string LightningResistanceExpiredMessage = "You feel less resistant to Lightning!";
    internal const string AcidResistanceExpiredMessage = "You feel less resistant to Acid!";
    internal const string FearResistanceExpiredMessage = "You feel less resistant to Fear!";
    internal const string RuneOfReturnCastMessage = "You feel the air charge around you...";
    internal const string RuneOfReturnExpiredMessage = "You feel yourself yanked in a direction you didn't know existed!";
    internal const string RuneOfReturnHelmMessage = "The charge is absorbed by the helm!";
    // InventoryStorage restores capacity to the two saved effects, dropping the spare slot.
    public static bool IsDetectMonstersPotion(ReadOnlySpan<byte> item) =>
        item.SequenceEqual(DetectMonstersPotion) ||
        item.Length == 32 && item[10] == 0x22 && item[..10].SequenceEqual(DetectMonstersPotion.AsSpan(0, 10)) &&
        item[11..].SequenceEqual(DetectMonstersPotion.AsSpan(11, 21));
    public static bool IsDetectMonstersScroll(ReadOnlySpan<byte> item) => item.SequenceEqual(DetectMonstersScroll);
    public static bool IsDistillationOfWater(ReadOnlySpan<byte> item) => item.SequenceEqual(DistillationOfWater);
    public static bool IsDetectObjectsPotion(ReadOnlySpan<byte> item) => item.SequenceEqual(DetectObjectsPotion);
    public static bool IsPhaseDoorScroll(ReadOnlySpan<byte> item) => item.SequenceEqual(PhaseDoorScroll);
    public static bool IsShieldScroll(ReadOnlySpan<byte> item) => item.SequenceEqual(ShieldScroll);
    public static bool IsTeleportScroll(ReadOnlySpan<byte> item) => item.Length == TeleportScroll.Length && item[0] == 2 && item[1] == 16 &&
        item[4..].SequenceEqual(TeleportScroll.AsSpan(4));
    public static bool IsDetectObjectsScroll(ReadOnlySpan<byte> item) => item.SequenceEqual(DetectObjectsScroll);
    public static bool IsDetectTrapsScroll(ReadOnlySpan<byte> item) => item.SequenceEqual(DetectTrapsScroll);
    public static bool IsDetectTrapsPotion(ReadOnlySpan<byte> item) => item.SequenceEqual(DetectTrapsPotion);
    public static bool IsMapQuadrantScroll(ReadOnlySpan<byte> item) => item.SequenceEqual(MapQuadrantScroll);
    public static bool IsMapLevelScroll(ReadOnlySpan<byte> item) => item.SequenceEqual(MapLevelScroll);
    public static bool IsSpellLearningBook(ReadOnlySpan<byte> item, int tier = 1) => tier is >= 1 and <= 5 &&
        item.Length == 22 && item[0] == 2 && item[1] == 1 &&
        BinaryPrimitives.ReadUInt32LittleEndian(item[2..]) == 400 * tier * tier &&
        item[6..16].SequenceEqual(SpellLearningBook.AsSpan(6, 10)) && item[18..].SequenceEqual(SpellLearningBook.AsSpan(18)) &&
        BinaryPrimitives.ReadUInt16LittleEndian(item[16..]) < 32;
    internal static bool IsDungeonLevitationPotion(ReadOnlySpan<byte> item) =>
        item.Length == 32 && item[10] == 0x22 && item[..10].SequenceEqual(LevitationPotion.AsSpan(0, 10)) &&
        item[11..].SequenceEqual(LevitationPotion.AsSpan(11, 21));
    public static bool IsLevitationPotion(ReadOnlySpan<byte> item) => item.SequenceEqual(LevitationPotion);
    public static bool IsLevitationScroll(ReadOnlySpan<byte> item) => item.SequenceEqual(LevitationScroll);
    public static bool IsType102Potion(ReadOnlySpan<byte> item) => item.SequenceEqual(Type102Potion);
    public static bool IsTrueSightPotion(ReadOnlySpan<byte> item) => item.SequenceEqual(TrueSightPotion);
    public static bool IsSpeedPotion(ReadOnlySpan<byte> item) => item.SequenceEqual(SpeedPotion);
    public static bool TryReadResistancePotion(ReadOnlySpan<byte> item, out int resistance)
    {
        for (resistance = 0; resistance < ResistancePotions.Length; resistance++)
            if (item.SequenceEqual(ResistancePotions[resistance])) return true;
        resistance = -1;
        return false;
    }
    public static bool IsInvisibilityPotion(ReadOnlySpan<byte> item) => InvisibilityPotionRules.Matches(item);
    public static bool IsHealMinorWoundsPotion(ReadOnlySpan<byte> item) => item.SequenceEqual(HealMinorWoundsPotion);
    public static bool IsHealMediumWoundsPotion(ReadOnlySpan<byte> item) => item.SequenceEqual(HealMediumWoundsPotion);
    public static bool TryReadRestoreAttributePotion(ReadOnlySpan<byte> item, out int attribute)
    {
        for (attribute = 0; attribute < RestoreAttributePotions.Length; attribute++)
            if (item.SequenceEqual(RestoreAttributePotions[attribute])) return true;
        attribute = -1;
        return false;
    }
    public static bool TryReadAttributeChangePotion(ReadOnlySpan<byte> item, out int attribute, out bool increase)
    {
        for (int index = 0; index < AttributeChangePotions.Length; index++)
            if (item.SequenceEqual(AttributeChangePotions[index]))
            {
                attribute = index % 4;
                increase = index >= 4;
                return true;
            }
        attribute = -1;
        increase = false;
        return false;
    }
    public static bool IsNeutralizePoisonPotion(ReadOnlySpan<byte> item) => CurePoisonItemRules.Matches(item) && item[0] == 1;
    public static bool IsNeutralizePoisonScroll(ReadOnlySpan<byte> item) => CurePoisonItemRules.Matches(item) && item[0] == 2;
    public static bool IsHealingPotion(ReadOnlySpan<byte> item) => item.Length == 22 && item[0] == 1 && HealingItemRules.TryRead(item, out _, out _);
    public static bool IsHealingScroll(ReadOnlySpan<byte> item) => item.Length == 22 && item[0] == 2 && HealingItemRules.TryRead(item, out _, out _);
    public static bool IsSupported(ReadOnlySpan<byte> item) => IsDetectMonstersPotion(item) || IsDetectMonstersScroll(item) ||
        IsDistillationOfWater(item) || IsDetectObjectsPotion(item) || IsDetectObjectsScroll(item) || IsDetectTrapsScroll(item) || IsDetectTrapsPotion(item) || IsMapQuadrantScroll(item) || IsMapLevelScroll(item) || IsSpellLearningBook(item) || IsLevitationPotion(item) || IsLevitationScroll(item) || IsPhaseDoorScroll(item) || IsHealMinorWoundsPotion(item) || IsHealMediumWoundsPotion(item) ||
        IsType102Potion(item) || IsTrueSightPotion(item) || IsInvisibilityPotion(item) || IsSpeedPotion(item) || TryReadResistancePotion(item, out _) ||
        IsTeleportScroll(item) || IsShieldScroll(item) || IsHealingPotion(item) || IsHealingScroll(item) || ManaRestorationItemRules.TryRead(item, out _, out _) ||
        IsNeutralizePoisonPotion(item) || IsNeutralizePoisonScroll(item) || TryReadRestoreAttributePotion(item, out _) ||
        TryReadAttributeChangePotion(item, out _, out _) || item.SequenceEqual(NoEffectHealMinorPotion);

    internal static string[] ApplyAttributeChangePotion(Span<byte> data, int attribute, bool increase, ItemStore items)
    {
        if ((uint)attribute >= 4 || data.Length != 65536)
            throw new NotSupportedException("C2 stat-change potions are recovered only for legal level-two attributes.");
        sbyte baseValue = unchecked((sbyte)data[0x4DEE + attribute]);
        sbyte modifier4 = unchecked((sbyte)data[0x4DF6 + attribute]);
        sbyte modifier2 = unchecked((sbyte)data[0x4DFA + attribute]);
        sbyte modifier8 = unchecked((sbyte)data[0x4DFE + attribute]);
        byte effectiveValue = data[0x4DF2 + attribute];
        if (baseValue is < 20 or > 72 || modifier4 != 0 || modifier2 != 0 || modifier8 != 0 || effectiveValue > 100)
            throw new NotSupportedException("C2 stat-change potions are recovered only for legal base attributes with no active modifiers.");

        var components = new AttributeComponents(baseValue, 0, 0, 0, effectiveValue);
        var derived = ReadDerivedAttributes(data);
        short delta = increase ? (short)4 : (short)-4;
        var changed = AttributeEffectRules.Change(attribute, components, derived, increase ? (ushort)1 : (ushort)4, delta);
        bool fatalConstitution = changed.DeathRequests != 0 && attribute == 2 && changed.Derived.Health <= 0;
        if (changed.DeathRequests != 0 && !fatalConstitution)
            throw new NotSupportedException("C2 stat-change potion death handling is not recovered for this attribute state.");
        WriteAttributeState(data, attribute, changed.Components, changed.Derived, items);
        var messages = new List<string>(2) { AttributeChangeMessage(attribute, increase) };
        if (changed.Components.Effective < 20) messages.Add(CriticalAttributeMessage(attribute));
        if (fatalConstitution)
        {
            data[0x4FCE] = 4;
            data.Slice(0x4E94, 80).Clear();
            "Killed by a fatally low Constitution\0"u8.CopyTo(data[0x4E94..]);
        }
        return messages.ToArray();
    }

    internal static string[] ApplySpellConstitutionLoss(Span<byte> data, ushort loss, ItemStore items)
    {
        const int attribute = 2;
        if (data.Length != 65536 || loss is < 5 or > 10)
            throw new NotSupportedException("C2 spell Constitution loss is recovered only for native 5-to-10 point losses.");
        sbyte baseValue = unchecked((sbyte)data[0x4DEE + attribute]);
        sbyte modifier4 = unchecked((sbyte)data[0x4DF6 + attribute]);
        sbyte modifier2 = unchecked((sbyte)data[0x4DFA + attribute]);
        sbyte modifier8 = unchecked((sbyte)data[0x4DFE + attribute]);
        int effective = baseValue + modifier4 + modifier2 + modifier8;
        if (baseValue is < 20 or > 72 || data[0x4DF2 + attribute] != Math.Clamp(effective, 0, 100))
            throw new NotSupportedException("C2 spell Constitution loss requires a consistent legal player attribute record.");

        var components = new AttributeComponents(baseValue, modifier4, modifier2, modifier8, data[0x4DF2 + attribute]);
        var changed = AttributeEffectRules.Change(attribute, components, ReadDerivedAttributes(data), 4, unchecked((short)-loss));
        bool fatalConstitution = changed.Components.Base + changed.Components.Modifier4 +
            changed.Components.Modifier2 + changed.Components.Modifier8 < 0 || changed.Derived.Health <= 0;
        if (changed.DeathRequests != 0 && !fatalConstitution)
            throw new NotSupportedException("C2 spell Constitution-loss death handling is not recovered.");
        WriteAttributeState(data, attribute, changed.Components, changed.Derived, items);
        if (fatalConstitution)
        {
            data[0x4FCE] = 4;
            data.Slice(0x4E94, 80).Clear();
            "Killed by a fatally low Constitution\0"u8.CopyTo(data[0x4E94..]);
        }
        return changed.Components.Effective < 20
            ? ["You feel frailer!", CriticalAttributeMessage(attribute)]
            : ["You feel frailer!"];
    }

    internal static string[] ApplyRestoreAttribute(Span<byte> data, int attribute, ItemStore items)
    {
        if ((uint)attribute >= 4 || data.Length != 65536)
            throw new NotSupportedException("C2 single-attribute restoration is recovered only for legal level-two attributes.");
        int offset = attribute;
        sbyte baseValue = unchecked((sbyte)data[0x4DEE + offset]);
        sbyte modifier4 = unchecked((sbyte)data[0x4DF6 + attribute]);
        sbyte modifier2 = unchecked((sbyte)data[0x4DFA + attribute]);
        sbyte modifier8 = unchecked((sbyte)data[0x4DFE + attribute]);
        int effective = baseValue + modifier4 + modifier2 + modifier8;
        bool noModifier = modifier4 == 0 && modifier2 == 0 && modifier8 == 0;
        if (baseValue is < 20 or > 72 ||
            !((modifier4, modifier2) is (0, 0) or (-4, 0) or (-5, 0) or (0, -5) or (-3, -2)) || modifier8 != 0 ||
            data[0x4DF2 + attribute] > 100 ||
            !noModifier && data[0x4DF2 + attribute] != Math.Clamp(effective, 0, 100))
            throw new NotSupportedException("C2 single-attribute restoration is recovered only for legal level-two attributes and captured modifier values.");

        var components = new AttributeComponents(baseValue, modifier4, modifier2, modifier8, data[0x4DF2 + offset]);
        var derived = ReadDerivedAttributes(data);
        var messages = new List<string>(2);
        if (modifier4 < 0)
        {
            var changed = AttributeEffectRules.Change(attribute, components, derived, 4, (short)-modifier4);
            if (changed.DeathRequests != 0) throw new NotSupportedException("C2 attribute restoration death handling is not recovered.");
            components = changed.Components; derived = changed.Derived;
            messages.Add(RestoreAttributeMessage(attribute));
            if (components.Effective < 20) messages.Add(CriticalAttributeMessage(attribute));
        }
        if (modifier2 < 0)
        {
            var changed = AttributeEffectRules.Change(attribute, components, derived, 2, (short)-modifier2);
            if (changed.DeathRequests != 0) throw new NotSupportedException("C2 attribute restoration death handling is not recovered.");
            components = changed.Components; derived = changed.Derived;
            messages.Add(RestoreAttributeMessage(attribute));
            if (components.Effective < 20) messages.Add(CriticalAttributeMessage(attribute));
        }

        WriteAttributeState(data, attribute, components, derived, items);
        return messages.ToArray();
    }

    internal static string[] ApplyCreatureAttributeEffect(Span<byte> data, int attribute, short delta,
        ushort flags, ItemStore items)
    {
        if ((uint)attribute >= 4 || data.Length != 65536 || flags is not (1 or 2 or 4 or 8))
            throw new NotSupportedException("C2 creature attribute effects require a recovered attribute and modifier flag.");
        sbyte baseValue = unchecked((sbyte)data[0x4DEE + attribute]);
        sbyte modifier4 = unchecked((sbyte)data[0x4DF6 + attribute]);
        sbyte modifier2 = unchecked((sbyte)data[0x4DFA + attribute]);
        sbyte modifier8 = unchecked((sbyte)data[0x4DFE + attribute]);
        var components = new AttributeComponents(baseValue, modifier4, modifier2, modifier8, data[0x4DF2 + attribute]);
        var changed = AttributeEffectRules.Change(attribute, components, ReadDerivedAttributes(data), flags, delta);
        if (changed.DeathRequests != 0)
            throw new NotSupportedException("C2 creature attribute-effect death handling is not recovered.");
        WriteAttributeState(data, attribute, changed.Components, changed.Derived, items);
        return changed.Components.Effective < 20
            ? [AttributeChangeMessage(attribute, delta > 0), CriticalAttributeMessage(attribute)]
            : [AttributeChangeMessage(attribute, delta > 0)];
    }

    static void WriteAttributeState(Span<byte> data, int attribute, AttributeComponents components,
        DerivedAttributeState derived, ItemStore items)
    {
        data[0x4DEE + attribute] = unchecked((byte)components.Base);
        data[0x4DF6 + attribute] = unchecked((byte)components.Modifier4);
        data[0x4DFA + attribute] = unchecked((byte)components.Modifier2);
        data[0x4DFE + attribute] = unchecked((byte)components.Modifier8);
        data[0x4DF2 + attribute] = components.Effective;
        ItemStore.Put(data, 0x4E02, unchecked((ushort)derived.Health));
        ItemStore.Put(data, 0x4E04, unchecked((ushort)derived.MaxHealth));
        ItemStore.Put(data, 0x4E06, unchecked((ushort)derived.Mana));
        ItemStore.Put(data, 0x4E08, unchecked((ushort)derived.MaxMana));
        ItemStore.Put(data, 0x4E14, unchecked((ushort)derived.Defense));
        ItemStore.Put(data, 0x4E16, unchecked((ushort)derived.Word4d10));
        ItemStore.Put(data, 0x4E18, unchecked((ushort)derived.Word4d12));
        if (attribute == 0)
        {
            byte[] inventory = items.Record(items.PlayerHandle);
            int strength = components.Effective;
            uint capacity = strength < 32 ? (uint)(25000 - (32 - strength) * 500) : strength > 48 ? (uint)(strength * 1000 - 23000) : 25000;
            ItemStore.Put32(inventory, 20, capacity);
            var load = InventoryCapacityRules.RecalculateLoad(ItemStore.Read32(inventory, 12), capacity, true,
                ItemStore.Word(data, 0x4E1E));
            ItemStore.Put(data, 0x4E1E, load.Value);
        }
    }

    static DerivedAttributeState ReadDerivedAttributes(ReadOnlySpan<byte> data) => new(
        SignedWord(data, 0x4E02), SignedWord(data, 0x4E04), SignedWord(data, 0x4E06), SignedWord(data, 0x4E08),
        SignedWord(data, 0x4E0A), SignedWord(data, 0x4E14), SignedWord(data, 0x4E16), SignedWord(data, 0x4E18));

    internal static string RestoreAttributeMessage(int attribute) => attribute switch
    {
        0 => "You feel stronger!",
        1 => "You feel smarter!",
        2 => "You feel hardier!",
        3 => "You feel nimbler!",
        _ => throw new ArgumentOutOfRangeException(nameof(attribute))
    };

    internal static string AttributeChangeMessage(int attribute, bool increase) => (attribute, increase) switch
    {
        (0, true) => "You feel stronger!", (1, true) => "You feel smarter!",
        (2, true) => "You feel hardier!", (3, true) => "You feel nimbler!",
        (0, false) => "You feel weaker!", (1, false) => "You feel stupider!",
        (2, false) => "You feel frailer!", (3, false) => "You feel clumsier!",
        _ => throw new ArgumentOutOfRangeException(nameof(attribute))
    };

    static short SignedWord(ReadOnlySpan<byte> data, int offset) => unchecked((short)ItemStore.Word(data, offset));

    internal static string CriticalAttributeMessage(int attribute) => $"Your {attribute switch
    {
        0 => "Strength",
        1 => "Intelligence",
        2 => "Constitution",
        3 => "Dexterity",
        _ => throw new ArgumentOutOfRangeException(nameof(attribute))
    }} is critically low!";

    internal static bool ApplyLevitation(byte[] data, ItemStore items, bool scroll, bool allowCapturedPotionStack = false)
    {
        bool announce = ApplyLevitationEffect(data, items, scroll ? (ushort)15 : (ushort)30, !scroll,
            allowCapturedPotionStack);
        data[scroll ? 0x3D8D : 0x3D7C] |= scroll ? (byte)0x08 : (byte)0x02;
        return announce;
    }

    internal static void ApplyType102Potion(byte[] data, ItemStore items)
    {
        if (BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4F1E)) != 0 ||
            data.AsSpan(0x4F20, 8).IndexOfAnyExcept((byte)0) >= 0 ||
            ItemStore.Word(data, 0x4DEC) != 0)
            throw new NotSupportedException("C2 Potion of Blindness with an existing timed effect is not recovered.");
        PlayerExpiryQueue.InsertEpisodeTwoType102(data, items, 30);
    }

    internal static void ApplyType102PotionStack(byte[] data, ItemStore items) =>
        PlayerExpiryQueue.InsertEpisodeTwoType102(data, items, 30);

    internal static void ApplyTrueSightPotion(byte[] data, ItemStore items)
    {
        PlayerExpiryQueue.InsertEpisodeTwoEffect(data, items, new TimedEffect(30, 73, 0xffff, 0, 0));
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4A46),
            unchecked((ushort)(BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4A46)) + 1)));
    }

    internal static void ApplyInvisibilityPotion(byte[] data, ItemStore items)
    {
        PlayerExpiryQueue.InsertEpisodeTwoEffect(data, items, new TimedEffect(30, 71, 0xffff, 0, 0));
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4A42),
            unchecked((ushort)(BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4A42)) + 1)));
    }

    internal static void ApplySpeedPotion(byte[] data, ItemStore items)
    {
        ushort queueHandle = ItemStore.Word(data, 0x4DEC);
        bool first = ItemStore.Word(data, 0x4E1A) == 100 && data.AsSpan(0x4F1E, 10).IndexOfAnyExcept((byte)0) < 0;
        bool stacked = ItemStore.Word(data, 0x4E1A) == 150 && ItemStore.Word(data, 0x4F1E) == 30 &&
            ItemStore.Word(data, 0x4F20) == 60 && ItemStore.Word(data, 0x4F22) == 0xFFCE &&
            ItemStore.Word(data, 0x4F24) == 0 && ItemStore.Word(data, 0x4F26) == 0;
        byte[]? queued = queueHandle == 0 ? null : items.Record(queueHandle);
        bool stackedTwice = ItemStore.Word(data, 0x4E1A) == 200 && ItemStore.Word(data, 0x4F1E) == 30 &&
            ItemStore.Word(data, 0x4F20) == 60 && ItemStore.Word(data, 0x4F22) == 0xFFCE &&
            ItemStore.Word(data, 0x4F24) == 0 && ItemStore.Word(data, 0x4F26) == 0 && queued is { Length: 14 } &&
            ItemStore.Word(queued, 0) == 1 && ItemStore.Word(queued, 2) == 1 && ItemStore.Word(queued, 4) == 0 &&
            ItemStore.Word(queued, 6) == 60 && ItemStore.Word(queued, 8) == 0xFFCE &&
            ItemStore.Word(queued, 10) == 0 && ItemStore.Word(queued, 12) == 0;
        if ((!first && !stacked && !stackedTwice) || queueHandle != 0 && !stackedTwice)
            throw new NotSupportedException("C2 Elixir of Speed supports only the captured base or up to two active doses.");
        ItemStore.Put(data, 0x4E1A, unchecked((ushort)(ItemStore.Word(data, 0x4E1A) + 50)));
        PlayerExpiryQueue.InsertEpisodeTwoEffect(data, items, new TimedEffect(30, 60, 0xFFCE, 0, 0));
    }

    internal static void ApplyResistancePotion(byte[] data, ItemStore items, int resistance)
    {
        if ((uint)resistance >= 5) throw new ArgumentOutOfRangeException(nameof(resistance));
        PlayerExpiryQueue.InsertEpisodeTwoResistance(data, items, 30, checked((ushort)(35 + resistance)));
        int counterOffset = 0x4A1E + resistance * 2;
        ItemStore.Put(data, counterOffset, checked((ushort)(ItemStore.Word(data, counterOffset) + 1)));
    }

    internal static string ResistancePotionMessage(int resistance) => resistance switch
    {
        0 => "You feel more resistant to Fire!",
        1 => "You feel more resistant to Cold!",
        2 => "You feel more resistant to Lightning!",
        3 => "You feel more resistant to Acid!",
        4 => "You feel more resistant to Fear!",
        _ => throw new ArgumentOutOfRangeException(nameof(resistance))
    };

    internal static void ApplyLevitationSpell(byte[] data, ushort playerLevel)
    {
        _ = ApplyLevitationEffect(data, null, unchecked((ushort)(playerLevel + 15)), false);
    }

    internal static bool ScheduleDetectMonsters(byte[] data, ItemStore items, ushort duration)
    {
        PlayerExpiryQueue.InsertEpisodeTwoDetectMonsters(data, items, duration);
        bool first = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4A48)) == 0;
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4A48), unchecked((ushort)(BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4A48)) + 1)));
        return first;
    }

    internal static bool ApplyShieldSpell(byte[] data, ItemStore items, ushort playerLevel)
    {
        if (PlayerExpiryQueue.CountEpisodeTwoShields(data, items) >= 5) return false;
        PlayerExpiryQueue.InsertEpisodeTwoShield(data, items, unchecked((ushort)(playerLevel + 10)));
        ItemStore.Put(data, 0x4E14, unchecked((ushort)(ItemStore.Word(data, 0x4E14) + 6)));
        return true;
    }

    internal static bool ApplyShieldScroll(byte[] data, ItemStore items)
    {
        if (PlayerExpiryQueue.CountEpisodeTwoShields(data, items) >= 5) return false;
        PlayerExpiryQueue.InsertEpisodeTwoShield(data, items, 10);
        ItemStore.Put(data, 0x4E14, unchecked((ushort)(ItemStore.Word(data, 0x4E14) + 6)));
        return true;
    }

    internal static string ApplyResistanceSpell(byte[] data, ItemStore items, int spellIndex)
    {
        if (spellIndex is < 18 or > 22) throw new ArgumentOutOfRangeException(nameof(spellIndex));
        int resistance = spellIndex - 18;
        int offset = 0x4A1E + resistance * 2;
        ItemStore.Put(data, offset, checked((ushort)(ItemStore.Word(data, offset) + 1)));
        PlayerExpiryQueue.InsertEpisodeTwoResistance(data, items, unchecked((ushort)(ItemStore.Word(data, 0x4E0A) + 10)),
            (ushort)(35 + resistance));
        return spellIndex switch
        {
            18 => "You feel more resistant to Fire!",
            19 => "You feel more resistant to Cold!",
            20 => "You feel more resistant to Lightning!",
            21 => "You feel more resistant to Acid!",
            _ => "You feel more resistant to Fear!"
        };
    }

    internal static void ApplyNeutralizePoison(byte[] data, ItemStore items)
    {
        TimedDamageQueue.RequireSupported(data, items, 0x40C, 0x40E);
        TimedDamageQueue.RemoveType(data, items, 0x40C, TimedDamageQueue.Damage32);
        TimedDamageQueue.RemoveType(data, items, 0x40E, TimedDamageQueue.Damage32);
    }

    static bool ApplyLevitationEffect(byte[] data, ItemStore? items, ushort duration, bool allowPotionStack,
        bool allowCapturedPotionStack = false)
    {
        if (data.Length != 65536)
            throw new ArgumentException("C2 Levitation requires a complete data segment.", nameof(data));
        bool capturedActorfulStack = allowCapturedPotionStack &&
            BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4A34)) == 1 &&
            BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4F1E)) == 30 &&
            BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4F20)) == 62 &&
            BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4F22)) == 0xFFFF &&
            BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4F24)) == 0 &&
            BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4DEC)) == 0;
        bool capturedLevelTwoStack = allowPotionStack &&
            BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4A34)) == 1 &&
            BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4F1E)) == 7 &&
            BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4F20)) == 62 &&
            BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4F22)) == 0xFFFF &&
            BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4F24)) == 0;
        if (capturedActorfulStack || capturedLevelTwoStack)
        {
            PlayerExpiryQueue.InsertEpisodeTwoLevitation(data, items ?? throw new InvalidOperationException("Missing C2 item store."), duration);
            return false;
        }
        if (BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4A34)) != 0 ||
            data.AsSpan(0x4F1E, 10).IndexOfAnyExcept((byte)0) >= 0)
            throw new NotSupportedException("C2 Levitation with an existing timed effect is not recovered.");

        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4A34), 1);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4F1E), duration);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4F20), 62);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4F22), 0xFFFF);
        return true;
    }

    internal static bool ApplyDetectMonstersPotion(Span<byte> data) => ApplyDetectMonsters(data, 30, 0x3D7C, 0x10);

    internal static void ApplyDetectMonstersScroll(Span<byte> data) { _ = ApplyDetectMonsters(data, 15, 0x3D8D, 0x01); }

    static bool ApplyDetectMonsters(Span<byte> data, ushort duration, int discoveryOffset, byte discoveryMask)
    {
        if (data.Length != 65536)
            throw new NotSupportedException("C2 Detect Monsters use requires a complete data segment.");

        ushort counter = BinaryPrimitives.ReadUInt16LittleEndian(data[0x4A48..]);
        // 1050:1538 forwards the captured active potion through 1068:070a to 1068:0000.
        // Admit only its observed one-count, 30-unit current-effect state with an empty pending queue.
        bool activePotion = duration == 30 && discoveryOffset == 0x3D7C && discoveryMask == 0x10 &&
            (data[discoveryOffset] & discoveryMask) != 0 && counter == 1 &&
            BinaryPrimitives.ReadUInt16LittleEndian(data[0x4F1E..]) == 30 &&
            BinaryPrimitives.ReadUInt16LittleEndian(data[0x4F20..]) == 93 &&
            BinaryPrimitives.ReadUInt16LittleEndian(data[0x4F22..]) == 0xFFFF &&
            BinaryPrimitives.ReadUInt32LittleEndian(data[0x4F24..]) == 0;
        if (activePotion)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(data[0x4A48..], 2);
            return false;
        }

        if ((data[discoveryOffset] & discoveryMask) != 0 || counter != 0 ||
            data[0x4F1E..0x4F28].IndexOfAnyExcept((byte)0) >= 0)
            throw new NotSupportedException("C2 Detect Monsters use with an existing detection effect is not recovered.");

        data[discoveryOffset] |= discoveryMask;
        BinaryPrimitives.WriteUInt16LittleEndian(data[0x4A48..], 1);
        BinaryPrimitives.WriteUInt16LittleEndian(data[0x4F1E..], duration);
        BinaryPrimitives.WriteUInt16LittleEndian(data[0x4F20..], 93);
        BinaryPrimitives.WriteUInt16LittleEndian(data[0x4F22..], 0xFFFF);
        return true;
    }
}
