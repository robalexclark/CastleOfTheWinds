using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class StartingPlayerSelfTest
{
    public static void Run(NeImage[] games)
    {
        var player = StartingPlayerRecovery.Create(games[0], new byte[] { 45, 45, 45, 45 });
        string[] native = [
            "000000000000000000c000000807000008070000a861000040420f0000000000000000000f000f0007000000000a0000000000000004600d00000000000000000008000000000b0000000000000000000d000000000e0000000005000000000c000000000900000000900000026010000d0660",
            "100119000000000000810060e8030000e8030000e02e000050c300000000000000000000000001000000000000",
            "0602900100000000830111000d0c0000000001000400",
            "100d19000000000000c100602c0100002c010000cc870100cc87010000000000000000000400040012000008601200000a601200000c601200000e600000000000",
            "12010000000000000009100000000000000000000000", "12020000000000000009100000000000000000000000",
            "12030000000000000009100000000000000000000000", "12040000000000000009100000000000000000000000"];
        for (int i = 0; i < native.Length; i++)
            Require(player.Items[(ushort)(0x6000 + i * 2)].SequenceEqual(Convert.FromHexString(native[i])), "Starting inventory differs from combined native New Game trace.");
        Require(Convert.ToHexStringLower(player.Data.AsSpan(0x4ce8, 0x56)) == "2d2d2d2d2d2d2d2d0000000000000000000000000a000a000500050001000000000000000000000000000000640064003200000000000000010000000000000000000000000000000000000000000000000000000000", "Starting player fields differ from native trace.");
        Require(Convert.ToHexStringLower(player.Data.AsSpan(0x90, 6)) == "040001000000", "Starting weapon activation differs from native trace.");
        Require(player.StatusRefreshes.SequenceEqual(new byte[] { 1, 0, 2, 2, 2, 2, 2 }) && player.InventoryHandle == 0x6000
            && BinaryPrimitives.ReadUInt16LittleEndian(player.Data.AsSpan(0x4dea)) == 0x6000, "Starting status/handle binding differs from native trace.");
        bool rejected = false;
        try { StartingPlayerRecovery.Create(games[0], new byte[] { 72, 72, 72, 72 }); } catch (ArgumentException) { rejected = true; }
        Require(rejected, "Invalid creation budget accepted.");
        uint seed = 0x12345678;
        int Rand(int n) { seed = unchecked(1664525 * seed + 1013904223); return (int)((seed >> 8) % n); }
        var fixtures = new List<byte[]> { new byte[] { 45, 45, 45, 45 } };
        for (int i = 0; i < 4; i++)
            foreach (byte value in new byte[] { 20, 72 }) { byte[] attributes = [45, 45, 45, 45]; attributes[i] = value; fixtures.Add(attributes); }
        while (fixtures.Count < 73)
        {
            byte[] attributes = Enumerable.Range(0, 4).Select(_ => (byte)(20 + Rand(53))).ToArray();
            if (attributes.Sum(value => value) is >= 130 and <= 230) fixtures.Add(attributes);
        }
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> word = stackalloc byte[2];
        foreach (var attributes in fixtures)
        {
            var fixture = StartingPlayerRecovery.Create(games[0], attributes);
            BinaryPrimitives.WriteUInt16LittleEndian(word, (ushort)fixture.Items.Count); hash.AppendData(word);
            foreach (var record in fixture.Items)
            {
                BinaryPrimitives.WriteUInt16LittleEndian(word, record.Key); hash.AppendData(word);
                BinaryPrimitives.WriteUInt16LittleEndian(word, (ushort)record.Value.Length); hash.AppendData(word); hash.AppendData(record.Value);
            }
            BinaryPrimitives.WriteUInt16LittleEndian(word, fixture.InventoryHandle); hash.AppendData(word);
            hash.AppendData(fixture.Data.AsSpan(0x4ce8, 0x56)); hash.AppendData(fixture.Data.AsSpan(0x90, 6));
            BinaryPrimitives.WriteUInt16LittleEndian(word, (ushort)fixture.StatusRefreshes.Count); hash.AppendData(word); hash.AppendData(fixture.StatusRefreshes.ToArray());
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "e563d2870f1642958600d14c66445b2a7eeb79245bf40e9382704a8db183b5dd", "Combined New Game attribute/inventory fixtures differ from native execution.");
        Console.WriteLine("PASS episode-one New Game inventory: 73 complete pre-world fixtures match all eight allocations, player fields, equipment activation and status requests.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
