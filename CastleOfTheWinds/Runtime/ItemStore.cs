using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

// Owns logical heap records and resolves container parents so callers cannot supply inconsistent totals chains.
internal sealed class ItemStore
{
    readonly Dictionary<ushort, byte[]> records;
    readonly HashSet<ushort> createdNames = [];
    readonly HashSet<ushort> retainedMapObjects = [];
    readonly byte[] data, tables;
    readonly ushort player;
    readonly int entityListOffset, bankOffset;
    bool SilentInventory => (data[entityListOffset - 3] & 128) != 0;
    ushort next;
    public ItemStore(RecoveredOpeningGame world, NeImage image, ushort? nextHandle = null)
    {
        records = world.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
        data = world.Player.Data; player = world.Player.InventoryHandle;
        tables = ItemDataRecovery.ReadContributionSegment(image);
        next = nextHandle ?? checked((ushort)(0x6000 + (records.Count + world.MapObjects.Count) * 2));
        entityListOffset = 0x4eba; bankOffset = 0x4c62;
    }
    public ItemStore(RecoveredEpisodeTwoStartWorld world, NeImage image)
    {
        if (image.Sha256 != "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e" ||
            world.Player.Data.Length != 65536 || Word(world.Player.Data, 0x4ef0) != world.Player.PlayerHandle ||
            !world.Player.Items.ContainsKey(world.Player.PlayerHandle))
            throw new InvalidDataException("Episode Two heap operations require the supplied executable and recovered player inventory.");
        records = world.Player.Items.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in world.MapObjects)
        {
            if (pair.Key == 0 || pair.Value.Length != 8 || !world.ObjectHandles.TryGetValue(pair.Key, out ushort handle) ||
                Word(world.Player.Data, 0x4a66 + pair.Key * 2) != handle ||
                (records.TryGetValue(handle, out byte[]? existing)
                    ? !existing.AsSpan().SequenceEqual(pair.Value)
                    : !records.TryAdd(handle, pair.Value.ToArray())))
                throw new InvalidDataException("Episode Two map-object handles do not match their native records.");
        }
        if (world.MapObjects.Count != world.ObjectHandles.Count || records.Count == 0)
            throw new InvalidDataException("Episode Two heap records or object handles are incomplete.");
        data = world.Player.Data; player = world.Player.PlayerHandle;
        tables = image.Data(image.Segments[12]);
        ushort minimumNext = checked((ushort)(records.Keys.Max() + 2));
        next = minimumNext;
        entityListOffset = 0x4fd2; bankOffset = 0x4d68;
    }
    internal void RestoreNextHandle(ushort nativeNext)
    {
        ushort minimumNext = checked((ushort)(records.Keys.Max() + 2));
        if (nativeNext < minimumNext || (nativeNext & 1) != 0)
            throw new ArgumentOutOfRangeException(nameof(nativeNext), "Native C2 allocation handle must be aligned and above retained heap records.");
        next = nativeNext;
    }
    internal ItemContribution Contribution(ushort handle) => ItemContributionRules.Read(Record(handle), tables);
    internal IReadOnlyDictionary<ushort, byte[]> Records => records;
    internal Action<ushort>? FreeObserver { get; set; }
    internal void ObserveExternalFree(ushort handle) => FreeObserver?.Invoke(handle);
    internal string StateSha256()
        => StateSha256(data.Length);
    // Native DS:6000+ allocator placement is represented by logical records here.
    internal string LogicalStateSha256()
        => StateSha256(0x6000);
    string StateSha256(int dataLength)
    {
        if (dataLength < 0 || dataLength > data.Length) throw new ArgumentOutOfRangeException(nameof(dataLength));
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        digest.AppendData(data.AsSpan(0, dataLength));
        Span<byte> header = stackalloc byte[4];
        foreach (var pair in records.OrderBy(pair => pair.Key))
        {
            BinaryPrimitives.WriteUInt16LittleEndian(header, pair.Key);
            BinaryPrimitives.WriteUInt16LittleEndian(header[2..], (ushort)pair.Value.Length);
            digest.AppendData(header);
            digest.AppendData(pair.Value);
        }
        return Convert.ToHexStringLower(digest.GetHashAndReset());
    }
    // The next logical handle the native heap would hand out, pinned by fixtures that allocate during a turn.
    internal ushort NextHandle => next;
    internal (Dictionary<ushort, (byte[] Original, byte[] Contents)> Records, ushort Next, HashSet<ushort> CreatedNames, HashSet<ushort> RetainedMapObjects) Checkpoint() =>
        (records.ToDictionary(pair => pair.Key, pair => (pair.Value, pair.Value.ToArray())), next, [.. createdNames], [.. retainedMapObjects]);

    internal void Restore((Dictionary<ushort, (byte[] Original, byte[] Contents)> Records, ushort Next, HashSet<ushort> CreatedNames, HashSet<ushort> RetainedMapObjects) checkpoint)
    {
        records.Clear();
        foreach (var (handle, saved) in checkpoint.Records)
        {
            saved.Contents.CopyTo(saved.Original, 0);
            records.Add(handle, saved.Original);
        }
        next = checkpoint.Next;
        createdNames.Clear(); createdNames.UnionWith(checkpoint.CreatedNames);
        retainedMapObjects.Clear(); retainedMapObjects.UnionWith(checkpoint.RetainedMapObjects);
    }
    public byte[] Record(ushort handle) => records.TryGetValue(handle, out var record) ? record : throw new InvalidDataException("Unresolved item handle.");
    public ushort ReserveHandle()
    {
        if (next > ushort.MaxValue - 2) throw new NotSupportedException("Logical item handle space is exhausted.");
        ushort handle = next; next += 2; return handle;
    }
    public ushort Allocate(byte[] record)
    {
        ushort handle = ReserveHandle(); records.Add(handle, record); return handle;
    }
    internal ushort AllocateText(string text)
    {
        ushort handle = Allocate(System.Text.Encoding.Latin1.GetBytes(text + '\0'));
        ObserveNameAllocation(handle);
        return handle;
    }
    internal byte[] AllocateMapObject(out ushort handle)
    {
        handle = Word(data, 0x4a66);
        if (handle == 0)
        {
            byte[] created = new byte[8];
            handle = Allocate(created);
            return created;
        }
        byte[] record = Record(handle);
        if (record.Length != 8 || record.AsSpan().ContainsAnyExcept((byte)0))
            throw new InvalidDataException("C2 free map-object record is not a zeroed eight-byte allocation.");
        Put(data, 0x4a66, (ushort)0);
        record.AsSpan().Clear();
        return record;
    }
    // Native1098:1228, shared by spawn and cache restoration to preserve allocation order.
    public void RegisterEntity(ushort actor)
    {
        _ = Record(actor);
        ushort list = Word(data, entityListOffset);
        if (list == 0)
        {
            var initial = new byte[6]; Put(initial, 2, 1); list = Allocate(initial); Put(data, entityListOffset, list);
        }
        byte[] raw = Record(list); ushort count = Word(raw, 0), capacity = Word(raw, 2);
        if (count == capacity) { Resize(list, (count + 4) * 2); raw = Record(list); Put(raw, 2, (ushort)(capacity + 2)); }
        Put(raw, 4 + count * 2, actor); Put(raw, 0, (ushort)(count + 1));
    }
    // Native1090:0000 preserves the unused tail after shifting the first matching entry.
    public void UnregisterEntity(ushort actor)
    {
        ushort handle = Word(data, 0x4eba);
        if (handle == 0) return;
        byte[] list = Record(handle); int count = Word(list, 0);
        if (list.Length < 4 + count * 2) throw new InvalidDataException("Truncated creature list.");
        for (int i = 0; i < count; i++)
        {
            if (Word(list, 4 + i * 2) != actor) continue;
            list.AsSpan(6 + i * 2, (count - i - 1) * 2).CopyTo(list.AsSpan(4 + i * 2));
            Put(list, 0, (ushort)(count - 1)); return;
        }
    }
    public void FreeEntity(ushort actor)
    {
        ushort contents = Word(Record(actor), 8);
        if (contents != 0) FreeInventory(contents);
        Free(actor);
    }
    public void FreeInventory(ushort handle)
    {
        var record = Record(handle);
        if ((record[9] & 128) != 0) foreach (ushort child in Contents(handle).Reverse()) if (child != 0) FreeInventory(child);
        ushort name = Word(record, 6); if (name != 0) Free(name);
        Free(handle);
    }
    internal bool ConsumeFirst(byte kind, byte subtype)
    {
        var visited = new HashSet<ushort>();
        bool Search(ushort container)
        {
            if (!visited.Add(container)) throw new InvalidDataException("Cyclic inventory ownership.");
            foreach (ushort handle in Contents(container))
            {
                if (handle == 0) continue;
                var item = Record(handle);
                if (item.Length < 10) throw new InvalidDataException("Truncated item record.");
                if (item[0] == kind && item[1] == subtype)
                {
                    Remove(container, handle);
                    FreeInventory(handle);
                    return true;
                }
                if ((item[9] & 128) != 0 && Search(handle)) return true;
            }
            return false;
        }
        return Search(player);
    }
    // Logical native queue allocation outcomes; development drivers may supply
    // environmental results without treating handle exhaustion as allocation failure.
    internal Func<bool, int, bool>? ScheduledQueueAllocationOutcome { get; set; }
    internal bool TryAllocateScheduledQueue(int size, out ushort handle)
    {
        handle = 0;
        if (ScheduledQueueAllocationOutcome?.Invoke(false, size) == false) return false;
        handle = Allocate(new byte[size]); return true;
    }
    internal bool TryResizeScheduledQueue(ushort handle, int size)
    {
        if (ScheduledQueueAllocationOutcome?.Invoke(true, size) == false) return false;
        Resize(handle, size); return true;
    }
    internal void ClearNativeMessageHistory()
    {
        for (int offset = 0x3d2a; offset < 0x3d66; offset += 2)
        {
            ushort handle = Word(data, offset);
            if (handle != 0) Free(handle);
            Put(data, offset, 0);
        }
    }
    public void Resize(ushort handle, int size)
    {
        if (size is < 1 or > ushort.MaxValue) throw new ArgumentOutOfRangeException(nameof(size));
        var record = Record(handle); Array.Resize(ref record, size); records[handle] = record; createdNames.Remove(handle); retainedMapObjects.Remove(handle);
    }
    internal void RetainMapObject(ushort handle, byte[] record)
    {
        if (handle == 0 || record.Length != 8 || !records.TryAdd(handle, record))
            throw new InvalidDataException("Cannot retain an invalid or already-owned map object.");
        retainedMapObjects.Add(handle);
    }
    internal void DetachMapObject(ushort handle)
    {
        if (!records.TryGetValue(handle, out var record) || record.Length != 8)
            throw new InvalidDataException("Cannot transfer an unresolved map object.");
        records.Remove(handle);
        createdNames.Remove(handle);
        retainedMapObjects.Remove(handle);
    }
    public void Free(ushort handle)
    {
        if (!records.Remove(handle)) throw new InvalidDataException("Cannot release an unresolved item.");
        createdNames.Remove(handle);
        retainedMapObjects.Remove(handle);
        FreeObserver?.Invoke(handle);
    }
    internal bool HasSharedName(ushort handle)
    {
        ushort name = Word(Record(handle), 6);
        if (name == 0) return false;
        ushort creatureList = entityListOffset == 0x4eba ? Word(data, entityListOffset) : (ushort)0;
        var creatures = new HashSet<ushort>();
        if (creatureList != 0 && records.TryGetValue(creatureList, out var registry) && registry.Length >= 4)
        {
            ushort count = Word(registry, 0), capacity = Word(registry, 2);
            if (count <= capacity && registry.Length >= 4 + count * 2)
                for (int i = 0; i < count; i++) creatures.Add(Word(registry, 4 + i * 2));
        }
        ushort expiryQueue = entityListOffset == 0x4eba ? Word(data, 0x4ce6) : (ushort)0;
        if (expiryQueue != 0 && records.TryGetValue(expiryQueue, out var expiry) && expiry.Length >= 4)
        {
            ushort count = Word(expiry, 0), capacity = Word(expiry, 2);
            if (count > capacity || expiry.Length != 4 + capacity * 10 && !(capacity == 0 && expiry.Length == 14)) expiryQueue = 0;
        }
        else expiryQueue = 0;
        ushort worldQueue = entityListOffset == 0x4eba ? Word(data, 0x4154) : (ushort)0;
        if (worldQueue != 0 && records.TryGetValue(worldQueue, out var worldExpiry) && worldExpiry.Length >= 4)
        {
            ushort count = Word(worldExpiry, 0), capacity = Word(worldExpiry, 2);
            if (count > capacity || worldExpiry.Length != Math.Max(14, 4 + capacity * 10)) worldQueue = 0;
        }
        else worldQueue = 0;
        return records.Any(pair => pair.Key != handle && pair.Key != name && pair.Key != creatureList && pair.Key != expiryQueue && pair.Key != worldQueue && !creatures.Contains(pair.Key) && !createdNames.Contains(pair.Key) && !retainedMapObjects.Contains(pair.Key) && pair.Value.Length >= 8 && Word(pair.Value, 6) == name);
    }
    internal void ObserveNameAllocation(ushort handle)
    {
        if (!records.ContainsKey(handle)) throw new InvalidDataException("Name allocation is not owned by the item store."); // recovery-guard: e1-inventory-window-save
        createdNames.Add(handle);
    }
    internal bool HasSharedInventoryName(ushort handle)
    {
        if (handle == 0) return false;
        if (HasSharedName(handle)) return true;
        return (Record(handle)[9] & 128) != 0 && Contents(handle).Any(HasSharedInventoryName);
    }
    // Native1030:1236 ->1060:51d4; unchanged OK still replaces the allocation.
    internal void Rename(ushort handle, string text)
    {
        int end = text.IndexOf('\0'); if (end >= 0) text = text[..end];
        text = text[..Math.Min(text.Length, 255)];
        if (text.Any(character => character > 255)) throw new ArgumentException("Use the original single-byte character set for an object name.", nameof(text));
        if (text.Length != 0 && next > ushort.MaxValue - 2)
            throw new NotSupportedException("Native1060:51d4 naming allocation-pressure failure requires1058:1f58 recovery."); // recovery-guard: e1-name-object
        byte[] item = Record(handle); ushort old = Word(item, 6);
        if (old != 0 && HasSharedName(handle))
            throw new NotSupportedException("Native1060:51d4 shared name-handle disposal and 10b0:2286 subsequent save require native heap ownership recovery. Cancel this dialog, save and reload the game, then retry this rename."); // recovery-guard: e1-name-object
        if (old != 0) Free(old);
        ushort name = text.Length == 0 ? (ushort)0 : AllocateText(text);
        Put(item, 6, name);
    }
    public ushort CreateContainer()
    {
        var record = new byte[45]; record[9] = 128; Put(record, 38, 1);
        Put32(record, 20, uint.MaxValue); Put32(record, 24, uint.MaxValue);
        return Allocate(record);
    }
    // Episode I1028:04c4: fixed player slots, then belt contents, in physical menu order.
    internal (ushort Selection, ushort Handle)[] UseMenuEntries(bool writeMapping = false)
    {
        var result = new List<(ushort Selection, ushort Handle)>();
        void Add(ushort selection, ushort handle)
        {
            if (handle == 0) return;
            byte[] item = Record(handle);
            if ((item[8] & 4) != 0 || (item[9] & 1) == 0)
            {
                if (writeMapping) Put(data, 0x4158 + result.Count * 2, selection);
                result.Add((selection, handle));
            }
        }
        for (ushort slot = 0; slot < 15; slot++) Add(slot, PlayerSlot(slot));
        ushort belt = PlayerSlot(4);
        if (belt != 0 && Record(belt)[0] == 15)
        {
            ushort[] contents = Contents(belt);
            for (ushort slot = 0; slot < contents.Length; slot++) Add((ushort)(15 + slot), contents[slot]);
        }
        return result.ToArray();
    }

    public ushort PlayerSlot(int index)
    {
        if ((uint)index >= 15) throw new ArgumentOutOfRangeException(nameof(index));
        return Word(Record(player), 43 + index * 5);
    }
    // Episode I1068:1b7c/1bd8: stable insertion; shifted slots retain all five bytes, inserted slots only the handle.
    internal ushort[] SortPack()
    {
        ushort bag=PlayerSlot(13);
        if (bag == 0) return [];
        byte[] container=Record(bag); ValidateContainer(container);
        if ((container[9]&64) == 0)
        {
            int count=Word(container,36);
            for (int index=0;index<count;index++)
            {
                ushort handle=Word(container,43+index*5);
                byte[] current=Record(handle);
                byte kind=current[0],subtype=MerchantIdentificationRules.IsKnown(current,data) ? current[1] : (byte)0xfa;
                int position=0;
                while (position<index)
                {
                    byte[] earlier=Record(Word(container,43+position*5));
                    if (earlier[0]>kind || earlier[0] == kind &&
                        (MerchantIdentificationRules.IsKnown(earlier,data) ? earlier[1] : (byte)0xfa)>subtype) break;
                    position++;
                }
                if (position == index) continue;
                container.AsSpan(40+position*5,(index-position)*5).CopyTo(container.AsSpan(45+position*5));
                Put(container,43+position*5,handle);
            }
        }
        List<ushort> invalidated=[];
        for (int index=0;index<unchecked((short)Word(data,0x4cbc));index++)
            if (Word(data,0x4b6f+index*17) == bag) invalidated.Add(Word(data,0x4b60+index*17));
        return invalidated.ToArray();
    }
    public ushort[] Contents(ushort handle)
    {
        var record = Record(handle); ValidateContainer(record);
        return Enumerable.Range(0, Word(record, 36)).Select(i => Word(record, 43 + i * 5)).ToArray();
    }
    public bool Append(ushort destination, ushort item, bool check = true, Action<ushort>? message = null)
        => AppendCore(destination, item, check, message is null ? null : (id, _) => message(id));

    bool AppendCore(ushort destination, ushort item, bool check, Action<ushort, ushort>? message)
    {
        var record = Record(destination); ValidateContainer(record);
        if (record[0] == 16 && record[1] == 13) return AppendPurse(destination, item, message);
        ushort count = Word(record, 36), capacity = Word(record, 38);
        var slots = record.AsSpan(40, capacity * 5).ToArray();
        var handles = Chain(destination); var capacities = Capacities(handles); int playerIndex = Array.IndexOf(handles, player);
        InventoryAppend result;
        if (check)
        {
            var incoming = Record(item);
            bool silent = SilentInventory;
            if ((incoming[9] & 128) != 0)
            {
                var candidate = ResolveContainer(item, new HashSet<ushort>(handles));
                result = InventoryAppendRules.AppendContainerChecked(ref slots, ref count, ref capacity, item, incoming,
                    tables, capacities, playerIndex, destination, candidate, silent);
            }
            else result = InventoryAppendRules.AppendChecked(ref slots, ref count, ref capacity, item, incoming, tables, capacities, playerIndex, silent);
        }
        else
        {
            var incoming = Record(item);
            if ((incoming[9] & 128) != 0)
                result = InventoryAppendRules.AppendContainerUnchecked(ref slots, ref count, ref capacity, item, incoming, tables, capacities,
                    playerIndex, destination, ResolveContainer(item, new HashSet<ushort>(handles)), SilentInventory);
            else
            {
                var totals = capacities.Select(node => node.Totals).ToArray();
                result = InventoryAppendRules.AppendUnchecked(ref slots, ref count, ref capacity, item, incoming, tables, totals, playerIndex);
                for (int i = 0; i < capacities.Length; i++) capacities[i] = capacities[i] with { Totals = totals[i] };
            }
        }
        if (!result.Inserted)
        {
            if (result.Message != 0) message?.Invoke(result.Message,
                result.Message is 0x2bd or 0x2be ? Admission(destination, item).FailedContainer : (ushort)0);
            return false;
        }
        if (record.Length != 40 + slots.Length)
        {
            Resize(destination, 40 + slots.Length);
            record = Record(destination);
        }
        slots.CopyTo(record, 40); Put(record, 36, count); Put(record, 38, capacity); records[destination] = record;
        Apply(handles, capacities.Select(node => node.Totals).ToArray(), result.RecalculateLoad);
        return true;
    }
    ContainerNode ResolveContainer(ushort handle, HashSet<ushort> owned)
    {
        if (!owned.Add(handle)) throw new InvalidDataException("Container ownership is cyclic or duplicated.");
        var record = Record(handle); ValidateContainer(record);
        var children = new List<ContainerNode?>();
        foreach (ushort child in Contents(handle))
        {
            if (child == 0) { children.Add(null); continue; }
            var incoming = Record(child);
            if ((incoming[9] & 128) != 0) children.Add(ResolveContainer(child, owned));
            else
            {
                if (!owned.Add(child)) throw new InvalidDataException("Container ownership is cyclic or duplicated.");
                children.Add(null);
            }
        }
        return new(record[9], children);
    }
    public void RequireOrdinaryMerge(ushort destination, ushort source)
    {
        if (destination == source) throw new ArgumentException("Expected distinct inventory roots.");
        ValidateContainer(Record(destination)); ValidateContainer(Record(source));
        var owned = new HashSet<ushort>();
        _ = ResolveContainer(destination, owned);
        _ = ResolveContainer(source, owned);
        byte[] target = Record(destination);
        if (target[0] == 16 && target[1] == 13)
        {
            // Ordinary0162 moves purses intact;1834 validates its two purse layouts separately.
            if (Contents(destination).Length != 4) throw new InvalidDataException("The native subtype13 purse must have four denomination slots.");
            foreach (ushort child in Contents(source))
            {
                if (child == 0) continue;
                byte[] item = Record(child);
                if (item[0] == 18 && (item.Length < 22 || item[1] > 4))
                    throw new NotSupportedException("Only native denomination records can be merged into a quantity purse.");
                if (item[0] == 16 && item[1] == 13) { RequirePurse(destination); RequirePurse(child); }
            }
        }
    }
    // Native1068:0572 keeps earlier successful appends when a later one fails; source is freed only on complete success.
    public bool MergeOrdinaryInventories(ushort destination, ushort source, Action<ushort, ushort>? message = null)
    {
        RequireOrdinaryMerge(destination, source);
        foreach (ushort child in Contents(source))
            if (child != 0 && !AppendCore(destination, child, true, message)) return false;
        ushort name = Word(Record(source), 6); if (name != 0) Free(name);
        Free(source); return true;
    }
    bool AppendPurse(ushort purseHandle, ushort item, Action<ushort, ushort>? message)
    {
        if (purseHandle == item) throw new ArgumentException("Expected distinct purse and item handles.");
        byte[] incoming = Record(item);
        if (incoming[0] == 18)
        {
            if (!StackCurrency(purseHandle, item, (id, failedContainer) => message?.Invoke(id, failedContainer))) return false;
            FreeInventory(item);
            return true;
        }
        if (incoming[0] != 16 || incoming[1] != 13) return false;
        TransferPurse(purseHandle, item, message);
        return false; // Native1068:0162 ignores1834 success and returns zero on this arm.
    }
    internal bool TransferPurse(ushort destination, ushort source, Action<ushort, ushort>? warning = null)
    {
        RequirePurse(destination); RequirePurse(source);
        var checkpoint = Checkpoint(); byte[] savedData = data.ToArray();
        try
        {
            for (int index = 0; index < 4; index++)
            {
                ushort coin = Word(Record(source), 43 + index * 5);
                uint quantity = CurrencyQuantity(coin);
                ChangeTotals(source, false, quantity, quantity, recalculatePlayerLoad: false);
                if (!StackCurrency(destination, coin, (id, container) => warning?.Invoke(id, container)))
                {
                    ChangeTotals(source, true, quantity, quantity, recalculatePlayerLoad: false);
                    return false;
                }
                // Native1834 captures the current pointer, then clears high BEFORE low.
                if (coin != 0) { Put(Record(coin), 20, 0); Put(Record(coin), 18, 0); }
                else
                {
                    ushort pointer = Word(data, 0);
                    _ = CurrencyQuantity(0); // Reject unrepresented word crossings before either write.
                    Put(data, unchecked((ushort)(pointer + 20)), 0);
                    Put(data, unchecked((ushort)(pointer + 18)), 0);
                }
            }
            return true;
        }
        catch { Restore(checkpoint); savedData.CopyTo(data, 0); throw; }
    }
    void RequirePurse(ushort handle)
    {
        byte[] purse = Record(handle);
        if (purse[0] != 16 || purse[1] != 13) throw new InvalidDataException("Expected a native subtype13 purse.");
        if (Contents(handle).Length != 4) throw new InvalidDataException("The native subtype13 purse must have four denomination slots.");
    }
    // Only call inside an atomic command or a staged world. A refused move must roll back the whole exchange.
    internal string EquipPack(ushort handle, bool purchased = false)
    {
        ushort old = PlayerSlot(13);
        var item = Record(handle);
        if (!new ItemKind(item[0], item[1]).IsPack || handle == old)
            throw new ArgumentException("Select a replacement pack.");
        if (old != 0 && EquipmentRules.CannotRemove(13, Record(old)))
            throw new ArgumentException("You cannot remove your current pack.");
        if (!purchased)
        {
            if (PlayerSlot(7) == handle) Remove(player, handle);
            else if (old != 0 && Contents(old).Contains(handle)) Remove(old, handle);
            else throw new ArgumentException("Select a pack from your inventory or free hand.");
        }
        if (old != 0)
        {
            Remove(player, old);
            foreach (ushort child in Contents(old))
            {
                Remove(old, child);
                if (!Append(handle, child))
                    throw new ArgumentException("The new pack cannot hold everything. Empty some of your current pack first.");
            }
        }
        if (!InsertPlayer(13, handle))
            throw new ArgumentException("You cannot carry the new pack with this load.");
        if (old == 0) return "Pack equipped.";
        if (Append(handle, old)) return "Pack equipped. Your old pack is inside it.";
        if (PlayerSlot(7) == 0 && InsertPlayer(7, old)) return "Pack equipped. Your old pack is in your free hand.";
        throw new ArgumentException("No room for the old pack. Free your hand or reduce your load first.");
    }

    public ushort PlayerHandle => player;
    public bool InsertPlayer(int slot, ushort item, bool recalculatePlayerLoad = true) => Insert(player, slot, item, recalculatePlayerLoad: recalculatePlayerLoad);
    public bool Insert(ushort destination, int slot, ushort item, bool check = true, Action<ushort>? message = null, bool recalculatePlayerLoad = true)
    {
        var record = Record(destination); ValidateContainer(record);
        if (record[0] == 16 && record[1] == 13) return AppendPurse(destination, item, message is null ? null : (id, _) => message(id));
        var handles = Chain(destination); var capacities = Capacities(handles); int playerIndex = Array.IndexOf(handles, player);
        ushort weapon = playerIndex == 0 ? PlayerSlot(2) : (ushort)0;
        byte? weaponSubtype = weapon == 0 ? null : Record(weapon)[1];
        var incoming = Record(item);
        var candidate = (incoming[9] & 128) != 0 ? ResolveContainer(item, new HashSet<ushort>(handles)) : null;
        bool silent = SilentInventory;
        var slots = record.AsSpan(40, Word(record, 36) * 5);
        var result = check
            ? InventoryInsertionRules.InsertChecked(slots, slot, item, incoming, tables, capacities, playerIndex, weaponSubtype, silent, candidate, destination)
            : InventoryInsertionRules.InsertUnchecked(slots, slot, item, incoming, tables, capacities, playerIndex, weaponSubtype, silent, candidate, destination);
        if (result.Inserted) Apply(handles, capacities.Select(node => node.Totals).ToArray(),
            result.RecalculateLoad && (entityListOffset == 0x4fd2 || recalculatePlayerLoad));
        foreach (ushort id in result.Messages) message?.Invoke(id);
        return result.Inserted;
    }
    public void Remove(ushort source, ushort item)
    {
        var record = Record(source); ValidateContainer(record); ushort count = Word(record, 36);
        var handles = Chain(source); var totals = Capacities(handles).Select(node => node.Totals).ToArray();
        bool refresh = InventoryRemovalRules.Remove(record.AsSpan(40), ref count, -1, item, Record(item), tables, totals, Array.IndexOf(handles, player));
        Put(record, 36, count);
        Apply(handles, totals, refresh);
    }
    public CurrencyWallet Wallet()
    {
        // Native1058:16b6 returns zero carried currency when the purse slot is empty.
        ushort purse = PlayerSlot(14);
        if (purse == 0) return new(0, 0, 0, 0, Read32(data, bankOffset));
        var coins = Contents(purse);
        if (coins.Length != 4) throw new InvalidDataException("Expected the four original denomination slots.");
        return new(CurrencyQuantity(coins[0]), CurrencyQuantity(coins[1]), CurrencyQuantity(coins[2]), CurrencyQuantity(coins[3]), Read32(data, bankOffset));
    }
    uint CurrencyQuantity(ushort handle)
    {
        if (handle != 0) return Read32(Record(handle), 18);
        // Native1700 dereferences DS:0 and wraps each effective word address independently.
        ushort pointer = Word(data, 0);
        if (unchecked((ushort)(pointer + 18)) == ushort.MaxValue || unchecked((ushort)(pointer + 20)) == ushort.MaxValue)
            throw new NotSupportedException("Native1058:1700 currency alias word crossing the retained DS arena requires adjacent-segment storage recovery."); // recovery-guard: e1-container-transfer
        return Word(data, unchecked((ushort)(pointer + 18))) | (uint)Word(data, unchecked((ushort)(pointer + 20))) << 16;
    }
    // Native1068:1d74 considers a purse empty by currency value, not by its persistent slots.
    internal bool IsEmptyForSale(ushort handle)
    {
        byte[] record = Record(handle);
        if (record[0] != 16 || record[1] != 13) return Contents(handle).All(child => child == 0);
        uint total = 0, denomination = 1;
        for (int slot = 0; slot < 4; slot++, denomination *= 10)
        {
            ushort coin = Word(record, 43 + slot * 5);
            uint quantity = CurrencyQuantity(coin);
            total = unchecked(total + quantity * denomination);
        }
        return total == 0;
    }
    // Native1088:035c. The caller1088:02b4 performs its final load refresh after the notice.
    public void DepositAllCurrency()
    {
        var checkpoint = Checkpoint(); byte[] savedData = data.ToArray();
        var observer = FreeObserver; List<ushort> freed = [];
        if (observer is not null) FreeObserver = freed.Add;
        void Credit(uint value) => Put32(data, bankOffset, unchecked(Read32(data, bankOffset) + value));
        void DepositPurse(ushort purse)
        {
            ValidateContainer(Record(purse));
            ushort[] coins = Contents(purse);
            if (coins.Length != 4) throw new InvalidDataException("The native subtype13 purse must have four denomination slots.");
            Credit(CurrencyRules.WalletTotal(new(CurrencyQuantity(coins[0]), CurrencyQuantity(coins[1]),
                CurrencyQuantity(coins[2]), CurrencyQuantity(coins[3]), 0)));
            for (int index = 0; index < 4; index++)
            {
                ushort coin = Word(Record(purse), 43 + index * 5);
                uint quantity = CurrencyQuantity(coin);
                if (coin != 0) Put32(Record(coin), 18, 0);
                else
                {
                    // Native0534 clears high then low through the pointer captured for this slot.
                    ushort pointer = Word(data, 0);
                    Put(data, unchecked((ushort)(pointer + 20)), 0);
                    Put(data, unchecked((ushort)(pointer + 18)), 0);
                }
                ChangeTotals(purse, false, quantity, quantity, recalculatePlayerLoad: false);
            }
        }
        void Visit(ushort source, ushort handle)
        {
            byte[] item = Record(handle);
            if (item[0] == 18)
            {
                if (HasSharedName(handle))
                    throw new NotSupportedException("Native1088:0436/1058:1fac shared name-handle disposal and 10b0:2286 subsequent save require native heap ownership recovery."); // recovery-guard: e1-bank-deposit
                uint value = Read32(item, 18);
                for (int denomination = item[1]; denomination > 1; denomination--)
                    value = unchecked(value * 10);
                Credit(value);
                Remove(source, handle);
                FreeInventory(handle);
            }
            else if (item[0] == 16 && item[1] == 13) DepositPurse(handle);
            else if ((item[9] & 128) != 0)
            {
                // Native1088:0436 walks backward so variable-slot compaction cannot skip coins.
                ushort[] children = Contents(handle);
                for (int index = children.Length - 1; index >= 0; index--)
                    if (children[index] != 0) Visit(handle, children[index]);
            }
        }
        try
        {
            // Native035c visits the player's fifteen fixed slots in ascending order.
            for (int slot = 0; slot < 15; slot++)
            {
                ushort handle = PlayerSlot(slot);
                if (handle != 0) Visit(player, handle);
            }
        }
        catch
        {
            Restore(checkpoint); savedData.CopyTo(data, 0); throw;
        }
        finally { FreeObserver = observer; }
        foreach (ushort handle in freed) observer!(handle);
    }
    public bool Pay(uint amount)
    {
        CurrencyWallet wallet = Wallet();
        if (!CurrencyRules.TryPay(wallet, amount, out var payment)) return false;
        var checkpoint = Checkpoint(); byte[] savedData = data.ToArray();
        try
        {
            uint required = Math.Min(CurrencyRules.WalletTotal(wallet), amount);
            Put32(data, bankOffset, payment.Wallet.Bank);
            if (required == 0 && amount != 0) return true;
            ushort purse = PlayerSlot(14);
            if (purse == 0)
                throw new NotSupportedException("Native1058:176a zero payment without a purse requires its DS:0 container alias recovery."); // recovery-guard: e1-container-transfer
            ushort Coin(int index)
            {
                if ((uint)index >= 4)
                    throw new NotSupportedException("Native1058:1822 borrowing beyond four denomination slots requires adjacent purse storage recovery."); // recovery-guard: e1-container-transfer
                return Word(Record(purse), 43 + index * 5);
            }
            (byte[] Bytes, int Low, int High) QuantityLocation(ushort handle)
            {
                if (handle != 0) return (Record(handle), 18, 20);
                ushort pointer = Word(data, 0);
                int low = unchecked((ushort)(pointer + 18)), high = unchecked((ushort)(pointer + 20));
                if (low == ushort.MaxValue || high == ushort.MaxValue)
                    throw new NotSupportedException("Native1058:176a/1822 currency alias word crossing DS requires adjacent-segment storage recovery."); // recovery-guard: e1-container-transfer
                return (data, low, high);
            }
            void Change(ushort handle, uint quantity, bool add)
            {
                // Each native add/sub captures its pointer afresh, then writes low before high.
                var location = QuantityLocation(handle);
                uint old = Word(location.Bytes, location.Low) | (uint)Word(location.Bytes, location.High) << 16;
                uint value = add ? unchecked(old + quantity) : unchecked(old - quantity);
                Put(location.Bytes, location.Low, (ushort)value);
                Put(location.Bytes, location.High, (ushort)(value >> 16));
            }
            uint Borrow(int index, uint available, uint needed)
            {
                ushort coin = Coin(index);
                uint changed = CurrencyRules.BorrowQuantity(available, needed);
                uint current = CurrencyQuantity(coin);
                if (unchecked((int)current) < unchecked((int)changed)) Change(coin, Borrow(index + 1, current, changed), true);
                Change(coin, changed, false);
                uint extra = unchecked(changed * 9);
                ChangeTotals(purse, true, extra, extra, recalculatePlayerLoad: false);
                return unchecked(changed * 10);
            }
            ushort ones = Coin(0); uint available = CurrencyQuantity(ones);
            if (available < required) Change(ones, Borrow(1, available, required), true);
            Change(ones, required, false);
            ChangeTotals(purse, false, required, required, recalculatePlayerLoad: false);
            return true;
        }
        catch { Restore(checkpoint); savedData.CopyTo(data, 0); throw; }
    }
    // Episode I 1058:18f6: a rejected wallet credit becomes a loose item, then is freed if the bag rejects it.
    public ushort[] CreditQuantity(int index, uint quantity) => CreditQuantity(index, quantity, out _);

    // CASTLE2 8:18f4 also tries the bag when the purse cannot take a denomination.
    internal ushort[] CreditQuantity(int index, uint quantity, out bool credited)
    {
        credited = false;
        if ((uint)index >= 4) throw new ArgumentOutOfRangeException(nameof(index));
        var messages = new List<ushort>(); ushort wallet = PlayerSlot(14);
        if (wallet == 0) messages.Add(0x32f);
        else
        {
            if (Word(Record(wallet), 43 + index * 5) == 0) return [];
            var handles = Chain(wallet);
            var admission = InventoryEntryRules.Check(Capacities(handles), new(quantity, quantity), Array.IndexOf(handles, player), SilentInventory);
            if (admission.Allowed)
            {
                byte[] coin = Record(Word(Record(wallet), 43 + index * 5));
                Put32(coin, 18, unchecked(Read32(coin, 18) + quantity));
                ChangeTotals(wallet, true, quantity, quantity, recalculatePlayerLoad: false);
                credited = true;
                return [];
            }
            if (admission.Message != 0) messages.Add(admission.Message);
            messages.Add(0x32e);
        }
        var record = QuantityItemRules.Create(index + 1, quantity); record[10] = 0x10;
        ushort item = Allocate(record), bag = PlayerSlot(13);
        if (bag == 0) messages.Add(0x1db);
        else if (Append(bag, item, message: messages.Add))
        {
            credited = true;
            return messages.ToArray();
        }
        Free(item); return messages.ToArray();
    }
    internal (InventoryEntry Result, ushort FailedContainer) Admission(ushort container, ushort item)
    {
        var handles = Chain(container);
        var result = InventoryEntryRules.Check(Capacities(handles), ItemContributionRules.Read(Record(item), tables), Array.IndexOf(handles, player), SilentInventory, out int failed);
        return (result, failed < 0 ? (ushort)0 : handles[failed]);
    }
    internal bool CollectQuantity(ushort item, Action<ushort, ushort> warning)
    {
        ushort wallet = PlayerSlot(14);
        if (wallet == 0) throw new ArgumentException("Expected a purse and a supported coin record.");
        return StackCurrency(wallet, item, warning);
    }
    public void CreditAdmittedQuantity(int index, uint quantity)
    {
        ushort wallet = PlayerSlot(14); var contents = Contents(wallet);
        if ((uint)index >= contents.Length) throw new ArgumentOutOfRangeException(nameof(index));
        if (contents[index] == 0) return; // Native18f6 leaves a missing selected denomination untouched.
        var handles = Chain(wallet); var capacities = Capacities(handles);
        if (!InventoryEntryRules.Check(capacities, new(quantity, quantity), Array.IndexOf(handles, player), false).Allowed)
            throw new NotSupportedException("Coin credit requires the original overflow/fallback item path.");
        byte[] coin = Record(contents[index]);
        Put32(coin, 18, unchecked(Read32(coin, 18) + quantity));
        ChangeTotals(wallet, true, quantity, quantity, recalculatePlayerLoad: false);
    }
    internal void BeginQuantitySelection(ushort source, ushort handle)
    {
        byte[] item = Record(handle), parent = Record(source);
        if (item.Length < 22 || (item[9] & 8) == 0 || !Contents(source).Contains(handle))
            throw new ArgumentException("Choose a quantity item in its current container.", nameof(handle));
        Put(data, 0x3d66, handle);
        Put(data, 0x3d68, parent[0] == 16 && parent[1] == 13 ? (ushort)1 : (ushort)0);
        Put(data, 0x3d6a, source);
    }
    internal (ushort Handle, bool RemoveOriginal) SelectQuantity(string? text)
    {
        ushort original = Word(data, 0x3d66), source = Word(data, 0x3d6a);
        byte[] item = Record(original);
        uint available = Read32(item, 18), quantity = text is null ? 0 : QuantitySelectionRules.Parse(text);
        if (quantity == 0 || quantity > available) return (0, false);
        if (quantity == available && Word(data, 0x3d68) == 0)
        {
            Put(data, 0x3d68, 1);
            return (original, true);
        }
        // Unlike native 23b0, give the split a private name so disposal cannot corrupt the source save.
        ushort name = Word(item, 6);
        byte[]? textRecord = name == 0 ? null : Record(name);
        if (textRecord != null && (textRecord.Length is < 1 or > 256 ||
            Array.IndexOf(textRecord, (byte)0) != textRecord.Length - 1))
            throw new InvalidDataException("Invalid quantity item name.");
        if (name != 0 && next > ushort.MaxValue - 4)
            throw new NotSupportedException("Named split requires two free handles."); // recovery-guard: e1-container-transfer
        byte[] split = item.ToArray();
        ushort handle = Allocate(split);
        if (textRecord != null)
        {
            ushort copy = Allocate(textRecord.ToArray());
            ObserveNameAllocation(copy);
            Put(split, 6, copy);
        }
        uint price = Read32(item, 2), remaining = available - quantity;
        Put32(item, 18, remaining); Put32(split, 18, quantity);
        Put32(split, 2, QuantitySelectionRules.PortionPrice(price, quantity, available));
        Put32(item, 2, QuantitySelectionRules.PortionPrice(price, remaining, available));
        var contribution = ItemContributionRules.Read(split, tables);
        ChangeTotals(source, false, contribution.Weight, contribution.Word10, recalculatePlayerLoad: false);
        RefreshPlayerLoad();
        Put(data, 0x3d68, 0);
        return (handle, false);
    }
    public void ChangeTotals(ushort container, bool add, uint quantity)
        => ChangeTotals(container, add, quantity, quantity);
    internal void ChangeTotals(ushort container, bool add, uint weight, uint word10, bool recalculatePlayerLoad = true)
    {
        var handles = Chain(container); var totals = Capacities(handles).Select(node => node.Totals).ToArray();
        bool refresh = InventoryTotalRules.Change(totals, weight, word10, add ? (ushort)1 : (ushort)0, Array.IndexOf(handles, player));
        Apply(handles, totals, refresh && recalculatePlayerLoad);
    }
    internal ushort CreateThiefCoin(byte denomination, uint quantity)
    {
        var record = QuantityItemRules.Create(denomination, quantity); record[10] = 0x10;
        return Allocate(record);
    }
    internal void DebitThiefCoin(ushort wallet, ushort coinHandle, uint quantity)
    {
        byte[] coin = Record(coinHandle);
        if (coin[0] != 18 || coin[1] is < 1 or > 4 || Read32(coin, 18) < quantity)
            throw new InvalidDataException("The Thief currency debit does not match a native denomination record.");
        byte[] taken = (byte[])coin.Clone(); Put32(taken, 18, quantity);
        var contribution = ItemContributionRules.Read(taken, tables);
        Put32(coin, 18, unchecked(Read32(coin, 18) - quantity));
        ChangeTotals(wallet, false, contribution.Weight, contribution.Word10);
    }
    internal bool StackThiefCoin(ushort purseHandle, ushort coinHandle, Action<ushort>? message = null)
        => StackCurrency(purseHandle, coinHandle, (id, _) => message?.Invoke(id));
    bool StackCurrency(ushort purseHandle, ushort coinHandle, Action<ushort, ushort> warning)
    {
        byte[] purse = Record(purseHandle), coin;
        if (coinHandle != 0) coin = Record(coinHandle);
        else
        {
            ushort pointer = Word(data, 0);
            coin = new byte[36];
            for (int index = 0; index < coin.Length; index++) coin[index] = data[unchecked((ushort)(pointer + index))];
        }
        if (purse[0] != 16 || purse[1] != 13 || coin[1] > 4)
            throw new NotSupportedException("Native1068:179a currency stacking requires a subtype13 purse and denomination0 through4."); // recovery-guard: e1-container-transfer
        if (coin[1] == 0) return true;
        uint incomingQuantity = CurrencyQuantity(coinHandle);
        if (coinHandle == 0 && (coin[9] & 128) != 0)
        {
            ushort pointer = Word(data, 0);
            foreach (int field in new[] { (coin[9] & 16) != 0 ? 28 : 12, (coin[9] & 32) != 0 ? 32 : 16 })
                if (unchecked((ushort)(pointer + field)) == ushort.MaxValue || unchecked((ushort)(pointer + field + 2)) == ushort.MaxValue)
                    throw new NotSupportedException("Native1078:0000 currency contribution alias crossing DS requires adjacent-segment storage recovery."); // recovery-guard: e1-container-transfer
        }
        var contribution = ItemContributionRules.Read(coin, tables);
        ushort[] slots = Contents(purseHandle);
        if (slots.Length != 4) throw new InvalidDataException("The native subtype13 purse must have four denomination slots.");
        var handles = Chain(purseHandle);
        var result = InventoryEntryRules.Check(Capacities(handles), contribution, Array.IndexOf(handles, player), SilentInventory, out int failed);
        if (!result.Allowed)
        {
            if (result.Message != 0) warning(result.Message, failed < 0 ? (ushort)0 : handles[failed]);
            return false;
        }
        ushort target = slots[coin[1] - 1];
        uint quantity = unchecked(CurrencyQuantity(target) + incomingQuantity);
        if (target != 0) Put32(Record(target), 18, quantity);
        else
        {
            // Capture the pointer before a low-word alias write can change DS:0 itself.
            ushort pointer = Word(data, 0);
            Put(data, unchecked((ushort)(pointer + 18)), (ushort)quantity);
            Put(data, unchecked((ushort)(pointer + 20)), (ushort)(quantity >> 16));
        }
        ChangeTotals(purseHandle, true, contribution.Weight, contribution.Word10, recalculatePlayerLoad: false);
        RefreshPlayerLoad();
        return true;
    }
    ushort[] Chain(ushort handle)
    {
        var chain = new List<ushort>();
        while (handle != 0)
        {
            if (chain.Contains(handle)) throw new InvalidDataException("Cyclic container ownership.");
            var record = Record(handle); ValidateContainer(record); chain.Add(handle); handle = Word(record, 10);
        }
        if (chain.Count == 0) throw new InvalidDataException("Empty container chain.");
        return chain.ToArray();
    }
    ContainerCapacity[] Capacities(ushort[] handles) => handles.Select(Capacity).ToArray();
    internal ContainerCapacity Capacity(ushort handle)
    {
        var record = Record(handle);
        return new ContainerCapacity(new(record[9], Read32(record, 12), Read32(record, 16)), Read32(record, 20), Read32(record, 24));
    }
    void Apply(ushort[] handles, ContainerTotals[] totals, bool refresh)
    {
        for (int i = 0; i < handles.Length; i++) { Put32(Record(handles[i]), 12, totals[i].Weight); Put32(Record(handles[i]), 16, totals[i].Word10); }
        if (refresh) RefreshPlayerLoad();
    }
    internal void RefreshPlayerLoad()
    {
        var record = Record(player);
        // C2 1050:1cfc stores the weight-derived action factor at DS:4e1e; C1 uses DS:4d18.
        int loadFactorOffset = entityListOffset == 0x4eba ? 0x4d18 : 0x4e1e;
        var load = InventoryCapacityRules.RecalculateLoad(Read32(record, 12), Read32(record, 20), true,
            Word(data, loadFactorOffset));
        Put(data, loadFactorOffset, load.Value);
    }
    static void ValidateContainer(byte[] record)
    {
        if (record.Length < 40 || (record[9] & 128) == 0 || Word(record, 36) > Word(record, 38) || record.Length < 40 + Word(record, 38) * 5)
            throw new InvalidDataException("Invalid container record.");
    }
    internal static ushort Word(ReadOnlySpan<byte> record, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(record[offset..]);
    internal static uint Read32(ReadOnlySpan<byte> record, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(record[offset..]);
    internal static void Put(Span<byte> record, int offset, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(record[offset..], value);
    internal static void Put32(Span<byte> record, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(record[offset..], value);
}
