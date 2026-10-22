using System.Buffers.Binary;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public sealed record RecoveredEpisodeTwoNewPlayer(byte[] Data, ushort PlayerHandle,
    IReadOnlyDictionary<ushort, byte[]> Items);

public static class EpisodeTwoNewPlayerRecovery
{
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";

    // shortcut: these fixed C2 starter records match the supplied executable; decode constructors for another build or selectable starts.
    static readonly string[] RecordHex = [
        "000000000000000000c00000dc05000072060000a861000040420f0000000000000000000f000f0007000000000a0000000000000000000d00000000000000000008000000000b0000000000000000000d000000000e0000000005000004600c000000000900000000900000026010000d0660",
        "100119000000000000810060e8030000e8030000e02e000050c300000000000000000000000001000000000000",
        "050a204e0000000083031100280c0000010000000000",
        "100d19000000000000c100602c0100002c010000cc870100cc87010000000000000000000400040012000008601200000a601200000c601200000e600000000000",
        "12010000000000000009100000000000000000000000",
        "12020000000000000009100000000000000000000000",
        "12030000000000000009100000000000000000000000",
        "12040000000000000009100000000000000000000000",
    ];

    public static RecoveredEpisodeTwoNewPlayer Create(NeImage image, ReadOnlySpan<byte> attributes)
    {
        if (image.Sha256 != SourceHash)
            throw new InvalidDataException("Episode Two new-player construction is established only for the supplied executable.");
        int total = 0;
        foreach (byte value in attributes)
        {
            if (value is < 20 or > 72) throw new ArgumentException("Expected four legal character-creation attributes with a total from 130 through 230.", nameof(attributes));
            total += value;
        }
        if (attributes.Length != 4 || total is < 130 or > 230)
            throw new ArgumentException("Expected four legal character-creation attributes with a total from 130 through 230.", nameof(attributes));

        var data = new byte[65536];
        image.Data(image.Segments[27]).CopyTo(data, 0);
        if (Word(data, 0x4EF0) != 0) throw new InvalidDataException("Episode Two fresh-player recovery requires an empty player handle.");
        attributes.CopyTo(data.AsSpan(0x4DF2));

        Write(data, 0x4E02, 10); Write(data, 0x4E04, 10);
        Write(data, 0x4E06, 5); Write(data, 0x4E08, 5);
        data.AsSpan(0x4DF2, 4).CopyTo(data.AsSpan(0x4DEE));
        data.AsSpan(0x4DFA, 4).Clear(); data.AsSpan(0x4DF6, 4).Clear(); data.AsSpan(0x4DFE, 4).Clear();
        data.AsSpan(0x4E34, 0x1B).Clear();
        Write(data, 0x4E1A, 100); Write(data, 0x4E1C, 100);
        Write(data, 0x4E0E, 0); Write(data, 0x4E0C, 0);
        Write(data, 0x4E12, 0); Write(data, 0x4E10, 0);
        Write(data, 0x4E0A, 1); Write(data, 0x4E26, 1);
        data[0x4E20] &= 0xFD;
        Write(data, 0x4E14, 0); Write(data, 0x4E18, 0); Write(data, 0x4E16, 0);

        int strength = attributes[0], intelligence = attributes[1], constitution = attributes[2], dexterity = attributes[3];
        if (strength > 60) Write(data, 0x4E18, (strength - 60) / 4);
        else if (strength < 32) Write(data, 0x4E18, (strength - 32) / 4);
        int capacity = strength < 32 ? 25000 - (32 - strength) * 500 : strength > 48 ? strength * 1000 - 23000 : 25000;
        int mana = intelligence > 64 ? (intelligence - 64) / 3 : intelligence < 32 ? -((32 - intelligence) / 4) : 0;
        int health = constitution > 56 ? (constitution - 56) / 4 : constitution < 32 ? -((32 - constitution) / 4) : 0;
        Write(data, 0x4E06, 5 + mana); Write(data, 0x4E08, 5 + mana);
        Write(data, 0x4E02, 10 + health); Write(data, 0x4E04, 10 + health);
        if (dexterity > 56) Write(data, 0x4E14, dexterity - 56);
        else if (dexterity < 32) Write(data, 0x4E14, dexterity - 32);
        if (dexterity > 60) Write(data, 0x4E16, dexterity - 60);
        else if (dexterity < 32) Write(data, 0x4E16, dexterity - 32);

        data.AsSpan(0x4A1E, 0x40).Clear();
        Write(data, 0x4A28, 1);
        data.AsSpan(0x4D58, 7).Clear();
        Write(data, 0x4D68, 0); Write(data, 0x4D6A, 0);
        Write(data, 0x3D0A, 1); Write(data, 0x3D0C, 0);
        Write(data, 0x4E26, 1);

        const ushort playerHandle = 0x6000;
        var items = new Dictionary<ushort, byte[]>(RecordHex.Length);
        for (int i = 0; i < RecordHex.Length; i++) items.Add((ushort)(playerHandle + i * 2), Convert.FromHexString(RecordHex[i]));
        BinaryPrimitives.WriteUInt32LittleEndian(items[playerHandle].AsSpan(20), (uint)capacity);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4EF0), playerHandle);
        // Native 1050:1cfc leaves the starting load at 50 for every legal creation strength.
        Write(data, 0x4E1E, 50);
        return new(data, playerHandle, items);
    }

    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
    static void Write(Span<byte> data, int offset, int value) => BinaryPrimitives.WriteUInt16LittleEndian(data[offset..], unchecked((ushort)value));
}
