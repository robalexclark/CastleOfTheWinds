using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public readonly record struct InventoryStack(bool Accepted, bool RecalculateLoad, ushort Message = 0);

public readonly record struct InventoryStackTransfer(bool Complete, int Transferred, int LoadRequests, ushort Message = 0);

public static class InventoryStackRules
{
    // Episode I 1068:1834: committed earlier slots stay transferred if a later slot fails admission.
    public static InventoryStackTransfer TransferFour(Span<byte> sourceItems, Span<uint> destinationQuantities,
        ReadOnlySpan<byte> tables, Span<ContainerCapacity> sourceChain, Span<ContainerCapacity> destinationChain,
        int sourcePlayerIndex, int destinationPlayerIndex, bool silent)
    {
        if (sourceItems.Length != 144 || destinationQuantities.Length != 4)
            throw new ArgumentException("Expected four source records and four destination quantities.");
        if (sourceChain.IsEmpty || destinationChain.IsEmpty) throw new ArgumentException("Expected resolved container chains.");
        if (sourcePlayerIndex < -1 || sourcePlayerIndex >= sourceChain.Length) throw new ArgumentOutOfRangeException(nameof(sourcePlayerIndex));
        if (destinationPlayerIndex < -1 || destinationPlayerIndex >= destinationChain.Length) throw new ArgumentOutOfRangeException(nameof(destinationPlayerIndex));
        for (int i = 0; i < 4; i++)
            if (sourceItems[i * 36] != 18 || sourceItems[i * 36 + 1] != i + 1 || (sourceItems[i * 36 + 9] & 0x80) != 0)
                throw new ArgumentException("Expected ordinary quantity records with subtypes 1 through 4.", nameof(sourceItems));
        int requests = 0;
        for (int i = 0; i < 4; i++)
        {
            var item = sourceItems.Slice(i * 36, 36);
            uint quantity = BinaryPrimitives.ReadUInt32LittleEndian(item[18..]);
            ChangeSource(sourceChain, quantity, 0, sourcePlayerIndex);
            var result = Add(ref destinationQuantities[i], item, tables, destinationChain, destinationPlayerIndex, silent);
            if (!result.Accepted)
            {
                ChangeSource(sourceChain, quantity, 1, sourcePlayerIndex);
                return new(false, i, requests, result.Message);
            }
            if (result.RecalculateLoad) requests++;
            BinaryPrimitives.WriteUInt32LittleEndian(item[18..], 0);
        }
        return new(true, 4, requests);
    }

    // Episode I 1068:179a. The caller resolves the quantity record selected by incoming subtype.
    public static InventoryStack Add(ref uint destinationQuantity, ReadOnlySpan<byte> incoming,
        ReadOnlySpan<byte> tables, Span<ContainerCapacity> chain, int playerIndex, bool silent)
    {
        if (incoming.Length < 22) throw new ArgumentException("Expected the raw item header and quantity field.", nameof(incoming));
        if (chain.IsEmpty) throw new ArgumentException("Expected a resolved container chain.", nameof(chain));
        if (playerIndex < -1 || playerIndex >= chain.Length) throw new ArgumentOutOfRangeException(nameof(playerIndex));
        if (incoming[1] == 0) return new(true, false);
        var contribution = ItemContributionRules.Read(incoming, tables);
        var admission = InventoryEntryRules.Check(chain, contribution, playerIndex, silent);
        if (!admission.Allowed) return new(false, false, admission.Message);
        destinationQuantity = unchecked(destinationQuantity + BinaryPrimitives.ReadUInt32LittleEndian(incoming[18..]));
        var totals = new ContainerTotals[chain.Length];
        for (int i = 0; i < chain.Length; i++) totals[i] = chain[i].Totals;
        InventoryTotalRules.Change(totals, contribution.Weight, contribution.Word10, 1, playerIndex);
        for (int i = 0; i < chain.Length; i++) chain[i] = chain[i] with { Totals = totals[i] };
        // The original requests load recalculation even when this destination is outside the player chain.
        return new(true, true);
    }
    static void ChangeSource(Span<ContainerCapacity> chain, uint quantity, ushort add, int playerIndex)
    {
        var totals = new ContainerTotals[chain.Length];
        for (int i = 0; i < chain.Length; i++) totals[i] = chain[i].Totals;
        InventoryTotalRules.Change(totals, quantity, quantity, add, playerIndex);
        for (int i = 0; i < chain.Length; i++) chain[i] = chain[i] with { Totals = totals[i] };
    }

}
