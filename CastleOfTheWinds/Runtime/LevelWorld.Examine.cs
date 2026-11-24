using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal sealed partial class LevelWorld
{
    // Native1048:062a/0674; cursor pixels belong to the host, pending input to the game.
    internal void BeginExamine()
    {
        AppendMessage(0x15c);
        ItemStore.Put(Data, 0x4eac, Word(0x3d74));
        ItemStore.Put(Data, 0x32a, 0x1a);
    }

    internal void CancelTargetInput()
    {
        AppendMessage(0x207);
        ItemStore.Put(Data, 0x4eac, Word(0x3d72));
        ItemStore.Put(Data, 0x32a, 0);
        ItemStore.Put(Data, 0x830, ushort.MaxValue);
        ItemStore.Put(Data, 0x98, 0);
    }

    internal bool Examine(MapPosition target)
    {
        byte[] graphics = image.Data(image.Segments[20]);
        bool sight = VisibilityRules.HasLineOfSight(target, new(Data[0x4d1d], Data[0x4d1c]),
            p => (graphics[0x10e + Data[0xce2 + (p.Y * 64 + p.X) * 3] * 4] & 64) == 0);
        // This routine excludes the right/bottom endpoints; the actor painter does not.
        if (target.X < Word(0x3d84) || target.X >= Word(0x4dde) || target.Y < Word(0x4be8) || target.Y >= Word(0x3cf6)) return false;
        ItemStore.Put(Data, 0x98, 0);
        int cell = 0xce2 + (target.Y * 64 + target.X) * 3;
        byte terrain = Data[cell], index = Data[cell + 2];
        byte[]? obj = index == 0 ? null : World.MapObjects[index];
        bool described = false;
        if ((Data[cell + 1] & 2) != 0)
        {
            described = true;
            AppendMessage(sight ? (ushort)0x15d : (ushort)0x38c);
            int category = graphics[0x10f + terrain * 4];
            ushort text;
            if (category == 11)
                text = (Data[cell + 1] & 0x10) != 0 ? Word(0x3f0) : Word(0x444 + (obj![4] & 0x7f) * 2);
            else if (category != 0) text = Word(0x374 + category * 2);
            else
            {
                int marker = graphics[0x10d + terrain * 4] & 0x7f;
                if (marker != 0) text = Word(0x3ec + marker * 2);
                else
                {
                    int appearance = graphics[0x10e + terrain * 4] & 0x3f;
                    if (appearance == 0x30) appearance = Data[0x4037 + terrain];
                    text = appearance == 0 ? (ushort)0 : Word(0x3b4 + appearance * 2);
                    if (text == 0x38d && Word(0x96) == 0)
                        text = terrain switch { 0x67 => 0x273, 0x69 => 0x274, 0x6a => 0x2c7, 0x6c or 0x6e => 0x406, _ => text };
                }
            }
            AppendMessage(text);
            if (obj is not null)
            {
                ushort floor = ItemStore.Word(obj, 2);
                if (floor != 0)
                    foreach (ushort item in items.Contents(floor))
                        combatMessages.Add(ItemNameRecovery.Read(image, items.Record(item), Data, items.Records));
                if (ItemStore.Word(obj, 6) != 0 && (obj[5] & 0xfc) == 0x2c) AppendMessage(ItemStore.Word(obj, 6));
            }
        }
        ushort actor = obj is null ? (ushort)0 : ItemStore.Word(obj, 0);
        if (actor != 0)
        {
            byte[] entity = items.Record(actor);
            byte[] definitions = Enumerable.Range(0, 256).Select(i => graphics[0x10e + i * 4]).ToArray();
            if (EntityGraphicsRules.IsVisible(Data, target, EntityDataRecovery.ReadDisplayRange(image, entity[1]), definitions))
            {
                if (!described) AppendMessage(sight ? (ushort)0x15d : (ushort)0x38b);
                described = true;
                int health = unchecked((short)(ItemStore.Word(entity, 2) * 5)) / unchecked((short)ItemStore.Word(entity, 4));
                ushort packed = ItemStore.Word(image.Data(image.Segments[18]), 0x70a + entity[1] * 2);
                ushort name = (ushort)((packed & 0x3fff) + ((packed & 0x4000) != 0 ? 1 : 0));
                string condition = OriginalTextRecovery.Read(image, Word(unchecked((ushort)(0x474 + health * 2))));
                string subject = OriginalTextRecovery.Read(image, name);
                bool named = name is 0x367 or 0x368;
                string[] format = OriginalTextRecovery.Read(image, named ? (ushort)0x6e : (ushort)0x67).Split("%i", StringSplitOptions.None);
                combatMessages.Add(format[0] + (named ? subject : condition) + format[1] + (named ? condition : subject) + format[2]);
            }
        }
        if (!described) AppendMessage(0x1ca);
        ItemStore.Put(Data, 0x4eac, Word(0x3d72));
        ItemStore.Put(Data, 0x32a, 0);
        return true;
    }
}
