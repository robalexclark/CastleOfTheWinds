using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace CastleOfTheWinds.Recovery;

public static class StoryTextSelfTest
{
    public static void Run(NeImage[] games)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); var count = new byte[2]; int cases = 0;
        foreach (var resource in games[0].Resources.Where(resource => resource.Type == "custom-260"))
        foreach (bool female in new[] { false, true })
        {
            byte[] text = Encoding.Latin1.GetBytes(StoryTextRecovery.Read(games[0], ushort.Parse(resource.Name, System.Globalization.CultureInfo.InvariantCulture), female));
            BinaryPrimitives.WriteUInt16LittleEndian(count, (ushort)text.Length); hash.AppendData(count); hash.AppendData(text); cases++;
        }
        if (cases != 30 || Convert.ToHexStringLower(hash.GetHashAndReset()) != "af257f58dcdc28d625b968762208eec3cfc4bb25474464c28970efd9b31d132b")
            throw new InvalidDataException("Story text line/paragraph/gender processing differs from native execution.");
        Console.WriteLine("PASS episode-one story text: all15 original pages and both sexes match native in-place formatting.");
    }
}
