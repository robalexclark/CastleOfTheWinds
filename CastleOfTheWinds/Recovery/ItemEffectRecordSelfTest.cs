using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class ItemEffectRecordSelfTest
{
    public static void Run(NeImage[] games)
    {
        var code = games[0].Data(games[0].Segments[13]);
        Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(0xb8a, 0xca0 - 0xb8a))) == "3b855c40ba1f8b2482fcfa44b514c58f6b9cc5eae1e514f734a9e2732c4c2194", "Item-effect append source changed.");
        uint seed = 0x12345678;
        int Rand(int n) { seed = unchecked(1664525 * seed + 1013904223); return (int)((seed >> 8) % n); }
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> output = stackalloc byte[3];
        for (int test = 0; test < 4096; test++)
        {
            int count = Rand(14), capacity = count + Rand(2);
            var item = new byte[12 + capacity * 10];
            for (int i = 0; i < item.Length; i++) item[i] = (byte)Rand(256);
            item[10] = (byte)((capacity << 4) | count);
            ushort duration = (ushort)Rand(65536), arg0 = (ushort)Rand(65536), arg1 = (ushort)Rand(65536), parameter = (ushort)Rand(65536), kind = (ushort)Rand(65536);
            byte flags = (byte)Rand(256);
            bool grown = ItemEffectRecordRules.Append(ref item, duration, arg0, arg1, parameter, kind, flags);
            BinaryPrimitives.WriteUInt16LittleEndian(output, (ushort)item.Length); output[2] = grown ? (byte)1 : (byte)0;
            hash.AppendData(output); hash.AppendData(item);
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "6452ee82781e0e1456a220f9ee300ca78fe485ed868ab5e9d8979b636a5d1dcc", "Item-effect append differs from native execution.");
        var guarded = new byte[152]; guarded[10] = 0xee; var before = guarded.ToArray(); bool rejected = false;
        try { ItemEffectRecordRules.Append(ref guarded, 0, 0, 0, 0, 0, 0); } catch (ArgumentOutOfRangeException) { rejected = true; }
        Require(rejected && guarded.SequenceEqual(before), "Effect capacity overflow mutated item.");
        Console.WriteLine("PASS episode-one item effect records: 4,096 native packed-flags/count/growth cases.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
