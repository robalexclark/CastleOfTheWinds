using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class ItemContributionSelfTest
{
    public static void Run(NeImage[] games)
    {
        var tables = ItemDataRecovery.ReadContributionSegment(games[0]);
        Require(Convert.ToHexStringLower(SHA256.HashData(tables)) == "0c1e7093c4e4607be85797ec678655ddb74512b40ff95deef12b14be3c13a063", "Item contribution source changed.");
        uint seed = 0x12345678;
        uint Rand() { seed = unchecked(1664525 * seed + 1013904223); return seed; }
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> record = stackalloc byte[36];
        Span<byte> output = stackalloc byte[8];
        for (int group = 0; group < 2; group++)
        for (int kind = 0; kind < 256; kind++)
        for (int subtype = 0; subtype < 16; subtype++)
        {
            record.Clear(); record[0] = (byte)kind; record[1] = (byte)subtype; record[9] = group == 0 ? (byte)0 : (byte)kind;
            foreach (int offset in new[] { 12, 16, 18, 28, 32 }) BinaryPrimitives.WriteUInt32LittleEndian(record[offset..], Rand());
            var value = ItemContributionRules.Read(record, tables);
            BinaryPrimitives.WriteUInt32LittleEndian(output, value.Weight); BinaryPrimitives.WriteUInt32LittleEndian(output[4..], value.Word10);
            hash.AppendData(output);
            ContainerTotals[] chain = [new(0, 0, 0), new(0, 1, 2)];
            Require(InventoryTotalRules.Change(chain, value.Weight, value.Word10, 1, 1), "Contribution did not reach player.");
            Require(chain[0].Weight == value.Weight && chain[1].Weight == unchecked(value.Weight + 1) && chain[1].Word10 == unchecked(value.Word10 + 2), "Contribution propagation mismatch.");
            InventoryTotalRules.Change(chain, value.Weight, value.Word10, 0, 1);
            Require(chain[0] == new ContainerTotals(0, 0, 0) && chain[1] == new ContainerTotals(0, 1, 2), "Contribution removal did not restore totals.");
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "37435830b0069097a7cc5de259c2c0fbb7fbdcafa651b2e5f5a79bc0d21d2797", "Item contributions differ from native execution.");
        bool rejected = false;
        try { ItemContributionRules.Read(new byte[9], tables); } catch (ArgumentException) { rejected = true; }
        Require(rejected, "Short item record accepted.");
        var compact = new byte[22]; compact[0] = 18;
        BinaryPrimitives.WriteUInt32LittleEndian(compact.AsSpan(18), 123);
        Require(ItemContributionRules.Read(compact, tables) == new ItemContribution(123, 123), "Native 22-byte quantity record rejected.");
        compact[0] = 2;
        Require(ItemContributionRules.Read(compact, tables) == new ItemContribution(150, 200), "Native compact ordinary record rejected.");
        var shortContainer = new byte[35]; shortContainer[9] = 0x80; rejected = false;
        try { ItemContributionRules.Read(shortContainer, tables); } catch (ArgumentException) { rejected = true; }
        Require(rejected, "Truncated container contribution fields accepted.");
        record.Clear(); record[0] = 6;
        rejected = false;
        try { ItemContributionRules.Read(record, []); } catch (ArgumentException) { rejected = true; }
        Require(rejected, "Missing table bytes accepted.");
        rejected = false;
        try { ItemDataRecovery.ReadContributionSegment(games[1]); } catch (InvalidDataException) { rejected = true; }
        Require(rejected, "Episode-two contribution data accepted without evidence.");
        Console.WriteLine("PASS episode-one item contributions: 8,192 native cases and contribution/total add-remove checks.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
