using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EntityDefaultCreationSelfTest
{
    public static void Run(NeImage[] games)
    {
        var templates = EntityDataRecovery.ReadTemplates(games[0]); var buffer = new byte[4];
        byte[] eligible = templates.Where(pair => pair.Key != 0 &&
            BinaryPrimitives.ReadUInt16LittleEndian(pair.Value.AsSpan(8)) is 0 or 6 or 7 or 8 or 9 or 10).Select(pair => pair.Key).Order().ToArray();
        Require(eligible.Length == 45, "No-op-initializer zero/coin species coverage changed.");
        var world = OpeningGameRecovery.Create(games[0], [45, 45, 45, 45]); var definitions = ItemDataRecovery.ReadBuilderSegment(games[0]);
        uint seed = 0x12345678;
        uint Rand() => seed = unchecked(1664525 * seed + 1013904223);
        using var created = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        for (int test = 0; test < 8192; test++)
        {
            byte species = eligible[test % eligible.Length]; ushort group = (ushort)(Rand() % 17), level = (ushort)Rand(), priceLevel = (ushort)Rand(), discount = (ushort)Rand(); uint clock = Rand(), random = Rand();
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
        Require(Convert.ToHexStringLower(created.GetHashAndReset()) == "8fd4187ea125f783aa2db62a9b2ec2703cd96911b2e9ad3e1db1513833baba72", "Native entity health/loot/record/handle/RNG state differs.");
        Console.WriteLine("PASS default creature creation: 8,192 native complete heap/HP/coin-loot/RNG cases across45 species with actual no-op mode0 initialization.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
}
