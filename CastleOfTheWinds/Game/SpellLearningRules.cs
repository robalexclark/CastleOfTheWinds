using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public readonly record struct SpellLearning(int? Index, bool NewlyLearned, bool RefreshMenu, ushort Message, ushort NameId);

public static class SpellLearningRules
{
    // Native10a8:066c dialog population; tier0 is promoted to1 here, unlike the level-up offer gate.
    public static int[] Choices(ReadOnlySpan<byte> table, ushort level)
    {
        if (table.Length != 432) throw new ArgumentException("Expected36 source spell records.", nameof(table));
        byte tier = unchecked((byte)(unchecked((short)level) >> 1)); if (tier == 0) tier = 1;
        var choices = new List<int>();
        for (int i = 0; i < 32; i++)
        {
            if (table[i * 12 + 2] > tier) break;
            if (table[i * 12 + 4] == 255) choices.Add(i);
        }
        return choices.ToArray();
    }

    // Native10a8:0000. The caller applies dialog eligibility; automatic selection scans only32 entries.
    public static SpellLearning Learn(Span<byte> table, Span<short> slots, int choice, ushort level)
    {
        if (table.Length != 432 || slots.Length != 10) throw new ArgumentException("Expected36 source spells and ten shortcut slots.");
        if (choice < -1 || choice >= 36) throw new ArgumentOutOfRangeException(nameof(choice));
        if (choice == -1)
        {
            for (int i = 0; i < 32; i++) if (table[i * 12 + 4] == 255) { choice = i; break; }
            if (choice == -1) return new(null, false, false, 0, 0);
        }
        int offset = choice * 12;
        if (table[offset + 4] != 255) return new(choice, false, false, 0x209, 0);
        table[offset + 4] = StartingSpellRules.CalculateLearnedCost(table[offset + 3], level);
        bool menu = false;
        for (int i = 0; i < slots.Length; i++) if (slots[i] == -1) { slots[i] = (short)choice; menu = true; break; }
        return new(choice, true, menu, 0x2a, BinaryPrimitives.ReadUInt16LittleEndian(table[offset..]));
    }
}
