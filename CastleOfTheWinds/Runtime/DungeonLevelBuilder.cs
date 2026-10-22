using CastleOfTheWinds.Recovery;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Runtime;

internal static class DungeonLevelBuilder
{
    // Original0a3a constructor with an injected original seed; caller owns staging, loader and publication.
    // shortcut: Level20 has no recovered onward route; extend after native exit evidence.
    public static (RecoveredOpeningGame World, IReadOnlyDictionary<byte, ushort> Handles) Create(
        NeImage image, RecoveredOpeningGame current, ItemStore items, uint seed)
        => CreateCore(image, current, items, () => seed);

    public static (RecoveredOpeningGame World, IReadOnlyDictionary<byte, ushort> Handles) Create(
        NeImage image, RecoveredOpeningGame current, ItemStore items, Func<DateTime> readLocalClock, StartupTimeZone? timeZone = null)
    {
        ArgumentNullException.ThrowIfNull(readLocalClock);
        return CreateCore(image, current, items, () => StartupClockRules.Sample(readLocalClock, timeZone));
    }

    static (RecoveredOpeningGame World, IReadOnlyDictionary<byte, ushort> Handles) CreateCore(
        NeImage image, RecoveredOpeningGame current, ItemStore items, Func<uint> sampleSeed)
    {
        byte[] data = current.Player.Data;
        if (current.MapObjects.Count != 0 || ItemStore.Word(data, 0x4eba) != 0)
            throw new ArgumentException("Release prior map objects and registry before dungeon construction.");
        var handles = new Dictionary<byte, ushort>();
        void PopulateFixedRoom(byte[] descriptor, (MapPosition Origin, short Width, short Height) room,
            IDictionary<byte, byte[]> objects, Func<(byte Index, byte[] Record)> allocate, ref uint random)
            => FixedDungeonRoomBuilder.Populate(image, data, items, objects, handles, descriptor, room, allocate, ref random);
        var terrain = DungeonTerrainBuilder.Create(image, data, sampleSeed, (index, record) =>
        {
            ushort handle = items.ReserveHandle(); handles.Add(index, handle); ItemStore.Put(data, 0x4960 + index * 2, handle);
        }, false, PopulateFixedRoom);
        var objects = terrain.ToDictionary(pair => pair.Key, pair => pair.Value);
        uint random = ItemStore.Read32(data, 0x4eb2);
        DungeonItemPopulationBuilder.Populate(image, data, items, objects, handles, ref random);
        DungeonCreaturePopulationBuilder.Populate(image, data, items, objects, handles, ref random);
        DungeonTrapPopulationBuilder.Populate(data, items, objects, handles, ref random);
        data[0x4eb7] &= 127;
        return (current with { Width = (short)ItemStore.Word(data, 0x482), Height = (short)ItemStore.Word(data, 0x480), MapObjects = objects }, handles);
    }
}
