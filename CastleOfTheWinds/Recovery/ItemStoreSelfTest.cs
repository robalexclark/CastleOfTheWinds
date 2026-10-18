using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class ItemStoreSelfTest
{
    public static void Run(NeImage[] games) { Run(games, false); Run(games, true); Run(games, true, true); Run(games, true, false, true); }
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
        var restoredLevelRecords = new Dictionary<ushort, byte[]>(); ushort nextLevelHandle = 0x6100;
        ushort AllocateLevel(byte[] raw) { ushort handle = nextLevelHandle; nextLevelHandle += 2; restoredLevelRecords.Add(handle, raw); return handle; }
        var restoredLevel = LevelStorage.DecodeUnoccupied(level, AllocateLevel, out int levelBytes);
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
        Console.WriteLine("PASS episode-one unoccupied town cache: complete native1873-byte save and37-record restoration match map, object handles, stock, recursive items and timestamp.");
        void CheckStorage(ushort handle, string encodedHash, string decodedHash, Func<ushort, byte[]> read)
        {
            byte[] encoded = InventoryStorage.Encode(handle, read);
            if (Convert.ToHexStringLower(SHA256.HashData(encoded)) != encodedHash)
                throw new InvalidDataException("Recursive inventory cache differs from native serialization.");
            var restored = new Dictionary<ushort, byte[]>(); ushort next = 0x6000;
            ushort Allocate(byte[] raw) { ushort allocated = next; next += 2; restored.Add(allocated, raw); return allocated; }
            ushort root = InventoryStorage.Decode(encoded.Concat(new byte[] { 9, 8 }).ToArray(), Allocate, out int consumed);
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
            try { InventoryStorage.Decode(encoded[..^1], Allocate, out _); } catch (InvalidDataException) { rejected = true; }
            if (!rejected || restored.Count != allocatedCount) throw new InvalidDataException("Truncated inventory cache changed owned records.");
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
        Console.WriteLine("PASS episode-one recursive inventory storage: native player, bag, purse, merchant stock and custom names encode/restore with matching handles, parent links and stream consumption.");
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
            levels.Enter(destination, entry); string transitionActual = WorldHash();
            if (transitionActual != expected) throw new InvalidDataException($"Fixed-area transition differs from native world, map, ownership, handles, positions or story state: {transitionActual}.");
        }
        var storyData = levels.World.Player.Data; storyData[0x4d1c] = 31; storyData[0x4d1d] = 42;
        int storyCell = 0xce2 + (31 * 64 + 42) * 3; byte storyObject = storyData[storyCell + 2];
        ushort storyId = StoryEventRules.Begin(levels.World.MapObjects[storyObject], storyData.AsSpan(storyCell, 3), storyData.AsSpan(0x4d2e, 16));
        if (storyId != 1 || !levels.RemoveIfEmpty(storyObject)) throw new InvalidDataException("Farm story did not clear its original empty event object.");
        storyData[storyCell + 2] = 0;
        if (WorldHash(true) != "74cd92db885d88a233e91b40fd8df45197c59be6a5dfce65f409815e78ec60b4")
            throw new InvalidDataException("Farm story/history/free-object state differs from native execution.");
        levels.Enter(0, 2);
        if (WorldHash(true) != "a5825755e3a82601d80602d1ba7febfa49f1cd14de71c8be6c780825485a9332") throw new InvalidDataException("Farm story town return differs from native state.");
        levels.Enter(1, 0);
        if (WorldHash(true) != "a60807805b95b7113887fcf7b904d4a7f7db039b78d767425bb94b956860a332") throw new InvalidDataException("Farm story removal/history did not persist through native cache restoration.");
        if (occupiedTransitions)
        {
            string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", stairTransitions ? "CastleOfTheWinds/evidence/ghidra/stair-transitions-episode-1.json" : shieldTransitions ? "CastleOfTheWinds/evidence/ghidra/shield-transitions-episode-1.json" : "CastleOfTheWinds/evidence/ghidra/occupied-transitions-episode-1.json"));
            using var oracle = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path));
            if (shieldTransitions)
            {
                foreach (ushort duration in new ushort[] { 1, 11, 3 }) ShieldExpiryQueue.Insert(levels.World.Player.Data, store, duration);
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
        var second = SecondAreaBuilder.Create(games[0], levels.World, store, ref secondRandom);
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
        if (!encodedNative.SequenceEqual(occupiedCache)) throw new InvalidDataException("Occupied cache writer differs from complete native1370-byte cache.");
        using var occupiedOracle = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(fixtureRoot, "occupied-level-storage-episode-1.json")));
        var occupiedRecords = new Dictionary<ushort, byte[]>(); var occupiedActors = new List<ushort>(); ushort occupiedNext = 0x7000;
        ushort AllocateOccupied(byte[] raw) { ushort h = occupiedNext; occupiedNext += 2; occupiedRecords.Add(h, raw); return h; }
        var occupied = LevelStorage.Decode(occupiedCache, AllocateOccupied, occupiedActors.Add, out int occupiedBytes);
        if (occupiedBytes != occupiedCache.Length || occupiedActors.Count != 4) throw new InvalidDataException("Occupied cache consumption/list differs.");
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
        ItemStore.Put32(occupiedData, 0x3cfa, occupied.SavedClock);
        byte[] occupiedEncoded = LevelStorage.Encode(occupiedData, occupied.Objects, index => occupied.ObjectHandles[index], handle => occupiedRecords[handle]);
        var roundRecords = new Dictionary<ushort, byte[]>(); ushort roundNext = 0x8000; var roundActors = new List<ushort>();
        ushort AllocateRound(byte[] raw) { ushort h = roundNext; roundNext += 2; roundRecords.Add(h, raw); return h; }
        var occupiedRound = LevelStorage.Decode(occupiedEncoded, AllocateRound, roundActors.Add, out int roundBytes);
        if (roundBytes != occupiedEncoded.Length || !occupiedRound.Map.SequenceEqual(occupied.Map) || roundActors.Count != 4 || roundRecords.Count != occupiedRecords.Count)
            throw new InvalidDataException("Occupied cache round-trip lost map, creatures or inventory records.");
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
        for (int i = 0; i < 4; i++)
            if (ItemStore.Word(ownedList, 4 + i * 2) != restoredActorHandles[i]) throw new InvalidDataException("Runtime entity registration traversal differs.");
        foreach (byte[] obj in ownedLevel.Objects.Values)
        {
            ushort actor = ItemStore.Word(obj, 0); if (actor != 0) ownershipStore.FreeEntity(actor);
            ushort contents = ItemStore.Word(obj, 2); if (contents != 0) ownershipStore.FreeInventory(contents);
        }
        foreach (ushort handle in ownedLevel.ObjectHandles.Values) ownershipStore.Free(handle);
        ownershipStore.Free(ownedListHandle);
        if (ownershipStore.Records.Count != initialOwned) throw new InvalidDataException("Occupied world release leaked creatures, loot, objects or list.");
        Console.WriteLine("PASS runtime occupied ownership: native list registration/growth and complete creature/loot release preserve player records.");
        Console.WriteLine("PASS occupied native cache: all four creature records, self handles, inventory ownership, list registration and atomic malformed-input rejection.");
        Console.WriteLine("PASS episode-one second-area construction: complete native map, six objects, armor, four creature/loot records, entity list, handles and RNG match before player placement.");
        Console.WriteLine("PASS episode-one farm story: native history marking, one-shot removal/free-object handling and return/revisit match complete map/object/item state.");
        Console.WriteLine("PASS episode-one fixed-area transitions: native town-to-area, return and revisit match complete map/object/item ownership, handles, position and story state.");
        Console.WriteLine("PASS episode-one item store: initial1500 credit, complete stock generation and three purchases match every native item/container byte, handles, load, bank and RNG.");
    }
}
