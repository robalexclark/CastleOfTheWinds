namespace CastleOfTheWinds.Game;

public readonly record struct StartingSpellLearned(ushort NameId, ushort MessageFormat, bool RefreshMenu);

public static class StartingSpellRules
{
    // Native10a8:3914 updates every learned cost; unknown and disabled records stay untouched.
    public static void RefreshLearnedCosts(Span<byte> spellTable, ushort level)
    {
        if (spellTable.Length != 36 * 12) throw new ArgumentException("Expected36 source spell records.", nameof(spellTable));
        for (int i = 0; i < 36; i++)
        {
            int offset = i * 12;
            if (spellTable[offset + 4] is 254 or 255) continue;
            spellTable[offset + 4] = CalculateLearnedCost(spellTable[offset + 3], level);
        }
    }

    internal static byte CalculateLearnedCost(byte basis, ushort level)
    {
        sbyte cost = unchecked((sbyte)(unchecked((sbyte)basis) * 3 / 2 - unchecked((sbyte)level) / 4));
        return cost < 1 ? (byte)1 : unchecked((byte)cost);
    }

    // Native1058:1398 level-up gate scans the first32 records, stopping at the first unavailable tier.
    public static bool HasLevelUpChoice(ReadOnlySpan<byte> spellTable, ushort level)
    {
        if (spellTable.Length != 36 * 12) throw new ArgumentException("Expected36 source spell records.", nameof(spellTable));
        byte tier = unchecked((byte)(unchecked((short)level) >> 1));
        for (int i = 0; i < 32; i++)
        {
            if (spellTable[i * 12 + 2] > tier) return false;
            if (spellTable[i * 12 + 4] == 255) return true;
        }
        return false;
    }

    // Episode I 10a8:0000; only the initial level-one, empty-list learning state is supported.
    public static StartingSpellLearned Learn(Span<byte> spellTable, Span<short> learnedSlots, int choice, ushort level)
    {
        if ((uint)choice >= 6) throw new ArgumentOutOfRangeException(nameof(choice));
        if (level != 1) throw new ArgumentOutOfRangeException(nameof(level));
        if (spellTable.Length != 36 * 12 || learnedSlots.Length != 10)
            throw new ArgumentException("Expected 36 spell records and ten learned-spell slots.");
        for (int i = 0; i < 36; i++)
            if (spellTable[i * 12 + 4] != (i is 21 or 22 ? 0xfe : 0xff)) throw new ArgumentException("Expected the initial unknown spell table.", nameof(spellTable));
        for (int i = 0; i < 6; i++)
            if (spellTable[i * 12 + 2] != 1 || spellTable[i * 12 + 3] != 1)
                throw new ArgumentException("Expected the six original level-one choices.", nameof(spellTable));
        foreach (short slot in learnedSlots)
            if (slot != -1) throw new ArgumentException("Expected empty initial learned-spell slots.", nameof(learnedSlots));
        var learned = SpellLearningRules.Learn(spellTable, learnedSlots, choice, level);
        return new(learned.NameId, learned.Message, learned.RefreshMenu);
    }
}
