using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

public sealed record ContentName(int Act, string Category, int Id, string Name, int? Variant = null);

public static class CampaignContent
{
    public static EpisodeTwoStartSession ContinueCampaign(NeImage first, NeImage second, ReadOnlySpan<byte> winner,
        Func<DateTime>? readLocalClock = null, StartupTimeZone? startupTimeZone = null)
    {
        var world = EpisodeTwoPartOneImportRecovery.Create(first, second, winner);
        return new(second, world, importedPartOne: true, showPartOneStory: true, movementAllowed: true,
            readLocalClock: readLocalClock, startupTimeZone: startupTimeZone);
    }

    public static IEnumerable<ContentName> Names(NeImage first, NeImage second)
    {
        for (int act = 1; act <= 2; act++)
        {
            var image = act == 1 ? first : second;
            var spells = act == 1 ? StartingSpellRecovery.ReadTable(image) : null;
            for (int i = 0; i < 36; i++)
            {
                string name = spells == null ? EpisodeTwoTableItemNameRecovery.ReadSpellName(image, i) :
                    OriginalTextRecovery.Read(image, ItemStore.Word(spells, i * 12));
                yield return new(act, "spell", i, name);
            }
            byte[] item = new byte[32];
            item[9] = 1;
            for (item[0] = 6; item[0] <= 11; item[0]++)
                for (item[1] = 0; EquipmentNameRecovery.IsSupported(image, item); item[1]++)
                    yield return new(act, "equipment", item[0], EquipmentNameRecovery.ReadBaseName(image, item), item[1]);
            if (act == 1)
            {
                foreach (var id in EntityDataRecovery.ReadTemplates(image).Keys)
                    yield return new(act, "entity", id, EntityDataRecovery.ReadName(image, id));
            }
            else
            {
                var data = image.Data(image.Segments[15]);
                // EpisodeTwoCreatureAttackTextRecovery name table ends before the graphics masks.
                for (int i = 0; i < 141; i++)
                {
                    ushort id = (ushort)(ItemStore.Word(data, 0xc32 + 2 * i) & 0x3fff);
                    if (id != 0) yield return new(act, "entity", i, OriginalTextRecovery.Read(image, id));
                }
            }
        }
    }
}
