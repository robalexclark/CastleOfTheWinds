using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class PositionSelfTest
{
    public static void Run(NeImage[] games)
    {
        var code = games[0].Data(games[0].Segments[8]);
        Require(Hash(code.AsSpan(0x453, 0x55f - 0x453)) == "bed532fb942cb85572c2ad0ef757d63b744e8478c74b48d507186065eb5b7a5d", "Position source changed.");
        Require(Hash(code.AsSpan(0x56c, 0x77f - 0x56c)) == "f6883b7e6547480d7a133806ab48095ff13cde6390312801dfcaf639f95171a4", "Region source changed.");
        // Actual0ba6 ->0444 retains host edges, including stale edges, before conditional recentering.
        foreach (var host in new[] {
            (Width:27,Height:28,Left:0,Top:0,Right:27,Bottom:28,Cx:0,Cy:0,ExpectedX:0,ExpectedY:0,Changed:false),
            (Width:6,Height:12,Left:0,Top:0,Right:27,Bottom:28,Cx:3,Cy:6,ExpectedX:0,ExpectedY:0,Changed:false),
            (Width:6,Height:12,Left:0,Top:0,Right:6,Bottom:12,Cx:3,Cy:6,ExpectedX:10,ExpectedY:11,Changed:true),
            (Width:6,Height:12,Left:10,Top:11,Right:16,Bottom:23,Cx:3,Cy:6,ExpectedX:10,ExpectedY:11,Changed:false) })
        {
            var retained = PositionRules.Commit(new(13,17),new(13,17),48,40,
                new((short)host.Left,(short)host.Top,(short)host.Width,(short)host.Height,0,0,(short)host.Cx,(short)host.Cy),
                new byte[40*64],0,1,allowInheritedView:true,currentRight:(ushort)host.Right,currentBottom:(ushort)host.Bottom);
            Require(retained.View.Left == host.ExpectedX && retained.View.Top == host.ExpectedY &&
                retained.RightRecomputed == host.Changed && retained.BottomRecomputed == host.Changed,
                "Native application-load retained host geometry differs from0444.");
        }
        uint seed = 0x12345678;
        int Rand(int n) { seed = unchecked(1664525 * seed + 1013904223); return (int)((seed >> 8) % n); }
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> output = stackalloc byte[13];
        int calls = 0;
        for (int test = 0; test < 12000; test++)
        {
            short width = (short)(1 + Rand(64)), height = (short)(1 + Rand(64));
            short ox = (short)Rand(width), oy = (short)Rand(height), x = (short)Rand(width), y = (short)Rand(height);
            short sx = (short)(1 + Rand(width)), sy = (short)(1 + Rand(height));
            short left = (short)Rand(width - sx + 1), top = (short)Rand(height - sy + 1);
            short mx = (short)Rand(sx / 2 + 1), my = (short)Rand(sy / 2 + 1), cx = (short)Rand(sx + 1), cy = (short)Rand(sy + 1);
            ushort option = (ushort)Rand(2), force = (ushort)Rand(2);
            int pattern = Rand(4);
            byte[] flags = new byte[height * 64];
            for (int row = 0; row < height; row++)
            for (int col = 0; col < width; col++)
                flags[row * 64 + col] = pattern == 1 || (pattern == 2 && col % 5 != 0 && row % 5 != 0) || (pattern == 3 && Rand(2) != 0) ? (byte)32 : (byte)0;
            var result = PositionRules.Commit(new(ox, oy), new(x, y), width, height, new(left, top, sx, sy, mx, my, cx, cy), flags, option, force);
            output[0] = (byte)result.Current.Y; output[1] = (byte)result.Current.X;
            output[2] = (byte)result.Previous.Y; output[3] = (byte)result.Previous.X;
            BinaryPrimitives.WriteUInt16LittleEndian(output[4..], (ushort)result.View.Left);
            BinaryPrimitives.WriteUInt16LittleEndian(output[6..], (ushort)result.View.Top);
            BinaryPrimitives.WriteUInt16LittleEndian(output[8..], (ushort)(result.View.Left + sx));
            BinaryPrimitives.WriteUInt16LittleEndian(output[10..], (ushort)(result.View.Top + sy));
            output[12] = (byte)result.Scroll.Count;
            hash.AppendData(output);
            foreach (var scroll in result.Scroll)
            {
                BinaryPrimitives.WriteUInt16LittleEndian(output, scroll.Bar);
                BinaryPrimitives.WriteUInt16LittleEndian(output[2..], scroll.Position);
                hash.AppendData(output[..4]);
                calls++;
            }
        }
        Require(calls == 14780 && Convert.ToHexStringLower(hash.GetHashAndReset()) == "aa738a45c6194a4c040214789bff9eaa6c07ffe9eda7f73dcdad2c0ab9980966", "Position/view differs from native execution.");
        int rejected = 0;
        Action[] invalid = [
            () => PositionRules.Commit(new(0, 0), new(1, 0), 1, 1, new(0, 0, 1, 1, 0, 0, 0, 0), new byte[64], 0, 0),
            () => PositionRules.Commit(new(0, 0), new(0, 0), 1, 1, new(0, 0, 2, 1, 0, 0, 0, 0), new byte[64], 0, 0),
            () => PositionRules.Commit(new(0, 0), new(0, 0), 1, 1, new(0, 0, 1, 1, 0, 0, 0, 0), new byte[1], 0, 0),
            () => PositionRules.Commit(new(0, 0), new(0, 0), 1, 1, new(0, 0, 65, 1, 0, 0, 0, 0), new byte[64], 0, 0, allowInheritedView: true),
            () => PositionRules.Commit(new(0, 0), new(0, 0), 1, 1, new(64, 0, 1, 1, 0, 0, 0, 0), new byte[64], 0, 0, allowInheritedView: true)];
        foreach (var action in invalid) { try { action(); } catch (ArgumentException) { rejected++; } }
        Require(rejected == invalid.Length, "Invalid position/view input accepted.");
        var clippedView = PositionRules.Commit(new(28, 5), new(28, 5), 48, 40,
            new(0, 16, 27, 28, 0, 0, 0, 0), new byte[40 * 64], 0, 1, allowInheritedView: true);
        Require(clippedView.View.Top == 5, "Out-of-map client viewport did not recenter within native scroll extent.");
        var inherited = new MapView(0, 36, 27, 28, 0, 0, 0, 0);
        Require(PositionRules.Commit(new(24, 39), new(24, 39), 48, 40, inherited, new byte[40 * 64], 0, 1,
            allowInheritedView: true).View.Top == 36, "Entry pre-clamped the inherited native viewport.");
        var recentered = PositionRules.Commit(new(29, 3), new(29, 3), 48, 40, inherited, new byte[40 * 64], 0, 1,
            allowInheritedView: true);
        Require(recentered.View.Left == 21 && recentered.View.Top == 3, "Entry recentering used an expanded extent instead of the destination dimensions.");
        Console.WriteLine("PASS episode-one position/view: 12,000 native cases and 14,780 scroll requests match; invalid inputs rejected.");
    }
    static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
