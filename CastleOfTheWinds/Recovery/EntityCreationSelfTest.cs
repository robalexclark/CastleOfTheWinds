using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EntityCreationSelfTest
{
    public static void Run(NeImage[] games)
    {
        var templates = EntityDataRecovery.ReadTemplates(games[0]); var buffer = new byte[4];
        using (var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
        {
            foreach (var pair in templates.OrderBy(pair => pair.Key))
            {
                BinaryPrimitives.WriteUInt16LittleEndian(buffer, pair.Key); BinaryPrimitives.WriteUInt16LittleEndian(buffer.AsSpan(2), (ushort)pair.Value.Length);
                hash.AppendData(buffer); hash.AppendData(pair.Value);
            }
            Require(templates.Count == 51 && Convert.ToHexStringLower(hash.GetHashAndReset()) == "d16ce112d865481509bb7bc94782c7201d72de7120840a781cf52d260c8d89e2", "Entity templates differ from native allocation/copy.");
        }
        Require(EntityDataRecovery.ReadName(games[0], 6) == "Goblin" && EntityDataRecovery.ReadName(games[0], 7) == "Kobold" && EntityDataRecovery.ReadName(games[0], 51) == "Giant Rat", "Next-area creature names changed.");
        var world = OpeningGameRecovery.Create(games[0], [45, 45, 45, 45]); var definitions = ItemDataRecovery.ReadBuilderSegment(games[0]);
        uint seed = 0x12345678;
        uint Rand() => seed = unchecked(1664525 * seed + 1013904223);
        using var created = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        for (int test = 0; test < 4096; test++)
        {
            byte species = new byte[] { 6, 7, 51 }[test % 3]; ushort group = (ushort)(Rand() % 17), level = (ushort)Rand(), priceLevel = (ushort)Rand(), discount = (ushort)Rand(); uint clock = Rand(), random = Rand();
            if (test % 8 < 4) level = new ushort[] { 0, 1, 5, 6 }[test % 8];
            var store = new ItemStore(world, games[0]);
            ushort handle = EntityCreationRules.Create(templates[species], group, level, priceLevel, discount, clock, definitions, ref random,
                store.Allocate, store.CreateContainer, (container, item) => store.Append(container, item, false), store.Free);
            var records = store.Records.Where(pair => pair.Key >= 0x602a).OrderBy(pair => pair.Key).ToArray();
            Require(handle == 0x602a, "Entity allocation order differs.");
            BinaryPrimitives.WriteUInt16LittleEndian(buffer, (ushort)records.Length); created.AppendData(buffer.AsSpan(0, 2));
            foreach (var pair in records)
            {
                BinaryPrimitives.WriteUInt16LittleEndian(buffer, pair.Key); BinaryPrimitives.WriteUInt16LittleEndian(buffer.AsSpan(2), (ushort)pair.Value.Length);
                created.AppendData(buffer); created.AppendData(pair.Value);
            }
            BinaryPrimitives.WriteUInt32LittleEndian(buffer, random); created.AppendData(buffer);
        }
        Require(Convert.ToHexStringLower(created.GetHashAndReset()) == "a53df3ebc7644f463e7674c913d6f4916683df66ecd74189332f0970056e414b", "Native entity health/loot/record/handle/RNG state differs.");
        uint failedRandom = 0x12345678;
        ushort failed = EntityCreationRules.Create(templates[6], 1, 1, 0, 0, 0, definitions, ref failedRandom, _ => 0,
            () => throw new InvalidOperationException("Unexpected loot allocation."), (_, _) => false, _ => { });
        Require(failed == 0 && failedRandom == 0x12345678, "Failed initial entity allocation consumed RNG.");
        Console.WriteLine("PASS episode-one entity creation: all51 native templates and4,096 Goblin/Kobold/GiantRat health/coin-loot/ownership/RNG cases.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
}
