using System.Text;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class PlayerAttributeEffects
{
    // Native1080:118e: modifier changes across all four player attributes.
    internal static string[] Apply(byte[] data, NeImage image, int attribute, short delta, ushort flags = 4, ItemStore? items = null)
    {
        if ((uint)attribute > 3) throw new ArgumentOutOfRangeException(nameof(attribute));
        short Word(int offset) => unchecked((short)ItemStore.Word(data, offset));
        var components = new AttributeComponents(unchecked((sbyte)data[0x4ce8 + attribute]), unchecked((sbyte)data[0x4cf0 + attribute]),
            unchecked((sbyte)data[0x4cf4 + attribute]), unchecked((sbyte)data[0x4cf8 + attribute]), data[0x4cec + attribute]);
        var derived = new DerivedAttributeState(Word(0x4cfc), Word(0x4cfe), Word(0x4d00), Word(0x4d02),
            Word(0x4d04), Word(0x4d0e), Word(0x4d10), Word(0x4d12));
        var changed = AttributeEffectRules.Change(attribute, components, derived, flags, delta);
        List<string> messages = [];
        if (delta != 0)
        {
            byte[] code = image.Data(image.Segments[16]);
            ushort id = ItemStore.Word(code, (delta < 0 ? 0x1453 : 0x145b) + (attribute + 4) * 2);
            messages.Add(Format(0x69, "You feel %i!", OriginalTextRecovery.Read(image, id)));
        }
        if (changed.Components.Effective < 20)
            messages.Add(Format(0xdc, "Your %i is critically low!", OriginalTextRecovery.Read(image, (ushort)(0x191 + attribute))));
        byte[]? death = null;
        if (changed.DeathRequests != 0)
        {
            string template = OriginalTextRecovery.Read(image, 0x3a);
            if (template != "Killed by %y%i") throw new InvalidDataException("Unsupported original attribute death template.");
            string reason = template.Replace("%y%i", "a " + OriginalTextRecovery.Read(image, 0x393), StringComparison.Ordinal)
                + OriginalTextRecovery.Read(image, (ushort)(0x191 + attribute));
            death = Encoding.Latin1.GetBytes(reason + "\0");
            if (death.Length > 80) throw new InvalidDataException("Attribute death reason exceeds the native buffer.");
        }
        data[0x4ce8 + attribute] = unchecked((byte)changed.Components.Base);
        data[0x4cf0 + attribute] = unchecked((byte)changed.Components.Modifier4);
        data[0x4cf4 + attribute] = unchecked((byte)changed.Components.Modifier2);
        data[0x4cf8 + attribute] = unchecked((byte)changed.Components.Modifier8);
        data[0x4cec + attribute] = changed.Components.Effective;
        ItemStore.Put(data, 0x4cfc, unchecked((ushort)changed.Derived.Health));
        ItemStore.Put(data, 0x4cfe, unchecked((ushort)changed.Derived.MaxHealth));
        ItemStore.Put(data, 0x4d00, unchecked((ushort)changed.Derived.Mana));
        ItemStore.Put(data, 0x4d02, unchecked((ushort)changed.Derived.MaxMana));
        ItemStore.Put(data, 0x4d0e, unchecked((ushort)changed.Derived.Defense));
        ItemStore.Put(data, 0x4d10, unchecked((ushort)changed.Derived.Word4d10));
        ItemStore.Put(data, 0x4d12, unchecked((ushort)changed.Derived.Word4d12));
        if (attribute == 0 && items is not null)
        {
            byte[] inventory = items.Record(items.PlayerHandle);
            uint capacity = InventoryCapacityRules.Change(changed.Components.Effective, true, ItemStore.Read32(inventory, 20)).Capacity;
            ItemStore.Put32(inventory, 20, capacity);
            var load = InventoryCapacityRules.RecalculateLoad(ItemStore.Read32(inventory, 12), capacity, true, ItemStore.Word(data, 0x4d18));
            ItemStore.Put(data, 0x4d18, load.Value);
        }
        if (death is not null) { death.CopyTo(data, 0x4d8e); data[0x4eb6] = 4; }
        return messages.ToArray();

        string Format(ushort id, string expected, string value)
        {
            string template = OriginalTextRecovery.Read(image, id);
            if (template != expected) throw new InvalidDataException("Unsupported original attribute message template.");
            return template.Replace("%i", value, StringComparison.Ordinal);
        }
    }
}
