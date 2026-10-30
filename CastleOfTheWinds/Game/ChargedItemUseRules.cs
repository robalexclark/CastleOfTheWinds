using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public readonly record struct ChargedItemUse(ushort EffectKind, ushort EffectParameter, ushort Charges,
    uint PerCharge, int KnowledgeOffset, byte KnowledgeBit, bool Empty, bool Dead)
{
    public bool HasCharges => !Empty && !Dead && Charges != 0;
    public bool Detection => HasCharges && EffectKind == 105 && EffectParameter is 1 or 8 or 9;
    public bool LightTarget => HasCharges && EffectKind == 105 && EffectParameter == 2;
    public bool MagicArrowTarget => HasCharges && EffectKind == 105 && EffectParameter == 3;
    public bool ColdBoltTarget => HasCharges && EffectKind == 105 && EffectParameter == 7;
    public bool FireBoltTarget => HasCharges && EffectKind == 105 && EffectParameter == 15;
    public bool LightningBoltTarget => HasCharges && EffectKind == 105 && EffectParameter == 16;
    public bool Supported => Empty || Dead || Charges == 0 ||
        EffectKind == 105 && EffectParameter is 1 or 2 or 3 or 7 or 8 or 9 or 14 or 15 or 16 or 27 or 30;
}

public static class ChargedItemUseRules
{
    // Episode I 1068:1522 charged-item arm; factory records are 1068:07c2 mode64.
    public static bool TryRead(ReadOnlySpan<byte> item, ReadOnlySpan<byte> definitions, out ChargedItemUse use)
    {
        use = default;
        if (item.Length is not (22 or 42) || item[0] is not (3 or 4) || definitions.Length < 0x23e9) return false;
        int count = item[0] == 3 ? 20 : 7, entry = (item[0] == 3 ? 0x22d1 : 0x1f77) + item[1] * 14;
        if (item[1] >= count || entry + 14 > definitions.Length) return false;
        ushort effectKind = Word(definitions, entry), effectParameter = Word(definitions, entry + 2);
        uint basePrice = BinaryPrimitives.ReadUInt32LittleEndian(definitions[(entry + 4)..]);
        ushort perCharge = Word(definitions, entry + 8);
        int knowledgeOffset = (item[0] == 3 ? 0x4100 : 0x3d81) + (item[1] >> 3);
        byte knowledgeBit = (byte)(1 << (item[1] & 7));
        if (item.Length == 22)
        {
            if (effectKind != 0 || item[1] != 0 || item[8] != 0x40 || item[9] != 0 || item[10] != 0x10 || item[11] != 0 ||
                BinaryPrimitives.ReadUInt32LittleEndian(item[2..]) != basePrice) return false;
            use = new(0, 0, 0, perCharge, knowledgeOffset, knowledgeBit, Empty: true, Dead: false);
            return true;
        }
        if (effectKind == 0 || item[8] != 0x64 || item[9] is not (2 or 3) || (item[10] & 0x0f) != 2 || (item[10] >> 4) != 3 || item[11] != 0)
            return false;
        if (Word(item, 12) != 0 || (Word(item, 14) & 3) != 0 || Word(item, 16) != 0 || Word(item, 18) != 0 || Word(item, 20) != 0)
            return false;
        ushort argument = item[0] == 3 && item[1] == 7 ? ushort.MaxValue : (ushort)0;
        if ((Word(item, 22) & 0x3ff) != effectKind || (Word(item, 24) & 3) != 0 || Word(item, 26) != effectParameter ||
            Word(item, 28) != argument || Word(item, 30) != argument) return false;
        ushort charges = (ushort)(Word(item, 14) >> 2);
        uint price = BinaryPrimitives.ReadUInt32LittleEndian(item[2..]);
        if (price != unchecked(basePrice + perCharge * (uint)charges)) return false;
        bool dead = item[9] == 3;
        if (dead && charges != 0) return false;
        use = new(effectKind, effectParameter, charges, perCharge, knowledgeOffset, knowledgeBit, Empty: false, Dead: dead);
        return true;
    }

    public static bool IsSupported(ReadOnlySpan<byte> item, ReadOnlySpan<byte> definitions)
        => TryRead(item, definitions, out var use) && use.Supported;

    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
}
