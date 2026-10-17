namespace CastleOfTheWinds.Game;

public static class TerrainRules
{
    // The original predicate combines immutable definition flags with dynamic tile/object state.
    public static bool CanEnter(int episode, byte tileType, byte definitionFlags, byte dynamicAppearance, byte objectIndex)
    {
        if (episode is not (1 or 2)) throw new ArgumentOutOfRangeException(nameof(episode));
        int appearance = definitionFlags & 0x3f;
        if (appearance == 0x30) appearance = dynamicAppearance;
        if (appearance != 0 && tileType >= 103 && tileType <= (episode == 1 ? 118 : 128) && objectIndex != 0) return true;
        return (definitionFlags & 0x80) != 0;
    }
}
