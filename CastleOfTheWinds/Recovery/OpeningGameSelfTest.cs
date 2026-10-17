using System.Security.Cryptography;

namespace CastleOfTheWinds.Recovery;

public static class OpeningGameSelfTest
{
    public static void Run(NeImage[] games)
    {
        var game = OpeningGameRecovery.Create(games[0], new byte[] { 45, 45, 45, 45 });
        Require(game.Width == 27 && game.Height == 28 && Convert.ToHexStringLower(game.Player.Data.AsSpan(0x4d1c, 4)) == "110d0000", "Opening world dimensions/positions differ from native loader.");
        Require(Convert.ToHexStringLower(SHA256.HashData(game.Player.Data.AsSpan(0xce2, game.Height * 64 * 3))) == "e4689353e9289eab47b0b275c300c2daee7f4167a69253ca37edc07e9ae9b625", "Opening world map differs from complete native level loader.");
        string[] objects = ["0000000000180000", "00000000002cc702", "00000000000c0000", "00000000002c7302", "0000000000100000", "00000000002c7402", "0000000000040000", "00000000002c4e02", "0000000000140000", "00000000002c0904", "0000000000206c03", "0000000000206c03", "00000000001c0000"];
        Require(game.MapObjects.Count == 13, "Opening world object count differs.");
        for (int i = 0; i < objects.Length; i++) Require(Convert.ToHexStringLower(game.MapObjects[(byte)(i + 1)]) == objects[i], "Opening world object differs from native loader.");
        Require(game.Player.StatusRefreshes.SequenceEqual(new byte[] { 1, 0, 2, 2, 2, 2, 2, 4 }), "Opening world status order differs from native loader.");
        Console.WriteLine("PASS episode-one opening world: complete native level-loader map, all 13 objects, positions and status order.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
