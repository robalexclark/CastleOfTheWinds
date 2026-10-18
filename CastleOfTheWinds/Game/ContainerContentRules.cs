using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public delegate ushort CreateGeneratedItem(ShopItemRequest request, ref uint random);

public static class ContainerContentRules
{
    // Episode I 1070:058f/0bf2; creation/insertion callbacks retain the original shared RNG and ownership.
    public static void Populate(ushort mode, ushort level, ReadOnlySpan<byte> container, ReadOnlySpan<byte> definitions,
        ref uint random, CreateGeneratedItem create, Func<ushort, ushort, bool, bool> insert, Action<ushort> release)
    {
        ArgumentNullException.ThrowIfNull(create); ArgumentNullException.ThrowIfNull(insert); ArgumentNullException.ThrowIfNull(release);
        if (container.Length < 40 || container[0] is not (15 or 16) || (container[9] & 128) == 0)
            throw new ArgumentException("Expected an original container header.", nameof(container));
        int subtype = container[1], count = container[0] == 15 ? 6 : 14;
        if (subtype >= count || definitions.Length < 0xe92) throw new ArgumentException("Invalid subtype or incomplete original definitions.");
        if (subtype == 0 || (mode & 32) == 0) return;
        int attempts = container[0] == 15 ? 2 : 3;
        for (int index = 0; index < attempts; index++)
        {
            ushort kind = container[0] == 15 ? (ushort)(index + 1)
                : BinaryPrimitives.ReadUInt16LittleEndian(definitions[(0xc7e + subtype * 38 + 32 + index * 2)..]);
            if (kind == 0) continue;
            if ((mode & 128) == 0)
            {
                var step = OriginalRandomRules.Next(random, 100); random = step.State;
                if (step.Value >= (container[0] == 15 ? 34 : 50)) continue;
            }
            ushort item = create(new(mode, 0, kind == 21 ? (ushort)0 : kind, level), ref random);
            if (item == 0) continue;
            bool checkedInsertion = container[0] == 16;
            if (!insert(item, checkedInsertion ? ushort.MaxValue : (ushort)index, checkedInsertion))
            {
                release(item);
                if (!checkedInsertion) return;
            }
        }
    }
}
