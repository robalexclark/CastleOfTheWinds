using System.Buffers.Binary;
using System.Security.Cryptography;

namespace CastleOfTheWinds.Recovery;

public static class StartingItemSelfTest
{
    public static void Run(NeImage[] games)
    {
        Require(Convert.ToHexStringLower(SHA256.HashData(games[0].Data(games[0].Segments[14]))) == "08b04212ed19a8987c9f9e7faf87f9c9f089d8071477f9c1f19f1f505645200a", "Starting-item builder/table segment changed.");
        var items = StartingItemDataRecovery.Read(games[0]);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> length = stackalloc byte[2];
        foreach (var record in new[] { items.Bag, items.QuantityContainer, items.Weapon }.Concat(items.Quantities))
        {
            BinaryPrimitives.WriteUInt16LittleEndian(length, (ushort)record.Length); hash.AppendData(length); hash.AppendData(record);
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "de1cef31e1fd9c1e5d80f5709c2199048468a3c4b41505df0c04a797149803c7", "Starting-item templates differ from original builders.");
        bool rejected = false;
        try { StartingItemDataRecovery.Read(games[1]); } catch (InvalidDataException) { rejected = true; }
        Require(rejected, "Episode-two starting items accepted without evidence.");
        Console.WriteLine("PASS episode-one starting items: all seven deterministic bag/weapon/quantity builder outputs match original instructions.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
