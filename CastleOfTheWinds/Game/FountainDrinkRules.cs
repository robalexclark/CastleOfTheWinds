using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public readonly record struct FountainDrinkResult(bool Applied, bool TryRemove, ushort MessageId, bool CurePoison = false);

public static class FountainDrinkRules
{
    static ReadOnlySpan<byte> RuneOfReturnEffect => [0x69, 0, 0x1a, 0, 0, 0, 0, 0, 0];
    static ReadOnlySpan<byte> SpeedEffect => [0x3c, 0, 0x32, 0, 0, 0, 0, 0, 1];
    static ReadOnlySpan<byte> FastnessEffect => [0x40, 0, 0x32, 0, 0, 0, 0, 0, 1];
    static ReadOnlySpan<byte> PoisonCureEffect => [0x69, 0, 0x0c, 0, 0, 0, 0, 0, 0];
    static ReadOnlySpan<byte> ClairvoyanceEffect => [0x69, 0, 0x06, 0, 0, 0, 0, 0, 0];
    static ReadOnlySpan<byte> ThiefSummonEffect => [0x7c, 0, 0, 0, 0, 0, 0, 0, 0];
    static ReadOnlySpan<byte> ObjectRevealEffect => [0x69, 0, 1, 0, 0, 0, 0, 0, 0];
    static ReadOnlySpan<byte> TrapRevealEffect => [0x69, 0, 9, 0, 0, 0, 0, 0, 0];
    static ReadOnlySpan<byte> MonsterDetectionEffect => [0x69, 0, 8, 0, 0, 0, 0, 0, 0];
    internal static bool IsPoisonCure(byte category, byte[]? mapObject, ReadOnlySpan<byte> effect) =>
        category == 5 && mapObject is { Length: 8 } && (mapObject[4] & 0x7f) == 2 && effect.SequenceEqual(PoisonCureEffect);
    internal static bool IsClairvoyance(byte category, byte[]? mapObject, ReadOnlySpan<byte> effect) =>
        mapObject is { Length: 8 } && ((category, (byte)(mapObject[4] & 0x7f)) is (5, 4) or (9, 5)) && effect.SequenceEqual(ClairvoyanceEffect);
    internal static bool IsHealing(byte category, byte[]? mapObject, ReadOnlySpan<byte> effect) =>
        category is 5 or 9 && mapObject is { Length: 8 } && (mapObject[4] & 0x7f) != 0 && effect.Length == 9 &&
        BinaryPrimitives.ReadUInt16LittleEndian(effect) == 105 && BinaryPrimitives.ReadUInt16LittleEndian(effect[2..]) is 0 or 14 or 27 or 30;
    internal static bool IsAttributeChange(byte category, byte[]? mapObject, ReadOnlySpan<byte> effect) =>
        category is 5 or 9 && mapObject is { Length: 8 } && (mapObject[4] & 0x7f) != 0 && effect.Length == 9 &&
        BinaryPrimitives.ReadUInt16LittleEndian(effect) is >= 4 and <= 7;
    internal static bool IsProgressionCallback(byte category, byte[]? mapObject, ReadOnlySpan<byte> effect) =>
        category is 5 or 9 && mapObject is { Length: 8 } && (mapObject[4] & 0x7f) != 0 && effect.Length == 9 &&
        BinaryPrimitives.ReadUInt16LittleEndian(effect) is 103 or 104 or 106;
    internal static bool IsRuneOfReturn(byte category, byte[]? mapObject, ReadOnlySpan<byte> effect) =>
        category == 9 && mapObject is { Length: 8 } && (mapObject[4] & 0x7f) == 4 && effect.SequenceEqual(RuneOfReturnEffect);
    internal static bool IsSpeedIncrease(byte category, byte[]? mapObject, ReadOnlySpan<byte> effect) =>
        mapObject is { Length: 8 } && ((category, (byte)(mapObject[4] & 0x7f)) is (5, 9) or (9, 10)) && effect.SequenceEqual(SpeedEffect);
    internal static bool IsFastnessIncrease(byte category, byte[]? mapObject, ReadOnlySpan<byte> effect) =>
        mapObject is { Length: 8 } && ((category, (byte)(mapObject[4] & 0x7f)) is (5, 10) or (9, 11)) && effect.SequenceEqual(FastnessEffect);
    internal static bool IsThiefSummon(byte category, byte[]? mapObject, ReadOnlySpan<byte> effect) =>
        category == 9 && mapObject is { Length: 8 } && (mapObject[4] & 0x7f) == 2 && effect.SequenceEqual(ThiefSummonEffect);
    internal static bool IsType32Damage(byte category, byte[]? mapObject, ReadOnlySpan<byte> effect) =>
        category is 5 or 9 && mapObject is { Length: 8 } && (mapObject[4] & 0x7f) != 0 &&
        effect.Length == 9 && BinaryPrimitives.ReadUInt16LittleEndian(effect) == 32;
    internal static bool IsObjectReveal(byte category, byte[]? mapObject, ReadOnlySpan<byte> effect)
    {
        if (mapObject is not { Length: 8 }) return false;
        byte subtype = (byte)(mapObject[4] & 0x7f);
        return ((category, subtype) is (5, 6) or (9, 7)) && effect.SequenceEqual(ObjectRevealEffect);
    }
    internal static bool IsTrapReveal(byte category, byte[]? mapObject, ReadOnlySpan<byte> effect) =>
        mapObject is { Length: 8 } && ((category, (byte)(mapObject[4] & 0x7f)) is (5, 7) or (9, 8)) &&
        effect.SequenceEqual(TrapRevealEffect);
    internal static bool IsMonsterDetection(byte category, byte[]? mapObject, ReadOnlySpan<byte> effect) =>
        mapObject is { Length: 8 } && ((category, (byte)(mapObject[4] & 0x7f)) is (5, 5) or (9, 6)) &&
        effect.SequenceEqual(MonsterDetectionEffect);

    // Episode I 1088:2134 subtype 1 forwards to 1080:070a type105/index0, which applies type100.
    public static FountainDrinkResult Apply(byte terrainCategory, Span<byte> player, byte[]? mapObject,
        ReadOnlySpan<byte> effect, ref uint randomState)
    {
        if (terrainCategory is not (5 or 9)) return default;
        if (player.Length < 0x4d00) throw new ArgumentException("Expected the original player data segment.", nameof(player));
        if (mapObject is { Length: not 8 }) throw new ArgumentException("Expected an eight-byte map object.", nameof(mapObject));
        if (mapObject is null || (mapObject[4] & 0x7f) == 0)
            return new(false, false, terrainCategory == 5 ? (ushort)0x39b : (ushort)0x13c);
        bool healing = IsHealing(terrainCategory, mapObject, effect);
        bool attributeChange = IsAttributeChange(terrainCategory, mapObject, effect);
        bool progressionCallback = IsProgressionCallback(terrainCategory, mapObject, effect);
        bool runeOfReturn = IsRuneOfReturn(terrainCategory, mapObject, effect);
        bool speedIncrease = IsSpeedIncrease(terrainCategory, mapObject, effect);
        bool fastnessIncrease = IsFastnessIncrease(terrainCategory, mapObject, effect);
        bool curePoison = IsPoisonCure(terrainCategory, mapObject, effect);
        bool clairvoyance = IsClairvoyance(terrainCategory, mapObject, effect);
        bool summonThief = IsThiefSummon(terrainCategory, mapObject, effect);
        bool type32Damage = IsType32Damage(terrainCategory, mapObject, effect);
        bool revealObjects = IsObjectReveal(terrainCategory, mapObject, effect);
        bool revealTraps = IsTrapReveal(terrainCategory, mapObject, effect);
        bool detectMonsters = IsMonsterDetection(terrainCategory, mapObject, effect);
        if (!healing && !attributeChange && !progressionCallback && !runeOfReturn && !speedIncrease && !fastnessIncrease && !curePoison && !clairvoyance && !summonThief && !type32Damage && !revealObjects && !revealTraps && !detectMonsters)
            throw new NotSupportedException("This fountain effect is still being reconstructed."); // recovery-guard: e1-fountain-command

        if (healing)
        {
            ushort current = BinaryPrimitives.ReadUInt16LittleEndian(player[0x4cfc..]);
            ushort maximum = BinaryPrimitives.ReadUInt16LittleEndian(player[0x4cfe..]);
            (ushort Minimum, ushort Percent) healingAmount = BinaryPrimitives.ReadUInt16LittleEndian(effect[2..]) switch
            { 0 => (8,20), 14 => (16,40), 27 => (24,60), _ => (32,100) };
            ushort health = SpellCastingRules.HealWounds(current, maximum, healingAmount.Minimum, healingAmount.Percent);
            BinaryPrimitives.WriteUInt16LittleEndian(player[0x4cfc..], health);
        }
        var roll = OriginalRandomRules.Next(randomState, 100);
        randomState = roll.State;
        ushort message = curePoison ? (ushort)900 : clairvoyance ? (ushort)0x206 : revealObjects ? (ushort)0x379 : revealTraps ? (ushort)0x37a : (ushort)0;
        if (roll.Value > 33) return new(true, false, message, curePoison);
        mapObject[4] &= 0x80;
        return new(true, true, message, curePoison);
    }
}
