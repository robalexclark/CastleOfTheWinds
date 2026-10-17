namespace CastleOfTheWinds.Recovery;

public static class OpeningMessageRecovery
{
    public static IReadOnlyDictionary<ushort, string> Read(NeImage image)
    {
        var scene = OpeningSceneRecovery.Read(image);
        var messages = new Dictionary<ushort, string>();
        foreach (var obj in scene.Objects.Where(obj => obj.State[5] >> 2 == 8))
        {
            ushort id = (ushort)(obj.State[6] | obj.State[7] << 8);
            messages[id] = OriginalTextRecovery.Read(image, id);
        }
        return messages;
    }
}
