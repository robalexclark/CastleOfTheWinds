using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class EntitySpeciesSelectionRules
{
    public static ushort SelectFromGroup(ushort group, ReadOnlySpan<byte> definitions, ReadOnlySpan<byte> speciesData, ref uint random)
    {
        if (group > 16 || definitions.Length < 0x9be || speciesData.Length < 0x70a + 256 * 2)
            throw new ArgumentException("Expected original species group and species tables.");
        ushort count = Word(definitions, 0x276 + group * 2), first = Word(definitions, 0x99c + group * 2);
        if (count == 0) throw new ArgumentException("The original species group is empty.", nameof(group));
        ushort species;
        do
        {
            var roll = OriginalRandomRules.Next(random, count); random = roll.State;
            species = (ushort)(first + roll.Value);
        } while ((Word(speciesData, 0x70a + species * 2) & 0x3fff) == 0);
        return species;
    }

    // Episode I 1098:0dee/1390 and the random-selection branch of 0e20, before allocation.
    public static (ushort Species, ushort Group) Select(ushort depth, ReadOnlySpan<byte> definitions, ref uint random)
    {
        if (depth > 20 || definitions.Length < 0x9be) throw new ArgumentException("Expected an original dungeon depth and species tables.");
        if (depth == 0) depth = 1;
        var tierRoll = OriginalRandomRules.Next(random, 20);
        byte tier = definitions[0x720 + depth * 20 + tierRoll.Value];
        if (tier == 0 || 0x5dc + tier * 2 > definitions.Length) throw new ArgumentException("Invalid original species tier.", nameof(definitions));
        int offset = Word(definitions, 0x5dc + (tier - 1) * 2);
        var roll = OriginalRandomRules.Next(tierRoll.State, 100);
        while (offset + 1 < definitions.Length && definitions[offset] < roll.Value) offset += 2;
        if (offset + 1 >= definitions.Length) throw new ArgumentException("Incomplete weighted species table.", nameof(definitions));
        ushort species = definitions[offset + 1]; ushort group = GroupOf(species, definitions);
        random = roll.State;
        return (species, group);
    }
    public static (ushort Species, ushort Group) SelectForSummon(ushort species, ushort group, ushort depth,
        ReadOnlySpan<byte> definitions, ReadOnlySpan<byte> speciesData, ref uint random)
    {
        if (group == ushort.MaxValue) return Select(depth, definitions, ref random);
        if (species == ushort.MaxValue)
        {
            if (group > 16) throw new ArgumentOutOfRangeException(nameof(group));
            return (SelectFromGroup(group, definitions, speciesData, ref random), group);
        }
        if (species > byte.MaxValue) throw new ArgumentOutOfRangeException(nameof(species));
        return (species, group);
    }

    public static bool IsSelectableAtDepth(ushort depth, ushort species, ReadOnlySpan<byte> definitions)
    {
        if (depth > 20 || definitions.Length < 0x9be) throw new ArgumentException("Expected an original dungeon depth and species tables.");
        if (depth == 0) depth = 1;
        for (int tierRoll = 0; tierRoll < 20; tierRoll++)
        {
            byte tier = definitions[0x720 + depth * 20 + tierRoll];
            if (tier == 0) continue;
            if (0x5dc + tier * 2 > definitions.Length) throw new ArgumentException("Invalid original species tier.", nameof(definitions));
            int table = Word(definitions, 0x5dc + (tier - 1) * 2);
            if (table + 1 >= definitions.Length) throw new ArgumentException("Incomplete weighted species table.", nameof(definitions));
            for (int roll = 0; roll < 100; roll++)
            {
                int offset = table;
                while (definitions[offset] < roll)
                {
                    offset += 2;
                    if (offset + 1 >= definitions.Length) throw new ArgumentException("Incomplete weighted species table.", nameof(definitions));
                }
                if (definitions[offset + 1] == species) return true;
            }
        }
        return false;
    }
    public static ushort GroupOf(ushort species, ReadOnlySpan<byte> definitions)
    {
        if (definitions.Length < 0x9be) throw new ArgumentException("Expected original species group bounds.", nameof(definitions));
        if (species == ushort.MaxValue) return ushort.MaxValue;
        for (int group = 16; group >= 0; group--)
            if (Word(definitions, 0x99c + group * 2) <= species) return (ushort)group;
        throw new ArgumentException("No original species group admits this value.", nameof(definitions));
    }
    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
}
