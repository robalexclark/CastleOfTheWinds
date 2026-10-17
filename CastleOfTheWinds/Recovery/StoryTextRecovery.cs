using System.Text;

namespace CastleOfTheWinds.Recovery;

public static class StoryTextRecovery
{
    // Episode I 1088:203c mutates resource text: unwrap lines, keep paragraph breaks, expand the sex-dependent word.
    public static string Read(NeImage image, ushort id, bool female)
    {
        if (image.Sha256 != "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0") throw new InvalidDataException("Story text requires the supplied episode-one executable.");
        var resource = image.Resources.SingleOrDefault(resource => resource.Type == "custom-260" && resource.Name == id.ToString(System.Globalization.CultureInfo.InvariantCulture))
            ?? throw new ArgumentOutOfRangeException(nameof(id));
        byte[] source = image.Data(resource), buffer = new byte[source.Length + 32]; source.CopyTo(buffer, 0);
        if (buffer[0] == '#')
        {
            byte[] gender = Encoding.Latin1.GetBytes(OriginalTextRecovery.Read(image, female ? (ushort)0x3e0 : (ushort)0x3df) + "\0");
            int read = 1, write = 0, steps = 0;
            while (read < buffer.Length && buffer[read] is not (0 or 35))
            {
                if (++steps > 65536 || read + 3 >= buffer.Length || write + gender.Length >= buffer.Length) throw new InvalidDataException("Unbounded original story text.");
                if (buffer[read] == 13)
                {
                    read += 2;
                    if (buffer[read] == 13) { buffer[write++] = buffer[read++]; buffer[write++] = buffer[read++]; }
                    else buffer[write++] = 32;
                }
                else if (buffer[read] == 37) { read += 2; gender.CopyTo(buffer, write); write += gender.Length - 1; }
                else buffer[write++] = buffer[read++];
            }
            buffer[write] = 0;
        }
        int length = buffer.AsSpan().IndexOf((byte)0);
        return Encoding.Latin1.GetString(buffer, 0, length);
    }
}
