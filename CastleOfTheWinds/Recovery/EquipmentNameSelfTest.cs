using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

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
        string episodeTwoPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/equipment-names-oracle-episode-2.json.gz"));
        using var episodeTwoFile = File.OpenRead(episodeTwoPath);
        using var episodeTwoGzip = new GZipStream(episodeTwoFile, CompressionMode.Decompress);
        using JsonDocument episodeTwo = JsonDocument.Parse(episodeTwoGzip);
        JsonElement episodeTwoRoot = episodeTwo.RootElement;
        if (episodeTwoRoot.GetProperty("sourceSha256").GetString() !=
                "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e" ||
            episodeTwoRoot.GetProperty("resultsSha256").GetString() !=
                "49959daf18bc55b1c2ddb914f1c5230b24cb7e0f64ef1fb47f1e00608d490170" ||
            episodeTwoRoot.GetProperty("unidentifiedResultsSha256").GetString() !=
                "d60eb82ba7eb0f0338c650ad951c5520498537310829a11f6f0c7a2b34a7d0ec")
            throw new InvalidDataException("Episode Two equipment-name fixture identity changed.");
        using var episodeTwoHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        int episodeTwoCases = 0;
        foreach (var (kind, count) in new (byte Kind, int Count)[] { (6, 18), (7, 11), (8, 14), (9, 9), (10, 3), (11, 7) })
        for (byte subtype = 0; subtype < count; subtype++)
        foreach (byte flags in new byte[] { 1, 3, 5, 7 })
        {
            var item = new byte[22]; item[0] = kind; item[1] = subtype; item[9] = flags;
            byte[] text = Encoding.Latin1.GetBytes(EquipmentNameRecovery.ReadBaseName(games[1], item));
            BinaryPrimitives.WriteUInt16LittleEndian(length, (ushort)text.Length); episodeTwoHash.AppendData(length); episodeTwoHash.AppendData(text);
            episodeTwoCases++;
        }
        string episodeTwoActual = Convert.ToHexStringLower(episodeTwoHash.GetHashAndReset());
        if (episodeTwoActual != episodeTwoRoot.GetProperty("resultsSha256").GetString())
            throw new InvalidOperationException($"Episode Two equipment names differ from native formatter: {episodeTwoActual}.");
        foreach (JsonElement row in episodeTwoRoot.GetProperty("names").EnumerateArray())
        {
            var item = new byte[22]; item[0] = row.GetProperty("kind").GetByte(); item[1] = row.GetProperty("subtype").GetByte();
            item[9] = row.GetProperty("flags").GetByte();
            if (EquipmentNameRecovery.ReadBaseName(games[1], item) != row.GetProperty("text").GetString())
                throw new InvalidDataException("Episode Two known equipment name differs from native.");
        }
        foreach (JsonElement row in episodeTwoRoot.GetProperty("unidentifiedNames").EnumerateArray())
        {
            var item = new byte[22]; item[0] = row.GetProperty("kind").GetByte(); item[1] = row.GetProperty("subtype").GetByte();
            item[9] = row.GetProperty("flags").GetByte();
            if (EquipmentNameRecovery.ReadBaseName(games[1], item) != row.GetProperty("text").GetString())
                throw new InvalidDataException("Episode Two unidentified equipment name differs from native.");
        }
        Console.WriteLine($"PASS equipment names: episode-one all {cases} known and 248 unidentified combinations, plus episode-two all {episodeTwoCases} known and 248 unidentified combinations, match native naming and formatting.");
    }
}
