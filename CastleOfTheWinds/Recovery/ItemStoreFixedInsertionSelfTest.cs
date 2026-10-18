using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class ItemStoreFixedInsertionSelfTest
{
    public static void Run(NeImage[] games)
    {
        var image = games[0]; byte[] definitions = ItemDataRecovery.ReadBuilderSegment(image), spells = StartingSpellRecovery.ReadTable(image); uint seed = 0x12345678;
        uint Rand() => seed = unchecked(1664525 * seed + 1013904223);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); var word = new byte[6]; int insertedCount = 0;
        for (int test = 0; test < 4096; test++)
        {
            ushort destinationSubtype = (ushort)(1 + (Rand() >> 16) % 5), kind = new ushort[] { 1, 2, 16 }[test % 3];
            ushort subtype = (ushort)((Rand() >> 16) % (kind == 1 ? 43u : kind == 2 ? 39u : 14u)), level = (ushort)Rand(); uint random = Rand();
            var data = new byte[65536]; image.Data(image.Segments[31]).CopyTo(data, 0); data[0x4eb7] = 128;
            var store = new ItemStore(new(new(data, 0, new Dictionary<ushort, byte[]>(), Array.Empty<byte>()), 1, 1, new Dictionary<byte, byte[]>()), image, 0x6000);
            ushort destination = store.Allocate(ContainerFactoryRules.CreateEmpty(new(64, destinationSubtype, 15, level), definitions, ref random));
            byte[] item = kind == 16 ? ContainerFactoryRules.CreateEmpty(new(64, subtype, kind, level), definitions, ref random)
                : ConsumableItemFactoryRules.Create(new(64, subtype, kind, level), definitions, spells, ref random);
            ushort incoming = store.Allocate(item);
            if ((test & 4) != 0) store.Record(destination).AsSpan(20, 8).Clear();
            bool inserted = store.Insert(destination, (test >> 1) % 2, incoming, (test & 1) != 0);
            if (inserted) insertedCount++;
            foreach (var pair in store.Records.OrderBy(pair => pair.Key))
            {
                BinaryPrimitives.WriteUInt16LittleEndian(word, pair.Key); BinaryPrimitives.WriteUInt16LittleEndian(word.AsSpan(2), (ushort)pair.Value.Length);
                hash.AppendData(word.AsSpan(0, 4)); hash.AppendData(pair.Value);
            }
            BinaryPrimitives.WriteUInt16LittleEndian(word, inserted ? (ushort)1 : (ushort)0); BinaryPrimitives.WriteUInt32LittleEndian(word.AsSpan(2), random); hash.AppendData(word);
        }
        string digest = Convert.ToHexStringLower(hash.GetHashAndReset());
        if (insertedCount != 2906 || digest != "8bd3a8bd11d11948031a5ad99bb72c6ac09d52e15c4ef4f47384b51d3b234f9f")
            throw new InvalidDataException($"Runtime fixed-slot insertion differs from complete native records: {digest}, inserted={insertedCount}.");
        Console.WriteLine("PASS runtime fixed-slot insertion: 4,096 complete native heap/return/RNG cases, checked and unchecked capacity, ordinary/nested items, slot restrictions, totals and parent ownership.");
    }
}
