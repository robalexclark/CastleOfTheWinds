using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class DungeonTerrainBuilder
{
    internal delegate void FixedDungeonRoomPopulator(byte[] descriptor,
        (MapPosition Origin, short Width, short Height) room, IDictionary<byte, byte[]> objects,
        Func<(byte Index, byte[] Record)> allocate, ref uint random);

    // Native1050:0a3a terrain stage; item/creature/additional-trap population follows separately.
    public static IReadOnlyDictionary<byte, byte[]> Create(NeImage image, byte[] data, uint seed,
        Action<byte, byte[]>? objectCreated = null, bool clearGenerationFlag = true,
        FixedDungeonRoomPopulator? fixedRoomPopulator = null, IReadOnlyDictionary<byte, byte[]>? inheritedObjects = null)
        => Create(image, data, () => seed, objectCreated, clearGenerationFlag, fixedRoomPopulator, inheritedObjects);

    public static IReadOnlyDictionary<byte, byte[]> Create(NeImage image, byte[] data, Func<uint> sampleSeed,
        Action<byte, byte[]>? objectCreated = null, bool clearGenerationFlag = true,
        FixedDungeonRoomPopulator? fixedRoomPopulator = null, IReadOnlyDictionary<byte, byte[]>? inheritedObjects = null)
    {
        ArgumentNullException.ThrowIfNull(sampleSeed); // recovery-guard: e1-level-cache-transition
        if (image.Sha256 != "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0") throw new NotSupportedException("Dungeon generation requires the supplied episode-one image."); // recovery-guard: e1-level-cache-transition
        if (data.Length != 65536) throw new ArgumentException("Expected original data segment."); // recovery-guard: e1-level-cache-transition
        ushort level = ItemStore.Word(data, 0x96); int metadata = 0x3d86 + level * 36;
        if (level is < 3 or > 20 || ItemStore.Word(data, metadata) != 2) throw new NotSupportedException("This level does not use procedural dungeon construction."); // recovery-guard: e1-level-cache-transition
        byte[] code = image.Data(image.Segments[10]), graphics = image.Data(image.Segments[20]);
        ushort fixedRoomPointer = ItemStore.Word(code, 0x67 + level * 36);
        if (fixedRoomPointer != 0 && level is not (6 or 10 or 13 or 15 or 17 or 20)) throw new NotSupportedException("Fixed quest rooms outside levels6,10,13,15,17 and20 need additional construction."); // recovery-guard: e1-level-cache-transition
        short width = (short)ItemStore.Word(data, 0x482), height = (short)ItemStore.Word(data, 0x480);
        if (width is < 24 or > 64 || height is < 24 or > 64)
            throw new ArgumentException("Terrain construction requires a bounded dungeon map."); // recovery-guard: e1-level-cache-transition
        if (inheritedObjects is null && (data.AsSpan(0xce2, 0x3000).ContainsAnyExcept((byte)0) ||
            data.AsSpan(0x4960, 512).ContainsAnyExcept((byte)0)))
            throw new ArgumentException("Terrain construction requires an empty map or explicit inherited objects."); // recovery-guard: e1-level-cache-transition
        if (width != data[metadata + 11] || height != data[metadata + 10]) throw new ArgumentException("Map dimensions differ from level metadata."); // recovery-guard: e1-level-cache-transition
        var objects = inheritedObjects?.ToDictionary(pair => pair.Key, pair => pair.Value) ?? new Dictionary<byte, byte[]>();
        for (int index = 1; index < 256; index++)
            if ((ItemStore.Word(data, 0x4960 + index * 2) != 0) != objects.ContainsKey((byte)index) ||
                objects.TryGetValue((byte)index, out var record) && record.Length != 8)
                throw new ArgumentException("Dungeon map-object table does not match its records."); // recovery-guard: e1-level-cache-transition
        for (int cell = 0; cell < height * 64; cell++)
        {
            byte index = data[0xce2 + cell * 3 + 2];
            if (index != 0 && !objects.ContainsKey(index))
                throw new ArgumentException("Dungeon map references an unresolved object."); // recovery-guard: e1-level-cache-transition
        }
        (byte Index, byte[] Record) Allocate()
        {
            bool[] occupied = new bool[256]; foreach (byte index in objects.Keys) occupied[index] = true;
            byte slot = MapObjectAllocation.FindFreeSlot(occupied); if (slot == 0) throw new NotSupportedException("Dungeon map-object slots are exhausted."); // recovery-guard: e1-level-cache-transition
            byte[] record = new byte[8]; objects.Add(slot, record); objectCreated?.Invoke(slot, record); return (slot, record);
        }
        byte Trap(MapPosition point, byte kind) { var entry = Allocate(); entry.Record[4] = kind; return entry.Index; }
        data[0x4eb7] |= 128; uint seed = sampleSeed(), random = seed;
        ushort Next(ushort bound) { var step = OriginalRandomRules.Next(random, bound); random = step.State; return step.Value; }
        Span<byte> Map() => data.AsSpan(0xce2, height * 192);
        ItemStore.Put32(data, 0x4e48 + level * 4, seed);
        int rooms = Next(10) + 10, lightChance = Math.Max(0, (11 - unchecked((short)ItemStore.Word(data, metadata + 2))) * 10);
        short top = (short)(height / 3 + Next((ushort)(height / 3))), left = (short)(width / 3 + Next((ushort)(width / 3)));
        short rh = (short)(Next(10) + 4), rw = (short)(Next(10) + 4); var origin = new MapPosition(left, top);
        DungeonRoomRules.Carve(Map(), width, height, origin, rw, rh);
        if (Next(100) < lightChance) DungeonRoomRules.Light(Map(), width, height, origin, rw, rh);
        bool horizontal = Math.Abs(width / 2 - left) < Math.Abs(height / 2 - top);
        DungeonCorridorRules.FromRoom(data, graphics, origin, rw, rh, horizontal ? (ushort)2 : (ushort)0, [], Trap, ref random);
        DungeonCorridorRules.FromRoom(data, graphics, origin, rw, rh, horizontal ? (ushort)6 : (ushort)4, [], Trap, ref random);
        if (fixedRoomPointer != 0)
        {
            if (fixedRoomPopulator is null) throw new NotSupportedException("Fixed-room item and creature placement is not connected."); // recovery-guard: e1-level-cache-transition
            byte[] table = SpecialRoomRecovery.ReadFixedRoomTable(image, level); int count = ItemStore.Word(table, 0);
            for (int index = 0; index < count; index++)
            {
                byte[] descriptor = table.AsSpan(2 + index * 27, 27).ToArray(); int definition = ItemStore.Word(descriptor, 0);
                var room = SpecialRoomBuilder.TryPlace(image, data, true, definition, 255 - objects.Count, Allocate, Trap, ref random);
                if (room is not null) fixedRoomPopulator(descriptor, room.Value, objects, Allocate, ref random);
            }
        }
        for (int room = 1; room < rooms; room++)
        {
            if (Next(10) == 0) SpecialRoomBuilder.TryPlace(image, data, Next(100) < lightChance, -1, 255 - objects.Count, Allocate, Trap, ref random);
            else
            {
                rh = (short)(Next(8) + 4); rw = (short)(Next(8) + 4);
                var placed = DungeonRoomRules.TryPlace(Map(), width, height, rw, rh, ref random);
                if (placed is not MapPosition point) { room--; rooms--; continue; }
                DungeonRoomRules.Carve(Map(), width, height, point, rw, rh);
                if (Next(100) < lightChance) DungeonRoomRules.Light(Map(), width, height, point, rw, rh);
                DungeonCorridorRules.ConnectRoom(data, graphics, point, rw, rh, [], Trap, ref random);
                DungeonCorridorRules.FromRoom(data, graphics, point, rw, rh, 4, [], Trap, ref random);
            }
        }
        MapPosition Floor() => FloorPlacementRules.Find(Map(), width, height, new(data[0x4d1d], data[0x4d1c]), 0,
            index => { var record = objects[index]; return new(ItemStore.Word(record, 0), ItemStore.Word(record, 2), record[4], record[5], ItemStore.Word(record, 6)); }, ref random)
            ?? throw new NotSupportedException("Generated dungeon has no available floor."); // recovery-guard: e1-level-cache-transition
        bool Visible(MapPosition from, MapPosition to) => VisibilityRules.HasLineOfSight(from, to, point => (graphics[0x10e + data[0xce2 + (point.Y * 64 + point.X) * 3] * 4] & 64) == 0);
        void Stair(MapPosition point, byte tile, int connection)
        {
            data[0xce2 + (point.Y * 64 + point.X) * 3] = tile; data[metadata + 12 + connection * 4] = (byte)point.Y; data[metadata + 13 + connection * 4] = (byte)point.X;
        }
        var up = Floor(); Stair(up, 18, 0);
        if (level is > 3 and < 7 || level > 10) { MapPosition other; do { other = Floor(); } while (Visible(other, up)); Stair(other, 18, 1); }
        if (level is not (6 or 20))
        {
            var down = Floor(); Stair(down, 19, 2); MapPosition other; do { other = Floor(); } while (Visible(other, down)); Stair(other, 19, 3);
        }
        if (clearGenerationFlag) data[0x4eb7] &= 127;
        ItemStore.Put32(data, 0x4eb2, random); return objects;
    }
}
