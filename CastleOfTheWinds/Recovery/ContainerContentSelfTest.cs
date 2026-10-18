using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class ContainerContentSelfTest
{
    public static void Run(NeImage[] games)
    {
        byte[] definitions = ItemDataRecovery.ReadBuilderSegment(games[0]); uint seed = 0x12345678;
        uint Rand() => seed = unchecked(1664525 * seed + 1013904223);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); var word = new byte[4]; int creates = 0;
        for (int test = 0; test < 8192; test++)
        {
            ushort kind = test % 2 == 0 ? (ushort)15 : (ushort)16;
            ushort subtype = (ushort)((Rand() >> 16) % (kind == 15 ? 6u : 14u)), level = (ushort)Rand();
            ushort mode = new ushort[] { 0, 32, 160, 96, 64, 1, 65 }[test % 7]; uint random = Rand();
            if (test % 8 < 4) level = new ushort[] { 0, 1, 5, 6 }[test % 8];
            byte[] item = ContainerFactoryRules.CreateEmpty(new(mode, subtype, kind, level), definitions, ref random);
            using var events = new MemoryStream(); using var writer = new BinaryWriter(events); int ordinal = 0;
            ushort Create(ShopItemRequest request, ref uint state)
            {
                uint before = state;
                for (int draw = 0; draw < 1 + ordinal % 3; draw++) state = OriginalRandomRules.Next(state, 0).State;
                ushort handle = ((test >> (ordinal % 8)) & 1) != 0 ? (ushort)0 : (ushort)(0x6100 + ordinal * 2);
                writer.Write((ushort)1); writer.Write(request.Mode); writer.Write(request.Subtype); writer.Write(request.Kind); writer.Write(request.Level);
                writer.Write(handle); writer.Write(before); writer.Write(state); ordinal++; return handle;
            }
            bool Insert(ushort handle, ushort slot, bool check)
            {
                bool success = ((test >> (8 + (ordinal - 1) % 4)) & 1) == 0;
                writer.Write((ushort)2); writer.Write(handle); writer.Write(slot); writer.Write((ushort)(check ? 1 : 0)); writer.Write((ushort)(success ? 1 : 0)); return success;
            }
            void Release(ushort handle) { writer.Write((ushort)3); writer.Write(handle); }
            ContainerContentRules.Populate(mode, level, item, definitions, ref random, Create, Insert, Release);
            writer.Flush(); hash.AppendData(events.ToArray()); BinaryPrimitives.WriteUInt32LittleEndian(word, random); hash.AppendData(word); creates += ordinal;
        }
        if (creates != 4628 || Convert.ToHexStringLower(hash.GetHashAndReset()) != "c87f77fff0cd378a568c72d4c88c6b162e7d0f3ad47b43e6dc103263cd4681e9")
            throw new InvalidDataException("Container content creation/insertion/disposal order or shared RNG differs from native orchestration.");
        Console.WriteLine("PASS container contents: 8,192 native orchestration cases with 4,628 controlled recursive creation calls, insertion failures, disposal, forced generation and shared RNG.");
    }
}
