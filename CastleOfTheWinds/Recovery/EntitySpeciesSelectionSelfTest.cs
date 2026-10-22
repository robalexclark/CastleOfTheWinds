using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class EntitySpeciesSelectionSelfTest
{
    public static void Run(NeImage[] games)
    {
        byte[] definitions = EntityDataRecovery.ReadSelectionSegment(games[0]); uint seed = 0x12345678;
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
        Console.WriteLine("PASS species selection: 8,192 native weighted depth/species/group/RNG cases, exhaustive depth tables exclude Hrungnir, and 8,192 group boundary/sentinel lookups.");
    }
}
