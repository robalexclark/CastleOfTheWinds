using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class PlayerInitializationRules
{
    // Episode I 1008:3194..324a, before inventory creation. Unnamed globals retain their original offsets.
    public static byte[] Initialize(Span<byte> data)
    {
        if (data.Length < 0x4dec) throw new ArgumentException("Expected the original player data region.", nameof(data));
        if (BinaryPrimitives.ReadUInt16LittleEndian(data[0x4dea..]) != 0) throw new ArgumentException("Starting inventory must not yet exist.", nameof(data));
        foreach (byte value in data.Slice(0x4cec, 4))
            if (value is < 20 or > 72) throw new ArgumentException("Expected character-creation attribute values.", nameof(data));
        data.Slice(0x4cec, 4).CopyTo(data[0x4ce8..]);
        data.Slice(0x4cf0, 12).Clear(); data.Slice(0x4d2e, 16).Clear();
        Write(data, 0x4d14, 100); Write(data, 0x4d16, 100);
        data.Slice(0x4d06, 8).Clear(); Write(data, 0x4d04, 1); Write(data, 0x4d20, 1);
        data[0x4d1a] &= 0xfd;
        int strength = data[0x4cec], intelligence = data[0x4ced], constitution = data[0x4cee], dexterity = data[0x4cef];
        int mana = 5 + (intelligence > 64 ? (intelligence - 64) / 3 : intelligence < 32 ? -((32 - intelligence) / 4) : 0);
        int health = 10 + (constitution > 56 ? (constitution - 56) / 4 : constitution < 32 ? -((32 - constitution) / 4) : 0);
        Write(data, 0x4cfc, health); Write(data, 0x4cfe, health); Write(data, 0x4d00, mana); Write(data, 0x4d02, mana);
        Write(data, 0x4d12, strength > 60 ? (strength - 60) / 4 : strength < 32 ? (strength - 32) / 4 : 0);
        Write(data, 0x4d0e, dexterity > 56 ? dexterity - 56 : dexterity < 32 ? dexterity - 32 : 0);
        Write(data, 0x4d10, dexterity > 60 ? dexterity - 60 : dexterity < 32 ? dexterity - 32 : 0);
        data.Slice(0x4918, 64).Clear(); data.Slice(0x4c62, 4).Clear();
        Write(data, 0x3cfa, 1); Write(data, 0x3cfc, 0); data.Slice(0x4c52, 7).Clear();
        return [1, 0];
    }
    static void Write(Span<byte> data, int offset, int value) => BinaryPrimitives.WriteUInt16LittleEndian(data[offset..], unchecked((ushort)value));
}
