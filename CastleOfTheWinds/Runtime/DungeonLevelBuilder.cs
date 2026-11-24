using CastleOfTheWinds.Recovery;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Runtime;

internal static class DungeonLevelBuilder
{
    // Original0a3a constructor with an injected original seed; caller owns staging, loader and publication.
    // shortcut: Level20 has no recovered onward route; extend after native exit evidence.
    public static (RecoveredOpeningGame World, IReadOnlyDictionary<byte, ushort> Handles) Create(
        NeImage image, RecoveredOpeningGame current, ItemStore items, uint seed, Action<string>? message = null)
        => CreateCore(image, current, items, () => seed, message);

    public static (RecoveredOpeningGame World, IReadOnlyDictionary<byte, ushort> Handles) Create(
        NeImage image, RecoveredOpeningGame current, ItemStore items, Func<DateTime> readLocalClock, StartupTimeZone? timeZone = null, Action<string>? message = null)
    {
        ArgumentNullException.ThrowIfNull(readLocalClock);
        return CreateCore(image, current, items, () => StartupClockRules.Sample(readLocalClock, timeZone), message);
    }

    static (RecoveredOpeningGame World, IReadOnlyDictionary<byte, ushort> Handles) CreateCore(
        NeImage image, RecoveredOpeningGame current, ItemStore items, Func<uint> sampleSeed, Action<string>? message)
    {
        byte[] data = current.Player.Data;
        var handles = current.MapObjects.ToDictionary(pair => pair.Key,
            pair => ItemStore.Word(data, 0x4960 + pair.Key * 2));
        if (handles.Values.Any(handle => handle == 0) || ItemStore.Word(data, 0x4960) != 0)
            throw new ArgumentException("Dungeon construction requires resolved map objects and an empty object free list.");
        void PopulateFixedRoom(byte[] descriptor, (MapPosition Origin, short Width, short Height) room,
            IDictionary<byte, byte[]> objects, Func<(byte Index, byte[] Record)> allocate, ref uint random)
            => FixedDungeonRoomBuilder.Populate(image, data, items, objects, handles, descriptor, room, allocate, ref random, message);
        var terrain = DungeonTerrainBuilder.Create(image, data, sampleSeed, (index, record) =>
        {
            ushort handle = items.ReserveHandle(); handles.Add(index, handle); ItemStore.Put(data, 0x4960 + index * 2, handle);
        }, false, PopulateFixedRoom, current.MapObjects);
        var objects = terrain.ToDictionary(pair => pair.Key, pair => pair.Value);
        uint random = ItemStore.Read32(data, 0x4eb2);
        DungeonItemPopulationBuilder.Populate(image, data, items, objects, handles, ref random, message);
        DungeonCreaturePopulationBuilder.Populate(image, data, items, objects, handles, ref random, message: message);
        DungeonTrapPopulationBuilder.Populate(data, items, objects, handles, ref random);
        data[0x4eb7] &= 127;
        return (current with { Width = (short)ItemStore.Word(data, 0x482), Height = (short)ItemStore.Word(data, 0x480), MapObjects = objects }, handles);
    }
}
