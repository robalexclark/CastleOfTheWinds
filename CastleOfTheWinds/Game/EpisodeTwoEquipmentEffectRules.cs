using System.Buffers.Binary;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Game;

public static class EpisodeTwoEquipmentEffectRules
{
    public static string? ApplyImmediate(Span<byte> data, ushort kind, ushort parameter, ushort arg0, ushort arg1,
        bool reverse, Span<byte> playerRecord = default, List<string>? additionalMessages = null)
    {
        if (data.Length != 0x10000) throw new ArgumentException("C2 equipment effects require the complete 64 KiB data segment.", nameof(data));
        switch (kind)
        {
            case 1:
            case 2:
                int offset = kind == 1 ? 0x4E16 : 0x4E18;
                ushort modifier = BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
                Write(data, offset, unchecked((ushort)(modifier + (reverse ? -parameter : parameter))));
                break;
            case 3:
                short defenseDelta = unchecked((short)parameter);
                if (reverse) defenseDelta = unchecked((short)-defenseDelta);
                Write(data, 0x4E14, unchecked((ushort)(BinaryPrimitives.ReadUInt16LittleEndian(data[0x4E14..]) + defenseDelta)));
                return defenseDelta > 0 ? "You feel protected!" : "You feel less protected!";
            case >= 4 and <= 7:
                return ApplyAttributeModifier(data, kind - 4, parameter, arg0, arg1, reverse, additionalMessages);
            case 13:
                Write(data, 0x0090, reverse ? (ushort)2 : arg1);
                Write(data, 0x0092, reverse ? (ushort)1 : arg0);
                Write(data, 0x0094, reverse ? (ushort)0 : parameter);
                break;
            case 14:
                ApplyConditionalWeapon(data, parameter, arg0, arg1, reverse);
                break;
            case 12:
                int manaDelta = reverse ? unchecked((short)-(short)parameter) : unchecked((short)parameter);
                Write(data, 0x4E06, unchecked((ushort)(BinaryPrimitives.ReadUInt16LittleEndian(data[0x4E06..]) + manaDelta)));
                if ((arg0 & 1) != 0)
                    Write(data, 0x4E08, unchecked((ushort)(BinaryPrimitives.ReadUInt16LittleEndian(data[0x4E08..]) + manaDelta)));
                return manaDelta < 1 ? "You lose  Mana" : "You gain  Mana";
            case 10:
                int healthDelta = reverse ? unchecked((short)-(short)parameter) : unchecked((short)parameter);
                Write(data, 0x4E02, unchecked((ushort)(BinaryPrimitives.ReadUInt16LittleEndian(data[0x4E02..]) + healthDelta)));
                if ((arg0 & 1) != 0)
                    Write(data, 0x4E04, unchecked((ushort)(BinaryPrimitives.ReadUInt16LittleEndian(data[0x4E04..]) + healthDelta)));
                if ((arg0 & 4) != 0)
                    Write(data, 0x4E30, unchecked((ushort)(BinaryPrimitives.ReadUInt16LittleEndian(data[0x4E30..]) + healthDelta)));
                break;
            case 11:
                int levelDelta = reverse ? unchecked((short)-(short)parameter) : unchecked((short)parameter);
                Write(data, 0x4E0A, unchecked((ushort)(BinaryPrimitives.ReadUInt16LittleEndian(data[0x4E0A..]) + levelDelta)));
                break;
            case 56:
                ushort value = BinaryPrimitives.ReadUInt16LittleEndian(data[0x4E14..]);
                Write(data, 0x4E14, unchecked((ushort)(value + (reverse ? -parameter : parameter))));
                break;
            case 57:
                if (playerRecord.Length < 0x10) throw new NotSupportedException("C2 Amulet of Burden requires the player inventory record.");
                uint weight = BinaryPrimitives.ReadUInt32LittleEndian(playerRecord[0x0C..]);
                BinaryPrimitives.WriteUInt32LittleEndian(playerRecord[0x0C..], unchecked(weight + (reverse ? (uint)-20000 : 20000)));
                return reverse ? "You feel lighter" : "You feel burdened";
            case 35:
            case 36:
            case 37:
            case 38:
            case 39:
            case 40:
            case 41:
            case 42:
            case 43:
            case 44:
            case 45:
                return ApplyResistance(data, kind - 35, parameter, reverse);
            case 93:
                return ApplyResistance(data, 21, parameter, reverse);
            case 61:
                return ApplyResistance(data, 16, parameter, reverse);
            case 62:
                return ApplyResistance(data, 11, parameter, reverse);
            case 90:
            case 97:
                break;
            default:
                throw new NotSupportedException($"C2 immediate equipment effect kind {kind} is not recovered.");
        }
        return null;
    }

    // Mirrors the immediate branches in C2 1050:1362 (equip) and 1050:1438 (remove).
    public static string[] ApplyItemEffects(Span<byte> data, ushort slot, Span<byte> item, bool activate,
        Action<TimedEffect>? schedule = null, Span<byte> playerRecord = default)
    {
        if (data.Length != 0x10000) throw new ArgumentException("C2 equipment effects require the complete 64 KiB data segment.", nameof(data));
        // A slot belt stores its parent handle at offset 10, not an effect count.
        if (slot == 4 && item.Length >= 40 && item[0] == 15 && (item[9] & 0x80) != 0) return [];
        if (item.Length < 12 || item[0] is < 5 or > 16 || item.Length < 12 + (item[10] & 15) * 10)
            throw new ArgumentException("Expected a complete C2 item effect record.", nameof(item));
        if (slot == 7 || slot == 2 && item[0] != 6 || slot == 4 && item[0] != 15) return [];

        byte effectsFlag = (byte)(activate ? 1 : 2);
        if ((item[8] & effectsFlag) == 0)
        {
            if (activate && (item[9] & 1) == 0 && (item[8] & 0xc0) == 0x80) item[9] |= 1;
            return [];
        }

        int count = item[10] & 15;
        var effects = new List<(ushort Kind, ushort Parameter, ushort Arg0, ushort Arg1, bool Reverse)>();
        for (int index = 0; index < count; index++)
        {
            var record = item.Slice(12 + index * 10, 10);
            ushort flags = BinaryPrimitives.ReadUInt16LittleEndian(record);
            ushort itemFlags = BinaryPrimitives.ReadUInt16LittleEndian(record[2..]);
            if ((flags & (activate ? 0x400 : 0x800)) == 0) continue;
            ushort kind = (ushort)(flags & 0x3ff);
            if ((flags & 0x8000) != 0)
            {
                var effect = new TimedEffect((ushort)(itemFlags >> 2), kind,
                    BinaryPrimitives.ReadUInt16LittleEndian(record[4..]),
                    BinaryPrimitives.ReadUInt16LittleEndian(record[6..]),
                    BinaryPrimitives.ReadUInt16LittleEndian(record[8..]));
                PlayerExpiryQueue.RequireSupportedEpisodeTwoEffect(effect);
                (schedule ?? throw new NotSupportedException(
                    "C2 scheduled equipment effects require the player expiry queue."))(effect);
                continue;
            }
            if (kind is not (1 or 2 or 3 or >= 4 and <= 7 or 10 or 11 or 12 or 13 or 14 or >= 35 and <= 45 or 56 or 57 or 62 or 90 or 93 or 97))
                throw new NotSupportedException($"C2 equipment effect kind {kind} is not recovered.");
            ushort parameter = BinaryPrimitives.ReadUInt16LittleEndian(record[4..]);
            ushort arg0 = BinaryPrimitives.ReadUInt16LittleEndian(record[6..]);
            ushort arg1 = BinaryPrimitives.ReadUInt16LittleEndian(record[8..]);
            if (kind is >= 4 and <= 7) RequireAttributeModifier(kind, parameter, arg0, arg1);
            effects.Add((kind, parameter, arg0, arg1,
                !activate && (flags & 0x400) != 0));
        }

        if (activate && (item[9] & 1) == 0 && (item[8] & 0xc0) == 0x80)
            item[9] |= 1;
        var messages = new List<string>();
        foreach (var effect in effects)
        {
            List<string> additional = [];
            if (ApplyImmediate(data, effect.Kind, effect.Parameter, effect.Arg0, effect.Arg1, effect.Reverse,
                    playerRecord, additional) is { } message)
                messages.Add(message);
            messages.AddRange(additional);
        }
        return messages.ToArray();
    }

    internal static bool HasMonsterSenseActivation(ushort slot, ReadOnlySpan<byte> item)
    {
        if (slot == 7 || slot == 2 && item[0] != 6 || slot == 4 && item[0] != 15 ||
            (item[8] & 1) == 0) return false;
        int count = item[10] & 15;
        for (int index = 0; index < count; index++)
        {
            ReadOnlySpan<byte> effect = item.Slice(12 + index * 10, 10);
            ushort flags = BinaryPrimitives.ReadUInt16LittleEndian(effect);
            if ((flags & 0x8400) == 0x400 && (flags & 0x3ff) == 93 &&
                BinaryPrimitives.ReadUInt16LittleEndian(effect[4..]) == 1) return true;
        }
        return false;
    }

    static string? ApplyResistance(Span<byte> data, int index, ushort parameter, bool reverse)
    {
        int offset = 0x4A1E + index * 2;
        short current = BinaryPrimitives.ReadInt16LittleEndian(data[offset..]);
        short delta = unchecked((short)parameter);
        if (reverse) delta = unchecked((short)-delta);
        short updated = unchecked((short)(current + delta));
        Write(data, offset, unchecked((ushort)updated));
        if (index <= 6)
        {
            string change = unchecked((short)(current * delta)) < 0 ? "less" : "more";
            string state = current > 0 || current == 0 && delta > 0 ? "resistant" : "vulnerable";
            return $"You feel {change} {state} to {new[] { "Fire", "Cold", "Lightning", "Acid", "Fear", "Drain Life", "Confusion" }[index]}!";
        }
        if (index is 11 or 21)
        {
            if (current == 0 && delta > 0) return index == 11 ? "You float into the air!" : "You sense monsters";
            if (updated == 0) return index == 11 ? "You float gently to the ground" : "You can no longer sense monsters";
        }
        return null;
    }

    static void RequireAttributeModifier(ushort kind, ushort parameter, ushort arg0, ushort arg1)
    {
        int delta = unchecked((short)parameter);
        bool captured = kind switch
        {
            4 => delta is -10 or -5 or 5 or 15,
            5 => delta is -10 or 15,
            6 => delta is -10 or 5 or 10,
            7 => delta is -10 or -5 or 5 or 10 or 15,
            _ => false
        };
        if (arg0 != 8 || arg1 != 0 || !captured)
            throw new NotSupportedException("C2 attribute equipment effects are recovered only for captured Modifier8 values.");
    }

    static string? ApplyAttributeModifier(Span<byte> data, int attribute, ushort parameter, ushort arg0,
        ushort arg1, bool reverse, List<string>? additionalMessages)
    {
        RequireAttributeModifier((ushort)(attribute + 4), parameter, arg0, arg1);
        int delta = unchecked((short)parameter);
        if (reverse) delta = -delta;
        int componentOffset = 0x4DFE + attribute;
        int baseOffset = 0x4DEE + attribute;
        int effectiveOffset = 0x4DF2 + attribute;
        sbyte baseValue = unchecked((sbyte)data[baseOffset]);
        sbyte modifier4 = unchecked((sbyte)data[0x4DF6 + attribute]);
        sbyte modifier2 = unchecked((sbyte)data[0x4DFA + attribute]);
        sbyte modifier8 = unchecked((sbyte)data[componentOffset]);
        int sum = baseValue + modifier4 + modifier2 + modifier8;
        byte effective = data[effectiveOffset];
        if (sum < 0 || effective != Math.Clamp(sum, 0, 100))
            throw new NotSupportedException("C2 attribute equipment effect requires a consistent nonfatal native attribute state.");

        var components = new AttributeComponents(baseValue, modifier4, modifier2, modifier8, effective);
        var derived = new DerivedAttributeState(
            unchecked((short)BinaryPrimitives.ReadUInt16LittleEndian(data[0x4E02..])),
            unchecked((short)BinaryPrimitives.ReadUInt16LittleEndian(data[0x4E04..])),
            unchecked((short)BinaryPrimitives.ReadUInt16LittleEndian(data[0x4E06..])),
            unchecked((short)BinaryPrimitives.ReadUInt16LittleEndian(data[0x4E08..])),
            unchecked((short)BinaryPrimitives.ReadUInt16LittleEndian(data[0x4E0A..])),
            unchecked((short)BinaryPrimitives.ReadUInt16LittleEndian(data[0x4E14..])),
            unchecked((short)BinaryPrimitives.ReadUInt16LittleEndian(data[0x4E16..])),
            unchecked((short)BinaryPrimitives.ReadUInt16LittleEndian(data[0x4E18..])));
        AttributeChange changed = AttributeEffectRules.Change(attribute, components, derived, 8, (short)delta);
        int changedSum = changed.Components.Base + changed.Components.Modifier4 +
            changed.Components.Modifier2 + changed.Components.Modifier8;
        if (changed.DeathRequests != 0 || changedSum < 0)
            throw new NotSupportedException("C2 low-attribute equipment death handling is not recovered.");
        data[baseOffset] = unchecked((byte)changed.Components.Base);
        data[0x4DF6 + attribute] = unchecked((byte)changed.Components.Modifier4);
        data[0x4DFA + attribute] = unchecked((byte)changed.Components.Modifier2);
        data[componentOffset] = unchecked((byte)changed.Components.Modifier8);
        data[effectiveOffset] = changed.Components.Effective;
        WriteSigned(data, 0x4E02, changed.Derived.Health);
        WriteSigned(data, 0x4E04, changed.Derived.MaxHealth);
        WriteSigned(data, 0x4E06, changed.Derived.Mana);
        WriteSigned(data, 0x4E08, changed.Derived.MaxMana);
        WriteSigned(data, 0x4E14, changed.Derived.Defense);
        WriteSigned(data, 0x4E16, changed.Derived.Word4d10);
        WriteSigned(data, 0x4E18, changed.Derived.Word4d12);
        if (changed.Components.Effective < 20)
            additionalMessages?.Add(EpisodeTwoItemUseRules.CriticalAttributeMessage(attribute));
        if (delta == 0) return null;
        return EpisodeTwoItemUseRules.AttributeChangeMessage(attribute, delta > 0);
    }

    static void WriteSigned(Span<byte> data, int offset, short value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(data[offset..], unchecked((ushort)value));

    static void ApplyConditionalWeapon(Span<byte> data, ushort parameter, ushort arg0, ushort arg1, bool reverse)
    {
        const int table = 0x4E76;
        ushort count = BinaryPrimitives.ReadUInt16LittleEndian(data[0x4E2C..]);
        if (reverse)
        {
            if (count is 0 or > 4) throw new NotSupportedException("C2 conditional weapon table count is outside its four native rows.");
            int index = 0;
            while (index < count && BinaryPrimitives.ReadUInt16LittleEndian(data[(table + index * 6)..]) != parameter) index++;
            if (index == count) throw new InvalidOperationException("The C2 conditional weapon row to remove is not active.");
            for (int row = index; row < 3; row++)
                data.Slice(table + (row + 1) * 6, 6).CopyTo(data[(table + row * 6)..]);
            BinaryPrimitives.WriteUInt16LittleEndian(data[0x4E2C..], (ushort)(count - 1));
            return;
        }

        if (count >= 4) throw new NotSupportedException("The C2 conditional weapon table has four native rows.");
        int offset = table + count * 6;
        BinaryPrimitives.WriteUInt16LittleEndian(data[offset..], parameter);
        BinaryPrimitives.WriteUInt16LittleEndian(data[(offset + 2)..], arg0);
        BinaryPrimitives.WriteUInt16LittleEndian(data[(offset + 4)..], arg1);
        BinaryPrimitives.WriteUInt16LittleEndian(data[0x4E2C..], (ushort)(count + 1));
    }

    static void Write(Span<byte> data, int offset, ushort value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(data[offset..], value);
}
