using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public sealed record RestoredLevel(uint SavedClock, byte[] LocalState, byte[] Map, IReadOnlyDictionary<byte, ushort> ObjectHandles, IReadOnlyDictionary<byte, byte[]> Objects)
{
    public ushort EffectQueueHandle { get; init; }
}

public static class LevelStorage
{
    // Native10b0:1efc consumes structured records and never validates the unused buffer suffix.
    internal static bool HasValidNativePadding(ReadOnlySpan<byte> bytes, int consumed)
        => consumed >= 0 && consumed <= bytes.Length;

    public static byte[] EncodeUnoccupied(ReadOnlySpan<byte> data, IReadOnlyDictionary<byte, byte[]> objects,
        Func<byte, ushort> objectHandle, Func<ushort, byte[]> inventoryRecord)
    {
        if (objects.Values.Any(obj => obj.Length != 8 || Word(obj, 0) != 0))
            throw new NotSupportedException("This caller requires an unoccupied level.");
        return Encode(data, objects, objectHandle, inventoryRecord);
    }
    // Episode I 10b0:1c8e writes the local effect and queue before the map.

    public static byte[] Encode(ReadOnlySpan<byte> data, IReadOnlyDictionary<byte, byte[]> objects,
        Func<byte, ushort> objectHandle, Func<ushort, byte[]> inventoryRecord)
    {
        ArgumentNullException.ThrowIfNull(objects); ArgumentNullException.ThrowIfNull(objectHandle); ArgumentNullException.ThrowIfNull(inventoryRecord);
        if (data.Length != 65536) throw new ArgumentException("Expected original data segment.", nameof(data));
        if (objects.Values.Any(obj => obj.Length != 8)) throw new InvalidDataException("Invalid cached map object.");
        using var output = new MemoryStream();
        output.Write(data.Slice(0x3cfa, 4)); output.Write(data.Slice(0x4de0, 10)); output.Write(data.Slice(0x4154, 2));
        ushort queueHandle = Word(data, 0x4154);
        if (queueHandle != 0)
        {
            byte[] queue = inventoryRecord(queueHandle); int count = Word(queue, 0), capacity = Word(queue, 2);
            if (count > capacity || queue.Length != Math.Max(14, 4 + capacity * 10)) throw new InvalidDataException("Invalid world-effect queue.");
            output.Write(queue.AsSpan(0, Math.Max(14, 4 + count * 10)));
        }
        output.Write(LevelMapStorage.Encode(data.Slice(0xce2, 0x3000)));
        var table = new byte[512]; BinaryPrimitives.WriteUInt16LittleEndian(table, Word(data, 0x4960));
        foreach (byte index in objects.Keys)
        {
            ushort handle = objectHandle(index);
            if (index == 0 || handle == 0) throw new InvalidDataException("Invalid object cache index or handle.");
            BinaryPrimitives.WriteUInt16LittleEndian(table.AsSpan(index * 2), handle);
        }
        output.Write(table);
        foreach (var pair in objects.OrderBy(pair => pair.Key))
        {
            output.Write(pair.Value);
            ushort actor = Word(pair.Value, 0);
            if (actor != 0)
            {
                byte[] entity = inventoryRecord(actor);
                if (entity.Length < 38) throw new InvalidDataException("Truncated creature record.");
                int length = Math.Max(38, 34 + entity[18] * 4);
                if (entity.Length < length) throw new InvalidDataException("Truncated creature attacks.");
                output.Write(entity.AsSpan(0, length));
                if (Word(entity, 8) != 0) output.Write(InventoryStorage.Encode(Word(entity, 8), inventoryRecord));
            }
            ushort contents = Word(pair.Value, 2);
            if (contents != 0) output.Write(InventoryStorage.Encode(contents, inventoryRecord));
        }
        return output.ToArray();
    }
    // Episode I 10b0:1efc; restoration allocates object and item records in original traversal order.
    public static RestoredLevel DecodeUnoccupied(ReadOnlySpan<byte> input, Func<byte[], ushort> allocate, out int consumed)
        => DecodeCore(input, allocate, _ => { }, false, out consumed, null);

    public static RestoredLevel Decode(ReadOnlySpan<byte> input, Func<byte[], ushort> allocate, Action<ushort> registerEntity, out int consumed,
        Action<ushort>? observeNameAllocation = null)
        => DecodeCore(input, allocate, registerEntity, true, out consumed, observeNameAllocation);

    static RestoredLevel DecodeCore(ReadOnlySpan<byte> input, Func<byte[], ushort> allocate, Action<ushort> registerEntity, bool allowEntities, out int consumed,
        Action<ushort>? observeNameAllocation)
    {
        ArgumentNullException.ThrowIfNull(registerEntity);
        ArgumentNullException.ThrowIfNull(allocate);
        byte[] bytes = input.ToArray(); int used = 0; ushort validationHandle = 1;
        Read(_ => validationHandle == ushort.MaxValue ? throw new InvalidDataException("Too many cached records.") : validationHandle++, false);
        var result = Read(allocate, true); consumed = used; return result;

        RestoredLevel Read(Func<byte[], ushort> create, bool publish)
        {
            used = 0;
            byte[] header = Take(16);
            var local = header.AsSpan(4, 10).ToArray();
            ushort queueHandle = 0;
            byte[]? queue = null;
            if (Word(header, 14) != 0)
            {
                queue = Take(14);
                ushort count = Word(queue, 0);
                if (count > Word(queue, 2)) throw new InvalidDataException("Invalid cached world-effect queue.");
                int length = Math.Max(14, 4 + count * 10);
                if (length > 14) queue = queue.Concat(Take(length - 14)).ToArray();
                BinaryPrimitives.WriteUInt16LittleEndian(queue.AsSpan(2), count);
                queueHandle = create(queue);
                if (queueHandle == 0) throw new InvalidDataException("World-effect queue allocation returned a null handle.");
            }
            var map = LevelMapStorage.Decode(bytes.AsSpan(used), out int mapBytes); used += mapBytes;
            byte[] table = Take(512);
            // Slot zero is the disposable map-object free-list handle, not an active object.
            var handles = new Dictionary<byte, ushort>(); var objects = new Dictionary<byte, byte[]>();
            for (int index = 1; index < 256; index++)
            {
                if (Word(table, index * 2) == 0) continue;
                byte[] obj = Take(8);
                if (!allowEntities && Word(obj, 0) != 0) throw new NotSupportedException("This caller requires an unoccupied level.");
                ushort handle = create(obj);
                if (handle == 0) throw new InvalidDataException("Object allocation returned a null handle.");
                if (Word(obj, 0) != 0)
                {
                    ushort oldActor = Word(obj, 0);
                    if (bytes.Length - used < 19) throw new InvalidDataException("Truncated creature record.");
                    byte[] entity = Take(Math.Max(38, 34 + bytes[used + 18] * 4));
                    ushort actor = create(entity);
                    if (actor == 0) throw new InvalidDataException("Creature allocation returned a null handle.");
                    BinaryPrimitives.WriteUInt16LittleEndian(obj, actor);
                    BinaryPrimitives.WriteUInt16LittleEndian(entity.AsSpan(28), actor);
                    if (queue is not null)
                        for (int effect = 0; effect < Word(queue, 0); effect++)
                        {
                            int offset = 4 + effect * 10;
                            if (Word(queue, offset + 2) != 0x90 && Word(queue, offset + 4) == oldActor)
                                BinaryPrimitives.WriteUInt16LittleEndian(queue.AsSpan(offset + 4), (ushort)(actor | 1));
                        }
                    if (Word(entity, 8) != 0)
                    {
                        ushort inventory = InventoryStorage.Decode(bytes.AsSpan(used), create, out int itemBytes, observeNameAllocation: publish ? observeNameAllocation : null); used += itemBytes;
                        BinaryPrimitives.WriteUInt16LittleEndian(entity.AsSpan(8), inventory);
                    }
                    if (publish) registerEntity(actor);
                    if (Word(local, 0) != 0 && Word(local, 2) != 0x90 && Word(local, 4) == oldActor)
                        BinaryPrimitives.WriteUInt16LittleEndian(local.AsSpan(4), (ushort)(actor | 1));
                }
                if (Word(obj, 2) != 0)
                {
                    ushort contents = InventoryStorage.Decode(bytes.AsSpan(used), create, out int itemBytes, observeNameAllocation: publish ? observeNameAllocation : null); used += itemBytes;
                    BinaryPrimitives.WriteUInt16LittleEndian(obj.AsSpan(2), contents);
                }
                handles.Add((byte)index, handle); objects.Add((byte)index, obj);
            }
            if (queue is not null)
                for (int effect = 0; effect < Word(queue, 0); effect++)
                {
                    int offset = 4 + effect * 10;
                    if (Word(queue, offset + 2) != 0x90) queue[offset + 4] &= 0xfe;
                }
            if (Word(local, 0) != 0 && Word(local, 2) != 0x90) local[4] &= 0xfe;
            return new(BinaryPrimitives.ReadUInt32LittleEndian(header), local, map, handles, objects) { EffectQueueHandle = queueHandle };
        }
        byte[] Take(int length)
        {
            if (bytes.Length - used < length) throw new InvalidDataException("Truncated level cache.");
            var result = bytes.AsSpan(used, length).ToArray(); used += length; return result;
        }
    }
    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
}
