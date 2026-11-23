using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public readonly record struct ChargedItemUse(ushort EffectKind, ushort EffectParameter, ushort Charges,
    uint PerCharge, int KnowledgeOffset, byte KnowledgeBit, bool Empty, bool Dead)
{
    public bool HasCharges => !Empty && !Dead && Charges != 0;
    public bool Detection => HasCharges && EffectKind == 105 && EffectParameter is 1 or 8 or 9;
    public bool Targeted => HasCharges && EffectKind == 105 && EffectParameter is 2 or 3 or 7 or 13 or 15 or 16 or 23 or 24 or 28 or 29 or 31 or 33 or 34 or 35;
    public bool Immediate => HasCharges && (EffectKind is 124 or 125 || EffectKind == 105 && EffectParameter is 26 or 32);
    public bool Supported => Empty || Dead || Charges == 0 ||
        (Targeted || Immediate || EffectKind == 105 && EffectParameter is 1 or 8 or 9 or 10 or 14 or 27 or 30);
}

public static class ChargedItemUseRules
{
    // Native1070:2c00: only wands/staffs debit their table price; SUB/SBB wraps.
    public static void DebitValue(Span<byte> item, ReadOnlySpan<byte> definitions)
    {
        if (item.Length < 10) throw new ArgumentException("Expected an item record.", nameof(item));
        if (item[0] is not (3 or 4)) return;
        int count = item[0] == 3 ? 20 : 7;
        if (item[1] >= count) throw new ArgumentException("Invalid charged-item subtype.", nameof(item));
        int offset = (item[0] == 3 ? 0x22d9 : 0x1f7f) + item[1] * 14;
        uint value = BinaryPrimitives.ReadUInt32LittleEndian(item[2..]);
        uint debit = BinaryPrimitives.ReadUInt32LittleEndian(definitions[offset..]);
        BinaryPrimitives.WriteUInt32LittleEndian(item[2..], unchecked(value - debit));
    }

    // Factory-layout reader retained for recovery diagnostics; runtime use walks live descriptors.
    public static bool TryRead(ReadOnlySpan<byte> item, ReadOnlySpan<byte> definitions, out ChargedItemUse use)
    {
        use = default;
        if (item.Length < 22 || item[0] is not (3 or 4) || definitions.Length < 0x23e9) return false;
        int count = item[10] & 15;
        if (!ItemEffectRecordRules.HasLayout(item, count)) return false;
        int subtypeCount = item[0] == 3 ? 20 : 7, entry = (item[0] == 3 ? 0x22d1 : 0x1f77) + item[1] * 14;
        if (item[1] >= subtypeCount || entry + 14 > definitions.Length) return false;
        ushort effectKind = Word(definitions, entry), effectParameter = Word(definitions, entry + 2);
        uint perCharge = BinaryPrimitives.ReadUInt32LittleEndian(definitions[(entry + 8)..]);
        int knowledgeOffset = (item[0] == 3 ? 0x4100 : 0x3d81) + (item[1] >> 3);
        byte knowledgeBit = (byte)(1 << (item[1] & 7));
        if (count == 0)
        {
            if (effectKind != 0 || item[1] != 0 || item[8] != 0x40 || (item[9] & ~1) != 0 || item[11] != 0) return false;
            use = new(0, 0, 0, perCharge, knowledgeOffset, knowledgeBit, Empty: true, Dead: false);
            return true;
        }
        // Native1522 iterates live effects; serialization restores capacity=count.
        // Spare descriptors do not change the recovered two-effect operation.
        if (effectKind == 0 || item[8] != 0x64 || item[9] is not (2 or 3) || count != 2 || item[11] != 0)
            return false;
        if (Word(item, 12) != 0 || Word(item, 16) != 0 || Word(item, 18) != 0 || Word(item, 20) != 0)
            return false;
        ushort argument = item[0] == 3 && item[1] == 7 ? ushort.MaxValue : (ushort)0;
        if ((Word(item, 22) & 0x3ff) != effectKind || (Word(item, 24) & 3) != 0 || Word(item, 26) != effectParameter ||
            Word(item, 28) != argument || Word(item, 30) != argument) return false;
        ushort charges = (ushort)(Word(item, 14) >> 2);
        // Native1522 checks charge bits, not the identification flag at byte9.
        bool dead = charges == 0 && (item[9] & 1) != 0;
        use = new(effectKind, effectParameter, charges, perCharge, knowledgeOffset, knowledgeBit, Empty: false, Dead: dead);
        return true;
    }

    public static bool IsSupported(ReadOnlySpan<byte> item, ReadOnlySpan<byte> definitions)
        => TryRead(item, definitions, out var use) && use.Supported;

    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
}
