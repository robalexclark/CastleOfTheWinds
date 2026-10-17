using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class PlayerInventorySelfTest
{
    public static void Run(NeImage[] games)
    {
        var code = games[0].Data(games[0].Segments[13]);
        Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(0x1a71, 0x1aef - 0x1a71))) == "025086b7e56760012b2e3fd989c2d88379ffe2226ad32e4ac9508ab2578fb606", "Player inventory source changed.");
        var kinds = ItemDataRecovery.ReadPlayerSlotKinds(games[0]);
        Require(Convert.ToHexStringLower(kinds) == "070a000d00080b000d0e050c091010", "Player slot definitions changed.");
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> output = stackalloc byte[3];
        for (byte strength = 0; strength <= 100; strength++)
        {
            var inventory = PlayerInventoryRules.CreateEmpty(strength, kinds); hash.AppendData(inventory.Record);
            BinaryPrimitives.WriteUInt16LittleEndian(output, inventory.Load); output[2] = inventory.RefreshStatus ? (byte)1 : (byte)0; hash.AppendData(output);
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "19db68089391a3239fa97d237d9445a2b4ead9dcbe901d194bb1055b7a9f1bd6", "Player inventory initialization differs from native execution.");
        bool rejected = false;
        try { PlayerInventoryRules.CreateEmpty(101, kinds); } catch (ArgumentOutOfRangeException) { rejected = true; }
        Require(rejected, "Invalid strength accepted.");
        Console.WriteLine("PASS episode-one empty player inventory: all 101 strength/capacity/load/slot-layout cases match original instructions.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
