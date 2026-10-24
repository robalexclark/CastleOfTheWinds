using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class EpisodeTwoRandomItemKindRules
{
    public static ushort Select(ReadOnlySpan<byte> thresholds, ushort requestedKind, ushort level, ref uint random)
    {
        if (thresholds.Length < 2 || (thresholds.Length & 1) != 0)
            throw new ArgumentException("C2 random-item kind thresholds are malformed.", nameof(thresholds));
        uint state = random;
        ushort kind = requestedKind;
        if (kind == 0)
        {
            RandomStep draw = EpisodeTwoRandomRules.Next(state, 0x352);
            state = draw.State;
            kind = 0;
            while (kind < thresholds.Length / 2 && BinaryPrimitives.ReadUInt16LittleEndian(thresholds[(kind * 2)..]) <= draw.Value)
                kind++;
            if (kind == thresholds.Length / 2)
                throw new InvalidDataException("C2 random-item kind table has no terminal threshold above the native draw.");
        }
        if (kind == 5 && level < 4) kind = 2;
        if (kind == 4 && level < 8) kind = 1;
        random = state;
        return kind;
    }
}
