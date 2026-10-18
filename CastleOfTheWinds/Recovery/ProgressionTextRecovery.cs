using System.Globalization;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class ProgressionTextRecovery
{
    internal static string ReadLifeDrainLevelLoss(NeImage image, ushort level)
    {
        string template = OriginalTextRecovery.Read(image, 0x2f);
        if (template != "You are drained to level %d!") throw new InvalidDataException("Unsupported original life-drain level message.");
        return template.Replace("%d", unchecked((short)level).ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    public static string Read(NeImage image, ExperienceRequest request)
    {
        return request.Kind switch
        {
            ExperienceCall.LevelMessage => Format(0x19, "Welcome to Level %d", "%d", unchecked((short)request.Value).ToString(CultureInfo.InvariantCulture)),
            ExperienceCall.LearnMessage => Format(0x2a, "You learn the spell of %i", "%i", OriginalTextRecovery.Read(image, request.Value)),
            _ => throw new ArgumentException("Expected a progression text request.", nameof(request))
        };
        string Format(ushort id, string expected, string token, string value)
        {
            string template = OriginalTextRecovery.Read(image, id);
            if (template != expected) throw new InvalidDataException("Unsupported original progression template.");
            return template.Replace(token, value, StringComparison.Ordinal);
        }
    }
}
