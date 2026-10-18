using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class DungeonLevelResumeBuilder
{
    // shortcut: active local effects reject; connect their expiry handlers before exposing dungeon returns.
    public static void Resume(NeImage image, byte[] data, ItemStore items, IDictionary<byte, byte[]> objects,
        IDictionary<byte, ushort> handles, uint savedClock)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected original data segment.", nameof(data));
        ushort level = ItemStore.Word(data, 0x96);
        if (level is < 3 or > 20 || ItemStore.Word(data, 0x3d86 + level * 36) != 2)
            throw new NotSupportedException("Expected a procedural dungeon return.");
        if (ItemStore.Word(data, 0x4de0) != 0) throw new NotSupportedException("Local effect catch-up is not yet connected.");
        uint now = ItemStore.Read32(data, 0x3cfa);
        ushort registry = ItemStore.Word(data, 0x4eba);
        var plan = LevelResumeRules.DungeonCatchUp(savedClock, now, ItemStore.Word(data, 0x3d88 + level * 36),
            ItemStore.Word(data, 0x4c60), registry == 0 ? (ushort)0 : ItemStore.Word(items.Record(registry), 0), registry != 0);
        ItemStore.Put(data, 0x484, 1); data[0x4eb7] |= 128;
        if (plan.SpawnAttempts != 0)
        {
            uint random = ItemStore.Read32(data, 0x4eb2);
            DungeonCreaturePopulationBuilder.Populate(image, data, items, objects, handles, ref random, plan.SpawnAttempts);
        }
        ushort currentRegistry = ItemStore.Word(data, 0x4eba);
        if (savedClock != 0 && currentRegistry != 0)
        {
            byte[] actors = items.Record(currentRegistry);
            for (int i = 0; i < ItemStore.Word(actors, 0); i++)
                LevelResumeRules.ResumeEntity(items.Record(ItemStore.Word(actors, 4 + i * 2)), savedClock, now);
        }
        data[0x4eb7] &= 127; ItemStore.Put(data, 0x484, 0);
    }
}
