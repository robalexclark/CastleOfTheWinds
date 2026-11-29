using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class ItemStoreSelfTest
{
    public static void Run(NeImage[] games) { CheckNativeHeapRollback(); CheckMapObjectTransfer(games); Run(games, false); Run(games, true); Run(games, true, true); Run(games, true, false, true); CheckWorldEffectTransition(games); VerifyEpisodeTwoLevelCache(games); }
    static void CheckNativeHeapRollback()
    {
        byte[] data = new byte[65536];
        NativeLocalHeap.Initialize(data, 0x1000, 0x1400, 0x1000);
        var heap = new NativeLocalHeap(data, ItemStore.Word(data, 6));
        ushort handle = heap.AllocateHandle(8, 0x42);
        void RefusesWithoutMutation(Action action)
        {
            byte[] before = data.ToArray();
            try { action(); }
            catch (NotSupportedException)
            {
                if (!data.SequenceEqual(before)) throw new InvalidOperationException("Heap refusal changed its data.");
                return;
            }
            throw new InvalidOperationException("Expected an unsupported heap operation.");
        }
        RefusesWithoutMutation(() => heap.AllocateHandle(0xfffe, 0x42));
        RefusesWithoutMutation(() => heap.Reallocate(handle, 0x1000, 0x42, "native-default-code1"));
        var failedResize = new NativeLocalHeap(data, ItemStore.Word(data, 6), "native-default-code1", 0x1400, _ => null);
        RefusesWithoutMutation(() => failedResize.AllocateHandle(0x2000, 0x42));
        if (failedResize.SegmentSize != 0x1400) throw new InvalidOperationException("Failed resize changed the segment size.");
        ItemStore.Put(data, ItemStore.Word(data, 6) + 0x20, (ushort)0);
        bool proposed = false;
        var noCallback = new NativeLocalHeap(data, ItemStore.Word(data, 6), "none", 0x1400, size => { proposed = true; return size; });
        RefusesWithoutMutation(() => noCallback.AllocateHandle(0x2000, 0x42));
        if (proposed) throw new InvalidOperationException("Heap without a growth callback requested a resize.");
        data[handle + 2] = 15;
        RefusesWithoutMutation(() => { heap.Compact(0x2000, "unknown"); });
        heap.Lock(handle, "lock");
        RefusesWithoutMutation(() => heap.Reallocate(handle, 0, 2, "none"));
        heap.Lock(handle, "unlock");
        ItemStore.Put(data, ItemStore.Word(data, 6) + 0x20, (ushort)0x1000);
        RefusesWithoutMutation(() => heap.Reallocate(handle, 0, 2, "return-zero-no-mutation"));
        byte[] pressure = new byte[65536];
        NativeLocalHeap.Initialize(pressure, 0x1000, 0x1400, 0x1000);
        var pressureHeap = new NativeLocalHeap(pressure, ItemStore.Word(pressure, 6), "native-default-code1");
        ushort source = pressureHeap.AllocateHandle(100, 0x0f02);
        for (int i = 0; i < 3; i++) pressureHeap.AllocateHandle(100, 2);
        byte[] beforePressure = pressure.ToArray();
        try { pressureHeap.Reallocate(source, 440, 0x42, "native-default-code1"); }
        catch (NotSupportedException error) when (error.Message.Contains("source is discarded"))
        {
            if (!pressure.SequenceEqual(beforePressure)) throw new InvalidOperationException("Discarded source refusal changed the heap.");
            return;
        }
        throw new InvalidOperationException("Expected atomic refusal when reallocation discards its source.");
    }
    static void CheckMapObjectTransfer(NeImage[] games)
    {
        var world = OpeningGameRecovery.Create(games[0], [45, 45, 45, 45]);
        var store = new ItemStore(world, games[0]);
        byte[] record = new byte[8]; ushort handle = store.Allocate(record);
        var freed = new List<ushort>(); store.FreeObserver = freed.Add;
        store.DetachMapObject(handle);
        if (freed.Count != 0 || store.Records.ContainsKey(handle))
            throw new InvalidOperationException("Map ownership transfer must not free its native handle.");
        store.RetainMapObject(handle, record);
        if (!ReferenceEquals(store.Record(handle), record)) throw new InvalidOperationException("Map record ownership was not preserved.");
        store.Free(handle);
        if (!freed.SequenceEqual([handle])) throw new InvalidOperationException("Map object release must notify the allocator.");
        var levels = new LevelWorld(world, store, games[0]);
        byte[] indices = levels.World.MapObjects.Keys.Take(2).ToArray();
        if (indices.Length != 2) throw new InvalidOperationException("Expected two map objects for release check.");
        ushort retained = levels.ObjectHandles[indices[0]], released = levels.ObjectHandles[indices[1]];
        foreach (byte index in indices) Array.Clear(levels.World.MapObjects[index]);
        ItemStore.Put(world.Player.Data, 0x4960, 0); freed.Clear();
        if (!levels.RemoveIfEmpty(indices[0]) || ItemStore.Word(world.Player.Data, 0x4960) != retained || freed.Count != 0 ||
            !levels.RemoveIfEmpty(indices[1]) || !freed.SequenceEqual([released]))
            throw new InvalidOperationException("Map removal must retain the first free object and release the next.");
        ushort rollbackHandle = store.Allocate(new byte[22]); freed.Clear();
        try
        {
            levels.RunAtomically<int>(() => { store.Free(rollbackHandle); throw new InvalidOperationException("rollback probe"); });
            throw new InvalidOperationException("Expected rollback probe to fail.");
        }
        catch (InvalidOperationException error) when (error.Message == "rollback probe") { }
        if (freed.Count != 0 || !store.Records.ContainsKey(rollbackHandle))
            throw new InvalidOperationException("Rolled-back frees must not notify observers.");
        levels.RunAtomically(() => { store.Free(rollbackHandle); return 0; });
        if (!freed.SequenceEqual([rollbackHandle])) throw new InvalidOperationException("Committed frees must notify observers once.");
        byte third = levels.World.MapObjects.Keys.First(); ushort thirdHandle = levels.ObjectHandles[third];
        Array.Clear(levels.World.MapObjects[third]); freed.Clear();
        try
        {
            levels.RunAtomically<int>(() => { levels.RemoveIfEmpty(third); throw new InvalidOperationException("rollback probe"); });
            throw new InvalidOperationException("Expected rollback probe to fail.");
        }
        catch (InvalidOperationException error) when (error.Message == "rollback probe") { }
        if (freed.Count != 0 || levels.ObjectHandles[third] != thirdHandle)
            throw new InvalidOperationException("Rolled-back map releases must remain owned and unreported.");
        ushort observed = store.Allocate(new byte[22]);
        store.FreeObserver = _ => throw new InvalidOperationException("observer probe");
        try
        {
            levels.RunAtomically(() => { store.Free(observed); return 0; });
            throw new InvalidOperationException("Expected observer probe to fail.");
        }
        catch (InvalidOperationException error) when (error.Message == "observer probe") { }
        if (store.Records.ContainsKey(observed)) throw new InvalidOperationException("Observer failure must not undo a committed free.");
        ushort traced = store.Allocate(new byte[22]); freed.Clear(); store.FreeObserver = freed.Add;
        var priorTrace = OriginalRandomRules.Trace;
        OriginalRandomRules.Trace = (_, _, _) => throw new InvalidOperationException("trace probe");
        bool traceThrew = false;
        try
        {
            try { levels.RunAtomically(() => { _ = OriginalRandomRules.Next(1, 2); store.Free(traced); return 0; }); }
            catch (InvalidOperationException error) when (error.Message == "trace probe") { traceThrew = true; }
        }
        finally { OriginalRandomRules.Trace = priorTrace; }
        if (!traceThrew || store.Records.ContainsKey(traced) || !freed.SequenceEqual([traced]))
            throw new InvalidOperationException("A throwing RNG observer must not suppress a committed free notification.");
    }
    static void Run(NeImage[] games, bool occupiedTransitions, bool shieldTransitions = false, bool stairTransitions = false)
    {
        var world = OpeningGameRecovery.Create(games[0], [45, 45, 45, 45]); var store = new ItemStore(world, games[0]);
        store.CreditAdmittedQuantity(0, 1500); uint random = 0x12345678; var definitions = ItemDataRecovery.ReadBuilderSegment(games[0]);
        ushort Create(ShopItemRequest request) => store.Allocate(PlainItemFactoryRules.Create(request, definitions, ref random));
        ushort stock = ShopStockRules.Create(0, ItemStore.Word(world.Player.Data, 0x96), ShopDataRecovery.ReadCounts(games[0], 0), ShopDataRecovery.ReadFixedItems(games[0]),
            ref random, store.CreateContainer, Create, handle => store.Record(handle)[9] |= 1, (destination, item) => store.Append(destination, item));
        ItemStore.Put32(world.Player.Data, 0x4eb2, random); int trades = 0;
        for (int i = 0; i < 4; i++)
        {
            ushort item = store.Contents(stock)[0]; uint price = MerchantPricingRules.Buy(ItemStore.Read32(store.Record(item), 2),
                unchecked((short)ItemStore.Word(world.Player.Data, 0x528)), ItemStore.Word(world.Player.Data, 0x4c60), ItemStore.Word(world.Player.Data, 0xaa));
            if (CurrencyRules.WalletTotal(store.Wallet()) < price) break;
            store.Remove(stock, item);
            if (!store.Append(store.PlayerSlot(13), item) || !store.Pay(price)) throw new InvalidOperationException("Expected original bag purchase failed.");
            trades++;
        }
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); var output = new byte[4];
        foreach (var pair in store.Records.OrderBy(pair => pair.Key))
        {
            BinaryPrimitives.WriteUInt16LittleEndian(output, pair.Key); BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(2), (ushort)pair.Value.Length);
            hash.AppendData(output); hash.AppendData(pair.Value);
        }
        hash.AppendData(world.Player.Data.AsSpan(0x4d18, 2)); hash.AppendData(world.Player.Data.AsSpan(0x4c62, 4)); hash.AppendData(world.Player.Data.AsSpan(0x4eb2, 4));
        string actual = Convert.ToHexStringLower(hash.GetHashAndReset());
        if (trades != 3 || actual != "8e12cd39b2502c1e5e5c014f19ef43c99eaf0185f210e5cdd24409dc2b39cf06") throw new InvalidOperationException($"Integrated item ownership/currency differs from native execution: {actual}; trades {trades}.");
        ItemStore.Put(world.Player.Data, 0x52e, stock);
        ShopStockOwnershipRules.Transfer(world.Player.Data, world.MapObjects, true);
        uint savedClock = ItemStore.Read32(world.Player.Data, 0x3cfa); ItemStore.Put32(world.Player.Data, 0x3cfa, 12345678);
        var level = LevelStorage.EncodeUnoccupied(world.Player.Data, world.MapObjects, index => (ushort)(0x600e + index * 2), store.Record);
        if (Convert.ToHexStringLower(SHA256.HashData(level)) != "db348e8b89e3306211a1d92e1812472d9ff100d504a0553ca3636a03b3861599")
            throw new InvalidDataException("Complete town cache differs from native map, object table, stock ownership or recursive item serialization.");
        string diskFixture = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/disk-level-storage-oracle-episode-1.bin"));
        byte[] nativeDiskCache = File.ReadAllBytes(diskFixture);
        if (!level.AsSpan().SequenceEqual(nativeDiskCache)) throw new InvalidDataException("Native temporary-file cache bytes differ from the memory-cache encoder.");
        var restoredLevelRecords = new Dictionary<ushort, byte[]>(); ushort nextLevelHandle = 0x6100;
        ushort AllocateLevel(byte[] raw) { ushort handle = nextLevelHandle; nextLevelHandle += 2; restoredLevelRecords.Add(handle, raw); return handle; }
        var restoredLevel = LevelStorage.DecodeUnoccupied(nativeDiskCache, AllocateLevel, out int levelBytes);
        using (var restoredLevelHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
        {
            foreach (var pair in restoredLevelRecords)
            {
                BinaryPrimitives.WriteUInt16LittleEndian(output, pair.Key); BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(2), (ushort)pair.Value.Length);
                restoredLevelHash.AppendData(output); restoredLevelHash.AppendData(pair.Value);
            }
            var objectTable = new byte[512];
            foreach (var pair in restoredLevel.ObjectHandles) BinaryPrimitives.WriteUInt16LittleEndian(objectTable.AsSpan(pair.Key * 2), pair.Value);
            restoredLevelHash.AppendData(restoredLevel.Map); restoredLevelHash.AppendData(objectTable); restoredLevelHash.AppendData(restoredLevel.LocalState);
            BinaryPrimitives.WriteUInt32LittleEndian(output, restoredLevel.SavedClock); restoredLevelHash.AppendData(output);
            if (levelBytes != level.Length || restoredLevelRecords.Count != 37 || Convert.ToHexStringLower(restoredLevelHash.GetHashAndReset()) != "7141818d669135982fc8a5ebc4eda60a6228e93c5defabc7d1d3079ad5c9b1ee")
                throw new InvalidDataException("Complete town restoration differs from native records, handles, map, table, local state or saved clock.");
        }
        bool invalidLevelRejected = false;
        try { LevelStorage.DecodeUnoccupied(level[..^1], AllocateLevel, out _); } catch (InvalidDataException) { invalidLevelRejected = true; }
        if (!invalidLevelRejected || restoredLevelRecords.Count != 37) throw new InvalidDataException("Truncated level cache changed ownership.");
        ItemStore.Put32(world.Player.Data, 0x3cfa, savedClock); ShopStockOwnershipRules.Transfer(world.Player.Data, world.MapObjects, false);
        Console.WriteLine("PASS episode-one town cache: C# matches native memory and temporary-file bytes; 37-record decode preserves map, handles, stock, recursive items and timestamp.");
        void CheckStorage(ushort handle, string encodedHash, string decodedHash, Func<ushort, byte[]> read)
        {
            byte[] encoded = InventoryStorage.Encode(handle, read);
            if (Convert.ToHexStringLower(SHA256.HashData(encoded)) != encodedHash)
                throw new InvalidDataException("Recursive inventory cache differs from native serialization.");
            var restored = new Dictionary<ushort, byte[]>(); ushort next = 0x6000;
            ushort Allocate(byte[] raw) { ushort allocated = next; next += 2; restored.Add(allocated, raw); return allocated; }
            var names = new List<ushort>();
            ushort root = InventoryStorage.Decode(encoded.Concat(new byte[] { 9, 8 }).ToArray(), Allocate, out int consumed, observeNameAllocation: names.Add);
            foreach (ushort name in names)
                if (!restored.ContainsKey(name) || !restored.Values.Any(record => record.Length >= 8 && ItemStore.Word(record, 6) == name))
                    throw new InvalidDataException("Restored name allocation was not linked to an inventory item.");
            using var restoredHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            foreach (var pair in restored)
            {
                BinaryPrimitives.WriteUInt16LittleEndian(output, pair.Key); BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(2), (ushort)pair.Value.Length);
                restoredHash.AppendData(output); restoredHash.AppendData(pair.Value);
            }
            BinaryPrimitives.WriteUInt16LittleEndian(output, (ushort)consumed); restoredHash.AppendData(output.AsSpan(0, 2));
            if (root != 0x6000 || consumed != encoded.Length || Convert.ToHexStringLower(restoredHash.GetHashAndReset()) != decodedHash)
                throw new InvalidDataException("Recursive inventory restoration differs from native records, new handles, parent links or stream consumption.");
            int allocatedCount = restored.Count;
            bool rejected = false;
            int nameCount = names.Count;
            try { InventoryStorage.Decode(encoded[..^1], Allocate, out _, observeNameAllocation: names.Add); } catch (InvalidDataException) { rejected = true; }
            if (!rejected || restored.Count != allocatedCount || names.Count != nameCount) throw new InvalidDataException("Truncated inventory cache changed owned records or names.");
        }
        foreach (var (handle, encoded, decoded) in new (ushort, string, string)[]
        {
            (store.PlayerHandle, "eea7ac7c82fe27e1e584a9341e720041fe2478abeeb9ce5666f0f4641acf02ef", "42abcfd4e1d1a2384964f90f7c03a9dc1d170f777febea1ca5dc5476fd228763"),
            (store.PlayerSlot(13), "964afa0516ccac415a64398c5ab390d3482cf07a9dd57c6577e52d8b2c750e04", "def91711845c7df9cc44f3ccdf91603a4d29cba58be67644173daac8d4289340"),
            (store.PlayerSlot(14), "d522b714abc535a3c04a37650558ece76658fcc8cc3e3be88c9fc9aa8e86c4f3", "ca26a101a1babe1e7082f5e2de540cabcbc3ebf6138c7d5f9621fd6ee39bf5b5"),
            (stock, "19ae21a6721bd126249527a2a975d59acd720010c638ff1e7afd36ba140bc4df", "43c47f78e9bc6dde531153969238e6836041c6d74bcbe13ba549f6bd238580bf")
        }) CheckStorage(handle, encoded, decoded, store.Record);
        ushort pack = store.PlayerSlot(13), firstItem = store.Contents(pack)[0];
        ItemStore.Put(store.Record(pack), 6, 0x5ff0); ItemStore.Put(store.Record(firstItem), 6, 0x5ff0);
        byte[] ReadNamed(ushort handle) => handle == 0x5ff0 ? System.Text.Encoding.Latin1.GetBytes("Family heirloom\0") : store.Record(handle);
        CheckStorage(pack, "cefa75d6bf2d38ee6022997660c2f45918b39e51cb3be8dfb9c1a1ee2e1e9c32", "6e2589317b357f109ca9875ca755f8bfc8c725d263f13c6095d8bbfb2b5f81d1", ReadNamed);
        ItemStore.Put(store.Record(pack), 6, 0); ItemStore.Put(store.Record(firstItem), 6, 0);
        byte[] zeroSlot = ContainerFactoryRules.CreateEmpty(new(64, 0, 15, 3), definitions, ref random);
        byte[] zeroSlotCache = InventoryStorage.Encode(0x5ff0, _ => zeroSlot);
        var restoredZeroSlot = new Dictionary<ushort, byte[]>();
        ushort AllocateZeroSlot(byte[] raw) { restoredZeroSlot.Add(0x6000, raw); return 0x6000; }
        ushort zeroSlotRoot = InventoryStorage.Decode(zeroSlotCache, AllocateZeroSlot, out int zeroSlotBytes);
        if (zeroSlot.Length != 40 || zeroSlotCache.Length != 45 || !zeroSlotCache.AsSpan(40).SequenceEqual(new byte[5]) ||
            Convert.ToHexStringLower(SHA256.HashData(zeroSlotCache)) != "dd0615aaa2210cfd2350dc83016ecf5ede3ff4473ddc899d36a77dc577ee1beb" ||
            zeroSlotRoot != 0x6000 || zeroSlotBytes != 45 || !restoredZeroSlot[zeroSlotRoot].AsSpan().SequenceEqual(zeroSlotCache))
            throw new InvalidDataException("Native zero-slot container cache length/padding/restoration differs.");
        Console.WriteLine("PASS episode-one recursive inventory storage: native player, bag, purse, merchant stock, custom names and zero-slot container encode/restore with matching bytes, handles, parent links and stream consumption.");
        var levels = new LevelWorld(world, store, games[0]); world.Player.Data[0x4eb6] = 1; ItemStore.Put32(world.Player.Data, 0x3cfa, 12345678);
        string WorldHash(bool history = false)
        {
            using var transitionHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            foreach (var (offset, length) in new (int, int)[] { (0x96, 2), (0x480, 4), (0xce2, 0x3000), (0x4960, 512), (0x4d1c, 4), (0x4de0, 10), (0x4eb6, 2), (0x522, 140) })
                transitionHash.AppendData(levels.World.Player.Data.AsSpan(offset, length));
            if (history) transitionHash.AppendData(levels.World.Player.Data.AsSpan(0x4d2e, 16));
            var allRecords = store.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key])));
            if (levels.FreeObjectHandle != 0) allRecords = allRecords.Append(new(levels.FreeObjectHandle, new byte[8]));
            foreach (var pair in allRecords.OrderBy(pair => pair.Key))
            {
                BinaryPrimitives.WriteUInt16LittleEndian(output, pair.Key); BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(2), (ushort)pair.Value.Length);
                transitionHash.AppendData(output); transitionHash.AppendData(pair.Value);
            }
            return Convert.ToHexStringLower(transitionHash.GetHashAndReset());
        }
        foreach (var (destination, entry, expected) in new (ushort, ushort, string)[]
        {
            (1, 0, "71da445d4ad370a317a70dfc8eb67205d5eac42f112461b97efcb91606ed1d0f"),
            (0, 2, "462ec3a79179cee639b6de955dd278bb1128edfc89794528a69573fbd6f00016"),
            (1, 0, "080bf2c3b868e928cd620dc5e6a3aec6d96cd66462d7b70f652d70381878d634")
        })
        {
            ItemStore.Put(levels.World.Player.Data, 0x4c6e, 1);
            levels.Enter(destination, entry); string transitionActual = WorldHash();
            if (transitionActual != expected) throw new InvalidDataException($"Fixed-area transition differs from native world, map, ownership, handles, positions or story state: {transitionActual}.");
        }
        if (ItemStore.Word(levels.World.Player.Data, 0x3d8e) == 0 || ItemStore.Word(levels.World.Player.Data, 0x3d8e + 36) != 0)
            throw new InvalidDataException("Disk-mode transition did not retain only the pending level0 temporary cache.");
        ItemStore.Put(levels.World.Player.Data, 0x4c6e, 0);
        var storyData = levels.World.Player.Data; storyData[0x4d1c] = 31; storyData[0x4d1d] = 42;
        int storyCell = 0xce2 + (31 * 64 + 42) * 3; byte storyObject = storyData[storyCell + 2];
        ushort storyId = StoryEventRules.Begin(levels.World.MapObjects[storyObject], storyData.AsSpan(storyCell, 3), storyData.AsSpan(0x4d2e, 16));
        if (storyId != 1 || !levels.RemoveIfEmpty(storyObject)) throw new InvalidDataException("Farm story did not clear its original empty event object.");
        storyData[storyCell + 2] = 0;
        if (WorldHash(true) != "74cd92db885d88a233e91b40fd8df45197c59be6a5dfce65f409815e78ec60b4")
            throw new InvalidDataException("Farm story/history/free-object state differs from native execution.");
        levels.Enter(0, 2);
        if (WorldHash(true) != "a5825755e3a82601d80602d1ba7febfa49f1cd14de71c8be6c780825485a9332") throw new InvalidDataException("Farm story town return differs from native state.");
        if (ItemStore.Word(levels.World.Player.Data, 0x3d8e) != 0) throw new InvalidDataException("Disk cache token survived a successful level restore.");
        levels.Enter(1, 0);
        if (WorldHash(true) != "a60807805b95b7113887fcf7b904d4a7f7db039b78d767425bb94b956860a332") throw new InvalidDataException("Farm story removal/history did not persist through native cache restoration.");
        if (occupiedTransitions)
        {
            string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", stairTransitions ? "CastleOfTheWinds/evidence/ghidra/stair-transitions-episode-1.json" : shieldTransitions ? "CastleOfTheWinds/evidence/ghidra/shield-transitions-episode-1.json" : "CastleOfTheWinds/evidence/ghidra/occupied-transitions-episode-1.json"));
            using var oracle = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path));
            if (shieldTransitions)
            {
                foreach (ushort duration in new ushort[] { 1, 11, 3 }) PlayerExpiryQueue.Insert(levels.World.Player.Data, store, duration);
                ItemStore.Put(levels.World.Player.Data, 0x4d0e, unchecked((ushort)(ItemStore.Word(levels.World.Player.Data, 0x4d0e) + 18)));
            }
            ItemStore.Put32(levels.World.Player.Data, 0x4eb2, 0x12345678);
            foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
            {
                byte[] raw = levels.World.Player.Data;
                ItemStore.Put32(raw, 0x3cfa, ItemStore.Read32(raw, 0x3cfa) + trace.GetProperty("elapsed").GetUInt32());
                if (trace.TryGetProperty("injure", out var injure) && injure.GetBoolean())
                    foreach (byte[] obj in levels.World.MapObjects.Values)
                    {
                        ushort actor = ItemStore.Word(obj, 0); if (actor != 0) ItemStore.Put(store.Record(actor), 2, 1);
                    }
                ushort companion = 0;
                if (stairTransitions && trace.GetProperty("transfer").GetBoolean())
                {
                    ushort actor = levels.World.MapObjects.Values.Select(obj => ItemStore.Word(obj, 0)).Where(actor => actor != 0 && store.Record(actor)[1] == 7).Single();
                    byte[] entity = store.Record(actor); int y = entity[22], x = entity[23]; int playerY = y < 39 ? y + 1 : y - 1;
                    raw[0x4d1c] = (byte)playerY; raw[0x4d1d] = (byte)x;
                    bool up = trace.GetProperty("level").GetUInt16() == 1;
                    raw[0xce2 + (playerY * 64 + x) * 3] = up ? (byte)18 : (byte)19;
                    companion = levels.DetachStairCompanion(up);
                    if (companion != trace.GetProperty("selected").GetUInt16()) throw new InvalidDataException("Complete stair transfer selected a different actor.");
                }
                levels.Enter(trace.GetProperty("level").GetUInt16(), trace.GetProperty("entry").GetUInt16(), companion);
                using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                foreach (var range in oracle.RootElement.GetProperty("ranges").EnumerateArray()) digest.AppendData(raw.AsSpan(range[0].GetInt32(), range[1].GetInt32()));
                var records = store.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key])));
                if (levels.FreeObjectHandle != 0) records = records.Append(new(levels.FreeObjectHandle, new byte[8]));
                foreach (var pair in records.OrderBy(pair => pair.Key))
                {
                    BinaryPrimitives.WriteUInt16LittleEndian(output, pair.Key); BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(2), (ushort)pair.Value.Length);
                    digest.AppendData(output); digest.AppendData(pair.Value);
                }
                string observed = Convert.ToHexStringLower(digest.GetHashAndReset());
                if (observed != trace.GetProperty("sha256").GetString())
                {
                    byte[] expected = Convert.FromHexString(trace.GetProperty("data").GetString()!);
                    foreach (var range in oracle.RootElement.GetProperty("ranges").EnumerateArray())
                        if (!raw.AsSpan(range[0].GetInt32(), range[1].GetInt32()).SequenceEqual(expected.AsSpan(range[0].GetInt32(), range[1].GetInt32())))
                            throw new InvalidDataException($"Occupied transition level{trace.GetProperty("level")} data{range[0].GetInt32():x} differs at{Enumerable.Range(range[0].GetInt32(), range[1].GetInt32()).First(i => raw[i] != expected[i]):x}: {observed}.");
                    throw new InvalidDataException($"Occupied transition ownership differs: {observed}.");
                }
            }
            byte[] guardedData = levels.World.Player.Data;
            ItemStore.Put(guardedData, 0x4154, 0x1111); byte[] guarded = guardedData.ToArray();
            var owned = store.Records.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            bool rejected = false; try { levels.Enter(1, 0); } catch (NotSupportedException) { rejected = true; }
            if (!rejected || !guardedData.SequenceEqual(guarded) || owned.Count != store.Records.Count || owned.Any(pair => !pair.Value.SequenceEqual(store.Record(pair.Key))))
                throw new InvalidDataException("Unsupported occupied transition mutated world ownership or data.");
            Console.WriteLine(stairTransitions ? "PASS complete stair transfers: six native states match detachment, source save/free, destination restoration/arrival, subsequent revisits, all records, registration, clocks and ownership without duplicate creatures." : shieldTransitions ? "PASS Shield transitions: six complete native entry/departure/revisit states preserve global effect queues, defense and every owned record." : "PASS occupied transitions: six complete native entry/departure/revisit states match all heap records, map, handles, creatures, time, history and stock.");
            return;
        }
        uint secondRandom = 0x12345678;
        // The native constructor golden follows0494/1af4's clear, not reconstruction over a loaded town.
        levels.World.Player.Data.AsSpan(0xce2, 0x3000).Clear(); levels.World.Player.Data.AsSpan(0x4960, 512).Clear();
        var secondArea = SecondAreaRecovery.Read(games[0]);
        ItemStore.Put(levels.World.Player.Data, 0x96, 2);
        ItemStore.Put(levels.World.Player.Data, 0x480, (ushort)secondArea.Height);
        ItemStore.Put(levels.World.Player.Data, 0x482, (ushort)secondArea.Width);
        var second = SecondAreaBuilder.Create(games[0], levels.World with { MapObjects = new Dictionary<byte, byte[]>() }, store, ref secondRandom);
        using (var secondHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
        {
            foreach (var (offset, length) in new (int, int)[] { (0x96, 2), (0x480, 4), (0xce2, 0x3000), (0x4960, 512), (0x4d1c, 4), (0x4de0, 10), (0x4eb6, 2), (0x4eba, 2), (0x4eb2, 4) })
                secondHash.AppendData(second.World.Player.Data.AsSpan(offset, length));
            foreach (var pair in store.Records.Concat(second.Handles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, second.World.MapObjects[pair.Key]))).OrderBy(pair => pair.Key))
            {
                BinaryPrimitives.WriteUInt16LittleEndian(output, pair.Key); BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(2), (ushort)pair.Value.Length);
                secondHash.AppendData(output); secondHash.AppendData(pair.Value);
            }
            string secondActual = Convert.ToHexStringLower(secondHash.GetHashAndReset());
            if (secondActual != "c2584fc202bc6d7fcf38da96bb1d5c67de2f82357f36b7bfaae88cea012eecd5")
                throw new InvalidDataException($"Second-area constructor differs from native map, six objects, armor, four creatures, list, handles or RNG: {secondActual}.");
        }
        var actorList = store.Record(ItemStore.Word(second.World.Player.Data, 0x4eba));
        if (ItemStore.Word(actorList, 0) != 4 || ItemStore.Word(actorList, 2) != 5 || secondRandom != 3420675535)
            throw new InvalidDataException("Second-area creature registration/count/RNG differs.");
        var fixtureRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra"));
        byte[] occupiedCache = File.ReadAllBytes(Path.Combine(fixtureRoot, "occupied-level-storage-episode-1.bin"));
        using var occupiedSource = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(fixtureRoot, "occupied-level-storage-source-episode-1.json")));
        byte[] nativeData = Convert.FromHexString(occupiedSource.RootElement.GetProperty("data").GetString()!);
        var nativeRecords = occupiedSource.RootElement.GetProperty("records").EnumerateObject().ToDictionary(p => ushort.Parse(p.Name), p => Convert.FromHexString(p.Value.GetString()!));
        var nativeObjects = new Dictionary<byte, byte[]>();
        for (int index = 1; index < 256; index++)
        {
            ushort handle = ItemStore.Word(nativeData, 0x4960 + index * 2);
            if (handle != 0) nativeObjects.Add((byte)index, nativeRecords[handle]);
        }
        byte[] encodedNative = LevelStorage.Encode(nativeData, nativeObjects, index => ItemStore.Word(nativeData, 0x4960 + index * 2), handle => nativeRecords[handle]);
        if (occupiedCache.Length != 1384 || !encodedNative.SequenceEqual(occupiedCache)) throw new InvalidDataException("Occupied cache writer differs from complete native1384-byte cache with active effects.");
        using var occupiedOracle = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(fixtureRoot, "occupied-level-storage-episode-1.json")));
        var occupiedRecords = new Dictionary<ushort, byte[]>(); var occupiedActors = new List<ushort>(); ushort occupiedNext = 0x7000;
        ushort AllocateOccupied(byte[] raw) { ushort h = occupiedNext; occupiedNext += 2; occupiedRecords.Add(h, raw); return h; }
        var occupied = LevelStorage.Decode(occupiedCache, AllocateOccupied, occupiedActors.Add, out int occupiedBytes);
        if (occupiedBytes != occupiedCache.Length || occupiedActors.Count != 4) throw new InvalidDataException("Occupied cache consumption/list differs.");
        byte[] savedQueue = Convert.FromHexString(occupiedOracle.RootElement.GetProperty("queueBefore").GetProperty("hex").GetString()!);
        ushort oldTarget = ItemStore.Word(savedQueue, 8);
        byte targetIndex = occupiedOracle.RootElement.GetProperty("before").EnumerateArray()
            .Single(actor => actor.GetProperty("handle").GetUInt16() == oldTarget).GetProperty("index").GetByte();
        ushort restoredTarget = ItemStore.Word(occupied.Objects[targetIndex], 0);
        CheckWorldQueue(occupiedRecords[occupied.EffectQueueHandle], restoredTarget, "native cache reader");
        CheckLocalEffect(occupied.LocalState, restoredTarget, "native cache reader");
        byte[] nativeQueue = Convert.FromHexString(occupiedOracle.RootElement.GetProperty("queueAfter").GetProperty("hex").GetString()!);
        ushort nativeTarget = occupiedOracle.RootElement.GetProperty("after").EnumerateArray()
            .Single(actor => actor.GetProperty("index").GetByte() == targetIndex).GetProperty("handle").GetUInt16();
        CheckWorldQueue(nativeQueue, nativeTarget, "native reader oracle");
        CheckLocalEffect(Convert.FromHexString(occupiedOracle.RootElement.GetProperty("localAfter").GetString()!), nativeTarget, "native reader oracle");
        foreach (var native in occupiedOracle.RootElement.GetProperty("before").EnumerateArray())
        {
            byte index = native.GetProperty("index").GetByte();
            byte[] expectedEntity = Convert.FromHexString(native.GetProperty("hex").GetString()!);
            ushort actor = ItemStore.Word(occupied.Objects[index], 0); byte[] entity = occupiedRecords[actor].ToArray();
            if (!occupiedActors.Contains(actor) || ItemStore.Word(entity, 28) != actor || (ItemStore.Word(entity, 8) == 0) != (ItemStore.Word(expectedEntity, 8) == 0))
                throw new InvalidDataException("Occupied cache entity ownership differs.");
            expectedEntity.AsSpan(8, 2).CopyTo(entity.AsSpan(8, 2)); expectedEntity.AsSpan(28, 2).CopyTo(entity.AsSpan(28, 2));
            if (!entity.SequenceEqual(expectedEntity)) throw new InvalidDataException("Occupied cache creature bytes differ from native save.");
        }
        var occupiedData = new byte[65536]; occupied.Map.CopyTo(occupiedData, 0xce2); occupied.LocalState.CopyTo(occupiedData, 0x4de0);
        ItemStore.Put(occupiedData, 0x4154, occupied.EffectQueueHandle);
        ItemStore.Put32(occupiedData, 0x3cfa, occupied.SavedClock);
        byte[] occupiedEncoded = LevelStorage.Encode(occupiedData, occupied.Objects, index => occupied.ObjectHandles[index], handle => occupiedRecords[handle]);
        var roundRecords = new Dictionary<ushort, byte[]>(); ushort roundNext = 0x8000; var roundActors = new List<ushort>();
        ushort AllocateRound(byte[] raw) { ushort h = roundNext; roundNext += 2; roundRecords.Add(h, raw); return h; }
        var occupiedRound = LevelStorage.Decode(occupiedEncoded, AllocateRound, roundActors.Add, out int roundBytes);
        if (roundBytes != occupiedEncoded.Length || !occupiedRound.Map.SequenceEqual(occupied.Map) || roundActors.Count != 4 || roundRecords.Count != occupiedRecords.Count)
            throw new InvalidDataException("Occupied cache round-trip lost map, creatures or inventory records.");
        CheckWorldQueue(roundRecords[occupiedRound.EffectQueueHandle], ItemStore.Word(occupiedRound.Objects[targetIndex], 0), "second cache round-trip");
        CheckLocalEffect(occupiedRound.LocalState, ItemStore.Word(occupiedRound.Objects[targetIndex], 0), "second cache round-trip");
        int occupiedCount = occupiedRecords.Count; bool occupiedRejected = false;
        try { LevelStorage.Decode(occupiedCache[..^1], AllocateOccupied, occupiedActors.Add, out _); } catch (InvalidDataException) { occupiedRejected = true; }
        if (!occupiedRejected || occupiedRecords.Count != occupiedCount || occupiedActors.Count != 4)
            throw new InvalidDataException("Truncated occupied cache mutated ownership or registration.");
        var ownershipWorld = OpeningGameRecovery.Create(games[0], [45, 45, 45, 45]);
        var ownershipStore = new ItemStore(ownershipWorld, games[0]); int initialOwned = ownershipStore.Records.Count;
        var ownedLevel = LevelStorage.Decode(occupiedCache, ownershipStore.Allocate, ownershipStore.RegisterEntity, out _);
        ushort ownedListHandle = ItemStore.Word(ownershipWorld.Player.Data, 0x4eba); byte[] ownedList = ownershipStore.Record(ownedListHandle);
        if (ItemStore.Word(ownedList, 0) != 4 || ItemStore.Word(ownedList, 2) != 5 || ownedList.Length != 14)
            throw new InvalidDataException("Restored runtime entity list differs from native count/capacity.");
        var restoredActorHandles = ownedLevel.Objects.Values.Select(obj => ItemStore.Word(obj, 0)).Where(h => h != 0).ToArray();
        CheckWorldQueue(ownershipStore.Record(ownedLevel.EffectQueueHandle), ItemStore.Word(ownedLevel.Objects[targetIndex], 0), "runtime ownership restore");
        for (int i = 0; i < 4; i++)
            if (ItemStore.Word(ownedList, 4 + i * 2) != restoredActorHandles[i]) throw new InvalidDataException("Runtime entity registration traversal differs.");
        foreach (byte[] obj in ownedLevel.Objects.Values)
        {
            ushort actor = ItemStore.Word(obj, 0); if (actor != 0) ownershipStore.FreeEntity(actor);
            ushort contents = ItemStore.Word(obj, 2); if (contents != 0) ownershipStore.FreeInventory(contents);
        }
        foreach (ushort handle in ownedLevel.ObjectHandles.Values) ownershipStore.Free(handle);
        ownershipStore.Free(ownedLevel.EffectQueueHandle);
        ownershipStore.Free(ownedListHandle);
        if (ownershipStore.Records.Count != initialOwned) throw new InvalidDataException("Occupied world release leaked creatures, loot, objects or list.");
        Console.WriteLine("PASS runtime occupied ownership: native list registration/growth and complete creature/loot release preserve player records.");
        Console.WriteLine("PASS occupied native cache: all four creature records, self handles, inventory ownership, list registration and atomic malformed-input rejection.");
        Console.WriteLine("PASS episode-one second-area construction: complete native map, six objects, armor, four creature/loot records, entity list, handles and RNG match before player placement.");
        Console.WriteLine("PASS episode-one farm story: native history marking, one-shot removal/free-object handling and return/revisit match complete map/object/item state.");
        Console.WriteLine("PASS episode-one fixed-area transitions: native town-to-area, disk-mode return and memory-mode fallback match complete map/object/item ownership, handles, position and story state.");
        Console.WriteLine("PASS episode-one item store: initial1500 credit, complete stock generation and three purchases match every native item/container byte, handles, load, bank and RNG.");
    }

    static void VerifyEpisodeTwoLevelCache(NeImage[] games)
    {
        string root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra"));
        byte[] cache = File.ReadAllBytes(Path.Combine(root, "level-storage-oracle-episode-1.bin"));
        using var oracle = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "episode-2-level-cache-oracle.json")));
        var rootElement = oracle.RootElement;
        if (games[1].Sha256 != rootElement.GetProperty("sourceSha256").GetString() ||
            Convert.ToHexStringLower(SHA256.HashData(cache)) != rootElement.GetProperty("cacheSha256").GetString() ||
            rootElement.GetProperty("nativeEntry").GetString() != "1098:1ffc")
            throw new InvalidDataException("Episode Two native level-cache fixture identity differs.");

        var records = new Dictionary<ushort, byte[]>(); ushort next = 0x6100;
        ushort Allocate(byte[] raw) { ushort handle = next; next += 2; records.Add(handle, raw); return handle; }
        var restored = LevelStorage.DecodeUnoccupied(cache, Allocate, out int consumed);
        var native = rootElement.GetProperty("nativeResult");
        var nativeRecords = native.GetProperty("records").EnumerateArray().ToArray();
        var managedRecords = records.OrderBy(pair => pair.Key).ToArray();
        byte[] objectTable = new byte[512];
        foreach (var pair in restored.ObjectHandles) BinaryPrimitives.WriteUInt16LittleEndian(objectTable.AsSpan(pair.Key * 2), pair.Value);
        if (consumed != cache.Length || native.GetProperty("clock").GetUInt32() != restored.SavedClock ||
            native.GetProperty("localState").GetString() != Convert.ToHexStringLower(restored.LocalState) ||
            native.GetProperty("mapSha256").GetString() != Convert.ToHexStringLower(SHA256.HashData(restored.Map)) ||
            !Convert.FromHexString(native.GetProperty("objectTable").GetString()!).AsSpan().SequenceEqual(objectTable) ||
            nativeRecords.Length != managedRecords.Length || nativeRecords.Length != 37)
            throw new InvalidDataException("Episode Two native cache restore differs from LevelStorage metadata, map, object table or record count.");
        for (int i = 0; i < nativeRecords.Length; i++)
            if (nativeRecords[i].GetProperty("handle").GetUInt16() != managedRecords[i].Key ||
                nativeRecords[i].GetProperty("size").GetInt32() != managedRecords[i].Value.Length ||
                nativeRecords[i].GetProperty("hex").GetString() != Convert.ToHexStringLower(managedRecords[i].Value))
                throw new InvalidDataException("Episode Two native cache restore differs from LevelStorage allocation order or record bytes.");
        JsonElement diskSlice = rootElement.GetProperty("diskReaderInstructionSlice");
        byte[] episodeTwoCode = games[1].Data(games[1].Segments[19]);
        int diskStart = diskSlice.GetProperty("startOffset").GetInt32();
        int diskEnd = diskSlice.GetProperty("endOffsetExclusive").GetInt32();
        if (rootElement.GetProperty("diskNativeEntry").GetString() != "1098:2876" || diskStart != 0x2876 || diskEnd != 0x2c68 ||
            Convert.ToHexStringLower(SHA256.HashData(episodeTwoCode.AsSpan(diskStart, diskEnd - diskStart))) != diskSlice.GetProperty("sha256").GetString())
            throw new InvalidDataException("Episode Two disk-cache reader instruction slice changed.");
        var disk = rootElement.GetProperty("diskReader");
        var diskRecords = disk.GetProperty("records").EnumerateArray().ToArray();
        if (disk.GetProperty("result").GetUInt32() != restored.SavedClock || disk.GetProperty("diskToken").GetUInt16() != 0 ||
            disk.GetProperty("bytesConsumed").GetInt32() != cache.Length || disk.GetProperty("opened").GetInt32() != 1 ||
            disk.GetProperty("closed").GetInt32() != 1 || disk.GetProperty("deleted").GetInt32() != 1 ||
            disk.GetProperty("localState").GetString() != Convert.ToHexStringLower(restored.LocalState) ||
            disk.GetProperty("mapSha256").GetString() != Convert.ToHexStringLower(SHA256.HashData(restored.Map)) ||
            !Convert.FromHexString(disk.GetProperty("objectTable").GetString()!).AsSpan().SequenceEqual(objectTable) ||
            diskRecords.Length != managedRecords.Length)
            throw new InvalidDataException("Episode Two disk-cache reader differs from the native file lifecycle or managed cache state.");
        for (int i = 0; i < diskRecords.Length; i++)
            if (diskRecords[i].GetProperty("handle").GetUInt16() != managedRecords[i].Key ||
                diskRecords[i].GetProperty("size").GetInt32() != managedRecords[i].Value.Length ||
                diskRecords[i].GetProperty("hex").GetString() != Convert.ToHexStringLower(managedRecords[i].Value))
                throw new InvalidDataException("Episode Two disk-cache reader differs from LevelStorage allocation order or record bytes.");
        var diskShort = rootElement.GetProperty("diskReaderShortRead");
        JsonElement shortRead = diskShort.GetProperty("readRequests")[0];
        if (diskShort.GetProperty("result").GetInt32() != 0 || diskShort.GetProperty("diskToken").GetUInt16() != 0 ||
            diskShort.GetProperty("bytesConsumed").GetInt32() != 1 || diskShort.GetProperty("opened").GetInt32() != 1 ||
            diskShort.GetProperty("closed").GetInt32() != 1 || diskShort.GetProperty("deleted").GetInt32() != 1 ||
            diskShort.GetProperty("records").GetArrayLength() != 0 || shortRead.GetProperty("requested").GetInt32() != 4 ||
            shortRead.GetProperty("received").GetInt32() != 1)
            throw new InvalidDataException("Episode Two disk-cache short-read cleanup differs from native execution.");
        var transfer = rootElement.GetProperty("cacheTransfer");
        int[] chunks = Enumerable.Range(0, (cache.Length + 255) / 256).Select(index => Math.Min(256, cache.Length - index * 256)).ToArray();
        int[] ReadSizes(System.Text.Json.JsonElement result) => result.GetProperty("readRequests").EnumerateArray().Select(item => item.GetProperty("requested").GetInt32()).ToArray();
        int[] ReadCounts(System.Text.Json.JsonElement result) => result.GetProperty("readRequests").EnumerateArray().Select(item => item.GetProperty("received").GetInt32()).ToArray();
        var memoryCopy = transfer.GetProperty("memory"); var memoryShort = transfer.GetProperty("memoryShort");
        var tempCopy = transfer.GetProperty("tempFile"); var tempShort = transfer.GetProperty("tempFileShort");
        byte[] incompleteDestination = Enumerable.Repeat((byte)0xa5, cache.Length).ToArray(); cache.AsSpan(0, 256).CopyTo(incompleteDestination);
        byte[] incompleteTemp = cache.AsSpan(0, 256).ToArray();
        if (rootElement.GetProperty("cacheTransferEntries")[0].GetString() != "1098:1d1e" ||
            rootElement.GetProperty("cacheTransferEntries")[1].GetString() != "1098:2d26" ||
            memoryCopy.GetProperty("result").GetInt32() != 1 || memoryCopy.GetProperty("destinationSha256").GetString() != Convert.ToHexStringLower(SHA256.HashData(cache)) ||
            !ReadSizes(memoryCopy).SequenceEqual(chunks) || !ReadCounts(memoryCopy).SequenceEqual(chunks) ||
            memoryShort.GetProperty("result").GetInt32() != 0 || memoryShort.GetProperty("destinationSha256").GetString() != Convert.ToHexStringLower(SHA256.HashData(incompleteDestination)) ||
            !ReadCounts(memoryShort).SequenceEqual([256, 77]) ||
            tempCopy.GetProperty("result").GetUInt16() != 0x0776 || tempCopy.GetProperty("openFlags").GetInt32() != 0x1002 ||
            tempCopy.GetProperty("tempBytes").GetInt32() != cache.Length || tempCopy.GetProperty("tempDataSha256").GetString() != Convert.ToHexStringLower(SHA256.HashData(cache)) ||
            tempCopy.GetProperty("closed").GetInt32() != 1 || !ReadSizes(tempCopy).SequenceEqual(chunks) ||
            !tempCopy.GetProperty("writeRequests").EnumerateArray().Select(item => item.GetProperty("written").GetInt32()).SequenceEqual(chunks) ||
            tempShort.GetProperty("result").GetInt32() != 0 || tempShort.GetProperty("tempBytes").GetInt32() != 256 ||
            tempShort.GetProperty("tempDataSha256").GetString() != Convert.ToHexStringLower(SHA256.HashData(incompleteTemp)) ||
            tempShort.GetProperty("closed").GetInt32() != 1)
            throw new InvalidDataException("Episode Two native cache-copy or temporary-file fallback differs from complete and short managed stream checks.");
        Console.WriteLine("PASS Episode Two cache paths: original1098:1ffc and1098:2876 restore the shared cache and all37 records;1098:2876 short-read cleanup,1098:1d1e copy and1098:2d26 fallback match native behavior.");
    }

    static void CheckWorldEffectTransition(NeImage[] games)
    {
        string root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra"));
        using var source = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "occupied-level-storage-source-episode-1.json")));
        using var oracle = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "occupied-level-storage-episode-1.json")));
        byte[] data = Convert.FromHexString(source.RootElement.GetProperty("data").GetString()!);
        for (int level = 0; level < 22; level++)
        {
            ItemStore.Put(data, 0x3d8c + level * 36, 0);
            ItemStore.Put(data, 0x3d8e + level * 36, 0);
        }
        ItemStore.Put(data, 0x4c6e, 0);
        var records = source.RootElement.GetProperty("records").EnumerateObject().ToDictionary(pair => ushort.Parse(pair.Name), pair => Convert.FromHexString(pair.Value.GetString()!));
        var objects = new Dictionary<byte, byte[]>(); var handles = new Dictionary<byte, ushort>();
        for (int index = 1; index < 256; index++)
        {
            ushort handle = ItemStore.Word(data, 0x4960 + index * 2);
            if (handle == 0) continue;
            objects.Add((byte)index, records[handle]); handles.Add((byte)index, handle); records.Remove(handle);
        }
        byte[] sourceQueue = Convert.FromHexString(source.RootElement.GetProperty("queue").GetProperty("hex").GetString()!);
        ushort oldTarget = ItemStore.Word(sourceQueue, 8);
        byte targetIndex = oracle.RootElement.GetProperty("before").EnumerateArray()
            .Single(actor => actor.GetProperty("handle").GetUInt16() == oldTarget).GetProperty("index").GetByte();
        var player = new RecoveredStartingPlayer(data, ItemStore.Word(data, 0x4dea), records, []);
        var world = new RecoveredOpeningGame(player, (short)ItemStore.Word(data, 0x482), (short)ItemStore.Word(data, 0x480), objects);
        var items = new ItemStore(world, games[0], source.RootElement.GetProperty("nextHandle").GetUInt16());
        var levels = new LevelWorld(world, items, games[0], handles);
        CheckWorldQueue(items.Record(ItemStore.Word(data, 0x4154)), ItemStore.Word(objects[targetIndex], 0), "transition source");
        CheckLocalEffect(data.AsSpan(0x4de0, 10), ItemStore.Word(objects[targetIndex], 0), "transition source");
        if (!levels.CanEnter(1, 0)) throw new InvalidDataException("A supported native world-effect queue still blocks a level transition.");
        levels.Enter(1, 0);
        var freed = new List<ushort>(); items.FreeObserver = freed.Add;
        levels.Enter(2, 0); items.FreeObserver = null;
        if (levels.ObjectHandles.Values.Any(freed.Contains))
            throw new InvalidDataException("Cached floor restore reported a live map object as freed.");
        ushort restoredActor = ItemStore.Word(levels.World.MapObjects[targetIndex], 0);
        CheckWorldQueue(items.Record(ItemStore.Word(data, 0x4154)), restoredActor, "LevelWorld return");
        CheckLocalEffect(data.AsSpan(0x4de0, 10), restoredActor, "LevelWorld return");
        WorldEffectQueue.RequireSupported(data, items, games[0]);
        byte[] entityList = items.Record(ItemStore.Word(data, 0x4eba));
        if (!Enumerable.Range(0, ItemStore.Word(entityList, 0)).Any(index => ItemStore.Word(entityList, 4 + index * 2) == restoredActor) || !levels.CanEnter(1, 0))
            throw new InvalidDataException("Restored world-effect targets or transition admission differ from the native actor remapping.");
        Console.WriteLine("PASS active creature-effect transition: supported 0x8c/0x8d local and queued effects survive save, world release and cached return with native actor remapping.");
    }

    static void CheckWorldQueue(byte[] queue, ushort actor, string source)
    {
        if (queue.Length != 14 || ItemStore.Word(queue, 0) != 1 || ItemStore.Word(queue, 2) != 1 ||
            ItemStore.Word(queue, 4) != 0 || ItemStore.Word(queue, 6) != 0x8d || ItemStore.Word(queue, 8) != actor ||
            ItemStore.Word(queue, 10) != 0xffce || ItemStore.Word(queue, 12) != 0)
            throw new InvalidDataException($"{source} world-effect queue differs from native type0x8d actor state.");
    }

    static void CheckLocalEffect(ReadOnlySpan<byte> local, ushort actor, string source)
    {
        if (local.Length != 10 || ItemStore.Word(local, 0) != 10 || ItemStore.Word(local, 2) != 0x8c ||
            ItemStore.Word(local, 4) != actor || ItemStore.Word(local, 6) != 0 || ItemStore.Word(local, 8) != 0)
            throw new InvalidDataException($"{source} local world effect differs from native type0x8c actor state.");
    }
}
