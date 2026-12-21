using System.Buffers.Binary;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

internal static class EpisodeTwoApplicationSaveRecovery
{
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
    const int InventoryOffset = 1010;

    public static RecoveredEpisodeTwoStartWorld Create(NeImage image, ReadOnlySpan<byte> input) => Create(image, input, coldStart: false);

    public static RecoveredEpisodeTwoStartWorld CreateCold(NeImage image, ReadOnlySpan<byte> input)
    {
        return Create(image, input, coldStart: true);
    }

    static RecoveredEpisodeTwoStartWorld Create(NeImage image, ReadOnlySpan<byte> input, bool coldStart)
    {
        if (image.Sha256 != SourceHash) throw new InvalidDataException("Episode Two application-save recovery is established only for the supplied executable.");
        if (input.Length < 256 || input.Length > 1_048_576 || Word(input, 0) != 0x7777 || input[2] != 1 || input[3] != 1 ||
            input[5] != 0x43 || Word(input, 8) != 128)
            throw new InvalidDataException("Unrecognized Episode Two version-one variant-one application save.");
        byte[] save = input.ToArray();
        int stateOffset = Word(save, 12), stateEnd = Word(save, 16), shopsOffset = Word(save, 20), shopsEnd = Word(save, 24);
        int cacheTableOffset = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(save.AsSpan(28)));
        int listsOffset = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(save.AsSpan(32)));
        int inventoryEnd = stateOffset - 15, auxiliaryOffset = stateEnd, auxiliaryEnd = shopsOffset - 256;
        if (stateOffset < InventoryOffset || stateEnd != stateOffset + 64 || inventoryEnd > save.Length || stateEnd > save.Length ||
            auxiliaryEnd < auxiliaryOffset || shopsEnd < shopsOffset || shopsEnd > save.Length ||
            shopsOffset != auxiliaryEnd + 256 || cacheTableOffset != shopsEnd + 198 ||
            listsOffset < cacheTableOffset || listsOffset > save.Length - 4)
            throw new InvalidDataException("Invalid Episode Two application-save block offsets.");
        ushort savedActiveLevel = Word(save, stateOffset + 15);
        // Older managed saves encoded fresh origin directly as mode zero.
        bool markedFresh = savedActiveLevel <= 27 && Word(save, stateOffset) == 1 &&
            save.AsSpan(stateOffset + 48, 4).SequenceEqual("C2F1"u8) &&
            (savedActiveLevel < 2 || save.AsSpan(stateOffset + 56, 4).SequenceEqual("C2R1"u8));
        bool fresh = markedFresh || (savedActiveLevel <= 27 && Word(save, stateOffset) == 0);
        if (savedActiveLevel > 27)
            throw new NotSupportedException("Episode Two application-save loading is recovered only for levels zero through twenty-seven."); // recovery-guard: e2-application-save
        bool managedImport = !fresh && save.AsSpan(stateOffset + 56, 4).SequenceEqual("C2R1"u8) &&
            (savedActiveLevel == 0 || shopsEnd > shopsOffset + 12 * 14);
        bool freshTown = fresh && savedActiveLevel == 0;
        byte[] data = new byte[65536];
        (coldStart && !fresh ? image.Relocated(image.Segments[27]) : image.Data(image.Segments[27])).CopyTo(data, 0);
        var records = new Dictionary<ushort, byte[]>(); ushort nextHandle = 0x6000;
        ushort Allocate(byte[] record)
        {
            if (nextHandle > ushort.MaxValue - 2) throw new NotSupportedException("Episode Two application-save heap handles are exhausted.");
            ushort handle = nextHandle; nextHandle += 2;
            if (!records.TryAdd(handle, record)) throw new InvalidDataException("Duplicate Episode Two application-save heap handle.");
            return handle;
        }

        ushort playerHandle = InventoryStorage.Decode(save.AsSpan(InventoryOffset, inventoryEnd - InventoryOffset), Allocate, out int inventoryBytes);
        if (playerHandle == 0 || inventoryBytes != inventoryEnd - InventoryOffset)
            throw new InvalidDataException("Invalid Episode Two application-save player inventory.");
        Put(data, 0x4ef0, playerHandle);
        var player = new RecoveredEpisodeTwoNewPlayer(data, playerHandle, records);
        RecoveredEpisodeTwoStartWorld initialWorld;
        if (fresh || savedActiveLevel is 1 or 2 or 3 or 4 || (coldStart || managedImport) && savedActiveLevel == 0)
        {
            RecoveredEpisodeTwoStartArea coldArea = EpisodeTwoStartAreaRecovery.Read(image, 0);
            initialWorld = new(player, coldArea.Width, coldArea.Height, coldArea.Start,
                new Dictionary<byte, byte[]>(), new Dictionary<byte, ushort>());
        }
        else initialWorld = EpisodeTwoStartWorldRecovery.Create(image, player);
        var items = new ItemStore(initialWorld, image);

        save.AsSpan(128, 128).CopyTo(data.AsSpan(0x4dee));
        EpisodeTwoImportRules.ApplyCoreBlocks(data, save.AsSpan(256, InventoryOffset - 256));
        EpisodeTwoImportRules.ApplyFixedFields(data, save.AsSpan(inventoryEnd, 15));
        EpisodeTwoImportRules.ApplyStateBlock(data, save.AsSpan(stateOffset, 64), partOne: false);
        if (markedFresh) Put(data, 0x4fce, 0);
        if ((savedActiveLevel >= 2 || markedFresh || managedImport) && save.AsSpan(stateOffset + 56, 4).SequenceEqual("C2R1"u8))
            save.AsSpan(stateOffset + 60, 4).CopyTo(data.AsSpan(0x4fca));
        int auxiliaryBytes = EpisodeTwoImportRules.ApplyAuxiliaryBlock(data, items, save.AsSpan(auxiliaryOffset, auxiliaryEnd - auxiliaryOffset));
        if (auxiliaryOffset + auxiliaryBytes != auxiliaryEnd)
            throw new InvalidDataException("Unexpected bytes after Episode Two application-save auxiliary data.");

        const int shopCount = 12, shopTableOffset = 0x42a, shopRecordLength = 14;
        if (shopsEnd - shopsOffset < shopCount * shopRecordLength)
            throw new InvalidDataException("Truncated Episode Two application-save shop table.");
        save.AsSpan(shopsOffset, shopCount * shopRecordLength).CopyTo(data.AsSpan(shopTableOffset));
        int shopCursor = shopsOffset + shopCount * shopRecordLength;

        int cacheWindowOffset = shopsEnd;
        if (cacheTableOffset != cacheWindowOffset + 198) throw new InvalidDataException("Episode Two cache table moved past its native window block.");
        int offsetsEnd = cacheTableOffset + 29 * 4, metadataEnd = offsetsEnd + 28 * 36, timestampsEnd = metadataEnd + 28 * 4;
        if (timestampsEnd > save.Length || cacheTableOffset > listsOffset - 29 * 4)
            throw new InvalidDataException("Truncated Episode Two cache tables.");
        var cacheOffsets = new uint[29];
        for (int i = 0; i < cacheOffsets.Length; i++) cacheOffsets[i] = BinaryPrimitives.ReadUInt32LittleEndian(save.AsSpan(cacheTableOffset + i * 4));
        // Payloads are ordered by floor number. A saved Level 12 can precede active Level 13.
        int firstCache = fresh ? Array.FindIndex(cacheOffsets, offset => offset != 0) : 0;
        if (firstCache < 0 || cacheOffsets[firstCache] != timestampsEnd || cacheOffsets[28] != listsOffset ||
            cacheOffsets.Take(28).Where(value => value != 0).Zip(cacheOffsets.Take(28).Where(value => value != 0).Skip(1),
                (left, right) => right > left).Any(isIncreasing => !isIncreasing))
            throw new InvalidDataException("Invalid Episode Two level-cache offset table.");
        save.AsSpan(offsetsEnd, 28 * 36).CopyTo(data.AsSpan(0x3d96));
        save.AsSpan(metadataEnd, 28 * 4).CopyTo(data.AsSpan(0x4f48));
        ushort activeLevel = Word(data, 0x0096);
        int activeDescriptor = 0x3d96 + activeLevel * 36;
        ushort activeMemoryHandle = Word(data, activeDescriptor + 6), activeDiskHandle = Word(data, activeDescriptor + 8);
        if (activeLevel != savedActiveLevel || activeMemoryHandle == 0 || activeDiskHandle != 0)
            throw new NotSupportedException("This Episode Two save requires an active memory-backed level cache.");

        var savedLevelCaches = new Dictionary<ushort, byte[]>();
        var seenCacheHandles = new HashSet<ushort>();
        byte[]? activeCache = null;
        for (int level = 0; level < 28; level++)
        {
            int descriptor = 0x3d96 + level * 36;
            ushort memoryHandle = Word(data, descriptor + 6), diskHandle = Word(data, descriptor + 8);
            uint offset = cacheOffsets[level];
            if (diskHandle != 0) throw new NotSupportedException("Episode Two disk-backed saved caches are not recovered.");
            if (memoryHandle == 0)
            {
                if (offset != 0) throw new InvalidDataException($"Episode Two cache level{level} has a payload without a memory handle.");
                continue;
            }
            if (offset == 0 || !seenCacheHandles.Add(memoryHandle))
                throw new InvalidDataException($"Episode Two cache level{level} has a missing offset or duplicate handle.");
            uint nextOffset = cacheOffsets.Skip(level + 1).FirstOrDefault(value => value != 0);
            if (nextOffset == 0 || offset < timestampsEnd || nextOffset <= offset || nextOffset > listsOffset)
                throw new InvalidDataException($"Episode Two cache level{level} payload range is invalid.");
            byte[] payload = save.AsSpan(checked((int)offset), checked((int)(nextOffset - offset))).ToArray();
            if (level == activeLevel) activeCache = payload;
            else savedLevelCaches.Add(memoryHandle, payload);
        }
        byte[] cache = activeCache ?? throw new InvalidDataException($"Episode Two save has no active level{activeLevel} cache payload.");
        RecoveredEpisodeTwoStartArea? area = null;
        Dictionary<byte, byte[]> objects;
        Dictionary<byte, ushort> objectHandles;
        bool HasCache(int level) => savedLevelCaches.ContainsKey(Word(data, 0x3d9c + level * 36));
        bool HasReturnedArchway()
        {
            byte[] payload = savedLevelCaches[Word(data, 0x3de4)];
            ushort handle = 1;
            var floor = LevelStorage.Decode(payload, _ => handle++, _ => { }, out int consumed);
            const int arch = (23 * 64 + 12) * 3;
            int index = floor.Map[arch + 2];
            return consumed == payload.Length && index > 37 && index % 35 == 2 &&
                floor.Map[arch] == 0x61 && floor.Map[arch + 64 * 3] == 0x61 &&
                floor.Map[arch + 64 * 3 + 2] == index - 1 && floor.Objects.ContainsKey((byte)index) &&
                floor.Objects.ContainsKey((byte)(index - 1));
        }
        bool HasTriggeredTrapdoor(int level, byte kind)
        {
            byte[] source = level == activeLevel ? cache : savedLevelCaches[Word(data, 0x3d9c + level * 36)];
            ushort handle = 1;
            var floor = LevelStorage.Decode(source, _ => handle++, _ => { }, out int consumed);
            return consumed == source.Length && Enumerable.Range(0, floor.Map.Length / 3).Any(i =>
                (floor.Map[i * 3] == 0x22 || kind == 22 && floor.Map[i * 3] == 0x3d) &&
                floor.Objects.TryGetValue(floor.Map[i * 3 + 2], out var trap) &&
                trap.Length >= 5 && trap[4] == (kind | 0x80));
        }
        bool ValidDeepCaches()
        {
            int first = HasCache(3) ? 3 : HasCache(4) ? 4 : HasCache(5) ? 5 : HasCache(7) ? 7 : HasCache(8) ? 8 : 12;
            // A first visit can leave Level 3 cached without the fixed Level 2 archway.
            if (first == 3 && !HasTriggeredTrapdoor(3, 22)) return false;
            int previous = first - 1;
            for (int level = first; level <= 27; level++)
            {
                if (level != activeLevel && !HasCache(level)) continue;
                if (level > previous + 1)
                {
                    // Only a triggered random trapdoor can skip one or two unvisited floors.
                    if (previous < first || previous == 3 || previous is >= 5 and < 12 || level > previous + 3) return false;
                    if (!HasTriggeredTrapdoor(previous, 11)) return false;
                }
                previous = level;
            }
            return !Enumerable.Range(0, first).Any(HasCache);
        }
        if (fresh && (savedLevelCaches.Count != 0 || activeLevel >= 14) && !(activeLevel switch
            {
                >= 1 and <= 3 when HasCache(0) && savedLevelCaches.Count == 3 =>
                    Enumerable.Range(0, 4).All(level => level == activeLevel || HasCache(level)),
                1 or 2 when HasCache(0) => savedLevelCaches.Count == 27 &&
                    Enumerable.Range(0, 28).All(level => level == activeLevel || HasCache(level)),
                3 or 4 when HasCache(2) => savedLevelCaches.Count is 1 or 2 &&
                    Enumerable.Range(2, savedLevelCaches.Count + 1).All(level => level == activeLevel || HasCache(level)) &&
                    HasReturnedArchway(),
                >= 4 and <= 11 when HasCache(3) => ValidDeepCaches(),
                >= 5 and <= 11 when HasCache(4) => ValidDeepCaches(),
                >= 6 and <= 11 when HasCache(5) => ValidDeepCaches(),
                >= 8 and <= 11 when HasCache(7) => ValidDeepCaches(),
                >= 9 and <= 11 when HasCache(8) => ValidDeepCaches(),
                <= 11 => savedLevelCaches.Count <= 27 - activeLevel &&
                    Enumerable.Range(activeLevel + 1, savedLevelCaches.Count).All(HasCache),
                >= 12 and <= 27 => ValidDeepCaches(),
                _ => false
            }))
            throw new InvalidDataException("Unexpected inactive cache for a fresh Episode Two character.");
        if (activeLevel == 1 && !fresh)
        {
            area = EpisodeTwoStartAreaRecovery.Read(image, 1);
            // The connector releases level-zero objects before allocating the two corridor records.
            ushort next = checked((ushort)(items.NextHandle + EpisodeTwoStartAreaRecovery.Read(image, 0).Objects.Length * 2));
            ushort handle = Word(data, 0x3d9c) == 0xa000 ? (ushort)0x6056 : next;
            RestoredLevel restored = LevelStorage.DecodeUnoccupied(cache, _ => { ushort current = handle; handle = checked((ushort)(handle + 2)); return current; }, out int cacheBytes);
            if (cacheBytes != cache.Length || restored.EffectQueueHandle != 0 || !restored.Map.AsSpan().SequenceEqual(area.Map) ||
                restored.Objects.Count != area.Objects.Length || !savedLevelCaches.ContainsKey(Word(data, 0x3d9c)) ||
                Word(data, 0x038a) != area.Width || Word(data, 0x0388) != area.Height ||
                data[0x4e23] >= area.Width || data[0x4e22] >= area.Height || restored.SavedClock != ItemStore.Read32(data, 0x3d0a))
                throw new InvalidDataException("Invalid Episode Two level-one corridor cache.");
            restored.Map.CopyTo(data, 0x0cf2);
            restored.LocalState.CopyTo(data, 0x4ee6);
            data.AsSpan(0x4a66, 512).Clear();
            Put(data, activeDescriptor + 6, 0);
            objects = restored.Objects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            objectHandles = restored.ObjectHandles.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var item in area.Objects)
            {
                if (!objects.TryGetValue(item.Index, out var record) || !record.AsSpan().SequenceEqual(item.State.ToArray()))
                    throw new InvalidDataException("Invalid Episode Two level-one object.");
                Put(data, 0x4a66 + item.Index * 2, objectHandles[item.Index]);
            }
            // Reserve the two corridor handles before loading merchant records.
            items.RestoreNextHandle(managedImport ? handle : next);
        }
        else if (activeLevel <= 1)
        {
            RestoredLevel restored = LevelStorage.DecodeUnoccupied(cache, items.Allocate, out int cacheBytes);
            if (cacheBytes != cache.Length || restored.EffectQueueHandle != 0)
                throw new NotSupportedException("Episode Two application-save actor or queued-effect caches are not recovered.");
            area = EpisodeTwoStartAreaRecovery.Read(image, activeLevel);
            if (activeLevel == 0 && (!freshTown || restored.Objects.Count <= 33) && (!restored.Map.AsSpan().SequenceEqual(area.Map) || restored.Objects.Count != 33 ||
                !restored.Objects.Keys.Order().SequenceEqual(Enumerable.Range(1, 33).Select(index => (byte)index))))
                throw new NotSupportedException("Episode Two start-map rebinding is recovered only for the captured unmodified level-zero layout.");
            if ((fresh || managedImport) && restored.SavedClock != ItemStore.Read32(data, 0x3d0a))
                throw new InvalidDataException("Fresh Episode Two cache clock differs from the save header.");
            byte[] mapTable = cache.AsSpan(16).ToArray();
            _ = LevelMapStorage.Decode(mapTable, out int mapBytes);
            // Town saves omit the freed map records. Their old handles can alias newly loaded items.
            ushort freeList = activeLevel == 0 ? (ushort)0 : Word(mapTable, mapBytes);
            restored.Map.CopyTo(data, 0x0cf2);
            restored.LocalState.CopyTo(data, 0x4ee6);
            BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x3d0a), restored.SavedClock);
            data.AsSpan(0x4a66, 512).Clear(); Put(data, 0x4a66, freeList);
            foreach (var pair in restored.ObjectHandles) Put(data, 0x4a66 + pair.Key * 2, pair.Value);
            data.AsSpan(activeDescriptor + 6, 4).Clear();
            objects = restored.Objects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            objectHandles = restored.ObjectHandles.ToDictionary(pair => pair.Key, pair => pair.Value);
        }
        else
        {
            if (activeLevel is 2 or 3 or 4 || fresh && activeLevel is >= 5 and <= 27)
            {
                int size = activeLevel == 2 ? 25 : activeLevel == 3 ? 48 : activeLevel == 4 ? 56 : 64;
                if (cache.Length < 16 || Word(data, 0x038a) != size || Word(data, 0x0388) != size ||
                    data[0x4e23] >= size || data[0x4e22] >= size || ItemStore.Read32(data, 0x3d0a) != ItemStore.Read32(cache, 0) ||
                    !fresh && Enumerable.Range(0, activeLevel).Any(i => !savedLevelCaches.ContainsKey(Word(data, 0x3d9c + 36 * i))))
                    throw new InvalidDataException($"Invalid Episode Two level {activeLevel} cache or connector state.");
            }
            data.AsSpan(0x0cf2, 0x3000).Clear(); data.AsSpan(0x4a66, 512).Clear();
            Put(data, 0x4fd2, 0); Put(data, 0x425a, 0);
            var emptyDestination = initialWorld with
            {
                Player = initialWorld.Player with { Data = data, Items = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value) },
                Width = checked((short)Word(data, 0x038a)), Height = checked((short)Word(data, 0x0388)),
                Start = new MapPosition(data[0x4e23], data[0x4e22]),
                MapObjects = new Dictionary<byte, byte[]>(), ObjectHandles = new Dictionary<byte, ushort>()
            };
            RecoveredEpisodeTwoStartWorld restored = EpisodeTwoLevelCacheRecovery.Decode(cache, emptyDestination, items, out int cacheBytes);
            if (cacheBytes != cache.Length) throw new InvalidDataException($"C2 active level{activeLevel} cache has trailing bytes.");
            // Slot zero is a spare allocation. The cache stores its old handle but no record to rebind.
            if (managedImport || fresh && activeLevel is 2 or 3 or 4 || coldStart) Put(data, 0x4a66, 0);
            if (activeLevel >= 3 && save.AsSpan(stateOffset + 52, 8).SequenceEqual("C2O1C2R1"u8))
            {
                ReadOnlySpan<byte> order = save.AsSpan(auxiliaryEnd, 256);
                ushort rosterHandle = Word(data, 0x4fd2);
                if (order[0] == 0 || !items.Records.TryGetValue(rosterHandle, out byte[]? roster) ||
                    Word(roster, 0) != order[0] || roster.Length < 4 + order[0] * 2)
                    throw new InvalidDataException("Invalid saved creature count.");
                var remaining = Enumerable.Range(0, order[0]).Select(i => Word(roster, 4 + 2 * i)).ToHashSet();
                for (int i = 0; i < order[0]; i++)
                {
                    if (!restored.MapObjects.TryGetValue(order[i + 1], out var obj) ||
                        !remaining.Remove((ushort)(Word(obj, 0) & 0xfffe)))
                        throw new InvalidDataException("Invalid saved creature order.");
                    Put(roster, 4 + 2 * i, (ushort)(Word(obj, 0) & 0xfffe));
                }
            }
            objects = restored.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            objectHandles = restored.ObjectHandles.ToDictionary(pair => pair.Key, pair => pair.Value);
            if (coldStart || activeLevel is 2 or 3 or 4 || activeLevel is >= 7 and <= 20) Put(data, 0x3d96 + activeLevel * 36 + 6, 0);
            else savedLevelCaches.Add(activeMemoryHandle, cache);
        }

        int listBytes = EpisodeTwoImportRules.ApplyEpisodeTwoSaveCollections(data, items, save.AsSpan(listsOffset));
        if (!fresh && activeLevel == 1 && objectHandles.Values.Any(items.Records.ContainsKey))
            throw new InvalidDataException("Episode Two corridor object overlaps a player record.");
        if (listsOffset + listBytes != save.Length)
            throw new InvalidDataException("Unexpected bytes after Episode Two application-save lists.");

        if (activeLevel != 0)
        {
            if (!fresh && !managedImport && Enumerable.Range(0, shopCount).Any(i =>
                ItemStore.Read32(data, shopTableOffset + i * shopRecordLength + 10) != 0))
                throw new NotSupportedException("Imported Episode Two active-floor merchant records are not recovered."); // recovery-guard: e2-application-save
            ReadShops();
            if (fresh && activeLevel == 1)
            {
                var objectRecords = objectHandles.Values.ToHashSet();
                var inventory = items.Records.Where(r => !objectRecords.Contains(r.Key)).ToDictionary();
                var corridor = new RecoveredEpisodeTwoStartWorld(new(data, playerHandle, inventory),
                    64, 40, new(data[0x4e23], data[0x4e22]), objects, objectHandles, savedLevelCaches);
                if (HasCache(2))
                {
                    if (Word(data, 0x38a) != 64 || Word(data, 0x388) != 40 || data[0x4e23] >= 64 || data[0x4e22] >= 40 ||
                        !data.AsSpan(0xcf2, 0x3000).SequenceEqual(area!.Map) || objects.Count != area.Objects.Length ||
                        area.Objects.Any(o => !objects.TryGetValue(o.Index, out var obj) || !obj.AsSpan().SequenceEqual(o.State.ToArray())))
                        throw new InvalidDataException("Invalid Episode Two return corridor.");
                }
                else if (objects.Count == 35) EpisodeTwoLevelTransitionRecovery.RequireLevelOneMovementSource(image, corridor);
                else EpisodeTwoLevelTransitionRecovery.RequireReenteredLevelOneReturnSource(image, corridor);
                return corridor;
            }
            var activePlayer = new RecoveredEpisodeTwoNewPlayer(data, playerHandle,
                items.Records.ToDictionary(pair => pair.Key, pair => pair.Value));
            return new(activePlayer, checked((short)Word(data, 0x038a)), checked((short)Word(data, 0x0388)),
                new MapPosition(data[0x4e23], data[0x4e22]), objects, objectHandles, savedLevelCaches);
        }
        void ReadShops()
        {
            for (int shop = 0; shop < shopCount; shop++)
            {
                int offset = shopTableOffset + shop * shopRecordLength;
                ushort title = Word(data, offset + 10);
                if (title != 0)
                {
                    if (shopCursor >= shopsEnd) throw new InvalidDataException("Truncated Episode Two merchant title.");
                    int length = save[shopCursor++];
                    if (shopsEnd - shopCursor < length) throw new InvalidDataException("Truncated Episode Two merchant title bytes.");
                    byte[] text = new byte[length + 1]; save.AsSpan(shopCursor, length).CopyTo(text); shopCursor += length;
                    Put(data, offset + 10, items.Allocate(text));
                }
                if (Word(data, offset + 12) != 0)
                {
                    ushort stock = InventoryStorage.Decode(save.AsSpan(shopCursor, shopsEnd - shopCursor), items.Allocate, out int stockBytes);
                    if (stock == 0) throw new InvalidDataException("Episode Two merchant stock resolved to a null handle.");
                    shopCursor += stockBytes; Put(data, offset + 12, stock);
                }
            }
            if (shopCursor != shopsEnd) throw new InvalidDataException("Unexpected bytes after Episode Two merchant records.");
        }

        if (freshTown || managedImport && activeLevel == 0)
        {
            bool townPiles = EpisodeTwoStartAreaRecovery.MatchesTownWithPiles(area!, data.AsSpan(0xcf2), objects);
            if (Word(data, 0x038a) != area!.Width || Word(data, 0x0388) != area.Height ||
                data[0x4e23] >= area.Width || data[0x4e22] >= area.Height ||
                !townPiles && area.Objects.Any(o => !objects.TryGetValue(o.Index, out var obj) || !obj.AsSpan().SequenceEqual(o.State.ToArray())))
                throw new InvalidDataException("Invalid Episode Two fresh town layout.");
            ReadShops();
            var objectRecords = objectHandles.Values.ToHashSet();
            var inventory = items.Records.Where(r => !objectRecords.Contains(r.Key)).ToDictionary();
            var town = new RecoveredEpisodeTwoStartWorld(new(data, playerHandle, inventory),
                area.Width, area.Height, area.Start, objects, objectHandles, savedLevelCaches);
            if (!townPiles && objects.Count > area.Objects.Length)
                EpisodeTwoLevelTransitionRecovery.RequireReturnedLevelZeroSource(image, town);
            return town;
        }
        area!.Map.CopyTo(data, 0x0cf2);
        byte[] areaData = image.Data(image.Segments[21]);
        if (areaData.Length < 0x25e + 0x0c00) Array.Resize(ref areaData, 0x25e + 0x0c00);
        int rebuiltObjectCount = coldStart ? area.Objects.Length : 28;
        for (int i = 0; i < rebuiltObjectCount; i++)
        {
            SceneObject source = area.Objects[i];
            int cell = 0x0cf2 + (source.Position.Y * 64 + source.Position.X) * 3;
            areaData.AsSpan(0xb1 + i * 13 + 2, 3).CopyTo(data.AsSpan(cell, 3));
            if (!coldStart && i == 27) continue;
            byte index = checked((byte)(34 + i));
            byte[] record = source.State.ToArray(); ushort handle = items.Allocate(record);
            objects.Add(index, record); objectHandles.Add(index, handle);
            Put(data, 0x4a66 + index * 2, handle); data[cell + 2] = index;
        }
        for (int i = rebuiltObjectCount; i < area.Objects.Length; i++)
        {
            SceneObject source = area.Objects[i];
            int tile = source.Position.Y * 64 + source.Position.X;
            data[0x0cf2 + tile * 3] = areaData[0x25e + tile];
            data[0x0cf2 + tile * 3 + 1] = 6;
        }
        ReadShops();
        Put(data, 0x4a66, 0);
        if (coldStart && activeLevel == 0)
            InitializeColdStartPosition(image, data, items);
        var restoredPlayer = new RecoveredEpisodeTwoNewPlayer(data, playerHandle, items.Records.ToDictionary(pair => pair.Key, pair => pair.Value));
        return new(restoredPlayer, checked((short)Word(data, 0x038a)), checked((short)Word(data, 0x0388)), area.Start,
            objects, objectHandles, savedLevelCaches);
    }

    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
    static void Put(Span<byte> data, int offset, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(data[offset..], value);

    static void InitializeColdStartPosition(NeImage image, byte[] data, ItemStore items)
    {
        uint state = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4FCA));
        RandomStep row = EpisodeTwoRandomRules.Next(state, Word(data, 0x0388));
        RandomStep column = EpisodeTwoRandomRules.Next(row.State, Word(data, 0x038A));
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4FCA), column.State);

        byte[] definitions = image.Data(image.Segments[17]);
        if (definitions.Length < 0x4F4) throw new InvalidDataException("Episode Two tile definitions are truncated during cold-load placement.");
        int height = Word(data, 0x0388), width = Word(data, 0x038A);
        int y = row.Value, x = column.Value;
        for (int scanned = 0; scanned < height * width; scanned++)
        {
            int cell = 0x0CF2 + (y * 64 + x) * 3;
            byte terrain = data[cell];
            byte tileFlags = definitions[0xF6 + terrain * 4];
            int appearance = tileFlags & 0x3F;
            if (appearance == 0x30) appearance = data[0x411F + terrain];
            bool passable = appearance != 0 && terrain is >= 0x67 and <= 0x80 && data[cell + 2] != 0 || (tileFlags & 0x80) != 0;
            byte objectIndex = data[cell + 2];
            bool occupied = passable && objectIndex != 0 &&
                Word(items.Record(Word(data, 0x4A66 + objectIndex * 2)), 0) != 0;
            if (passable && !occupied)
            {
                data[0x4E22] = checked((byte)y);
                data[0x4E23] = checked((byte)x);
                data[0x4E24] = checked((byte)y);
                data[0x4E25] = checked((byte)x);
                return;
            }
            if (++x == width)
            {
                x = 0;
                if (++y == height) y = 0;
            }
        }
        throw new NotSupportedException("Episode Two cold-load start-position search found no native-valid floor cell.");
    }
}
