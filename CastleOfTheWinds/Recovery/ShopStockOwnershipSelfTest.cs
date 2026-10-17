using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class ShopStockOwnershipSelfTest
{
    public static void Run(NeImage[] games)
    {
        var source = games[0].Data(games[0].Segments[17]);
        Require(Convert.ToHexStringLower(SHA256.HashData(source.AsSpan(0x1910, 0x1a20 - 0x1910))) == "de4a59828169689570a0ff1e8b586ed21f359abbc535f7ed421338b10057f7d7", "Shop ownership source changed.");
        uint seed = 0x12345678;
        uint Rand() => seed = unchecked(1664525 * seed + 1013904223);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        for (int test = 0; test < 4096; test++)
        {
            var data = new byte[65536]; var objects = new Dictionary<byte, byte[]>();
            Put(data, 0x96, (ushort)(test % 2 == 0 ? 0 : 21));
            for (byte index = 0; index < 10; index++)
            {
                int x = index * 3 + 1, y = 5, descriptor = 0x522 + index * 14;
                data[descriptor] = (byte)y; data[descriptor + 1] = (byte)x;
                Put(data, descriptor + 12, test % 4 < 2 ? (ushort)Rand() : (ushort)0);
                byte obj = (byte)(index + 1); data[0xce2 + (y * 64 + x) * 3 + 2] = obj;
                var record = new byte[8]; Put(record, 2, (ushort)Rand()); objects.Add(obj, record);
            }
            foreach (bool leaving in new[] { true, false })
            {
                ShopStockOwnershipRules.Transfer(data, objects, leaving);
                hash.AppendData(data.AsSpan(0x522, 140));
                foreach (var obj in objects.Values) hash.AppendData(obj);
            }
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "c8b2fb377e966f19ee996422d2cd8b50355f642543e4e20876d3a370fb2c9922", "Shop ownership transfer differs from native execution.");
        var invalid = new byte[65536]; Put(invalid, 0x522 + 12, 123); var original = invalid.ToArray();
        bool rejected = false;
        try { ShopStockOwnershipRules.Transfer(invalid, new Dictionary<byte, byte[]>(), true); } catch (InvalidDataException) { rejected = true; }
        Require(rejected && original.SequenceEqual(invalid), "Unresolved merchant stock partially mutated ownership.");
        Console.WriteLine("PASS episode-one town stock ownership: 4,096 native leave/enter cases across both town shop ranges, zero stock and object restoration.");
    }
    static void Put(Span<byte> data, int offset, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(data[offset..], value);
    static void Require(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
}
