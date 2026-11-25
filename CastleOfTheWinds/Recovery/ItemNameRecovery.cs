using System.Buffers.Binary;
using System.Text;

namespace CastleOfTheWinds.Recovery;

public static class ItemNameRecovery
{
    // Original Episode I1078:0808 mode0. Base-name helpers deliberately bypass
    // custom handles; all public inventory/floor callers use this shared mode.
    public static string Read(NeImage image, ReadOnlySpan<byte> item, ReadOnlySpan<byte> data,
        IReadOnlyDictionary<ushort, byte[]> records)
    {
        if (item.Length < 10) throw new ArgumentException("Expected an original item record.", nameof(item));
        ushort custom = BinaryPrimitives.ReadUInt16LittleEndian(item[6..]);
        if (item[0] is >= 1 and <= 16 && custom != 0)
        {
            if (!records.TryGetValue(custom, out byte[]? text))
                throw new NotSupportedException("Native1078:0a94 custom-name handle requires unresolved DS-heap alias storage."); // recovery-guard: e1-item-record-admission
            int end = Array.IndexOf(text, (byte)0);
            if (end < 0)
                throw new NotSupportedException("Native1078:0a97 custom-name scan crosses its logical allocation into unresolved DS-heap alias storage."); // recovery-guard: e1-item-record-admission
            string name = Encoding.Latin1.GetString(text, 0, end);
            // Wand custom names still pass through the charge/knowledge tail.
            // Staff and all other custom-name cases return before that tail.
            if (item[0] != 3 || (item[9] & 1) != 0) return name;
            return (data[0x4100 + (item[1] >> 3)] & (1 << (item[1] & 7))) == 0
                ? OriginalTextRecovery.Read(image, 0x141) : WithoutChargeDigits(name);
        }
        return item[0] switch
        {
            >= 6 and <= 11 => EquipmentNameRecovery.ReadBaseName(image, item),
            1 or 2 or 3 or 4 or 5 or >= 12 and <= 16 => TableItemNameRecovery.ReadBaseName(image, item, data),
            17 or 19 or 20 => FixedItemNameRecovery.ReadBaseName(image, item),
            18 => QuantityNameRecovery.ReadBaseName(image, item, 0),
            _ => throw new NotSupportedException($"Item naming is not recovered for kind {item[0]}.") // recovery-guard: e1-item-record-admission
        };
    }

    // Original1010:08d8 is strcspn(text, DS04ee/04f9="1234567890").
    internal static string WithoutChargeDigits(string text)
    {
        int digit = text.AsSpan().IndexOfAnyInRange('0', '9');
        return digit < 0 ? text : text[..digit];
    }
}
