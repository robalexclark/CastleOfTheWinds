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
        return Create(image, attributes, _ => { ushort handle = next; next += 2; return handle; }, (_, _) => { });
    }

    internal static RecoveredStartingPlayer Create(NeImage image, ReadOnlySpan<byte> attributes,
        Func<ushort, ushort> allocate, Action<ushort, ushort> resize)
    {
        var values = attributes.ToArray();
        if (values.Length != 4 || values.Any(value => value is < 20 or > 72) || values.Sum(value => value) is < 130 or > 230)
            throw new ArgumentException("Expected four legal character-creation attributes and remaining points 0 through 100.", nameof(attributes));
        var definitions = StartingItemDataRecovery.Read(image);
        var tables = ItemDataRecovery.ReadContributionSegment(image);
        var data = new byte[65536]; image.Data(image.Segments[31]).CopyTo(data, 0);
        attributes.CopyTo(data.AsSpan(0x4cec)); BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4dea), 0);
        var refresh = PlayerInitializationRules.Initialize(data).ToList();
        ushort playerHandle = allocate(115), bagHandle = allocate(45), weaponHandle = allocate(22), purseHandle = allocate(45);
        resize(purseHandle, 65);
        var inventory = PlayerInventoryRules.CreateEmpty(attributes[0], ItemDataRecovery.ReadPlayerSlotKinds(image));
        var records = new Dictionary<ushort, byte[]> { [playerHandle] = inventory.Record, [bagHandle] = definitions.Bag, [weaponHandle] = definitions.Weapon,
            [purseHandle] = definitions.QuantityContainer };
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
        definitions.Bag[9] |= 1; Insert(bagHandle, 13, new(definitions.Bag[9], []));
        definitions.Weapon[9] |= 1; Insert(weaponHandle, 2);
        // The starting weapon's original activated effect is type 13: arg1, arg0, parameter become attack words 0090/0092/0094.
        if ((BinaryPrimitives.ReadUInt16LittleEndian(definitions.Weapon.AsSpan(12)) & 0x3ff) != 13)
            throw new InvalidDataException("Starting weapon effect changed.");
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x90), BinaryPrimitives.ReadUInt16LittleEndian(definitions.Weapon.AsSpan(20)));
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x92), BinaryPrimitives.ReadUInt16LittleEndian(definitions.Weapon.AsSpan(18)));
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x94), BinaryPrimitives.ReadUInt16LittleEndian(definitions.Weapon.AsSpan(16)));
        UpdateLoad();
        for (int i = 0; i < 4; i++)
        {
            ushort handle = allocate(22); records.Add(handle, definitions.Quantities[i]);
            BinaryPrimitives.WriteUInt16LittleEndian(definitions.QuantityContainer.AsSpan(43 + i * 5), handle);
        }
        Insert(purseHandle, 14, new(definitions.QuantityContainer[9], definitions.Quantities.Select(item => (ContainerNode?)new ContainerNode(item[9], [])).ToArray()));
        return new(data, playerHandle, records, refresh);
    }
}
