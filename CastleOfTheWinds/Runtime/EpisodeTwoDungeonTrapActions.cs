using System.Buffers.Binary;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class EpisodeTwoDungeonTrapActions
{
    internal static bool IsRandomTrapdoor(ReadOnlySpan<byte> data, ReadOnlySpan<byte> categories,
        IReadOnlyDictionary<byte, byte[]> objects, MapPosition target)
    {
        int cell = Cell(target);
        return data[cell] < categories.Length && categories[data[cell]] == 11 &&
            objects.TryGetValue(data[cell + 2], out byte[]? trap) && trap.Length >= 5 &&
            (trap[4] & 0x7f) == 11;
    }

    internal static (ushort DestinationLevel, string Message) TriggerRandomTrapdoor(
        NeImage image, Span<byte> data, IReadOnlyDictionary<byte, byte[]> objects,
        IReadOnlyDictionary<byte, ushort> handles, ItemStore items, MapPosition target)
    {
        uint random = BinaryPrimitives.ReadUInt32LittleEndian(data[0x4fca..]);
        ushort level = BinaryPrimitives.ReadUInt16LittleEndian(data[0x0096..]);
        ushort offset = 1;
        if (level != 26)
        {
            RandomStep first = EpisodeTwoRandomRules.Next(random, 2);
            random = first.State;
            if (first.Value != 0)
            {
                offset = 2;
                if (level != 25)
                {
                    RandomStep second = EpisodeTwoRandomRules.Next(random, 2);
                    random = second.State;
                    if (second.Value != 0) offset = 3;
                }
            }
        }

        int cell = Cell(target);
        byte index = data[cell + 2];
        if (!objects.TryGetValue(index, out byte[]? trap) || !handles.TryGetValue(index, out ushort handle))
            throw new InvalidDataException("C2 random trapdoor has no matching map-object handle.");
        byte[] trapRecord = items.Record(handle);
        if (!trapRecord.AsSpan().SequenceEqual(trap))
            throw new InvalidDataException("C2 random trapdoor map object and heap record diverged before dispatch.");
        trap[4] |= 0x80;
        trapRecord[4] = trap[4];
        data[cell + 1] &= 0xef;
        BinaryPrimitives.WriteUInt32LittleEndian(data[0x4fca..], random);
        return (checked((ushort)(level + offset)), OriginalTextRecovery.Read(image, 0x233));
    }

    internal static bool Supports(ReadOnlySpan<byte> data, ReadOnlySpan<byte> categories,
        IReadOnlyDictionary<byte, byte[]> objects, MapPosition target, out byte index)
    {
        index = 0;
        if (BinaryPrimitives.ReadUInt16LittleEndian(data[0x0096..]) is < 3 or > 5) return false;
        int cell = Cell(target);
        index = data[cell + 2];
        return index != 0 && data[cell] == 0x22 && (data[cell + 1] & 1) != 0 &&
            categories[data[cell]] == 11 && objects.TryGetValue(index, out byte[]? trap) && trap.Length >= 5 &&
            (trap[4] & 0x7f) is 1 or 2 or 3 or 4 or 5 or 6 or 7 or 8 or 9 or 10;
    }

    internal static string[] Trigger(NeImage image, Span<byte> data,
        IReadOnlyDictionary<byte, byte[]> objects, IReadOnlyDictionary<byte, ushort> handles,
        ItemStore items, byte[] tileDefinitions, IReadOnlyList<byte> categories, byte[] roomMarkers, byte index)
    {
        var position = new MapPosition(data[0x4e23], data[0x4e22]);
        int cell = Cell(position);
        if (data[cell + 2] != index || !objects.TryGetValue(index, out byte[]? trap) ||
            trap.Length < 5 || (trap[4] & 0x7f) is not (1 or 2 or 3 or 4 or 5 or 6 or 7 or 8 or 9 or 10) || !handles.TryGetValue(index, out ushort handle))
            throw new NotSupportedException("C2 generated-floor trap state changed before dispatch.");
        byte kind = (byte)(trap[4] & 0x7f);
        byte[] trapRecord = items.Record(handle);
        if (!trapRecord.AsSpan().SequenceEqual(trap))
            throw new InvalidDataException("C2 trap object and heap record diverged before dispatch.");
        bool hidden = (data[cell + 1] & 0x10) != 0;

        uint random = BinaryPrimitives.ReadUInt32LittleEndian(data[0x4fca..]);
        int damage = 0;
        ushort outcome = 0;
        ushort directMessage = 0;
        bool resistanceWarning = false;
        if (kind == 3)
        {
            byte[] relocationData = data.ToArray();
            var destination = EpisodeTwoTeleportRules.FindDestination(relocationData, tileDefinitions, categories,
                objects, position.X, position.Y, ref random, generatedDungeon: true);
            int width = ItemStore.Word(data, 0x038a), height = ItemStore.Word(data, 0x0388);
            EpisodeTwoPhaseDoorRules.Relocate(relocationData, destination.X, destination.Y, width, height,
                "C2 generated-floor teleport into a room event is not recovered.",
                () => RoomRevealRules.Reveal(relocationData.AsSpan(0x0cf2, height * 64 * 3), width, height,
                    new MapPosition((short)destination.X, (short)destination.Y), roomMarkers, tileDefinitions),
                forceRoomViewport: true, allowUninitializedViewport: true);
            relocationData.CopyTo(data);
            directMessage = 0x255;
            trap[4] |= 0x80;
        }
        else if (kind == 1)
        {
            if (hidden)
            {
                directMessage = 0x227;
                RandomStep pit = EpisodeTwoRandomRules.Next(random, 6);
                random = pit.State;
                damage = pit.Value + 1;
                trap[4] |= 0x80;
            }
            else
            {
                RandomStep skirt = EpisodeTwoRandomRules.Next(random, 400);
                random = skirt.State;
                ushort threshold = unchecked((ushort)(0x78 - data[0x4df5]));
                directMessage = skirt.Value > threshold ? (ushort)0x2c8 : (ushort)0x2c9;
                if (skirt.Value <= threshold)
                {
                    RandomStep pit = EpisodeTwoRandomRules.Next(random, 6);
                    random = pit.State;
                    damage = pit.Value + 1;
                }
            }
            if (damage != 0)
            {
                short resistance = BinaryPrimitives.ReadInt16LittleEndian(data[0x4a2c..]);
                if (resistance != 0)
                {
                    resistanceWarning = true;
                    damage >>= (byte)resistance & 0x1f;
                }
            }
        }
        else if (kind == 4)
        {
            directMessage = 0x22c;
            RandomStep water = EpisodeTwoRandomRules.Next(random, 4);
            random = water.State;
            byte[] player = items.Record(ItemStore.Word(data, 0x4ef0));
            uint capacity = BinaryPrimitives.ReadUInt32LittleEndian(player.AsSpan(0x14));
            if (capacity == 0) throw new InvalidDataException("Native kind-four water-trap damage divides by zero player capacity.");
            uint weight = BinaryPrimitives.ReadUInt32LittleEndian(player.AsSpan(0x0c));
            damage = unchecked((int)(water.Value + (ulong)weight * 8 / capacity));
        }
        else if (kind == 8)
        {
            directMessage = 0x228;
            RandomStep fire = EpisodeTwoRandomRules.Next(random, 10);
            random = fire.State;
            damage = fire.Value + 1;
            short fireResistance = BinaryPrimitives.ReadInt16LittleEndian(data[0x4a1e..]);
            if (fireResistance != 0)
            {
                resistanceWarning = true;
                damage >>= (byte)fireResistance & 0x1f;
            }
        }
        else if (kind == 9)
        {
            directMessage = 0x22e;
            RandomStep acid = EpisodeTwoRandomRules.Next(random, 10);
            random = acid.State;
            damage = acid.Value;
        }
        else if (kind == 10)
        {
            directMessage = 0x230;
            RandomStep glyph = EpisodeTwoRandomRules.Next(random, 10);
            random = glyph.State;
            damage = glyph.Value + 1;
            short impactResistance = BinaryPrimitives.ReadInt16LittleEndian(data[0x4a32..]);
            if (impactResistance != 0)
            {
                resistanceWarning = true;
                damage >>= (byte)impactResistance & 0x1f;
            }
        }
        else
        {
            ushort avoidanceBound = kind switch { 2 or 7 => 160, 5 => 100, 6 => 140, _ => throw new InvalidDataException() };
            ushort damageBound = kind switch { 2 => 6, 5 => 10, 6 => 4, 7 => 10, _ => throw new InvalidDataException() };
            RandomStep avoidance = EpisodeTwoRandomRules.Next(random, avoidanceBound);
            random = avoidance.State;
            if (avoidance.Value < data[0x4df5]) outcome = 0x232;
            else
            {
                outcome = 0x231;
                RandomStep spike = EpisodeTwoRandomRules.Next(random, damageBound);
                random = spike.State;
                damage = spike.Value + 1;
                if (kind is 2 or 5 or 7)
                {
                    short resistance = BinaryPrimitives.ReadInt16LittleEndian(data[0x4a2c..]);
                    if (resistance != 0)
                    {
                        resistanceWarning = true;
                        damage >>= (byte)resistance & 0x1f;
                    }
                }
            }
        }

        short health = BinaryPrimitives.ReadInt16LittleEndian(data[0x4e02..]);
        bool lethal = damage != 0 && health <= damage;
        // Native 1070:1760 indexes the death subject by trap kind.
        ushort deathSubject = kind switch { 1 => 0x165, 2 => 0x168, 4 => 0x169, 5 => 0x16a, 6 => 0x1e1, 7 => 0x167, 8 => 0x166, 9 => 0x1e2, 10 => 0x1e0, _ => 0 };
        byte[]? deathReason = lethal
            ? System.Text.Encoding.Latin1.GetBytes(DeathTextRecovery.ReadReason(image, deathSubject) + "\0")
            : null;
        if (deathReason is { Length: > 80 }) throw new InvalidDataException("C2 trap death reason exceeds the native buffer.");

        data[0x023e] = 0;
        data[cell + 1] &= 0xef;
        if (kind == 5)
        {
            trap[4] &= 0x80;
            data[cell] = data[cell] switch { 0x22 => (byte)0x23, 0x3d => (byte)0x3e, _ => (byte)0xa2 };
            data[cell + 1] &= 0xfe;
        }
        else if (kind == 8)
        {
            trap[4] = 0x80;
            data[cell] = data[cell] == 0x22 ? (byte)0x24 : (byte)0x3f;
            data[cell + 1] &= 0xfe;
        }
        else if (kind == 10)
        {
            trap[4] = 0x80;
            data[cell] = data[cell] == 0x22 ? (byte)0x25 : (byte)0x40;
            data[cell + 1] &= 0xfe;
        }
        else if (kind != 1 || hidden) trap[4] |= 0x80;
        trapRecord[4] = trap[4];
        BinaryPrimitives.WriteUInt32LittleEndian(data[0x4fca..], random);
        if (damage != 0) BinaryPrimitives.WriteInt16LittleEndian(data[0x4e02..], (short)(health - damage));
        if (deathReason is not null)
        {
            data[0x4fce] = 4;
            deathReason.CopyTo(data[0x4e94..]);
        }

        string message;
        if (directMessage != 0) message = OriginalTextRecovery.Read(image, directMessage);
        else
        {
            message = OriginalTextRecovery.Read(image, 0x2e);
            if (message != "You are %i by %i!") throw new InvalidDataException("Unsupported C2 trap message template.");
            message = message.ReplaceFirst("%i", OriginalTextRecovery.Read(image, outcome));
            ushort trapName = kind switch { 2 => 0x22a, 5 => 0x22b, 6 => 0x22f, 7 => 0x229, _ => 0 };
            if (trapName != 0) message = message.ReplaceFirst("%i", OriginalTextRecovery.Read(image, trapName));
        }
        return resistanceWarning ? [message, OriginalTextRecovery.Read(image, 0x159)] : [message];
    }

    static int Cell(MapPosition point) => 0x0cf2 + (point.Y * 64 + point.X) * 3;

    static string ReplaceFirst(this string value, string oldValue, string newValue)
    {
        int index = value.IndexOf(oldValue, StringComparison.Ordinal);
        if (index < 0) throw new InvalidDataException("C2 trap message template lost a placeholder.");
        return value[..index] + newValue + value[(index + oldValue.Length)..];
    }
}
