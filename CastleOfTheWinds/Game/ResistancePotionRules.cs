using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class ResistancePotionRules
{
    public static bool TryRead(ReadOnlySpan<byte> item, out ushort effect)
    {
        effect = 0;
        if (ItemEffectRecordRules.HasLayout(item, 2) && item[0] == 1 && item[1] is >= 18 and <= 22)
        {
            ushort type = (ushort)(item[1] + 17);
            bool matches = Word(item, 2) == 1500 && Word(item, 4) == 0 && Word(item, 6) == 0 &&
                item[8] == 0x54 && (item[9] & ~1) == 2 && item[11] == 0 &&
                Word(item, 12) == 0x9000 + type && Word(item, 14) == 120 && Word(item, 16) == 0xffff &&
                Word(item, 18) == 0 && Word(item, 20) == 0 && Word(item, 22) == 0x1000 + type &&
                Word(item, 24) == 0 && Word(item, 26) == 1 && item[28..].IndexOfAnyExcept((byte)0) < 0;
            if (matches) effect = type;
            return matches;
        }
        if (item.Length != 22 || item[0] != 2 || item[1] is < 25 or > 29) return false;
        ushort scrollType = (ushort)(item[1] + 10);
        bool scrollMatches = Word(item, 2) == 1500 && Word(item, 4) == 0 && Word(item, 6) == 0 &&
            item[8] == 0x54 && (item[9] & ~3) == 0 && item[10] == 0x11 && item[11] == 0 &&
            Word(item, 12) == 0x1069 && Word(item, 14) == 0 && Word(item, 16) == item[1] - 7 &&
            Word(item, 18) == 0 && Word(item, 20) == 0;
        if (scrollMatches) effect = scrollType;
        return scrollMatches;
    }

    public static bool TryReadMixture(ReadOnlySpan<byte> item, out ushort strongerType, out ushort weakerType)
    {
        strongerType = weakerType = 0;
        if (!ItemEffectRecordRules.HasLayout(item, 4) || item[0] != 1 || item[1] is < 30 or > 33 || Word(item, 2) != 5000 || Word(item, 4) != 0 ||
            Word(item, 6) != 0 || item[8] != 0x54 || (item[9] & ~1) != 2 || item[11] != 0 ||
            item[52..].IndexOfAnyExcept((byte)0) >= 0) return false;
        (strongerType, weakerType) = item[1] switch
        {
            30 => ((ushort)35, (ushort)36), 31 => ((ushort)36, (ushort)35), 32 => ((ushort)37, (ushort)38), 33 => ((ushort)38, (ushort)37), _ => ((ushort)0, (ushort)0)
        };
        return Effect(item, 12, strongerType, 120, 0xfffe) && Effect(item, 22, strongerType, 0, 2) &&
            Effect(item, 32, weakerType, 120, 1) && Effect(item, 42, weakerType, 0, 0xffff);
    }

    static bool Effect(ReadOnlySpan<byte> item, int offset, ushort type, ushort duration, ushort parameter) =>
        Word(item, offset) == (ushort)((duration == 0 ? 0x1000 : 0x9000) + type) && Word(item, offset + 2) == duration &&
        Word(item, offset + 4) == parameter && Word(item, offset + 6) == 0 && Word(item, offset + 8) == 0;

    static ushort Word(ReadOnlySpan<byte> item, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(item[offset..]);
}
