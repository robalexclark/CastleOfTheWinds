using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class EntitySpeciesSelectionSelfTest
{
    public static void Run(NeImage[] games)
    {
        byte[] definitions = EntityDataRecovery.ReadSelectionSegment(games[0]); uint seed = 0x12345678;
        var templates = EntityDataRecovery.ReadTemplates(games[0]); byte[] speciesData = games[0].Data(games[0].Segments[18]);
        ushort group9Count = BinaryPrimitives.ReadUInt16LittleEndian(definitions.AsSpan(0x276 + 18));
        ushort group9First = BinaryPrimitives.ReadUInt16LittleEndian(definitions.AsSpan(0x99c + 18));
        if (group9Count != 9 || Enumerable.Range(group9First, group9Count).Any(species =>
                ((BinaryPrimitives.ReadUInt16LittleEndian(speciesData.AsSpan(0x70a + species * 2)) & 0x3fff) != 0) != templates.ContainsKey((byte)species)))
            throw new InvalidDataException("The native group9 summon table and species/template availability disagree.");
        var selectedGroup9 = new HashSet<ushort>();
        uint groupSeed = 0x6e5a3412;
        uint GroupRand() => groupSeed = unchecked(1664525 * groupSeed + 1013904223);
        for (int test = 0; test < 8192; test++)
        {
            uint random = GroupRand(); ushort species = EntitySpeciesSelectionRules.SelectFromGroup(9, definitions, speciesData, ref random);
            if (!templates.ContainsKey((byte)species)) throw new InvalidDataException("The native group9 selector returned a species without a template.");
            selectedGroup9.Add(species);
        }
        if (!Enumerable.Range(group9First, group9Count).Where(species => templates.ContainsKey((byte)species)).Select(species => (ushort)species).ToHashSet().SetEquals(selectedGroup9))
            throw new InvalidDataException("The native group9 selector did not reach every usable species.");
        uint Rand() => seed = unchecked(1664525 * seed + 1013904223);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); var output = new byte[8];
        for (int test = 0; test < 8192; test++)
        {
            ushort depth = (ushort)((Rand() >> 16) % 21); uint random = Rand();
            var choice = EntitySpeciesSelectionRules.Select(depth, definitions, ref random);
            BinaryPrimitives.WriteUInt16LittleEndian(output, choice.Species); BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(2), choice.Group);
            BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(4), random); hash.AppendData(output);
        }
        for (int test = 0; test < 8192; test++)
        {
            ushort species = (ushort)Rand();
            if (test < 128) species = (ushort)test;
            if (test == 128) species = ushort.MaxValue;
            BinaryPrimitives.WriteUInt16LittleEndian(output, EntitySpeciesSelectionRules.GroupOf(species, definitions)); hash.AppendData(output.AsSpan(0, 2));
        }
        string actual = Convert.ToHexStringLower(hash.GetHashAndReset());
        if (actual != "815d0f9e097862bd680ae3a0cd3ae14d9db7a07d916239888398332832fe9e8e") throw new InvalidDataException($"Creature species/group selection differs from native instructions: {actual}.");
        if (Enumerable.Range(1, 20).Any(depth => EntitySpeciesSelectionRules.IsSelectableAtDepth((ushort)depth, 74, definitions)))
            throw new InvalidDataException("The original weighted creature tables unexpectedly select Hrungnir outside its fixed room.");
        uint guarded = 0x12345678; bool rejected = false;
        try { EntitySpeciesSelectionRules.Select(21, definitions, ref guarded); } catch (ArgumentException) { rejected = true; }
        if (!rejected || guarded != 0x12345678) throw new InvalidDataException("Unsupported species-selection depth changed RNG.");
        foreach (ushort group in new ushort[] { 17, 0x1234, 0xfffe })
        {
            uint explicitRandom = 0x89abcdef;
            var selected = EntitySpeciesSelectionRules.SelectForSummon(36, group, 3, definitions, speciesData, ref explicitRandom);
            if (selected != (36, group) || explicitRandom != 0x89abcdef)
                throw new InvalidDataException("An explicit summon species did not preserve a native default group selector.");
        }
        uint invalidGroupRandom = 0x89abcdef; rejected = false;
        try { EntitySpeciesSelectionRules.SelectForSummon(ushort.MaxValue, 17, 3, definitions, speciesData, ref invalidGroupRandom); }
        catch (ArgumentOutOfRangeException) { rejected = true; }
        if (!rejected || invalidGroupRandom != 0x89abcdef)
            throw new InvalidDataException("A wildcard summon indexed an invalid group or changed RNG before refusal.");
        Console.WriteLine("PASS species selection: 8,192 native weighted depth/species/group/RNG cases, all nine group9 entries and seven selectable templates, exhaustive depth tables exclude Hrungnir, and 8,192 group boundary/sentinel lookups.");
    }
}
