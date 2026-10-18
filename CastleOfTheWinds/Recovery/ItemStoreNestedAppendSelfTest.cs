using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class ItemStoreNestedAppendSelfTest
{
    public static void Run(NeImage[] games)
    {
        var image = games[0]; byte[] definitions = ItemDataRecovery.ReadBuilderSegment(image); uint seed = 0x12345678;
        uint Rand() => seed = unchecked(1664525 * seed + 1013904223);
        ItemStore CreateStore()
        {
            var data = new byte[65536]; image.Data(image.Segments[31]).CopyTo(data, 0); data[0x4eb7] = 128;
            return new ItemStore(new(new(data, 0, new Dictionary<ushort, byte[]>(), Array.Empty<byte>()), 1, 1, new Dictionary<byte, byte[]>()), image, 0x6000);
        }
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); var word = new byte[4];
        for (int test = 0; test < 4096; test++)
        {
            ushort[] subtypes = [(ushort)((Rand() >> 16) % 13), (ushort)((Rand() >> 16) % 13), (ushort)((Rand() >> 16) % 14)];
            ushort level = (ushort)Rand(); var store = CreateStore(); uint random = 0;
            foreach (ushort subtype in subtypes) store.Allocate(ContainerFactoryRules.CreateEmpty(new(64, subtype, 16, level), definitions, ref random));
            bool first = store.Append(0x6002, 0x6004), second = store.Append(0x6000, 0x6002);
            foreach (var pair in store.Records.OrderBy(pair => pair.Key))
            {
                BinaryPrimitives.WriteUInt16LittleEndian(word, pair.Key); BinaryPrimitives.WriteUInt16LittleEndian(word.AsSpan(2), (ushort)pair.Value.Length);
                hash.AppendData(word); hash.AppendData(pair.Value);
            }
            BinaryPrimitives.WriteUInt16LittleEndian(word, first ? (ushort)1 : (ushort)0); BinaryPrimitives.WriteUInt16LittleEndian(word.AsSpan(2), second ? (ushort)1 : (ushort)0); hash.AppendData(word);
        }
        string digest = Convert.ToHexStringLower(hash.GetHashAndReset());
        if (digest != "18f59795e90e67d01a14da70d189f0f3ae685b8912258c60ed30786897331a71")
            throw new InvalidDataException($"Runtime nested-container appends differ from complete native records: {digest}.");
        var guardedStore = CreateStore(); uint guardedRandom = 0;
        ushort destination = guardedStore.Allocate(ContainerFactoryRules.CreateEmpty(new(64, 0, 16, 0), definitions, ref guardedRandom));
        ushort candidate = guardedStore.Allocate(ContainerFactoryRules.CreateEmpty(new(64, 0, 16, 0), definitions, ref guardedRandom));
        var corrupt = guardedStore.Record(candidate); ItemStore.Put(corrupt, 36, 1); ItemStore.Put(corrupt, 43, candidate);
        byte[] before = guardedStore.Record(destination).ToArray(), candidateBefore = corrupt.ToArray(); bool rejected = false;
        try { guardedStore.Append(destination, candidate); } catch (InvalidDataException) { rejected = true; }
        if (!rejected || !before.SequenceEqual(guardedStore.Record(destination)) || !candidateBefore.SequenceEqual(corrupt))
            throw new InvalidDataException("Cyclic candidate ownership must reject before changing records.");
        Console.WriteLine("PASS runtime nested-container append: 4,096 complete native heap/return cases, capacities, recursive restrictions, totals, resize, parent ownership and pre-mutation cycle rejection.");
    }
}
