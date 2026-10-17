using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace CastleOfTheWinds.Recovery;

public static class EquipmentNameSelfTest
{
    public static void Run(NeImage[] games)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); var length = new byte[2]; int cases = 0;
        foreach (var (kind, count) in new (byte Kind, int Count)[] { (6, 18), (7, 11), (8, 14), (9, 9), (10, 3), (11, 7) })
        for (byte subtype = 0; subtype < count; subtype++)
        foreach (byte flags in new byte[] { 1, 3, 5, 7 })
        {
            var item = new byte[22]; item[0] = kind; item[1] = subtype; item[9] = flags;
            byte[] text = Encoding.Latin1.GetBytes(EquipmentNameRecovery.ReadBaseName(games[0], item));
            BinaryPrimitives.WriteUInt16LittleEndian(length, (ushort)text.Length); hash.AppendData(length); hash.AppendData(text); cases++;
        }
        string actual = Convert.ToHexStringLower(hash.GetHashAndReset());
        if (actual != "49959daf18bc55b1c2ddb914f1c5230b24cb7e0f64ef1fb47f1e00608d490170") throw new InvalidOperationException($"Equipment names differ from native formatter: {actual}.");
        bool rejected = false;
        try { EquipmentNameRecovery.ReadBaseName(games[0], new byte[22]); } catch (ArgumentException) { rejected = true; }
        if (!rejected) throw new InvalidOperationException("Unknown equipment was described as known.");
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/equipment-unidentified-names-episode-1.json"));
        using (var oracle = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path)))
            foreach (var row in oracle.RootElement.GetProperty("names").EnumerateArray())
            {
                var item = new byte[22]; item[0] = row.GetProperty("kind").GetByte(); item[1] = row.GetProperty("subtype").GetByte(); item[9] = row.GetProperty("flags").GetByte();
                if (EquipmentNameRecovery.ReadBaseName(games[0], item) != row.GetProperty("text").GetString()) throw new InvalidDataException("Unidentified equipment name differs from native.");
            }
        Console.WriteLine($"PASS episode-one equipment names: all {cases} known-equipment subtype/quality combinations and248 unidentified combinations match native naming and formatting.");
    }
}
