namespace CastleOfTheWinds.Game;

public static class ItemSelectionRules
{
    // Episode I 1030:02c8/0708, selector mode25: individually known and still bound by a curse.
    public static bool CanRemoveCurse(ReadOnlySpan<byte> item)
    {
        if (item.Length < 10) throw new InvalidDataException("Truncated selectable item.");
        return (item[9] & 7) == 5;
    }

    // Episode I 1030:02c8/0708, selector bit 2. Family knowledge does not identify
    // an individual charged record (item byte8 bit20).
    public static bool CanIdentify(ReadOnlySpan<byte> item, ReadOnlySpan<byte> data)
    {
        if (item.Length < 10) throw new InvalidDataException("Truncated selectable item.");
        if ((item[9] & 1) != 0) return false;
        return !MerchantIdentificationRules.IsKnown(item, data) || (item[8] & 0x20) != 0;
    }
}
