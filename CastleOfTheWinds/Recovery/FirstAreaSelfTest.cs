using System.Security.Cryptography;

namespace CastleOfTheWinds.Recovery;

public static class FirstAreaSelfTest
{
    public static void Run(NeImage[] games)
    {
        var area = FirstAreaRecovery.Read(games[0]);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData(area.Map);
        foreach (var obj in area.Objects) { hash.AppendData(new[] { obj.Index }); hash.AppendData(obj.State.ToArray()); }
        hash.AppendData(area.Metadata);
        if (Convert.ToHexStringLower(hash.GetHashAndReset()) != "d51332c83c610e7d8f4655ec3905f9a28b081c29eb78446f7de5009b75b5dcb0" ||
            area.Width != 48 || area.Height != 40 || area.Start.X != 10 || area.Start.Y != 39)
            throw new InvalidDataException("First fixed area differs from native constructor map, objects or metadata.");
        if (area.Objects.Any(obj => obj.Position.X < 0 || obj.Position.Y < 0 || obj.Position.X >= area.Width || obj.Position.Y >= area.Height))
            throw new InvalidDataException("First-area object lies outside its bounds.");
        var graphics = SceneGraphicsRecovery.ReadFirstArea(games[0]);
        using var drawing = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); var encoded = new byte[11];
        foreach (var draw in graphics.Operations)
        {
            encoded[0] = draw.Kind; System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(encoded.AsSpan(1), draw.ResourceId);
            System.Buffers.Binary.BinaryPrimitives.WriteInt16LittleEndian(encoded.AsSpan(3), draw.X); System.Buffers.Binary.BinaryPrimitives.WriteInt16LittleEndian(encoded.AsSpan(5), draw.Y);
            System.Buffers.Binary.BinaryPrimitives.WriteInt16LittleEndian(encoded.AsSpan(7), draw.Width); System.Buffers.Binary.BinaryPrimitives.WriteInt16LittleEndian(encoded.AsSpan(9), draw.Height); drawing.AppendData(encoded);
        }
        if (graphics.Operations.Count != 2019 || Convert.ToHexStringLower(drawing.GetHashAndReset()) != "b301d8d6ff326c8ae27ca2b49f6fec048cafcf205e2c95490f23300e23d95c78")
            throw new InvalidDataException("First-area drawing differs from native tile/resource/anchor decisions.");
        Console.WriteLine("PASS episode-one first fixed area: complete native 64-stride map, eight allocated object records and level metadata match; transitions/story remain separate.");
    }
}
