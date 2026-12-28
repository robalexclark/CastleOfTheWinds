using System.Buffers.Binary;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class EpisodeTwoDungeonTrapActions
{
    static bool SupportsManaGlyph(ushort level, byte mode) =>
        (level, mode) is (6 or 9, 0) or (11, 1) or (12, 0) or (13, 0 or 1) or (14 or 15, 0) or (18, 0) or (20 or 21, 0) or (25, 0 or 1) or (27, 0);

    internal static bool IsRandomTrapdoor(ReadOnlySpan<byte> data, ReadOnlySpan<byte> categories,
        IReadOnlyDictionary<byte, byte[]> objects, MapPosition target)
    {
        int cell = Cell(target);
        return data[cell] < categories.Length && categories[data[cell]] == 11 &&
            objects.TryGetValue(data[cell + 2], out byte[]? trap) && trap.Length >= 5 &&
            (trap[4] & 0x7f) == 11;
    }

    internal static bool IsCapturedFallingTrapdoor(ReadOnlySpan<byte> data, ReadOnlySpan<byte> categories,
        IReadOnlyDictionary<byte, byte[]> objects, MapPosition target)
    {
        int cell = Cell(target);
        if (!objects.TryGetValue(data[cell + 2], out byte[]? trap) || trap.Length < 5) return false;
        // The cached floor retains a revealed trapdoor after the first fall.
        return data[cell] == 0x22 && categories[data[cell]] == 11 && (trap[4] & 0x7f) == 22 ||
            data[cell] == 0x3d && trap[4] == 0x96;
    }

    internal static void PrepareFallingTrapdoor(Span<byte> data, MapPosition target,
        IReadOnlyDictionary<byte, byte[]> objects, IReadOnlyDictionary<byte, ushort> handles,
        ItemStore items, byte index)
    {
        if (!objects.TryGetValue(index, out byte[]? trap) || trap.Length < 5 || (trap[4] & 0x7f) != 22 ||
            !handles.TryGetValue(index, out ushort handle))
            throw new NotSupportedException("C2 falling-trapdoor record changed before dispatch.");
        byte[] record = items.Record(handle);
        if (!record.AsSpan().SequenceEqual(trap))
            throw new InvalidDataException("C2 falling-trapdoor map object and heap record diverged before dispatch.");
        trap[4] |= 0x80;
        record[4] = trap[4];
        data[Cell(target) + 1] &= 0xef;
    }

    internal static void FinishFallingTrapdoor(Span<byte> data, MapPosition target)
        => data[Cell(target) + 1] &= 0xfe;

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
        IReadOnlyDictionary<byte, byte[]> objects, MapPosition target, out byte index,
        bool allowCapturedLevelSixPoisonGas = false)
    {
        index = 0;
        ushort level = BinaryPrimitives.ReadUInt16LittleEndian(data[0x0096..]);
        int cell = Cell(target);
        index = data[cell + 2];
        if (index == 0 || (data[cell + 1] & 1) == 0 || categories[data[cell]] != 11 ||
            !objects.TryGetValue(index, out byte[]? trap) || trap.Length < 5) return false;
        byte kind = (byte)(trap[4] & 0x7f);
        if (data[cell] == 0x3d) return data[0x4fce] == 0 && (level == 18 && kind == 8 || level == 27 && kind is 2 or 16 || level == 4 && kind == 13);
        if (data[cell] != 0x22) return false;
        return level is >= 3 and <= 5 && (kind is >= 1 and <= 10 or 12 or 13 or 14 or 15 or 16 or 17 or 18 or 19 or 20 or 21) ||
            level is 8 or 13 && data[0x4fce] == 0 && kind == 3 ||
            level is 6 or 8 && data[0x4fce] == 0 && kind == 13 ||
            allowCapturedLevelSixPoisonGas && level == 6 && kind == 13 ||
            level == 6 && data[0x4fce] == 0 && kind is 1 or 4 or 10 ||
            level is 8 or 9 && kind == 18 || level == 7 && kind == 16 || level == 8 && kind is 16 or 17 ||
            level == 18 && kind is 4 or 10 ||
            level == 18 && data[0x4fce] == 0 && kind == 15 ||
            level == 25 && data[0x4fce] == 1 && kind == 4 ||
            level == 20 && kind is 4 or 6 ||
            level == 20 && data[0x4fce] == 0 && kind is 5 or 7 or 10 or 13 or 16 ||
            level == 20 && data[0x4fce] is 0 or 1 && kind == 14 ||
            level is 10 or 15 && data[0x4fce] == 0 && kind == 2 ||
            level == 15 && data[0x4fce] == 0 && kind == 14 ||
            level == 8 && data[0x4fce] == 0 && kind is 2 or 6 or 14 ||
            level == 7 && data[0x4fce] == 0 && kind is 5 or 14 or 15 ||
            level == 9 && data[0x4fce] == 0 && kind is 2 or 4 or 10 or 14 or 15 ||
            level == 23 && data[0x4fce] == 0 && kind is 6 or 10 or 13 or 14 or 17 or 18 ||
            level == 19 && data[0x4fce] == 0 && kind is 2 or 5 or 8 or 13 or 15 or 16 ||
            level == 19 && data[0x4fce] is 0 or 1 && kind == 6 ||
            level == 17 && data[0x4fce] == 1 && kind is 10 or 18 ||
            level == 17 && data[0x4fce] == 0 && kind == 17 ||
            (level, data[0x4fce]) is (13 or 17 or 21, 0) or (24 or 25, 1) && kind == 12 ||
            level is 15 or 20 or 21 or 27 && data[0x4fce] == 0 && kind == 1 ||
            level == 21 && data[0x4fce] == 0 && kind is 2 or 6 or 7 or 9 or 13 or 16 or 17 ||
            level == 24 && data[0x4fce] == 0 && kind is 6 or 12 or 16 ||
            level == 22 && data[0x4fce] == 0 && kind is 5 or 9 or 13 or 18 ||
            level == 22 && data[0x4fce] == 1 && kind is 6 or 16 or 17 or 21 ||
            level == 16 && data[0x4fce] == 1 && kind is 7 or 19 or 21 ||
            kind == 20 && SupportsManaGlyph(level, data[0x4fce]) ||
            level == 11 && data[0x4fce] == 0 && kind is 6 or 8 or 15 or 18 ||
            level is 11 or 12 or 15 && data[0x4fce] == 0 && kind == 9 ||
            (level is 6 or 10 or 16 or 18 or 19 && kind == 19 || level == 26 && kind is 4 or 8 or 10 or 12 or 16 or 18 or 19) && data[0x4fce] == 0 ||
            level == 14 && data[0x4fce] == 0 && kind is 15 or 17 or 19 ||
            level is 8 or 11 or 16 or 17 or 20 or 21 or 25 && data[0x4fce] == 0 && kind == 21 ||
            level == 13 && kind is 5 or 13 ||
            level == 13 && data[0x4fce] == 0 && kind == 8 ||
            level == 25 && data[0x4fce] == 0 && kind is 2 or 4 or 7 or 12 or 14 or 18 or 19 ||
            level == 27 && data[0x4fce] == 0 && kind is 2 or 3 or 5 or 7 or 8 or 9 or 10 or 12 or 13 or 14 or 15 or 16 or 18 or 19 ||
            level == 27 && data[0x4fce] == 1 && kind is 3 or 7 or 10 ||
            level is 16 or 27 && data[0x4fce] == 0 && kind == 6 ||
            level == 23 && data[0x4fce] == 0 && kind == 2 ||
            level == 12 && kind is 2 or 8;
    }

    internal static string[] Trigger(NeImage image, Span<byte> data,
        IReadOnlyDictionary<byte, byte[]> objects, IReadOnlyDictionary<byte, ushort> handles,
        ItemStore items, byte[] tileDefinitions, IReadOnlyList<byte> categories, byte[] roomMarkers, byte index,
        out bool removedMapObject, bool allowCapturedLevelSixPoisonGas = false)
    {
        removedMapObject = false;
        var position = new MapPosition(data[0x4e23], data[0x4e22]);
        int cell = Cell(position);
        if (data[cell + 2] != index || !objects.TryGetValue(index, out byte[]? trap) ||
            trap.Length < 5 || (trap[4] & 0x7f) is not (1 or 2 or 3 or 4 or 5 or 6 or 7 or 8 or 9 or 10 or 12 or 13 or 14 or 15 or 16 or 17 or 18 or 19 or 20 or 21) ||
            (((trap[4] & 0x7f) is 19 or 20) && BinaryPrimitives.ReadUInt16LittleEndian(data[0x0096..]) is not (3 or 4 or 5) &&
                !(data[0x4fce] == 1 && ItemStore.Word(data, 0x96) == 16 && (trap[4] & 0x7f) == 19) &&
                !((trap[4] & 0x7f) == 20 && SupportsManaGlyph(ItemStore.Word(data, 0x96), data[0x4fce])) &&
                !(data[0x4fce] == 0 && BinaryPrimitives.ReadUInt16LittleEndian(data[0x0096..]) is 6 or 10 or 14 or 16 or 18 or 19 or 25 or 26 or 27 && (trap[4] & 0x7f) == 19)) ||
            ((trap[4] & 0x7f) == 16 && BinaryPrimitives.ReadUInt16LittleEndian(data[0x0096..]) is not (>= 3 and <= 5 or 7 or 8) &&
                !(data[0x4fce] == 0 && ItemStore.Word(data, 0x96) is 19 or 20 or 21 or 24 or 26 or 27) &&
                !(data[0x4fce] == 1 && ItemStore.Word(data, 0x96) == 22)) ||
            ((trap[4] & 0x7f) == 17 && BinaryPrimitives.ReadUInt16LittleEndian(data[0x0096..]) is not (>= 3 and <= 5 or 8) &&
                !((ItemStore.Word(data, 0x96), data[0x4fce]) is (22, 1) or (14 or 17 or 21 or 23, 0))) ||
            ((trap[4] & 0x7f) == 13 && BinaryPrimitives.ReadUInt16LittleEndian(data[0x0096..]) is not (>= 3 and <= 5 or 13) &&
                !(data[0x4fce] == 0 && ItemStore.Word(data, 0x96) is 6 or 8 or 19 or 20 or 21 or 22 or 23 or 27) &&
                !(allowCapturedLevelSixPoisonGas && BinaryPrimitives.ReadUInt16LittleEndian(data[0x0096..]) == 6)) ||
            !handles.TryGetValue(index, out ushort handle))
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
        ushort followupMessage = 0;
        string[] attributeMessages = [];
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
        else if (kind == 15)
        {
            directMessage = 0x230;
            outcome = 0x231;
            RandomStep fire = EpisodeTwoRandomRules.Next(random, 10);
            random = fire.State;
            damage = fire.Value;
            short fireResistance = BinaryPrimitives.ReadInt16LittleEndian(data[0x4a1e..]);
            if (fireResistance != 0)
            {
                resistanceWarning = true;
                damage >>= (byte)fireResistance & 0x1f;
            }
        }
        else if (kind == 21)
        {
            directMessage = 0x230;
            RandomStep attribute = EpisodeTwoRandomRules.Next(random, 4);
            random = attribute.State;
            RandomStep loss = EpisodeTwoRandomRules.Next(random, 10);
            random = loss.State;
            attributeMessages = EpisodeTwoItemUseRules.ApplyCreatureAttributeEffect(data, attribute.Value,
                unchecked((short)-(loss.Value + 10)), 2, items);
            string lossTemplate = OriginalTextRecovery.Read(image, 0x28f);
            if (lossTemplate != "You lose ")
                throw new InvalidDataException("Unsupported C2 glyph attribute-loss text template.");
            attributeMessages = [.. attributeMessages,
                lossTemplate + " " + OriginalTextRecovery.Read(image, (ushort)(0x191 + attribute.Value))];
        }
        else if (kind == 16)
        {
            directMessage = 0x230;
            outcome = 0x231;
            short lightningResistance = BinaryPrimitives.ReadInt16LittleEndian(data[0x4a22..]);
            if (lightningResistance > 0) resistanceWarning = true;
            else
            {
                RandomStep lightning = EpisodeTwoRandomRules.Next(random, 10);
                random = lightning.State;
                damage = lightning.Value;
                if (lightningResistance != 0)
                {
                    resistanceWarning = true;
                    damage >>= (byte)lightningResistance & 0x1f;
                }
            }
        }
        else if (kind == 17)
        {
            directMessage = 0x230;
            outcome = 0x231;
            short coldResistance = BinaryPrimitives.ReadInt16LittleEndian(data[0x4a20..]);
            if (coldResistance > 0) resistanceWarning = true;
            else
            {
                RandomStep cold = EpisodeTwoRandomRules.Next(random, 10);
                random = cold.State;
                damage = cold.Value;
                if (coldResistance != 0)
                {
                    resistanceWarning = true;
                    damage >>= (byte)coldResistance & 0x1f;
                }
            }
        }
        else if (kind == 19)
        {
            directMessage = 0x230;
            RandomStep first = EpisodeTwoRandomRules.Next(random, 10);
            random = first.State;
            RandomStep second = EpisodeTwoRandomRules.Next(random, 10);
            random = second.State;
            damage = first.Value + second.Value;
            trap[4] &= 0x80;
        }
        else if (kind == 20)
        {
            directMessage = 0x230;
            ushort mana = BinaryPrimitives.ReadUInt16LittleEndian(data[0x4e06..]);
            if (mana != 0)
            {
                RandomStep loss = EpisodeTwoRandomRules.Next(random, (ushort)(mana / 2));
                random = loss.State;
                string? manaMessage = EpisodeTwoEquipmentEffectRules.ApplyImmediate(data, 12,
                    (ushort)(loss.Value + 1), 0, 0, reverse: true);
                if (manaMessage is null) throw new InvalidDataException("Native kind-twenty mana loss produced no message.");
                attributeMessages = [manaMessage];
            }
        }
        else if (kind == 12)
        {
            directMessage = 0x22d;
            followupMessage = 0x33c;
            BinaryPrimitives.WriteUInt16LittleEndian(data[0x023a..], 0x39);
            BinaryPrimitives.WriteUInt16LittleEndian(data[0x023c..], 600);
        }
        else if (kind == 13) directMessage = 0x22d;
        else if (kind == 14)
        {
            directMessage = 0x22d;
            followupMessage = 0x2b9;
            BinaryPrimitives.WriteUInt16LittleEndian(data[0x4e1c..],
                unchecked((ushort)(BinaryPrimitives.ReadUInt16LittleEndian(data[0x4e1c..]) + 50)));
            byte[] effectData = data.ToArray();
            PlayerExpiryQueue.InsertEpisodeTwoFastness(effectData, items, 30);
            effectData.AsSpan(0x4dec, 2).CopyTo(data[0x4dec..]);
            effectData.AsSpan(0x4f1e, 10).CopyTo(data[0x4f1e..]);
        }
        else if (kind == 18)
        {
            directMessage = 0x230;
            followupMessage = 0x2b9;
            BinaryPrimitives.WriteUInt16LittleEndian(data[0x4e1c..],
                unchecked((ushort)(BinaryPrimitives.ReadUInt16LittleEndian(data[0x4e1c..]) + 50)));
            byte[] effectData = data.ToArray();
            PlayerExpiryQueue.InsertEpisodeTwoFastness(effectData, items, 30);
            effectData.AsSpan(0x4dec, 2).CopyTo(data[0x4dec..]);
            effectData.AsSpan(0x4f1e, 10).CopyTo(data[0x4f1e..]);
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
        ushort deathSubject = kind switch { 1 => 0x165, 2 => 0x168, 4 => 0x169, 5 => 0x16a, 6 => 0x1e1, 7 => 0x167, 8 => 0x166, 9 => 0x1e2, 10 or 15 or 16 or 17 or 19 => 0x1e0, _ => 0 };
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
            if (BinaryPrimitives.ReadUInt16LittleEndian(data[0x0096..]) is 4 or 13 ||
                ItemStore.Word(data, 0x96) is 7 or 19 or 20 or 27 && ItemStore.Word(trap, 2) == 0)
            {
                data[cell + 2] = 0;
                removedMapObject = true;
            }
        }
        else if (kind == 8)
        {
            trap[4] = 0x80;
            data[cell] = data[cell] == 0x22 ? (byte)0x24 : (byte)0x3f;
            data[cell + 1] &= 0xfe;
            if (BinaryPrimitives.ReadUInt16LittleEndian(data[0x0096..]) is 12 or 13 ||
                ItemStore.Word(data, 0x96) is 11 or 18 && ItemStore.Word(trap, 0) == 0 && ItemStore.Word(trap, 2) == 0 ||
                ItemStore.Word(data, 0x96) is 26 or 27 && ItemStore.Word(trap, 2) == 0)
            {
                data[cell + 2] = 0;
                removedMapObject = true;
            }
        }
        else if (kind == 21 || kind == 10 && ItemStore.Word(data, 0x96) is not (17 or 18))
        {
            trap[4] = 0x80;
            data[cell] = data[cell] == 0x22 ? (byte)0x25 : (byte)0x40;
            data[cell + 1] &= 0xfe;
            if ((kind == 21 && ItemStore.Word(data, 0x96) is 8 or 11 or 16 or 20 or 21 or 22 or 25 ||
                 kind == 10 && ItemStore.Word(data, 0x96) is 6 or 20 or 23 or 26 or 27) &&
                ItemStore.Word(trap, 0) == 0 && ItemStore.Word(trap, 2) == 0)
            {
                data[cell + 2] = 0;
                removedMapObject = true;
            }
        }
        else if (kind == 15)
        {
            trap[4] &= 0x80;
            data[cell] = data[cell] == 0x22 ? (byte)0x24 : (byte)0x3f;
            data[cell + 1] &= 0xfe;
            data[cell + 2] = 0;
            removedMapObject = true;
        }
        else if (kind == 20)
        {
            trap[4] &= 0x80;
            data[cell] = data[cell] == 0x22 ? (byte)0x25 : (byte)0x40;
            data[cell + 1] &= 0xfe;
            if (ItemStore.Word(trap, 0) == 0 && ItemStore.Word(trap, 2) == 0)
            {
                data[cell + 2] = 0;
                removedMapObject = true;
            }
        }
        else if (kind == 13)
        {
            trap[4] |= 0x80;
            ushort levelClock = BinaryPrimitives.ReadUInt16LittleEndian(data[(0x3d98 + BinaryPrimitives.ReadUInt16LittleEndian(data[0x0096..]) * 36)..]);
            byte[] effectData = data.ToArray();
            TimedDamageQueue.InsertEpisodeTwo(effectData, items, 0x040c,
                new TimedEffect(unchecked((ushort)(levelClock * 3)), TimedDamageQueue.Damage32, 1, 0, 0));
            effectData.AsSpan(0x040c, 2).CopyTo(data[0x040c..]);
        }
        else if (kind is 10 or 16 or 17 or 18 or 19)
        {
            trap[4] = 0x80;
            data[cell] = data[cell] == 0x22 ? (byte)0x25 : (byte)0x40;
            data[cell + 1] &= 0xfe;
            if (ItemStore.Word(trap, 0) == 0 && ItemStore.Word(trap, 2) == 0)
            {
                data[cell + 2] = 0;
                removedMapObject = true;
            }
        }
        else if (kind != 1 || hidden) trap[4] |= 0x80;
        trapRecord[4] = trap[4];
        if (removedMapObject)
            trapRecord.AsSpan().Clear();
        BinaryPrimitives.WriteUInt32LittleEndian(data[0x4fca..], random);
        if (damage != 0) BinaryPrimitives.WriteInt16LittleEndian(data[0x4e02..], (short)(health - damage));
        if (deathReason is not null)
        {
            data[0x4fce] = 4;
            deathReason.CopyTo(data[0x4e94..]);
        }

        string message;
        if (kind == 15)
        {
            string first = OriginalTextRecovery.Read(image, directMessage);
            string second = OriginalTextRecovery.Read(image, 0x2e);
            if (second != "You are %i by %i!")
                throw new InvalidDataException("Unsupported C2 fire-glyph hit text template.");
            second = second.ReplaceFirst("%i", OriginalTextRecovery.Read(image, outcome))
                .ReplaceFirst("%i", OriginalTextRecovery.Read(image, 0x172));
            return resistanceWarning
                ? [first, second, OriginalTextRecovery.Read(image, 0x159)]
                : [first, second];
        }
        if (kind is 16 or 17)
        {
            message = OriginalTextRecovery.Read(image, 0x2e)
                .ReplaceFirst("%i", OriginalTextRecovery.Read(image, outcome))
                .ReplaceFirst("%i", OriginalTextRecovery.Read(image, kind == 16 ? (ushort)0x175 : (ushort)0x173));
            string first = OriginalTextRecovery.Read(image, directMessage);
            return resistanceWarning
                ? [first, message, OriginalTextRecovery.Read(image, 0x159)]
                : [first, message];
        }
        if (directMessage != 0) message = OriginalTextRecovery.Read(image, directMessage);
        else
        {
            message = OriginalTextRecovery.Read(image, 0x2e);
            if (message != "You are %i by %i!") throw new InvalidDataException("Unsupported C2 trap message template.");
            message = message.ReplaceFirst("%i", OriginalTextRecovery.Read(image, outcome));
            ushort trapName = kind switch { 2 => 0x22a, 5 => 0x22b, 6 => 0x22f, 7 => 0x229, _ => 0 };
            if (trapName != 0) message = message.ReplaceFirst("%i", OriginalTextRecovery.Read(image, trapName));
        }
        if (attributeMessages.Length != 0) return [message, .. attributeMessages];
        if (followupMessage != 0)
            return resistanceWarning
                ? [message, OriginalTextRecovery.Read(image, followupMessage), OriginalTextRecovery.Read(image, 0x159)]
                : [message, OriginalTextRecovery.Read(image, followupMessage)];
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
