using System.Text;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class FloorPickupActions
{
    // shortcut: recovered Get routes only; unidentified item actions still refuse.
    public static string[] Run(LevelWorld levels, ItemStore items, NeImage image)
    {
        var world = levels.World; byte[] data = world.Player.Data;
        int cell = 0xce2 + (data[0x4d1c] * 64 + data[0x4d1d]) * 3; byte index = data[cell + 2];
        ushort root = index == 0 ? (ushort)0 : ItemStore.Word(world.MapObjects[index], 2);
        if (root == 0) return [OriginalTextRecovery.Read(image, 0x1dc)];
        var contents = items.Contents(root).Reverse().ToArray();
        string Name(ushort handle)
        {
            byte[] raw = items.Record(handle); ushort custom = ItemStore.Word(raw, 6);
            if (custom != 0 && raw[0] != 18)
            {
                byte[] text = items.Record(custom); int end = Array.IndexOf(text, (byte)0);
                if (end < 0) throw new InvalidDataException("Unterminated item name.");
                return Encoding.Latin1.GetString(text, 0, end);
            }
            if (raw[0] == 18) return QuantityNameRecovery.ReadBaseName(image, raw);
            if (raw[0] is 1 or 2 or 3 or 4 or 5 or >= 12 and <= 16) return TableItemNameRecovery.ReadBaseName(image, raw, data);
            if (raw[0] is 17 or 19 or 20) return FixedItemNameRecovery.ReadBaseName(image, raw);
            return EquipmentNameRecovery.ReadBaseName(image, raw);
        }
        foreach (ushort item in contents)
        {
            byte[] raw = items.Record(item);
            if (raw[0] is not (1 or 2 or 3 or 4 or 5 or >= 6 and <= 16 or 17 or 18 or 19 or 20) ||
                ((raw[9] & 128) != 0 && raw[0] is not (15 or 16)) ||
                ((raw[9] & 128) != 0 && raw.Length < 36))
                throw new NotSupportedException("This floor item needs container or item-action integration.");
            _ = Name(item);
        }
        ushort bag = items.PlayerSlot(13), purse = items.PlayerSlot(14);
        if (bag != 0) _ = Name(bag); if (purse != 0) _ = Name(purse);
        List<string> messages = []; bool failed = false;
        void Warning(ushort id, ushort container)
        {
            string text = OriginalTextRecovery.Read(image, id);
            if (id is 0x2bd or 0x2be) text += Name(container);
            messages.Add(text);
        }
        foreach (ushort item in contents)
        {
            byte[] raw = items.Record(item);
            bag = items.PlayerSlot(13); purse = items.PlayerSlot(14);
            if (raw[0] == 18 && purse != 0)
            {
                if (!items.CollectQuantity(item, Warning)) { failed = true; continue; }
                messages.Add(Name(item)); items.Remove(root, item); items.FreeInventory(item); continue;
            }
            if (raw[0] == 18) messages.Add(OriginalTextRecovery.Read(image, 0x32f));
            int playerSlot = (raw[9] & 128) == 0 ? -1 : raw[0] == 15 && items.PlayerSlot(4) == 0 ? 4 :
                raw[0] == 16 && raw[1] == 13 && purse == 0 ? 14 :
                raw[0] == 16 && bag == 0 && raw[1] is 1 or 3 or 6 or >= 10 and <= 12 ? 13 : -1;
            if (playerSlot >= 0)
            {
                items.Remove(root, item);
                if (items.Insert(items.PlayerHandle, playerSlot, item, message: id => messages.Add(OriginalTextRecovery.Read(image, id))))
                    messages.Add(Name(item));
                else
                {
                    if (!items.Append(root, item, false)) throw new InvalidDataException("Original floor restoration failed.");
                    failed = true;
                }
                continue;
            }
            if (bag == 0)
            {
                if (!failed) messages.Add(OriginalTextRecovery.Read(image, 0x1db));
                failed = true; continue;
            }
            var admission = items.Admission(bag, item);
            items.Remove(root, item);
            bool inserted = items.Append(bag, item, message: id => Warning(id, admission.FailedContainer));
            if (inserted) messages.Add(Name(item));
            else
            {
                if (!items.Append(root, item, false)) throw new InvalidDataException("Original floor restoration failed.");
                failed = true;
            }
        }
        if (!failed)
        {
            ItemStore.Put(world.MapObjects[index], 2, 0);
            items.FreeInventory(root);
            if (levels.RemoveIfEmpty(index)) data[cell + 2] = 0;
        }
        return messages.ToArray();
    }
}
