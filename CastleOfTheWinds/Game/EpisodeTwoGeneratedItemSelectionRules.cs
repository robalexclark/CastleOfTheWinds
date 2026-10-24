using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class EpisodeTwoGeneratedItemSelectionRules
{
    public static byte SelectRandomTemplate(ReadOnlySpan<byte> itemSegment, ushort depth, ref uint random)
    {
        if (depth == 0) depth = 1;
        if (itemSegment.Length < 0x0C5C + (depth + 1) * 20 || itemSegment.Length < 0x0AAE)
            throw new ArgumentException("C2 item-selection tables are truncated.", nameof(itemSegment));

        uint state = random;
        RandomStep tierRoll = EpisodeTwoRandomRules.Next(state, 20);
        state = tierRoll.State;
        byte tier = itemSegment[0x0C5C + depth * 20 + tierRoll.Value];
        if (tier == 0) throw new NotSupportedException("C2 generated-item depth has no recovered category tier.");
        int table = BinaryPrimitives.ReadUInt16LittleEndian(itemSegment.Slice(0x0AAC + (tier - 1) * 2, 2));

        RandomStep categoryRoll = EpisodeTwoRandomRules.Next(state, 100);
        state = categoryRoll.State;
        while (table + 1 < itemSegment.Length && itemSegment[table] < categoryRoll.Value) table += 2;
        if (table + 1 >= itemSegment.Length)
            throw new InvalidDataException("C2 generated-item category table has no matching terminal entry.");

        byte template = itemSegment[table + 1];
        random = state;
        return template;
    }
}
