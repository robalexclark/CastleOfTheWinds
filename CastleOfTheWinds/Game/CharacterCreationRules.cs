namespace CastleOfTheWinds.Game;

public readonly record struct AttributeAdjustment(int Value, int AvailablePoints, int AppliedDelta);

public static class CharacterCreationRules
{
    public const int InitialAttribute = 45;
    public const int InitialAvailablePoints = 50;
    public const int MinimumAttribute = 20;
    public const int MaximumAttribute = 72;
    public const int MaximumAvailablePoints = 100;

    // CASTLE1 segment 7:0x1ac6 and CASTLE2 segment 4:0x1af0; see evidence/ghidra/allocation-oracle*.json.
    public static AttributeAdjustment AdjustAttribute(int value, int availablePoints, int requestedDelta)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(value, MinimumAttribute);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value, MaximumAttribute);
        ArgumentOutOfRangeException.ThrowIfNegative(availablePoints);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(availablePoints, MaximumAvailablePoints);
        int delta = Math.Clamp(requestedDelta,
            Math.Max(MinimumAttribute - value, availablePoints - MaximumAvailablePoints),
            Math.Min(MaximumAttribute - value, availablePoints));
        return new(value + delta, availablePoints - delta, delta);
    }
}
