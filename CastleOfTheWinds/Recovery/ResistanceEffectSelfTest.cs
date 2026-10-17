using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class ResistanceEffectSelfTest
{
    public static void Run(NeImage[] games)
    {
        var code = games[0].Data(games[0].Segments[16]);
        Require(Hash(code.AsSpan(0x147a, 0x1576 - 0x147a)) == "db11c5a8f7b24de8a9e980c23cc422539a9acd4f1f66ece2b99e9710c88dcdb6", "Resistance update source changed.");
        Require(Hash(code.AsSpan(0x71a, 0x10f4 - 0x71a)) == "ec24c5b155bf4eca92d872cc75074f4686b8351175975ac41c448981e4031a55", "Resistance effect dispatcher source changed.");
        ushort[] messages = CombatDataRecovery.ReadResistanceMessages(games[0]);
        byte[] messageBytes = new byte[30];
        for (int i = 0; i < messages.Length; i++) BinaryPrimitives.WriteUInt16LittleEndian(messageBytes.AsSpan(i * 2), messages[i]);
        Require(Hash(messageBytes) == "56cda85b1c4dc1f83e9a7e762da5af7439209b034a74f406124770f59fb06dc5", "Resistance message data changed.");
        short[] edges = [short.MinValue, -32767, -1, 0, 1, 2, 32766, short.MaxValue];
        Span<byte> output = stackalloc byte[56];
        using var direct = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        for (ushort index = 0; index < 22; index++)
        foreach (short current in edges)
        foreach (short delta in edges)
        foreach (ushort mode in new ushort[] { 0, 1 })
        {
            var result = ResistanceEffectRules.Change(index, current, delta, mode, messages);
            BinaryPrimitives.WriteInt16LittleEndian(output, result.Value);
            WriteNotice(output[2..], result.Notice);
            direct.AppendData(output[..13]);
        }
        Require(Convert.ToHexStringLower(direct.GetHashAndReset()) == "7040b8e3e30cd8827e7cc996f9e17aaee47d53d5d59d1390409815abde96cb9a", "Resistance arithmetic/messages differ from native helper.");
        using var dispatch = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        ushort[] types = Enumerable.Range(35, 11).Select(i => (ushort)i).Concat(new ushort[] { 61, 62, 63, 70, 71, 72, 73, 101 }).ToArray();
        short[] values = new short[22];
        foreach (ushort type in types)
        foreach (short current in edges)
        foreach (ushort parameter in new ushort[] { 0, 1, 32767, 32768, 65535 })
        foreach (ushort reverse in new ushort[] { 0, 1, 65535 })
        foreach (ushort mode in new ushort[] { 0, 1 })
        {
            Array.Fill(values, current);
            var result = ResistanceEffectRules.Apply(type, parameter, reverse, mode, values, messages);
            for (int i = 0; i < values.Length; i++) BinaryPrimitives.WriteInt16LittleEndian(output[(i * 2)..], values[i]);
            WriteNotice(output[44..], result.Notice);
            output[55] = result.InvalidateMap ? (byte)1 : (byte)0;
            dispatch.AppendData(output);
        }
        Require(Convert.ToHexStringLower(dispatch.GetHashAndReset()) == "c9b75eb184edea4e523d8b3e45d539aa34e36f4189c35e35a650cb3761b8831e", "Resistance dispatch/reversal differs from original instructions.");
        Array.Fill(values, (short)123);
        Reject(() => ResistanceEffectRules.Apply(35, 1, 0, 0, values, new ushort[14]));
        Require(values.All(value => value == 123), "Invalid message data partially changed resistance state.");
        bool unsupported = false;
        try { ResistanceEffectRules.Apply(32, 1, 0, 0, values, messages); } catch (NotSupportedException) { unsupported = true; }
        Require(unsupported && values.All(value => value == 123), "Unsupported effect was silently applied.");
        bool wrongEpisode = false;
        try { CombatDataRecovery.ReadResistanceMessages(games[1]); } catch (InvalidDataException) { wrongEpisode = true; }
        Require(wrongEpisode, "Episode-two resistance messages silently accepted.");
        Console.WriteLine("PASS episode-one resistance effects: 2,816 helper and 4,560 dispatcher/reversal cases match native state and message traces.");
    }
    static void WriteNotice(Span<byte> output, ResistanceNotice notice)
    {
        output[0] = notice.Kind;
        BinaryPrimitives.WriteUInt16LittleEndian(output[1..], notice.Subject);
        BinaryPrimitives.WriteUInt16LittleEndian(output[3..], notice.State);
        BinaryPrimitives.WriteUInt16LittleEndian(output[5..], notice.Change);
        BinaryPrimitives.WriteUInt16LittleEndian(output[7..], notice.Message);
        BinaryPrimitives.WriteUInt16LittleEndian(output[9..], notice.Mode);
    }
    static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    static void Reject(Action action)
    {
        try { action(); } catch (ArgumentException) { return; }
        throw new InvalidOperationException("Invalid resistance input accepted.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
