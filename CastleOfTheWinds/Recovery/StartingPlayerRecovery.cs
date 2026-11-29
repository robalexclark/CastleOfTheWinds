using System.Buffers.Binary;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public sealed record RecoveredStartingPlayer(byte[] Data, ushort InventoryHandle,
    IReadOnlyDictionary<ushort, byte[]> Items, IReadOnlyList<byte> StatusRefreshes);

public static class StartingPlayerRecovery
{
    // 1008:3194..32f7. Handles are deterministic logical IDs matching the oracle's allocator, not Win16 heap addresses.
    public static RecoveredStartingPlayer Create(NeImage image, ReadOnlySpan<byte> attributes)
    {
        ushort next = 0x6000;
        return Create(image, attributes, _ => { ushort handle = next; next += 2; return handle; }, (_, _) => { }, (_, _) => { });
    }

    internal static RecoveredStartingPlayer Create(NeImage image, ReadOnlySpan<byte> attributes,
        Func<ushort, ushort> allocate, Action<ushort, ushort> resize, Action<ushort, byte[]> write,
        byte[]? initializedData = null)
    {
        var values = attributes.ToArray();
        if (values.Length != 4 || values.Any(value => value is < 20 or > 72) || values.Sum(value => value) is < 130 or > 230)
            throw new ArgumentException("Expected four legal character-creation attributes and remaining points 0 through 100.", nameof(attributes));
        var definitions = StartingItemDataRecovery.Read(image);
        var tables = ItemDataRecovery.ReadContributionSegment(image);
        byte[] data;
        if (initializedData is null)
        {
            data = new byte[65536]; image.Data(image.Segments[31]).CopyTo(data, 0);
        }
        else
        {
            if (initializedData.Length != 65536) throw new ArgumentException("Expected a complete 64K data segment.", nameof(initializedData));
            data = initializedData;
        }
        attributes.CopyTo(data.AsSpan(0x4cec)); BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4dea), 0);
        var refresh = PlayerInitializationRules.Initialize(data).ToList();
        var inventory = PlayerInventoryRules.CreateEmpty(attributes[0], ItemDataRecovery.ReadPlayerSlotKinds(image));
        ushort playerHandle = allocate(115);
        var records = new Dictionary<ushort, byte[]> { [playerHandle] = inventory.Record };
        write(playerHandle, inventory.Record);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4dea), playerHandle);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4d18), inventory.Load); if (inventory.RefreshStatus) refresh.Add(2);
        var player = inventory.Record;
        var chain = new[] { new ContainerCapacity(new(player[9], 0, 0), BinaryPrimitives.ReadUInt32LittleEndian(player.AsSpan(20)), BinaryPrimitives.ReadUInt32LittleEndian(player.AsSpan(24))) };
        void UpdateLoad()
        {
            BinaryPrimitives.WriteUInt32LittleEndian(player.AsSpan(12), chain[0].Totals.Weight);
            BinaryPrimitives.WriteUInt32LittleEndian(player.AsSpan(16), chain[0].Totals.Word10);
            var load = InventoryCapacityRules.RecalculateLoad(chain[0].Totals.Weight, chain[0].WeightCapacity, true, 0);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4d18), load.Value); if (load.RefreshStatus) refresh.Add(2);
        }
        void Insert(ushort handle, int index, ContainerNode? candidate = null)
        {
            var item = records[handle];
            var result = InventoryInsertionRules.InsertChecked(player.AsSpan(40, 75), index, handle, item, tables, chain, 0, null, false, candidate, playerHandle);
            if (!result.Inserted) throw new InvalidDataException($"Original starting item {handle:x4} did not fit slot {index}.");
            if (result.RecalculateLoad) UpdateLoad();
        }
        ushort bagHandle = allocate(45); records.Add(bagHandle, definitions.Bag);
        definitions.Bag[9] |= 1; Insert(bagHandle, 13, new(definitions.Bag[9], []));
        write(bagHandle, definitions.Bag); write(playerHandle, player);
        ushort weaponHandle = allocate(22); records.Add(weaponHandle, definitions.Weapon);
        definitions.Weapon[9] |= 1; Insert(weaponHandle, 2);
        // The starting weapon's original activated effect is type 13: arg1, arg0, parameter become attack words 0090/0092/0094.
        if ((BinaryPrimitives.ReadUInt16LittleEndian(definitions.Weapon.AsSpan(12)) & 0x3ff) != 13)
            throw new InvalidDataException("Starting weapon effect changed.");
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x90), BinaryPrimitives.ReadUInt16LittleEndian(definitions.Weapon.AsSpan(20)));
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x92), BinaryPrimitives.ReadUInt16LittleEndian(definitions.Weapon.AsSpan(18)));
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x94), BinaryPrimitives.ReadUInt16LittleEndian(definitions.Weapon.AsSpan(16)));
        UpdateLoad();
        write(weaponHandle, definitions.Weapon); write(playerHandle, player);
        ushort purseHandle = allocate(45);
        byte[] initialPurse = definitions.QuantityContainer[..45];
        initialPurse[9] &= 0xbf;
        BinaryPrimitives.WriteUInt16LittleEndian(initialPurse.AsSpan(36), 0);
        BinaryPrimitives.WriteUInt16LittleEndian(initialPurse.AsSpan(38), 1);
        initialPurse.AsSpan(40, 5).Clear();
        write(purseHandle, initialPurse);
        resize(purseHandle, 65);
        records.Add(purseHandle, definitions.QuantityContainer);
        write(purseHandle, definitions.QuantityContainer);
        for (int i = 0; i < 4; i++)
        {
            ushort handle = allocate(22); records.Add(handle, definitions.Quantities[i]);
            BinaryPrimitives.WriteUInt16LittleEndian(definitions.QuantityContainer.AsSpan(43 + i * 5), handle);
            write(handle, definitions.Quantities[i]); write(purseHandle, definitions.QuantityContainer);
        }
        Insert(purseHandle, 14, new(definitions.QuantityContainer[9], definitions.Quantities.Select(item => (ContainerNode?)new ContainerNode(item[9], [])).ToArray()));
        write(purseHandle, definitions.QuantityContainer); write(playerHandle, player);
        return new(data, playerHandle, records, refresh);
    }
}
