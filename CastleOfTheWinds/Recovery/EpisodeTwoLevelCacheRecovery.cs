using System.Buffers.Binary;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoLevelCacheRecovery
{
    public static byte[] EncodeUnoccupied(RecoveredEpisodeTwoStartWorld world) => Encode(world, unoccupied: true);

    public static byte[] Encode(RecoveredEpisodeTwoStartWorld world) => Encode(world, unoccupied: false);

    internal static byte[] Save(RecoveredEpisodeTwoStartWorld world, ushort handle)
    {
        if (handle == 0) throw new ArgumentOutOfRangeException(nameof(handle));
        byte[] data = world.Player.Data;
        ushort level = Word(data, 0x0096), actorList = Word(data, 0x4fd2);
        int actorCapacity = actorList == 0 ? 0 : Word(Record(actorList), 2);
        int objectCount = Enumerable.Range(1, 255).Count(index => Word(data, 0x4a66 + index * 2) != 0);
        ushort allocationSize = unchecked((ushort)(0x3600 + objectCount * 0x4b - actorCapacity * 0x1d));
        byte[] cache = Encode(world);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0cd2), checked((ushort)cache.Length));
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0cd4), allocationSize);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x0cd6), handle);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x3d9c + level * 36), handle);
        return cache;

        byte[] Record(ushort recordHandle) => world.Player.Items.TryGetValue(recordHandle, out byte[]? record)
            ? record
            : throw new InvalidDataException($"C2 level cache handle {recordHandle:x4} is unresolved.");
    }

    internal static RecoveredEpisodeTwoStartWorld Decode(ReadOnlySpan<byte> cache,
        RecoveredEpisodeTwoStartWorld emptyDestination, ItemStore items, out int consumed)
    {
        ArgumentNullException.ThrowIfNull(emptyDestination);
        ArgumentNullException.ThrowIfNull(items);
        byte[] data = emptyDestination.Player.Data;
        if (data.Length != 65536 || cache.IsEmpty || emptyDestination.MapObjects.Count != 0 ||
            emptyDestination.ObjectHandles.Count != 0 || data.AsSpan(0x0cf2, 0x3000).ContainsAnyExcept((byte)0) ||
            data.AsSpan(0x4a66, 512).ContainsAnyExcept((byte)0) || Word(data, 0x4fd2) != 0)
            throw new NotSupportedException("C2 level-cache restore requires an empty generated-floor destination and actor list.");

        RestoredLevel restored = LevelStorage.Decode(cache, items.Allocate, items.RegisterEntity, out consumed);
        if (consumed != cache.Length || restored.Map.Length != 0x3000)
            throw new InvalidDataException("C2 generated-floor cache length or map size is invalid.");
        byte[] mapTable = cache[16..].ToArray();
        _ = LevelMapStorage.Decode(mapTable, out int mapBytes);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4a66), Word(mapTable, mapBytes));
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x3d0a), restored.SavedClock);
        restored.LocalState.CopyTo(data, 0x4ee6);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x425a), restored.EffectQueueHandle);
        restored.Map.CopyTo(data, 0x0cf2);
        foreach (var pair in restored.ObjectHandles)
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4a66 + pair.Key * 2), pair.Value);
        return emptyDestination with
        {
            Player = emptyDestination.Player with
            {
                Items = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value)
            },
            MapObjects = restored.Objects,
            ObjectHandles = restored.ObjectHandles
        };
    }

    internal static RecoveredEpisodeTwoStartWorld ClearActiveFloor(RecoveredEpisodeTwoStartWorld world, ItemStore items)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(items);
        byte[] data = world.Player.Data;
        if (data.Length != 65536 || world.MapObjects.Count != world.ObjectHandles.Count)
            throw new NotSupportedException("C2 active-floor cleanup requires a complete generated-floor object table.");
        var actors = new HashSet<ushort>();
        foreach (var pair in world.ObjectHandles)
        {
            if (pair.Key == 0 || !world.MapObjects.TryGetValue(pair.Key, out byte[]? obj) || obj.Length != 8 ||
                Word(data, 0x4a66 + pair.Key * 2) != pair.Value ||
                !items.Record(pair.Value).AsSpan().SequenceEqual(obj))
                throw new InvalidDataException("C2 active-floor object handles do not match their records.");
            ushort actor = Word(obj, 0);
            if (actor != 0 && !actors.Add(actor))
                throw new InvalidDataException("C2 active-floor object table repeats an actor handle.");
        }
        ushort actorList = Word(data, 0x4fd2);
        if (actorList == 0)
        {
            if (actors.Count != 0) throw new InvalidDataException("C2 active-floor actors have no native actor list.");
        }
        else
        {
            byte[] list = items.Record(actorList);
            int count = Word(list, 0), capacity = Word(list, 2);
            if (count > capacity || list.Length < 4 + count * 2 ||
                (count != actors.Count || Enumerable.Range(0, count).Select(index => Word(list, 4 + index * 2))
                    .ToHashSet().SetEquals(actors) is false))
                throw new NotSupportedException("C2 active-floor actor list is not exactly represented by its map objects.");
        }

        foreach (byte[] obj in world.MapObjects.OrderBy(pair => pair.Key).Select(pair => pair.Value))
        {
            ushort actor = Word(obj, 0), contents = Word(obj, 2);
            if (actor != 0) items.FreeEntity(actor);
            if (contents != 0) items.FreeInventory(contents);
        }
        foreach (ushort handle in world.ObjectHandles.Values) items.Free(handle);
        ushort freeList = Word(data, 0x4a66);
        if (freeList != 0) items.Free(freeList);
        if (actorList != 0) items.Free(actorList);
        ushort effectQueue = Word(data, 0x425a);
        if (effectQueue != 0) items.Free(effectQueue);
        data.AsSpan(0x0cf2, 0x3000).Clear();
        data.AsSpan(0x4a66, 512).Clear();
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4fd2), 0);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x425a), 0);
        return world with
        {
            Player = world.Player with { Items = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value) },
            MapObjects = new Dictionary<byte, byte[]>(),
            ObjectHandles = new Dictionary<byte, ushort>()
        };
    }

    static byte[] Encode(RecoveredEpisodeTwoStartWorld world, bool unoccupied)
    {
        byte[] source = world.Player.Data;
        var data = new byte[source.Length];
        source.AsSpan(0x3D0A, 4).CopyTo(data.AsSpan(0x3CFA));
        source.AsSpan(0x4EE6, 10).CopyTo(data.AsSpan(0x4DE0));
        source.AsSpan(0x425A, 2).CopyTo(data.AsSpan(0x4154));
        source.AsSpan(0x0CF2, 0x3000).CopyTo(data.AsSpan(0x0CE2));
        source.AsSpan(0x4A66, 512).CopyTo(data.AsSpan(0x4960));
        ushort ObjectHandle(byte index) => world.ObjectHandles.TryGetValue(index, out ushort handle)
            ? handle
            : throw new InvalidDataException($"C2 level cache object {index:x2} has no handle.");
        byte[] ItemRecord(ushort handle) => world.Player.Items.TryGetValue(handle, out byte[]? record)
            ? record
            : throw new InvalidDataException($"C2 level cache handle {handle:x4} is unresolved.");
        return unoccupied
            ? LevelStorage.EncodeUnoccupied(data, world.MapObjects, ObjectHandle, ItemRecord)
            : LevelStorage.Encode(data, world.MapObjects, ObjectHandle, ItemRecord);
    }

    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
}
