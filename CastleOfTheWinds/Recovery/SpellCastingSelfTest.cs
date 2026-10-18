using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class SpellCastingSelfTest
{
    public static void Run(NeImage[] games)
    {
        var castCode = games[0].Data(games[0].Segments[21]); var effectCode = games[0].Data(games[0].Segments[16]);
        Require(Hash(castCode.AsSpan(0xf3, 0x173 - 0xf3)) == "9f8838843fe41a89eeb4d6540aa66d7d0766353646c3e03e4b2c13fd115f1152", "Starter mana code changed.");
        Require(Hash(effectCode.AsSpan(0xabe, 0xb2c - 0xabe)) == "7f1c38090deed62560829469decf5af810a781e482dd8eee533f80f27a4c38f8", "Minor healing code changed.");
        uint seed = 0x12345678;
        uint Rand() { seed = unchecked(1664525 * seed + 1013904223); return seed; }
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> output = stackalloc byte[10];
        for (int i = 0; i < 8192; i++)
        {
            short mana = unchecked((short)Rand()); bool proceed = Rand() % 2 == 0; uint random = Rand();
            if (i % 8 < 4) mana = new short[] { 0, 1, -1, -2 }[i % 8];
            var result = SpellCastingRules.DebitStarterMana(mana, proceed, ref random);
            output[0] = result.Accepted ? (byte)1 : (byte)0; output[1] = result.Prompted ? (byte)1 : (byte)0;
            output[2] = result.RefreshMana ? (byte)1 : (byte)0; output[3] = (byte)result.ConstitutionDrain;
            BinaryPrimitives.WriteInt16LittleEndian(output[4..], result.Mana); BinaryPrimitives.WriteUInt32LittleEndian(output[6..], random); digest.AppendData(output);
        }
        Require(Convert.ToHexStringLower(digest.GetHashAndReset()) == "d3eadfbb09ae1779302187e74535824b91c30596f93e62429cec36b7b0deaf06", "Starter mana/overdraw/RNG differs from native execution.");
        uint savedSeed = seed; seed = 0x6a09e667;
        for (int i = 0; i < 8192; i++)
        {
            short mana = unchecked((short)Rand()); bool proceed = Rand() % 2 == 0; uint random = Rand();
            if (i % 8 < 4) mana = new short[] { 0, 1, -32768, -1 }[i % 8];
            var result = SpellCastingRules.DebitMana(mana, unchecked((sbyte)i), proceed, ref random);
            output[0] = result.Accepted ? (byte)1 : (byte)0; output[1] = result.Prompted ? (byte)1 : (byte)0;
            output[2] = result.RefreshMana ? (byte)1 : (byte)0; output[3] = (byte)result.ConstitutionDrain;
            BinaryPrimitives.WriteInt16LittleEndian(output[4..], result.Mana); BinaryPrimitives.WriteUInt32LittleEndian(output[6..], random); digest.AppendData(output);
        }
        Require(Convert.ToHexStringLower(digest.GetHashAndReset()) == "d37e0edd831e0c0e1770e8a2896d63b4c17840ae9681ee56911a44785cffbfac", "Signed spell cost/overdraw/RNG differs from native execution.");
        seed = savedSeed;
        for (int i = 0; i < 8192; i++)
        {
            ushort health = (ushort)Rand(), maximum = (ushort)Rand();
            if (i % 8 < 4) health = new ushort[] { 0, 1, 32767, 65535 }[i % 8];
            BinaryPrimitives.WriteUInt16LittleEndian(output, SpellCastingRules.HealMinorWounds(health, maximum)); output[2] = 1; digest.AppendData(output[..3]);
        }
        Require(Convert.ToHexStringLower(digest.GetHashAndReset()) == "89a97f9c83d0440af7a38d4780f7450b8647ba70d99de8d494fee261a942d42e", "Minor healing differs from native execution.");
        Console.WriteLine("PASS episode-one starter casting arithmetic: 16,384 native mana/confirmation/overdraw/RNG cases across all signed-byte costs and 8,192 minor-healing cases.");
    }
    static string Hash(ReadOnlySpan<byte> data) => Convert.ToHexStringLower(SHA256.HashData(data));
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
