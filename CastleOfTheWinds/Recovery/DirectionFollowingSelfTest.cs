using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class DirectionFollowingSelfTest
{
    public static void Run(NeImage[] games)
    {
        var templates = EntityDataRecovery.ReadTemplates(games[0]);
        MapPosition[] vectors = [new(0, -1), new(1, -1), new(1, 0), new(1, 1), new(0, 1), new(-1, 1), new(-1, 0), new(-1, -1)];
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (byte species in new byte[] { 7, 6, 51 })
        for (byte heading = 0; heading < 8; heading++)
        for (int mask = 0; mask < 256; mask++)
        {
            var queries = new List<byte>();
            bool CanEnter(MapPosition p)
            {
                queries.Add((byte)p.X); queries.Add((byte)p.Y);
                int direction = Array.FindIndex(vectors, v => v.X == p.X - 20 && v.Y == p.Y - 20);
                if (direction < 0) throw new InvalidDataException("Direction candidate is not adjacent.");
                return (mask & (1 << direction)) != 0;
            }
            var chosen = EntityMovementRules.FollowDirection(new(20, 20), heading, CanEnter); var raw = templates[species];
            var header = new byte[6]; header[0] = chosen is null ? (byte)255 : heading;
            uint clock = 0x12345678u + (chosen is null ? ActionCostRules.ScaleEntity(50, raw[7], raw[6]) : 0u);
            BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(1), clock); header[5] = (byte)(queries.Count / 2);
            digest.AppendData(header); digest.AppendData(queries.ToArray()); digest.AppendData(new byte[] { (byte)(chosen?.X ?? 255), (byte)(chosen?.Y ?? 255) });
        }
        string actual = Convert.ToHexStringLower(digest.GetHashAndReset());
        if (actual != "3745fc5d0abbb008a0c108126a4aea25a43b9c989812daba295f854bb7a8c804") throw new InvalidDataException($"Direction following differs from native17c6: {actual}.");
        Console.WriteLine("PASS direction following: 6,144 native candidate-order, chosen-step and blocked-delay cases across three creatures/all headings/admission masks.");
    }
}
