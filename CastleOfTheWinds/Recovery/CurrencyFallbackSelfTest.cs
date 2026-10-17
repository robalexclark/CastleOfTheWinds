using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class CurrencyFallbackSelfTest
{
    public static void Run(NeImage[] games)
    {
        var cases = new (string Name, int Index, uint Amount, uint Headroom, bool BagFull, bool WalletMissing, bool BagMissing, string Hash)[]
        {
            ("wallet-full", 0, 600, 0, false, false, false, "0cb0d05974fe70747b5e4092c65b8e9d7c0c956349045ea5c056ebb60583a09f"),
            ("both-full", 0, 600, 0, true, false, false, "8b140ad9865aa9a891f136c2697036343ada34ed762c5df9b1205133af87add8"),
            ("wallet-missing", 0, 600, 0, false, true, false, "46251f30ace0bd1f2f33400137e43c338da9530a03cb6ee1364220112e367b79"),
            ("bag-missing", 0, 600, 0, false, false, true, "abe6aa19b200a3c0f21511e43bbaf349f3160761cfaea1e0d22b12fe015e44e1"),
            ("sale-fallback", -1, 12345, 0, false, false, false, "9a3f39015a540db5a4c228c912afa13f2be9bc82ff6886ed574fdc24763f93fa"),
            ("sale-mixed", -1, 12345, 7, false, false, false, "e247aa1176e75e02b523a3ed06d94f076aefaec018e45abbd3ff8220314f2790")
        };
        byte[] buffer = new byte[4];
        foreach (var test in cases)
        {
            var world = OpeningGameRecovery.Create(games[0], [45, 45, 45, 45]);
            var store = new ItemStore(world, games[0]);
            store.CreditAdmittedQuantity(0, 1500);
            byte[] wallet = store.Record(store.PlayerSlot(14)), bag = store.Record(store.PlayerSlot(13));
            ItemStore.Put32(wallet, 20, ItemStore.Read32(wallet, 12) + test.Headroom);
            if (test.BagFull) ItemStore.Put32(bag, 20, ItemStore.Read32(bag, 12));
            byte[] player = store.Record(store.PlayerHandle);
            if (test.WalletMissing) ItemStore.Put(player, 43 + 14 * 5, 0);
            if (test.BagMissing) ItemStore.Put(player, 43 + 13 * 5, 0);
            var messages = new List<ushort>();
            if (test.Index == -1)
            {
                foreach (var credit in CurrencyRules.PlanSaleCredit(test.Amount))
                    messages.AddRange(store.CreditQuantity(credit.DenominationIndex, credit.Quantity));
            }
            else messages.AddRange(store.CreditQuantity(test.Index, test.Amount));
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            Span<byte> output = buffer;
            foreach (var pair in store.Records.OrderBy(pair => pair.Key))
            {
                BinaryPrimitives.WriteUInt16LittleEndian(output, pair.Key);
                BinaryPrimitives.WriteUInt16LittleEndian(output[2..], (ushort)pair.Value.Length);
                hash.AppendData(output); hash.AppendData(pair.Value);
            }
            hash.AppendData(world.Player.Data.AsSpan(0x4d18, 2));
            hash.AppendData(world.Player.Data.AsSpan(0x4c62, 4));
            BinaryPrimitives.WriteUInt16LittleEndian(output, (ushort)messages.Count); hash.AppendData(output[..2]);
            foreach (ushort message in messages)
            {
                BinaryPrimitives.WriteUInt16LittleEndian(output, message); hash.AppendData(output[..2]);
            }
            string actual = Convert.ToHexStringLower(hash.GetHashAndReset());
            if (actual != test.Hash) throw new InvalidOperationException($"Currency fallback {test.Name} differs from native records/totals/load/messages: {actual}.");
        }
        Console.WriteLine("PASS episode-one currency fallback: six complete wallet/bag failure and multi-denomination sale paths match native item records, handles, totals, load, bank and ordered messages.");
    }
}
