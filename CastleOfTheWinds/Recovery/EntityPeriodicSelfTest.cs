using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class EntityPeriodicSelfTest
{
    public static void Run(NeImage[] games)
    {
        var code = games[0].Data(games[0].Segments[11]);
        Require(Hash(code.AsSpan(0x1005, 0x10ae - 0x1005)) == "6f71513d2be0c659a21976f8a32f972c3d77886cfc8bd00ed0b175418f42a280", "Proximity source changed.");
        Require(Hash(code.AsSpan(0xfaf, 0xfeb - 0xfaf)) == "8580bf6e775db6467aafc2cdec953e9ac9a31176aa20bda0e8dd7ecd1604d538", "Periodic source changed.");
        uint seed = 0x12345678;
        int Rand(int n) { seed = unchecked(1664525 * seed + 1013904223); return (int)((seed >> 8) % n); }
        using var near = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> output = stackalloc byte[4];
        for (int test = 0; test < 8192; test++)
        {
            short width = (short)(1 + Rand(64)), height = (short)(1 + Rand(64));
            short x = (short)Rand(width), y = (short)Rand(height);
            int radius = Rand(65), pattern = Rand(4);
            byte[] objects = new byte[height * 64];
            for (int row = 0; row < height; row++)
            for (int col = 0; col < width; col++)
                objects[row * 64 + col] = pattern == 1 || (pattern == 2 && row == y) || (pattern == 3 && col == x) ? (byte)Rand(9) : (byte)0;
            ushort[] words = new ushort[256];
            for (int index = 1; index < 9; index++) words[index] = (ushort)(Rand(3) * 32767);
            output[0] = EntityPeriodicRules.HasActiveObject(new(x, y), width, height, radius, objects, words) ? (byte)1 : (byte)0;
            near.AppendData(output[..1]);
        }
        Require(Convert.ToHexStringLower(near.GetHashAndReset()) == "44535d833f605011de0f6446500e36e8f70bdf19523114dbeb0df837330ef6f2", "Proximity differs from original instructions.");
        seed = 0x12345678;
        short[] values = [short.MinValue, -32767, -1, 0, 1, 32766, short.MaxValue];
        using var updates = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        for (int test = 0; test < 4096; test++)
        {
            PeriodicEntityWords[] entities = Enumerable.Range(0, 8).Select(_ => new PeriodicEntityWords(values[Rand(values.Length)], values[Rand(values.Length)])).ToArray();
            int[] order = Enumerable.Range(0, Rand(17)).Select(_ => Rand(8)).ToArray();
            bool present = Rand(2) != 0;
            EntityPeriodicRules.IncrementSecondWords(entities, present ? order : []);
            foreach (var entity in entities)
            {
                BinaryPrimitives.WriteInt16LittleEndian(output, entity.Offset2);
                BinaryPrimitives.WriteInt16LittleEndian(output[2..], entity.Offset4);
                updates.AppendData(output);
            }
        }
        Require(Convert.ToHexStringLower(updates.GetHashAndReset()) == "d3b67ee526cfb5df64ff53b81afdcc8fb9b22bfcc5552414b954aa9b30dfb863", "Periodic update differs from original instructions.");
        PeriodicEntityWords[] unchanged = [new(0, 4)];
        Reject(() => EntityPeriodicRules.IncrementSecondWords(unchanged, new int[] { 0, 1 }));
        Require(unchanged[0].Offset2 == 0, "Invalid list partially mutated entities.");
        Reject(() => EntityPeriodicRules.HasActiveObject(new(0, 0), 1, 1, 65, new byte[64], new ushort[256]));
        Reject(() => EntityPeriodicRules.HasActiveObject(new(1, 0), 1, 1, 0, new byte[64], new ushort[256]));
        Reject(() => EntityPeriodicRules.HasActiveObject(new(0, 0), 1, 1, 0, new byte[1], new ushort[256]));
        Reject(() => EntityPeriodicRules.HasActiveObject(new(0, 0), 1, 1, 0, new byte[64], new ushort[255]));
        Console.WriteLine("PASS episode-one entity helpers: 8,192 proximity and 4,096 periodic cases match native execution; invalid inputs rejected without partial mutation.");
    }
    static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    static void Reject(Action action)
    {
        try { action(); } catch (ArgumentException) { return; }
        throw new InvalidOperationException("Invalid entity input accepted.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
