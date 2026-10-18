using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class AttackClassificationSelfTest
{
    public static void Run(NeImage[] games)
    {
        var code = games[0].Data(games[0].Segments[18]);
        Require(Hash(code.AsSpan(0x2771, 0x27d4 - 0x2771)) == "c6fffca6248c6b16dec3cdd93aacb46a14812e98bd2d311db03b9a673dea566c", "Attack classifier source changed.");
        Require(Hash(code.AsSpan(0x271f, 0x2758 - 0x271f)) == "cb6b2fb25549980c855086ef19be49536a4df321aeea892395f6fce2e7f9466a", "Immunity helper source changed.");
        Require(Hash(code.AsSpan(0x225b, 0x2297 - 0x225b)) == "664532340ffa87cb09796693dd023e17d38f5d06ff351127c89e562f55da9e5c", "Attack routing source changed.");
        short[] mapping = CombatDataRecovery.ReadResistanceMapping(games[0]);
        byte[] mappingBytes = new byte[74];
        for (int i = 0; i < mapping.Length; i++) BinaryPrimitives.WriteInt16LittleEndian(mappingBytes.AsSpan(i * 2), mapping[i]);
        Require(Hash(mappingBytes) == "123e6168cdaddb72c7eeb8f76e84db9ded29a169ca675fe665ecd345f49e8a04", "Attack mapping differs from source.");
        using var ordinary = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> output = stackalloc byte[3];
        for (int type = 0; type < 65536; type++)
        {
            output[0] = AttackClassificationRules.UsesOrdinaryDamage((ushort)type) ? (byte)1 : (byte)0;
            ordinary.AppendData(output[..1]);
        }
        Require(Convert.ToHexStringLower(ordinary.GetHashAndReset()) == "1a2bc9b529e183c1244eb39ab50cbc299efc6290c1ae0551a5f229c859264090", "Ordinary classifier differs from native switch.");
        using var immunity = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        for (int type = 0; type < 37; type++)
        for (int value = short.MinValue; value <= short.MaxValue; value++)
        {
            short? resistance = mapping[type] == -1 ? null : (short)value;
            output[0] = AttackClassificationRules.IsImmune((ushort)type, resistance) ? (byte)1 : (byte)0;
            immunity.AppendData(output[..1]);
        }
        Require(Convert.ToHexStringLower(immunity.GetHashAndReset()) == "49ad75c867cd55c4d871b18958fbf68c0df7cdaeab3080b995dbc2b5d0a950a3", "Immunity differs from original helper.");
        using var routing = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        short[] resistances = new short[11];
        for (int type = 0; type < 37; type++)
        foreach (int bit in new[] { 0, 1 })
        for (int flags = 0; flags < 256; flags++)
        foreach (short value in new short[] { short.MinValue, -1, 0, 1, short.MaxValue })
        {
            Array.Fill(resistances, value);
            var result = AttackClassificationRules.Classify((byte)flags, (byte)(type * 2 + bit), mapping, resistances);
            Require(result.Resistance == (mapping[type] == -1 ? null : (short?)value), "Mapped resistance lost.");
            output[0] = (byte)result.Route;
            BinaryPrimitives.WriteUInt16LittleEndian(output[1..], result.Message ?? 0);
            routing.AppendData(output);
        }
        Require(Convert.ToHexStringLower(routing.GetHashAndReset()) == "28c6de75f8adc62b8dbe6b94c3f5eea477a985c0cecb492b0cae8c39458c80f8", "Attack routing differs from native dispatch.");
        Reject(() => AttackClassificationRules.Classify(0, 74, mapping, resistances));
        Reject(() => AttackClassificationRules.Classify(0, 0, new short[36], resistances));
        short[] malformed = (short[])mapping.Clone(); malformed[0] = 11;
        Reject(() => AttackClassificationRules.Classify(0, 0, malformed, resistances));
        bool wrongEpisode = false;
        try { CombatDataRecovery.ReadResistanceMapping(games[1]); } catch (InvalidDataException) { wrongEpisode = true; }
        Require(wrongEpisode, "Episode-two combat mapping silently accepted.");
        Console.WriteLine("PASS episode-one attack classification: 65,536 classifier, 2,424,832 immunity and 94,720 routing cases match original instructions and mapping.");
    }
    static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    static void Reject(Action action)
    {
        try { action(); } catch (ArgumentException) { return; }
        throw new InvalidOperationException("Invalid attack classification input accepted.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
