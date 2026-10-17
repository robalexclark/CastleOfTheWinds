namespace CastleOfTheWinds.Game;

public readonly record struct HitDecision(bool Hit, uint RandomState, bool RandomUsed);

public readonly record struct HealthDamage(short Remaining, bool DeathRequested, bool StatusRefreshRequested);

public readonly record struct DamageRoll(ushort Amount, ushort? Message, uint RandomState);

public static class CombatRules
{
    // Native1040:1372, with source species defense and trait words resolved by the caller.
    public static HitDecision CheckPlayerHit(ReadOnlySpan<byte> data, short speciesDefense, ushort speciesTraits, sbyte creaturePenalty, uint randomState)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected original data segment.", nameof(data));
        int bonus = 0;
        if (data[0x4d26] != 0)
            for (int row = 0; row < 4; row++) if ((Word(data, 0x4d70 + row * 6) & speciesTraits) != 0) bonus += data[0x4d72 + row * 6];
        short threshold = unchecked((short)((Word(data, 0x4d04) - speciesDefense + 9) * 5 - creaturePenalty + bonus + Word(data, 0x4d10) +
            (1 - Word(data, 0x4c60)) * Word(data, 0xa6)));
        if (threshold < 1) threshold = 1;
        var roll = OriginalRandomRules.Next(randomState, 100);
        return new(roll.Value < threshold, roll.State, true);
    }

    // Native1040:140c, before target damage resistance/application and narrative RNG.
    public static DamageRoll RollPlayerDamage(ReadOnlySpan<byte> data, ushort speciesTraits, uint randomState)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected original data segment.", nameof(data));
        ushort count = Word(data, 0x92), amount = unchecked((ushort)(count + Word(data, 0x94)));
        for (int die = 0; die < count; die++)
        {
            var roll = OriginalRandomRules.Next(randomState, Word(data, 0x90)); randomState = roll.State;
            amount = unchecked((ushort)(amount + roll.Value));
        }
        amount = unchecked((ushort)(amount + Word(data, 0x4d12)));
        if (data[0x4d26] != 0)
            for (int row = 0; row < 4; row++) if ((Word(data, 0x4d70 + row * 6) & speciesTraits) != 0) amount = unchecked((ushort)(amount + data[0x4d73 + row * 6]));
        return new((short)amount < 1 ? (ushort)1 : amount, null, randomState);
    }
    static ushort Word(ReadOnlySpan<byte> data, int offset) => System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);

    // Episode I timed type 32 checks attack type 5, mapped to resistance word 8.
    public static HealthDamage ApplyTimedDamage32(short health, ushort parameter, short resistance8) =>
        AttackClassificationRules.IsImmune(5, resistance8) ? new(health, false, false) :
        ApplyHealthDamage(health, unchecked((short)parameter));

    // Episode I 1090:2297..231d, after ordinary-attack and immunity classification.
    public static DamageRoll RollOrdinaryDamage(byte count, byte sides, bool mapped, short resistance, uint randomState)
    {
        if (count > 127) throw new ArgumentOutOfRangeException(nameof(count));
        if (sides > 15) throw new ArgumentOutOfRangeException(nameof(sides));
        ushort amount = count;
        for (int die = 0; die < count; die++)
        {
            var roll = OriginalRandomRules.Next(randomState, sides);
            randomState = roll.State;
            amount = unchecked((ushort)(amount + roll.Value));
        }
        ushort? message = null;
        if (mapped && resistance != 0)
        {
            if (resistance > 0)
            {
                message = 0x159;
                amount = unchecked((ushort)((short)amount >> (resistance & 31)));
            }
            else
            {
                message = 0x316;
                amount = unchecked((ushort)(amount << ((-resistance) & 31)));
            }
        }
        return new(amount, message, randomState);
    }

    // Episode I 1090:268a requests phase 4 at nonpositive wrapped health.
    public static HealthDamage ApplyHealthDamage(short health, short damage)
    {
        short remaining = unchecked((short)(health - damage));
        return new(remaining, remaining <= 0, true);
    }

    // Episode I 1090:21b4. Species/player fields retain their raw source meanings.
    public static HitDecision CheckHit(byte attackFlags2, short speciesWord, sbyte turnPenalty, short defense,
        ushort level, ushort difficulty, uint randomState)
    {
        if ((attackFlags2 & 0xf0) != 0) return new(true, randomState, false);
        short basis = unchecked((short)(speciesWord * 10 - turnPenalty - defense + 265));
        uint quotient = (uint)(basis * basis) / 1000;
        ushort bonus = unchecked((ushort)((level - 1) * difficulty));
        uint total = quotient + bonus;
        ushort threshold = unchecked((short)(total >> 16)) < 0 ? (ushort)1 : unchecked((ushort)total);
        var roll = OriginalRandomRules.Next(randomState, 100);
        return new(roll.Value < threshold, roll.State, true);
    }
}
