using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class AdjacentSequenceSelfTest
{
    public static void Run(NeImage[] games)
    {
        var code = games[0].Data(games[0].Segments[18]);
        Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(0x1fe7, 0x2038 - 0x1fe7))) == "8c21fdce6b186680d7452864dbb3fded4e35f64d3064d4a6992c27d6017ce59e", "Adjacent sequence source changed.");
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> output = stackalloc byte[5];
        var actions = new List<AdjacentActionStep>();
        int calls = 0;
        foreach (byte entries in new byte[] { 0, 1, 2, 3, 255 })
        foreach (byte start in new byte[] { 0, 1, 254, 255 })
        for (int count = 0; count < 256; count++)
        {
            byte index = start;
            actions.Clear();
            for (int remaining = count; remaining > 0; remaining--)
            {
                var step = EntityDecisionRules.NextAdjacentAction(entries, index, (byte)remaining);
                Require(step.HasAction, "Adjacent action omitted.");
                index = step.Index;
                actions.Add(step);
            }
            var end = EntityDecisionRules.NextAdjacentAction(entries, index, 0);
            Require(!end.HasAction && end.Index == index, "Zero count changed action index.");
            output[0] = end.Index;
            BinaryPrimitives.WriteUInt16LittleEndian(output[1..], end.Repeat);
            BinaryPrimitives.WriteUInt16LittleEndian(output[3..], (ushort)actions.Count);
            hash.AppendData(output);
            foreach (var step in actions)
            {
                Require(step.Repeat == 0, "Adjacent action did not stop repeat.");
                output[0] = step.Index; output[1] = step.Last ? (byte)1 : (byte)0;
                hash.AppendData(output[..2]);
                calls++;
            }
        }
        Require(calls == 652800 && Convert.ToHexStringLower(hash.GetHashAndReset()) == "ca971bdba10d5721f39b2be7ba6287466fb09cdd7d262598f1db73a7dc56b288", "Adjacent action sequence differs from native trace.");
        Console.WriteLine("PASS episode-one adjacent sequence: 5,120 states and 652,800 action selections match original instructions.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
