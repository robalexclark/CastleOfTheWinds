using System.Buffers.Binary;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoPartOneImportRecovery
{
    const string EpisodeOneHash = "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0";
    const string EpisodeTwoHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
    const int InventoryOffset = 1010;

    public static RecoveredEpisodeTwoStartWorld Create(NeImage episodeOne, NeImage episodeTwo, ReadOnlySpan<byte> save)
    {
        if (episodeOne.Sha256 != EpisodeOneHash || episodeTwo.Sha256 != EpisodeTwoHash)
            throw new InvalidDataException("Episode Two Part One import is established only for the supplied executables.");
        if (save.Length < 256 || Word(save, 0) != 0x7776 || save[2] != 1 || save[3] != 1 ||
            save[5] != 0x43 || Word(save, 8) != 128)
            throw new InvalidDataException("Unrecognized completed Episode One application save.");
        if ((save[178] & 2) == 0)
            throw new NotSupportedException("Only winning characters from game one can be brought forward.");

        RecoveredOpeningGame baseline = OpeningGameRecovery.Create(episodeOne, save.Slice(132, 4));
        var decoded = NativeApplicationSaveReader.Decode(save, baseline.Player.Data);
        byte[] data = new byte[65536];
        episodeTwo.Data(episodeTwo.Segments[27]).CopyTo(data, 0);
        save.Slice(128, 128).CopyTo(data.AsSpan(0x4DEE));
        data.AsSpan(0x4E34, 0x1B).Clear();
        EpisodeTwoImportRules.ApplyCoreBlocks(data, save.Slice(256, InventoryOffset - 256));

        int stateOffset = Word(save, 12), inventoryEnd = stateOffset - 15;
        if (inventoryEnd < InventoryOffset || stateOffset + 64 > save.Length)
            throw new InvalidDataException("Invalid completed Episode One application-save offsets.");

        var initialPlayer = new RecoveredStartingPlayer(data, 0, new Dictionary<ushort, byte[]>(), Array.Empty<byte>());
        var importItems = new ItemStore(new RecoveredOpeningGame(initialPlayer, 1, 1, new Dictionary<byte, byte[]>()), episodeOne, 0x6000);
        ReadOnlySpan<byte> inventory = save.Slice(InventoryOffset, inventoryEnd - InventoryOffset);
        int inventoryBytes = EpisodeTwoImportRules.ApplyInventoryBlock(data, importItems, inventory);
        if (inventoryBytes != inventory.Length) throw new InvalidDataException("Episode One player inventory has trailing bytes.");

        EpisodeTwoImportRules.ApplyFixedFields(data, save.Slice(inventoryEnd, 15));
        EpisodeTwoImportRules.ApplyStateBlock(data, save.Slice(stateOffset, 64), partOne: true);
        int auxiliaryOffset = stateOffset + 64;
        int auxiliaryBytes = EpisodeTwoImportRules.ApplyAuxiliaryBlock(data, importItems, save[auxiliaryOffset..]);
        int windowOffset = Word(save, 24);
        if (auxiliaryOffset + auxiliaryBytes > Word(save, 20) || windowOffset + 198 > save.Length)
            throw new InvalidDataException("Truncated Episode One inventory-window layout block.");
        var collections = save.Slice(decoded.EffectsOffset, decoded.EffectsLength);
        int collectionBytes = EpisodeTwoImportRules.ApplyEpisodeTwoSaveCollections(data, importItems, collections);
        if (collectionBytes != collections.Length)
            throw new InvalidDataException("Trailing bytes after Episode One import collections.");

        var player = new RecoveredEpisodeTwoNewPlayer(data, Word(data, 0x4EF0), importItems.Records.ToDictionary(item => item.Key, item => item.Value));
        return EpisodeTwoStartWorldRecovery.Create(episodeTwo, player);
    }

    static ushort Word(ReadOnlySpan<byte> bytes, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(bytes[offset..]);
}
