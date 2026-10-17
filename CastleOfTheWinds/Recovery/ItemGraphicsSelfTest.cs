using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class ItemGraphicsSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/item-graphics-episode-1.json"));
        using var oracle = JsonDocument.Parse(File.ReadAllText(path));
        byte[] data = new byte[65536], code = games[0].Data(games[0].Segments[13]), item = new byte[45], encoded = new byte[2];
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); int count = 0;
        void Add(ushort icon) { encoded[0] = (byte)icon; encoded[1] = (byte)(icon >> 8); digest.AppendData(encoded); count++; }
        Add(ItemGraphicsRules.ReadIcon([], data, code));
        foreach (byte kind in Enumerable.Range(0, 21).Select(i => (byte)i).Append((byte)255))
        for (int subtype = 0; subtype < 48; subtype++)
        for (int flags = 0; flags < 8; flags++)
        for (int known = 0; known < 2; known++)
        {
            item[0] = kind; item[1] = (byte)subtype; item[9] = (byte)flags;
            data.AsSpan(0x3d6c, 32).Clear(); data.AsSpan(0x4100, 8).Clear();
            int offset = kind switch { 1 => 0x3d6c, 2 => 0x3d7c, 3 => 0x4100, 4 => 0x3d81, _ => -1 };
            if (known != 0 && offset != -1) data[offset + subtype / 8] = (byte)(1 << (subtype % 8));
            Add(ItemGraphicsRules.ReadIcon(item, data, code));
        }
        if (count != oracle.RootElement.GetProperty("cases").GetInt32() || Convert.ToHexStringLower(digest.GetHashAndReset()) != oracle.RootElement.GetProperty("resultsSha256").GetString())
            throw new InvalidDataException("Item icon selection differs from original0cac/1956 execution.");
        Console.WriteLine($"PASS item graphics: {count} native icon selections match null/default cases, all item classes, raw subtypes, identification/quality flags and global knowledge.");
    }
}
