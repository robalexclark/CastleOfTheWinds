using System.Buffers.Binary;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class EpisodeTwoApplicationSavePrefix
{
    internal static byte[] Encode(RecoveredEpisodeTwoStartWorld world)
    {
        byte[] data = world.Player.Data;
        if (data.Length != 65536) throw new ArgumentException("Expected original data segment.", nameof(world));
        if (Word(data, 0x4fce) != 1 || Word(data, 0x0096) != 0)
            throw new NotSupportedException("Episode Two save writing is recovered only for an imported level-zero character.");
        if (data[0x4e29] != 0)
            throw new NotSupportedException("Episode Two custom player-icon saves are not recovered.");
        if (Word(data, 0x4dec) != 0 || Word(data, 0x40c) != 0 || Word(data, 0x40e) != 0)
            throw new NotSupportedException("Episode Two auxiliary and collection lists are not recovered for save writing.");
        if (Word(data, 0x4dc2) != 0)
            throw new NotSupportedException("Episode Two open inventory-window saves are not recovered.");

        byte[] saveData = data.ToArray();
        for (int level = 0; level < 28; level++)
        {
            int descriptor = 0x3d96 + level * 36;
            ushort memory = Word(saveData, descriptor + 6), disk = Word(saveData, descriptor + 8);
            if (level != 0 && (memory != 0 || disk != 0) || level == 0 && disk != 0)
                throw new NotSupportedException("Episode Two save writing supports only one active memory-backed level-zero cache.");
        }
        for (int shop = 0; shop < 12; shop++)
        {
            int descriptor = 0x42a + shop * 14;
            if (Word(saveData, descriptor + 10) != 0 || Word(saveData, descriptor + 12) != 0)
                throw new NotSupportedException("Episode Two merchant names and stock are not recovered for save writing.");
        }

        ushort inventory = Word(saveData, 0x4ef0);
        if (inventory == 0) throw new InvalidDataException("Episode Two application save has no player inventory.");
        byte[] Record(ushort handle) => world.Player.Items.TryGetValue(handle, out byte[]? record)
            ? record
            : throw new InvalidDataException($"Episode Two application-save handle {handle:x4} is unresolved.");

        using var output = new MemoryStream();
        output.Write(new byte[128]);
        byte[] headerData = saveData.AsSpan(0x4dee, 128).ToArray();
        headerData.AsSpan(0x4e2a - 0x4dee, 2).Clear(); // C2 1098:0ef1/0f20 replaces this process-local LOADICON handle on load.
        output.Write(headerData);
        output.Write(saveData.AsSpan(0x41a0, 80)); output.Write(saveData.AsSpan(0x4a1e, 64));
        output.Write(saveData.AsSpan(0x90, 6)); output.Write(saveData.AsSpan(0x4e76, 24));
        output.Write(saveData.AsSpan(0x558, 480)); output.Write(saveData.AsSpan(0x73a, 20));
        output.Write(saveData.AsSpan(0x4294, 80));
        output.Write(InventoryStorage.Encode(inventory, Record));
        output.Write(saveData.AsSpan(0x41f2, 3)); output.Write(saveData.AsSpan(0x3d8c, 5));
        output.Write(saveData.AsSpan(0x3d91, 1)); output.Write(saveData.AsSpan(0x3d7c, 6));

        ushort stateOffset = checked((ushort)output.Position);
        var state = new byte[64];
        saveData.AsSpan(0x4fce, 2).CopyTo(state);
        saveData.AsSpan(0x4d58, 7).CopyTo(state.AsSpan(4));
        saveData.AsSpan(0x3d0a, 4).CopyTo(state.AsSpan(11));
        saveData.AsSpan(0x0096, 2).CopyTo(state.AsSpan(15));
        saveData.AsSpan(0x023a, 2).CopyTo(state.AsSpan(17));
        saveData.AsSpan(0x0238, 2).CopyTo(state.AsSpan(19));
        saveData.AsSpan(0x074e, 2).CopyTo(state.AsSpan(21));
        saveData.AsSpan(0x00b2, 2).CopyTo(state.AsSpan(23));
        saveData.AsSpan(0x4d68, 2).CopyTo(state.AsSpan(25));
        saveData.AsSpan(0x4d6a, 2).CopyTo(state.AsSpan(27));
        saveData.AsSpan(0x0388, 2).CopyTo(state.AsSpan(29));
        saveData.AsSpan(0x038a, 2).CopyTo(state.AsSpan(31));
        saveData.AsSpan(0x4d66, 2).CopyTo(state.AsSpan(33));
        output.Write(state);
        output.Write(saveData.AsSpan(0x4f1e, 10)); output.Write(saveData.AsSpan(0x4dec, 2));
        output.Write(new byte[256]);

        ushort shopsOffset = checked((ushort)output.Position);
        output.Write(saveData.AsSpan(0x42a, 12 * 14));
        ushort shopsEnd = checked((ushort)output.Position);
        Span<byte> windowState = stackalloc byte[198];
        windowState.Clear();
        BinaryPrimitives.WriteUInt16LittleEndian(windowState, Word(saveData, 0x4dc2));
        BinaryPrimitives.WriteUInt16LittleEndian(windowState[2..], Word(saveData, 0x422e));
        BinaryPrimitives.WriteUInt16LittleEndian(windowState[4..], Word(saveData, 0x4230));
        output.Write(windowState);
        ushort cacheTableOffset = checked((ushort)output.Position);
        output.Write(new byte[29 * 4]);
        // shortcut: canonicalizes the unused stack tail with no open windows; recover window records before supporting them.
        Put(saveData, 0x3d9c, 0xa000);
        output.Write(saveData.AsSpan(0x3d96, 28 * 36));
        output.Write(saveData.AsSpan(0x4f48, 28 * 4));
        uint cacheStart = checked((uint)output.Position);
        output.Write(EpisodeTwoLevelCacheRecovery.EncodeUnoccupied(world));
        uint cacheEnd = checked((uint)output.Position), collectionsOffset = cacheEnd;
        output.Write(new byte[4]);

        output.Position = cacheTableOffset;
        Span<byte> offsetBytes = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(offsetBytes, cacheStart); output.Write(offsetBytes);
        for (int i = 1; i < 28; i++) output.Write(new byte[4]);
        BinaryPrimitives.WriteUInt32LittleEndian(offsetBytes, cacheEnd); output.Write(offsetBytes);

        var header = new byte[128];
        BinaryPrimitives.WriteUInt16LittleEndian(header, 0x7777);
        header[2] = 1; header[3] = 1; header[5] = 0x43;
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(8), 128);
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(12), stateOffset);
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(16), checked((ushort)(stateOffset + 64)));
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(20), shopsOffset);
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(24), shopsEnd);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(28), cacheTableOffset);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(32), collectionsOffset);
        output.Position = 0; output.Write(header);
        return output.ToArray();
    }

    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
    static void Put(Span<byte> data, int offset, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(data[offset..], value);
}
