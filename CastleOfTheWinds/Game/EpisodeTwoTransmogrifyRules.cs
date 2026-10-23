using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class EpisodeTwoTransmogrifyRules
{
    // C2 1080:184e/1080:1df0 select a species and its loot group from the code-segment tables.
    public static (ushort Species, ushort Group) Select(ReadOnlySpan<byte> definitions, ushort depth, ref uint random)
    {
        if (definitions.Length < 0x11B8) throw new ArgumentException("Expected the Episode Two creature tables.", nameof(definitions));
        if (depth == 0) depth = 1;
        RandomStep tierRoll = EpisodeTwoRandomRules.Next(random, 20);
        random = tierRoll.State;
        int tierOffset = 0x0C5C + depth * 20 + tierRoll.Value;
        if ((uint)tierOffset >= definitions.Length) throw new InvalidDataException("C2 Transmogrify depth tier is outside the creature table.");
        int tier = definitions[tierOffset];
        if (tier is < 1 or > 8) throw new InvalidDataException("C2 Transmogrify selected an unsupported creature tier.");

        RandomStep speciesRoll = EpisodeTwoRandomRules.Next(random, 100);
        random = speciesRoll.State;
        int pointerOffset = 0x0AAC + (tier - 1) * 2;
        int pointer = BinaryPrimitives.ReadUInt16LittleEndian(definitions.Slice(pointerOffset, 2));
        if (pointer == 0 || pointer >= definitions.Length) throw new InvalidDataException("C2 Transmogrify species pointer is outside the creature table.");
        while (pointer + 1 < definitions.Length && definitions[pointer] < speciesRoll.Value) pointer += 2;
        if (pointer + 1 >= definitions.Length) throw new InvalidDataException("C2 Transmogrify species table is truncated.");
        ushort species = definitions[pointer + 1];

        int group = 0x10;
        while (group >= 0 && BinaryPrimitives.ReadUInt16LittleEndian(definitions.Slice(0x0F9A + group * 2, 2)) > species) group--;
        if (group < 0) throw new InvalidDataException("C2 Transmogrify loot group is outside the creature table.");
        return (species, (ushort)group);
    }

    // Native GDI MULDIV rounds to nearest; the handler uses old maximum, old current and new maximum health.
    public static ushort PreserveHealth(ushort oldCurrent, ushort oldMaximum, ushort newMaximum)
    {
        if (newMaximum == 0) return 1;
        int value = ((int)oldMaximum * oldCurrent + newMaximum / 2) / newMaximum;
        if (value <= 0) return 1;
        return value > ushort.MaxValue ? throw new NotSupportedException("C2 Transmogrify health exceeds the native word range.") : (ushort)value;
    }
}
