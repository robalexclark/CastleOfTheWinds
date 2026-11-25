using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class CurrencySelfTest
{
    public static void Run(NeImage[] games)
    {
        var code = games[0].Data(games[0].Segments[11]);
        foreach (var (start, end, hash) in new[]
        {
            (0x16b6, 0x176a, "c094c2ae5c98c01266db04cdc0b85054b3f334b754e40c44d87c70e8cdef4eea"),
            (0x176a, 0x1822, "4ca32c66f4f70a52eb096320c95c89835e4e9ea166fab39d040d5c292a2d9364"),
            (0x1822, 0x18f6, "be336d3053456baf4f923896696e6c4115f569525578132d48dc2c6f731f25d3"),
            (0x18f6, 0x19e0, "b1cfc8dd39ded8c1481c5a84fe4ba40091153f2ff77cc289514846ec778dddda"),
            (0x19e0, 0x1a66, "df5218642cdb367a35ae7c2471786a76ebb1c7a0bc4d77aa206a2eef40232353")
        }) Require(Hash(code.AsSpan(start, end - start)) == hash, "Currency source changed.");
        uint seed = 0x12345678;
        int Rand(int n) { seed = unchecked(seed * 1664525 + 1013904223); return (int)((seed >> 8) % n); }
        uint Raw() => (uint)Rand(65536) | ((uint)Rand(65536) << 16);
        using var total = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        byte[] output = new byte[4];
        for (int test = 0; test < 8192; test++)
        {
            var wallet = new CurrencyWallet(Raw(), Raw(), Raw(), Raw(), 0);
            BinaryPrimitives.WriteUInt32LittleEndian(output, CurrencyRules.WalletTotal(wallet));
            total.AppendData(output);
        }
        Require(Convert.ToHexStringLower(total.GetHashAndReset()) == "01a4adcd55f5fd32143cc5040cc54f2176f41fe5f4bb7409a078180287d306bd", "Wallet total differs from native execution.");
        seed = 0x12345678;
        using var debit = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        for (int test = 0; test < 8192; test++)
        {
            var wallet = new CurrencyWallet((uint)Rand(10000), (uint)Rand(10000), (uint)Rand(10000), (uint)Rand(10000), (uint)Rand(1000000));
            uint amount = (uint)Rand((int)(CurrencyRules.WalletTotal(wallet) + wallet.Bank + 1));
            Require(CurrencyRules.TryPay(wallet, amount, out var payment), "Affordable payment rejected.");
            Append(debit, payment);
            Require((ulong)CurrencyRules.WalletTotal(payment.Wallet) + payment.Wallet.Bank + amount == (ulong)CurrencyRules.WalletTotal(wallet) + wallet.Bank, "Payment did not conserve value.");
        }
        foreach (var (wallet, amount) in new (CurrencyWallet, uint)[]
        {
            (new(0, 0, 0, 0, 500), 100), (new(), 0), (new(0, 0, 0, 1, 0), 1),
            (new(0, 0, 0, 1, 0), 1000), (new(0, 0, 0, 0, 100), 100), (new(4294967286, 0, 0, 0, 0), 4294967286)
        })
        {
            Require(CurrencyRules.TryPay(wallet, amount, out var payment), "Boundary payment rejected.");
            Append(debit, payment);
        }
        Require(Convert.ToHexStringLower(debit.GetHashAndReset()) == "96342ca78a7a13d5c803eb609bbe3dd0247e132136a2c52bebda9cc2deec9274", "Payment/change differs from native execution.");
        seed = 0x12345678;
        using var credit = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        for (int test = 0; test < 4096; test++)
        {
            var wallet = new CurrencyWallet(Raw(), Raw(), Raw(), Raw(), Raw());
            int denomination = Rand(4);
            Append(credit, CurrencyRules.CreditAdmitted(wallet, denomination, Raw()));
        }
        Require(Convert.ToHexStringLower(credit.GetHashAndReset()) == "968059e891bd582bb8616dbf35e7e572bc64de15ca2e669fb150a7e93cad60e0", "Admitted currency credit differs from native execution.");
        seed = 0x12345678;
        using var salePlan = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var saleAmounts = Enumerable.Range(0, 8192).Select(_ => Raw()).Concat(new uint[] { 0, 1, 9, 10, 99, 100, 999, 1000, 65535, 65536, 2147483648, uint.MaxValue });
        byte[] planEntry = new byte[5];
        foreach (uint amount in saleAmounts)
        {
            var credits = CurrencyRules.PlanSaleCredit(amount);
            output[0] = (byte)credits.Length;
            salePlan.AppendData(output.AsSpan(0, 1));
            ulong value = 0;
            foreach (var item in credits)
            {
                Span<byte> entry = planEntry;
                entry[0] = (byte)item.DenominationIndex;
                BinaryPrimitives.WriteUInt32LittleEndian(entry[1..], item.Quantity);
                salePlan.AppendData(entry);
                value += (ulong)item.Quantity * (item.DenominationIndex == 0 ? 1u : item.DenominationIndex == 1 ? 10u : 100u);
            }
            Require(value == amount, "Sale-credit plan did not conserve value.");
        }
        Require(Convert.ToHexStringLower(salePlan.GetHashAndReset()) == "d1c6c2b92473dcd0a5e5718db932561624f820bf35d8adaa11cc01a2c00e838f", "Sale-credit plan differs from native execution.");
        var unchanged = new CurrencyWallet(1, 2, 3, 4, 5);
        Require(!CurrencyRules.TryPay(unchanged, 5000, out var rejected) && rejected.Wallet == unchanged && rejected.Adjustments.Length == 0 && !rejected.Refresh, "Insufficient funds changed currency.");
        Require(CurrencyRules.TryPay(new(uint.MaxValue, 0, 0, 0, 0), 1, out var maximum) && maximum.Wallet.Ones == uint.MaxValue - 1,
            "Native maximum ones payment rejected.");
        Require(!CurrencyRules.TryPay(new(uint.MaxValue, 0, 0, 0, 1), 1, out _), "Caller affordability must wrap wallet plus bank.");
        Require(CurrencyRules.BorrowQuantity(0, 0xfffffff9) == 0 && CurrencyRules.BorrowQuantity(0, 0x80000000) == 0xf3333335,
            "Native wrapped signed borrowing changed.");
        bool invalid = false;
        try { CurrencyRules.CreditAdmitted(unchanged, 4, 1); } catch (ArgumentOutOfRangeException) { invalid = true; }
        Require(invalid, "Invalid denomination accepted.");
        Console.WriteLine("PASS episode-one currency: 8,192 totals, 8,198 payments/change cases and 4,096 admitted credits and 8,204 sale-credit plans match original instructions.");
    }

    static void Append(IncrementalHash hash, CurrencyPayment payment)
    {
        Span<byte> output = stackalloc byte[23];
        BinaryPrimitives.WriteUInt32LittleEndian(output, payment.Wallet.Ones);
        BinaryPrimitives.WriteUInt32LittleEndian(output[4..], payment.Wallet.Tens);
        BinaryPrimitives.WriteUInt32LittleEndian(output[8..], payment.Wallet.Hundreds);
        BinaryPrimitives.WriteUInt32LittleEndian(output[12..], payment.Wallet.Thousands);
        BinaryPrimitives.WriteUInt32LittleEndian(output[16..], payment.Wallet.Bank);
        output[20] = payment.Refresh ? (byte)1 : (byte)0;
        BinaryPrimitives.WriteUInt16LittleEndian(output[21..], (ushort)payment.Adjustments.Length);
        hash.AppendData(output);
        foreach (var adjustment in payment.Adjustments)
        {
            output[0] = adjustment.Add ? (byte)1 : (byte)0;
            BinaryPrimitives.WriteUInt32LittleEndian(output[1..], adjustment.Amount);
            hash.AppendData(output[..5]);
        }
    }
    static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    static void Require(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
}
