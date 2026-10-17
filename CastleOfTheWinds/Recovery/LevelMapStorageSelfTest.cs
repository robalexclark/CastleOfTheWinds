using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class LevelMapStorageSelfTest
{
    public static void Run(NeImage[] games)
    {
        var source = games[0].Data(games[0].Segments[22]);
        Require(Hash(source.AsSpan(0x1d8c, 0x1e16 - 0x1d8c)) == "20528f2795cf1502ffa078303f1db8a3a6111136d956adb7e6dcdf346d6f8947", "Map encoder source changed.");
        Require(Hash(source.AsSpan(0x1fc0, 0x2009 - 0x1fc0)) == "ab36cb1d341c00a46f4bb113f9e219ec4813dbe68f6e34c9e2c23d490bd0f6b0", "Map decoder source changed.");
        uint seed = 0x12345678;
        uint Rand() => seed = unchecked(1664525 * seed + 1013904223);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        byte[] count = new byte[2];
        for (int test = 0; test < 128; test++)
        {
            var map = new byte[0x3000];
            for (int plane = 0; plane < 3; plane++)
            {
                byte value = 0;
                for (int cell = 0; cell < 4096; cell++)
                {
                    uint draw = Rand();
                    if (cell == 0 || draw % new uint[] { 1, 2, 8, 256 }[test % 4] == 0) value = (byte)(draw >> 16);
                    map[cell * 3 + plane] = value;
                }
            }
            var encoded = LevelMapStorage.Encode(map); var decoded = LevelMapStorage.Decode(encoded, out int consumed);
            Require(consumed == encoded.Length && decoded.SequenceEqual(map), "Map cache round trip differs.");
            BinaryPrimitives.WriteUInt16LittleEndian(count, (ushort)encoded.Length); hash.AppendData(count); hash.AppendData(encoded); hash.AppendData(decoded);
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "6670937aac54c088d975350eaa3377b01574bafa360c2e84b643360def2ef485", "Map storage differs from native execution.");
        var empty = LevelMapStorage.Encode(new byte[0x3000]);
        Require(empty.Length == 102, "255-byte run splitting differs.");
        foreach (var malformed in new[] { Array.Empty<byte>(), new byte[] { 0, 5 }, empty[..^1], Enumerable.Repeat(new byte[] { 255, 7 }, 17).SelectMany(run => run).ToArray() })
        {
            bool rejected = false;
            try { LevelMapStorage.Decode(malformed, out _); } catch (InvalidDataException) { rejected = true; }
            Require(rejected, "Malformed map cache accepted.");
        }
        var suffix = empty.Concat(new byte[] { 9, 8, 7 }).ToArray();
        LevelMapStorage.Decode(suffix, out int used); Require(used == empty.Length, "Map decoder consumed the next save record.");
        Console.WriteLine("PASS episode-one level-map storage: 128 native encode/decode cases, complete map bytes and stream consumption; malformed runs reject.");
    }
    static string Hash(ReadOnlySpan<byte> data) => Convert.ToHexStringLower(SHA256.HashData(data));
    static void Require(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
}
