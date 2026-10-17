using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class OpeningMapSelfTest
{
    public static void Run(NeImage[] games)
    {
        var map = OpeningMapRecovery.Read(games[0]);
        Require(map.Width == 27 && map.Height == 28 && map.Start == new MapPosition(13, 17), "Opening map metadata changed.");
        Require(map.BaseTerrain.Count == map.Width * map.Height && map.FixedObjects.Count == 13, "Opening map inventory changed.");
        Require(Hash(map.BaseTerrain.ToArray()) == "9789a217abeffe240ae3ae5959e845c5d0d2704339b5bd51f917bd6127f179b6", "Opening terrain differs from original copy-loop output.");
        byte[] scene = games[0].Data(games[0].Segments[24]);
        Require(Hash(scene.AsSpan(0x17, 30)) == "2abccf07826eeefb4f9b7cb098b592fb9af4733afba3b6e4043e4cdc26c735ea", "Opening map copy instructions changed.");
        byte[] metadata = games[0].Data(games[0].Segments[10]);
        Require(Hash(metadata.AsSpan(0x63, 36)) == "596ede95f3a5b07fa49a94a21c08879703985a8bf76c9c4ae38565a3116973bd", "Opening level metadata changed.");
        List<byte> objects = [];
        foreach (var obj in map.FixedObjects)
        {
            Require(obj.Position.X >= 0 && obj.Position.X < map.Width && obj.Position.Y >= 0 && obj.Position.Y < map.Height, "Fixed object is outside map.");
            objects.Add((byte)obj.Position.Y);
            objects.Add((byte)obj.Position.X);
            objects.AddRange(obj.TileBytes);
            objects.AddRange(obj.ObjectBytes);
        }
        Require(Hash(objects.ToArray()) == "30fcb0fcd710eed92ea9f50da3766eecc36fe24ac3caffb7cb433ec2c201fbba", "Fixed object records changed.");
        try { OpeningMapRecovery.Read(games[1]); }
        catch (InvalidDataException)
        {
            Console.WriteLine("PASS recovered opening map: 27x28 terrain matches original copy loop, 13 fixed records preserved, episode identity enforced.");
            return;
        }
        throw new InvalidOperationException("Opening-map offsets were applied to the wrong executable.");
    }
    static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
