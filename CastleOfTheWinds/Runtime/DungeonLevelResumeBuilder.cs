using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class DungeonLevelResumeBuilder
{
    public static void Resume(NeImage image, byte[] data, ItemStore items, IDictionary<byte, byte[]> objects,
        IDictionary<byte, ushort> handles, uint savedClock, List<string> messages, Func<int>? animationClock = null,
        Func<bool, string>? revealMap = null, Action? phaseDoor = null, Action? teleport = null)
    {
        WorldEffectQueue.RequireSupported(data, items, image);
        if (WorldEffectQueue.RequiresPhaseDoor(data, items, image) && phaseDoor is null)
            throw new NotSupportedException("World-effect Phase Door requires an active level handler."); // recovery-guard: e1-world-expiry
        if (WorldEffectQueue.RequiresCreateTraps(data, items, image))
            throw new NotSupportedException("World-effect Create Traps requires an active level handler."); // recovery-guard: e1-effect-105
        if (WorldEffectQueue.RequiresTeleport(data, items, image) && teleport is null)
            throw new NotSupportedException("World-effect Teleport requires an active level handler."); // recovery-guard: e1-effect-105
        var resume = Begin(image, data, items, objects, handles, savedClock, messages.Add);
        if (resume.EffectTicks != 0)
        {
            void RevealObjects() => ObjectDetectionRules.Reveal(data.AsSpan(0xce2, ItemStore.Word(data, 0x480) * 64 * 3),
                ItemStore.Word(data, 0x482), ItemStore.Word(data, 0x480), objects);
            messages.AddRange(WorldEffectQueue.Advance(data, items, image, resume.EffectTicks,
                unchecked((short)ItemStore.Word(data, 0x4cfc)), animationClock, revealMap: revealMap,
                revealObjects: RevealObjects, phaseDoor: phaseDoor, teleport: teleport).Messages);
        }
        resume.Complete();
    }
    internal static (ushort EffectTicks, Action Complete) Begin(NeImage image, byte[] data, ItemStore items,
        IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> handles, uint savedClock, Action<string>? message = null)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected original data segment.", nameof(data));
        ushort level = ItemStore.Word(data, 0x96);
        if (level is < 3 or > 20 || ItemStore.Word(data, 0x3d86 + level * 36) != 2)
            throw new NotSupportedException("Expected a procedural dungeon return.");
        uint now = ItemStore.Read32(data, 0x3cfa);
        ushort registry = ItemStore.Word(data, 0x4eba);
        var plan = LevelResumeRules.DungeonCatchUp(savedClock, now, ItemStore.Word(data, 0x3d88 + level * 36),
            ItemStore.Word(data, 0x4c60), registry == 0 ? (ushort)0 : ItemStore.Word(items.Record(registry), 0), registry != 0);
        ItemStore.Put(data, 0x484, 1); data[0x4eb7] |= 128;
        if (plan.SpawnAttempts != 0)
        {
            uint random = ItemStore.Read32(data, 0x4eb2);
            DungeonCreaturePopulationBuilder.Populate(image, data, items, objects, handles, ref random, plan.SpawnAttempts, message);
        }
        void Complete()
        {
            ushort currentRegistry = ItemStore.Word(data, 0x4eba);
            if (savedClock != 0 && currentRegistry != 0)
            {
                byte[] actors = items.Record(currentRegistry);
                for (int i = 0; i < ItemStore.Word(actors, 0); i++)
                    LevelResumeRules.ResumeEntity(items.Record(ItemStore.Word(actors, 4 + i * 2)), savedClock, now);
            }
            data[0x4eb7] &= 127; ItemStore.Put(data, 0x484, 0);
        }
        return (ItemStore.Word(data, 0x4de0) == 0 ? (ushort)0 : plan.EffectTicks, Complete);
    }
}
