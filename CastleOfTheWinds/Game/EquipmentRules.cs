using System.Buffers.Binary;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Game;

public readonly record struct EquipmentEffect(ushort Kind, ushort Parameter, ushort Arg0, ushort Arg1,
    ushort Duration, ushort MessageMode, ushort Reverse, bool Scheduled);

public static class EquipmentRules
{
    // Episode I 1068:14de is slot applicability, not the cursed-item test in its caller.
    public static bool Applies(ushort slot, byte kind) => slot == 2 ? kind == 6 : slot != 7 && (slot != 4 || kind == 15);

    public static bool CannotRemove(ushort slot, ReadOnlySpan<byte> item)
    {
        Validate(item);
        return (item[9] & 6) == 4 && Applies(slot, item[0]);
    }

    // Episode I 1068:134c/1422. Scheduled dispatch false stops the native loop; immediate results are ignored.
    // shortcut: callbacks must not resize or mutate the effect records, revisit with queue-changing equipment effects.
    public static void Process(ushort slot, Span<byte> item, bool activate, Func<EquipmentEffect, bool> dispatch)
    {
        Validate(item); ArgumentNullException.ThrowIfNull(dispatch);
        if (!Applies(slot, item[0]) || !activate && (item[8] & 2) == 0) return;
        ushort mode = 0;
        if (activate && (item[9] & 1) == 0 && (item[8] & 0xc0) == 0x80)
        {
            item[9] |= 1;
            mode = 1;
        }
        if (activate && (item[8] & 1) == 0) return;
        int count = item[10] & 15;
        if (item.Length < 12 + count * 10)
            throw new ArgumentException("Expected complete native item effect records.", nameof(item));
        for (int index = 0; index < count; index++)
        {
            var record = item.Slice(12 + index * 10, 10);
            ushort flags = BinaryPrimitives.ReadUInt16LittleEndian(record);
            if ((flags & (activate ? 0x400 : 0x800)) == 0) continue;
            bool scheduled = (flags & 0x8000) != 0;
            var effect = new EquipmentEffect((ushort)(flags & 0x3ff), BinaryPrimitives.ReadUInt16LittleEndian(record[4..]),
                BinaryPrimitives.ReadUInt16LittleEndian(record[6..]), BinaryPrimitives.ReadUInt16LittleEndian(record[8..]),
                scheduled ? (ushort)(BinaryPrimitives.ReadUInt16LittleEndian(record[2..]) >> 2) : (ushort)0, scheduled ? (ushort)0 : mode,
                !activate && !scheduled ? (ushort)((flags & 0x400) >> 10) : (ushort)0, scheduled);
            bool success = dispatch(effect);
            if (scheduled && !success) break;
        }
    }

    // Reject unsupported selected effects before identifying or changing state.
    public static ushort[] ApplyPlain(ushort slot, Span<byte> item, Span<byte> player, Span<byte> inventory, bool activate) =>
        ApplyPlain(slot, item, player, inventory, activate, null, null);

    public static ushort[] ApplyPlain(ushort slot, Span<byte> item, Span<byte> player, Span<byte> inventory, bool activate,
        Func<EquipmentEffect, bool>? supportsScheduled, Action<EquipmentEffect>? schedule,
        Action<ResistanceNotice>? resistanceNotice = null, ReadOnlySpan<ushort> resistanceMessages = default,
        Func<EquipmentEffect, bool>? supportsImmediate = null, Action<EquipmentEffect>? applyImmediate = null, Action? invalidateMap = null)
    {
        Validate(item);
        if (player.Length != 65536) throw new ArgumentException("Expected original player data.", nameof(player));
        if (!SupportsPlain(slot, item, activate, schedule is null ? null : supportsScheduled, supportsImmediate))
            throw new NotSupportedException("This equipment effect requires its recovered effect dispatcher.");
        // Span cannot be captured by a callback; the native bounded effect list is collected before application.
        var effects = new List<EquipmentEffect>();
        Process(slot, item, activate, effect => { effects.Add(effect); return true; });
        if (effects.Any(effect => effect.Kind == 57) && inventory.Length < 16)
            throw new ArgumentException("Expected the original player inventory weight fields.", nameof(inventory));
        List<ushort> messages = [];
        foreach (var effect in effects)
        {
            if (effect.Scheduled) { schedule!(effect); continue; }
            // Native070a epilogues also occur in supplied equipment (helmet90/97).
            if (WorldEffectQueue.IsEpisodeOneNoOp(effect.Kind)) continue;
            if (effect.Kind is >= 1 and <= 7 or 10 or 11 or 12 or 60 or 64)
            {
                if (applyImmediate is null) throw new InvalidOperationException("Immediate equipment support changed after preflight.");
                applyImmediate(effect);
            }
            else if (effect.Kind == 14)
            {
                int count = BinaryPrimitives.ReadUInt16LittleEndian(player[0x4d26..]);
                int row = 0x4d70;
                if (effect.Reverse == 0)
                {
                    if (count >= 4) throw new NotSupportedException("The native conditional weapon table has four rows.");
                    row += count * 6;
                    BinaryPrimitives.WriteUInt16LittleEndian(player[row..], effect.Parameter);
                    BinaryPrimitives.WriteUInt16LittleEndian(player[(row + 2)..], effect.Arg0);
                    BinaryPrimitives.WriteUInt16LittleEndian(player[(row + 4)..], effect.Arg1);
                    BinaryPrimitives.WriteUInt16LittleEndian(player[0x4d26..], (ushort)(count + 1));
                }
                else
                {
                    int index = 0;
                    while (index < count && BinaryPrimitives.ReadUInt16LittleEndian(player[(row + index * 6)..]) != effect.Parameter) index++;
                    if (index == count) throw new InvalidOperationException("The conditional weapon bonus to remove is not equipped.");
                    int source = row + (index + 1) * 6;
                    player.Slice(source, (3 - index) * 6).CopyTo(player[(row + index * 6)..]);
                    BinaryPrimitives.WriteUInt16LittleEndian(player[0x4d26..], (ushort)(count - 1));
                }
            }
            else if (effect.Kind is 25 or 26)
                CombatBonusRules.Apply(player, effect.Kind, effect.Reverse != 0);
            else if (effect.Kind is >= 130 and <= 134)
            {
                ushort mask = effect.Kind switch { 130 => 0x1000, 131 => 0x0800, 132 => 0x0200, 133 => 1, _ => 0x0010 };
                CombatBonusRules.ApplyCustom(player, mask, 0x0303, 0, effect.Reverse != 0);
            }
            else if (effect.Kind == 13)
            {
                Put(player, 0x90, effect.Reverse == 0 ? effect.Arg1 : (ushort)2);
                Put(player, 0x92, effect.Reverse == 0 ? effect.Arg0 : (ushort)1);
                Put(player, 0x94, effect.Reverse == 0 ? effect.Parameter : (ushort)0);
            }
            else if (effect.Kind == 57)
            {
                BinaryPrimitives.WriteUInt32LittleEndian(inventory[12..], unchecked(BinaryPrimitives.ReadUInt32LittleEndian(inventory[12..]) + (uint)(effect.Reverse == 0 ? 20_000 : -20_000)));
                messages.Add(effect.Reverse == 0 ? (ushort)0x317 : (ushort)0x318);
            }
            else if (ResistanceType(effect.Kind))
            {
                short[] values = new short[22];
                for (int i = 0; i < values.Length; i++) values[i] = BinaryPrimitives.ReadInt16LittleEndian(player[(0x4918 + i * 2)..]);
                var result = ResistanceEffectRules.Apply(effect.Kind, effect.Parameter, effect.Reverse, effect.MessageMode,
                    values, resistanceMessages);
                for (int i = 0; i < values.Length; i++) BinaryPrimitives.WriteInt16LittleEndian(player[(0x4918 + i * 2)..], values[i]);
                if (result.Notice.Kind != 0) resistanceNotice?.Invoke(result.Notice);
                if (result.InvalidateMap) invalidateMap?.Invoke();
            }
            else Put(player, 0x4d0e, unchecked((ushort)(BinaryPrimitives.ReadUInt16LittleEndian(player[0x4d0e..]) +
                (effect.Reverse == 0 ? effect.Parameter : -effect.Parameter))));
        }
        return messages.ToArray();
    }

    public static bool SupportsPlain(ushort slot, ReadOnlySpan<byte> item, bool activate,
        Func<EquipmentEffect, bool>? supportsScheduled = null, Func<EquipmentEffect, bool>? supportsImmediate = null)
    {
        Validate(item);
        if (!Applies(slot, item[0]) || (item[8] & (activate ? 1 : 2)) == 0) return true;
        bool supported = true;
        Process(slot, item.ToArray(), activate, effect =>
        {
            if (effect.Scheduled ? supportsScheduled?.Invoke(effect) != true : effect.Kind is >= 1 and <= 7 or 10 or 11 or 12 or 60 or 64
                ? supportsImmediate?.Invoke(effect) != true
                : effect.Kind is not (13 or 14 or 25 or 26 or 56 or 57 or >= 130 and <= 134) && !ResistanceType(effect.Kind) && !WorldEffectQueue.IsEpisodeOneNoOp(effect.Kind))
                supported = false;
            return true;
        });
        return supported;
    }

    static bool ResistanceType(ushort type) => type is >= 35 and <= 45 or 61 or 63 or 62 or >= 70 and <= 73 or 93;

    static void Put(Span<byte> player, int offset, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(player[offset..], value);

    static void Validate(ReadOnlySpan<byte> item)
    {
        if (item.Length < 12)
            throw new ArgumentException("Expected a native item header.", nameof(item));
    }
}
