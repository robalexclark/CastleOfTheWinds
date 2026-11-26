using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class AttributeEffectSelfTest
{
    public static void Run(NeImage[] games)
    {
        var code = games[0].Data(games[0].Segments[16]);
        (int Start, int End, string Hash)[] ranges = [
            (0x119d, 0x144f, "e89370ada59e896642ad696e68ce316ccf0629a2f26e6acf2b12e89d77867139"),
            (0x15a0, 0x175e, "a729f9c3f004a871e604da841a0119e9a83bfe77d948b7b7682837bba9317bf8"),
            (0x175e, 0x17da, "788a39be2a0024635610c2b0dd5ff44fc039197894f2a3c5f9395f2081e9b72d")];
        foreach (var range in ranges)
            Require(Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(range.Start, range.End - range.Start))) == range.Hash, "Attribute source changed.");
        uint seed = 0x12345678;
        int Rand(int n) { seed = unchecked(1664525 * seed + 1013904223); return (int)((seed >> 8) % n); }
        short Word() => unchecked((short)Rand(65536));
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> output = stackalloc byte[25];
        short[] deltas = [-32768, -256, -128, -1, 0, 1, 127, 256, 32767];
        for (int attribute = 0; attribute < 4; attribute++)
        for (ushort flags = 0; flags < 16; flags++)
        foreach (short delta in deltas)
        for (int sample = 0; sample < 16; sample++)
        {
            var components = new AttributeComponents(unchecked((sbyte)Rand(256)), unchecked((sbyte)Rand(256)), unchecked((sbyte)Rand(256)), unchecked((sbyte)Rand(256)), (byte)Rand(101));
            var derived = new DerivedAttributeState(Word(), Word(), Word(), Word(), Word(), Word(), Word(), Word());
            var result = AttributeEffectRules.Change(attribute, components, derived, flags, delta);
            var c = result.Components; var d = result.Derived;
            output[0] = unchecked((byte)c.Base); output[1] = unchecked((byte)c.Modifier4);
            output[2] = unchecked((byte)c.Modifier2); output[3] = unchecked((byte)c.Modifier8); output[4] = c.Effective;
            short[] words = [d.Health, d.MaxHealth, d.Mana, d.MaxMana, d.LevelWord, d.Defense, d.Word4d10, d.Word4d12];
            for (int i = 0; i < words.Length; i++) BinaryPrimitives.WriteInt16LittleEndian(output[(5 + i * 2)..], words[i]);
            output[21] = result.DeathRequests; output[22] = (byte)result.StatusRefreshes.Length;
            result.StatusRefreshes.CopyTo(output[23..]);
            hash.AppendData(output[..(23 + result.StatusRefreshes.Length)]);
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "bacf305a6ca2675cc1b5527802d48c4abf43dbd5de369827675d5286c3705fd5", "Attribute components/derived stats differ from native execution.");
        foreach (int invalid in new[] { -1, 4 })
        {
            bool rejected = false;
            try { AttributeEffectRules.Change(invalid, default, default, 0, 0); } catch (ArgumentOutOfRangeException) { rejected = true; }
            Require(rejected, "Invalid attribute accepted.");
        }
        foreach (var (cached, expected) in new (byte, short)[] { (101,-18), (127,-24), (128,32), (255,0) })
        {
            var changed = AttributeEffectRules.Change(0, new(0, 0, 0, 0, cached), default, 0, 0);
            Require(changed.Components.Effective == 0 && changed.Derived.Word4d12 == expected,
                "Native15a0 signed cached effective byte was rejected or interpreted unsigned.");
        }
        Console.WriteLine("PASS episode-one attributes: 9,216 component/derived-stat cases match original instructions (inventory absent).");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
