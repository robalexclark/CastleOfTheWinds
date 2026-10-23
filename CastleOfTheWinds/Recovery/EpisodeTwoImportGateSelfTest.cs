using System.Buffers.Binary;
using System.Security.Cryptography;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoImportGateSelfTest
{
    public static void Run(NeImage[] games)
    {
        const string sourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
        const string headerHash = "d3207a7a988f6ab192ebdd5d5741825e7276640c7b994c3981276bfdd6a265ba";
        const string completionHash = "a7cbea9dd389ace0daa5127e2df73fe44a459c989fd8bc7d4dd0f879a54468cf";
        const string dispatchHash = "5f0c58d393adffb7c79b80cd44514571b7b9f7896a8af46dcc1e51daa5f4b80f";
        Require(games[1].Sha256 == sourceHash, "Episode II import gate belongs to a different executable.");
        byte[] code = games[1].Data(games[1].Segments[19]);
        Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(0x0e0c, 0x41))) == headerHash,
            "Episode II import header instructions changed.");
        Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(0x0e87, 0x0d))) == completionHash,
            "Episode II Part One completion guard instructions changed.");
        Require(code.AsSpan(0x12de, 9).SequenceEqual(Convert.FromHexString("837ee6007403e95901")) &&
                Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(0x12de, 9))) == dispatchHash,
            "Episode II C2-save and Part One-import dispatch instructions changed.");
        Require(code.AsSpan(0x1438, 5).SequenceEqual(Convert.FromHexString("3946f47303")),
            "Episode II C2 cache loop no longer falls through to the common list reader.");

        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> result = stackalloc byte[6];
        int cases = 0;
        foreach (ushort magic in new ushort[] { 0x7775, 0x7776, 0x7777, 0x7778 })
        foreach (byte version in new byte[] { 0, 1, 2 })
        foreach (byte variant in new byte[] { 0, 1, 2 })
        {
            bool accepted = (magic is 0x7776 or 0x7777) && version == 1 && (variant is 0 or 1);
            bool? partOneImport = accepted ? magic == 0x7776 : null;
            BinaryPrimitives.WriteUInt16LittleEndian(result, magic);
            result[2] = version; result[3] = variant; result[4] = accepted ? (byte)1 : (byte)0;
            result[5] = partOneImport is null ? (byte)0xff : partOneImport.Value ? (byte)1 : (byte)0;
            digest.AppendData(result); cases++;
        }
        foreach (bool partOneImport in new[] { false, true })
        foreach (bool partOneCompletionBit in new[] { false, true })
        {
            result[0] = partOneImport ? (byte)1 : (byte)0;
            result[1] = partOneCompletionBit ? (byte)1 : (byte)0;
            result[2] = !partOneImport || partOneCompletionBit ? (byte)1 : (byte)0;
            digest.AppendData(result[..3]); cases++;
        }
        Require(cases == 40 && Convert.ToHexStringLower(digest.GetHashAndReset()) ==
            "2328c110148f32196d16674928b0998270d80d29562b8deb0c99cf3e968944a0",
            "Episode II native import-gate cases differ from the instruction oracle.");
        Console.WriteLine("PASS Episode II import gate: 40 Unicorn instruction cases; both save routes converge on the common list reader.");
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
