using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public readonly record struct AttackNarrative(ushort Message, uint RandomState);

public static class PlayerAttackNarrativeRules
{
    // Native1090:340a/3148. Text selection consumes the same RNG as combat.
    public static AttackNarrative Choose(bool hit, bool killed, short damage, byte weaponClass, ushort speciesTraits,
        ReadOnlySpan<byte> table, uint randomState)
        => Choose(hit, killed, damage, weaponClass, speciesTraits, table, randomState, OriginalRandomRules.Next);

    public static AttackNarrative Choose(bool hit, bool killed, short damage, byte weaponClass, ushort speciesTraits,
        ReadOnlySpan<byte> table, uint randomState, RandomStepProvider random)
    {
        if (table.Length != (hit ? 40 : 35) * 5) throw new ArgumentException("Expected the original attack narrative table.", nameof(table));
        ArgumentNullException.ThrowIfNull(random);
        ushort fallback = hit ? (ushort)0x1e : (ushort)0x1f;
        var coin = random(randomState, 2); randomState = coin.State;
        if (coin.Value == 0) return new(fallback, randomState);
        byte flags = hit ? (byte)(weaponClass | (killed ? 128 : damage < 5 ? 16 : damage < 13 ? 32 : 64)) : weaponClass;
        Span<ushort> eligible = stackalloc ushort[40]; int count = 0;
        for (int offset = 0; offset < table.Length; offset += 5)
        {
            ushort traits = BinaryPrimitives.ReadUInt16LittleEndian(table[(offset + 3)..]);
            if ((table[offset + 2] & flags) == flags && (traits & speciesTraits) == traits)
                eligible[count++] = BinaryPrimitives.ReadUInt16LittleEndian(table[offset..]);
        }
        if (count == 0) return new(fallback, randomState);
        var choice = random(randomState, (ushort)count);
        return new(eligible[choice.Value], choice.State);
    }
}
