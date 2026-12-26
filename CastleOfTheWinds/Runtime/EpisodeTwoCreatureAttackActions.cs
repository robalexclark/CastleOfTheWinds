using System.Buffers.Binary;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class EpisodeTwoCreatureAttackActions
{
    static ushort Word(ReadOnlySpan<byte> bytes, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(bytes[offset..]);

    internal static void RecordDeath(NeImage image, byte[] data, byte species)
    {
        byte[] code = image.Data(image.Segments[15]);
        // The next string contains the full name for the death record.
        ushort entry = Word(code, 0x0c32 + species * 2);
        ushort nameId = (ushort)((entry & 0x3fff) + ((entry & 0x4000) != 0 ? 1 : 0));
        byte[] reason = System.Text.Encoding.Latin1.GetBytes(DeathTextRecovery.ReadReason(image, nameId) + "\0");
        if (reason.Length > 80) throw new InvalidDataException("C2 creature death reason exceeds its native buffer.");
        reason.CopyTo(data.AsSpan(0x4e94));
    }

    internal static int ApplyResistance(ReadOnlySpan<byte> data, int index, int amount, ref ushort warning)
    {
        if (index < 0) return amount;
        if (index >= 11) throw new InvalidDataException("C2 resistance index exceeds the player table.");
        short resistance = unchecked((short)Word(data, 0x4a1e + index * 2));
        if (resistance == 0) return amount;
        warning = resistance > 0 ? (ushort)0x159 : (ushort)0x316;
        return resistance > 0 ? unchecked((short)amount) >> (resistance & 31)
            : unchecked((ushort)(amount << (-resistance & 31)));
    }

    internal static bool SupportsLevelSixTroll(ReadOnlySpan<byte> actor) => actor.Length == 42 && actor[1] == 20 &&
        actor[18] == 2 && actor[20] == 1 && actor[34] == 4 && actor[35] == 0 && actor[36] == 0 &&
        actor[37] == 0x42 && actor[38] == 4 && actor[39] == 0 && actor[40] == 0 && actor[41] == 0x61;

    internal static void Run(byte[] data, byte[] actor, NeImage image, List<string> messages, ItemStore? items = null)
    {
        byte[] code = image.Data(image.Segments[15]);
        if (data.Length != 0x10000 || actor[6] == 0 || actor[18] == 0 || actor[19] >= actor[18] ||
            actor.Length < 34 + actor[18] * 4 || actor[20] == 0 || code.Length < 0x75 || code.Length < 0xaa7 + 49)
            throw new InvalidDataException("C2 creature attack record or species table is incomplete.");

        data[0x023e] = 0;
        for (int action = 0; action < actor[20]; action++)
        {
            actor[19]++;
            if (actor[19] == actor[18]) actor[19] = 0;
            Execute(data, actor, code, image, messages, actor.AsSpan(34 + actor[19] * 4, 4), items);
            if (action == actor[20] - 1)
            {
                BinaryPrimitives.WriteUInt32LittleEndian(actor.AsSpan(14), unchecked(
                    BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14)) + (uint)Math.Max(1, actor[7] * 50 / actor[6])));
                data[0x4e2e] = unchecked((byte)(data[0x4e2e] - 10));
            }
        }

        int dx = Math.Clamp(data[0x4e23] - actor[23] + 3, 0, 6);
        int dy = Math.Clamp(data[0x4e22] - actor[22] + 3, 0, 6);
        actor[21] = code[0xaa7 + dy * 7 + dx];
    }

    internal static void RunDescriptor(byte[] data, byte[] actor, NeImage image, List<string> messages,
        ReadOnlySpan<byte> descriptor)
    {
        byte[] code = image.Data(image.Segments[15]);
        bool thiassa = actor.Length == 42 && actor[1] == 135 && descriptor is [6, 0x3b, 0, 0xa1];
        bool supportedActor = thiassa || actor.Length == 38 && actor[1] == 131 &&
            descriptor is [16, 2, 0x10, 0x61] or [14, 8, 0x10, 0x61] or [16, 0x48, 0x10, 0x71] ||
            (EpisodeTwoGeneratedPlayerMeleeActions.IsHillGiant(actor) ||
             actor.Length == 42 && actor[1] == 22 && actor[18] == 2 && descriptor is [4, 0x3d, 0, 0xa1] ||
             data.Length == 0x10000 && EpisodeTwoGeneratedPlayerMeleeActions.SupportsFireGiant(Word(data, 0x96), actor)) &&
            descriptor.SequenceEqual(actor.AsSpan(38)) ||
            actor.Length == 42 && actor[1] == 118 && descriptor is [4, 2, 0, 0x61] ||
            actor.Length == 42 && actor[1] is 97 or 121 || actor.Length == 46 && actor[1] is 119 or 120;
        if (data.Length != 0x10000 || !supportedActor || code.Length < 0xaa7 + 49)
            throw new NotSupportedException("C2 descriptor execution requires a recovered actor record and direction table.");

        data[0x023e] = 0;
        Execute(data, actor, code, image, messages, descriptor);
        BinaryPrimitives.WriteUInt32LittleEndian(actor.AsSpan(14), unchecked(
            BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14)) + (uint)Math.Max(1, actor[7] * 50 / actor[6])));
        data[0x4e2e] = unchecked((byte)(data[0x4e2e] - 10));
        int dx = Math.Clamp(data[0x4e23] - actor[23] + 3, 0, 6);
        int dy = Math.Clamp(data[0x4e22] - actor[22] + 3, 0, 6);
        actor[21] = code[0xaa7 + dy * 7 + dx];
    }

    internal static bool RunGlobParalysis(byte[] data, byte[] actor, NeImage image, List<string> messages)
    {
        byte[] code = image.Data(image.Segments[15]);
        if (data.Length != 0x10000 || actor.Length != 38 || actor[1] != 66 || actor[6] == 0 ||
            actor.Length < 34 + actor[18] * 4 || code.Length < 0xaa7 + 49)
            throw new InvalidDataException("C2 Glob paralysis attack requires a complete species66 record and table.");

        RandomStep attack = EpisodeTwoRandomRules.Next(
            BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4fca)), 3);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4fca), attack.State);
        if (attack.Value != 0 || BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4a4a)) != 0) return false;
        actor[26] = 0;
        data[0x023e] = 0;
        Execute(data, actor, code, image, messages, [0x01, 0x42, 0x00, 0x01]);
        BinaryPrimitives.WriteUInt32LittleEndian(actor.AsSpan(14), unchecked(
            BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14)) + (uint)Math.Max(1, actor[7] * 50 / actor[6])));
        data[0x4e2e] = unchecked((byte)(data[0x4e2e] - 10));
        int dx = Math.Clamp(data[0x4e23] - actor[23] + 3, 0, 6);
        int dy = Math.Clamp(data[0x4e22] - actor[22] + 3, 0, 6);
        actor[21] = code[0xaa7 + dy * 7 + dx];
        return true;
    }

    static void Execute(byte[] data, byte[] actor, byte[] code, NeImage image, List<string> messages,
        ReadOnlySpan<byte> descriptor, ItemStore? items = null)
    {
        byte flags = descriptor[0], kind = descriptor[1], hitByte = descriptor[2], damageByte = descriptor[3];
        int type = kind >> 1;
        int repeats = damageByte & 15;
        short resistanceIndex = BinaryPrimitives.ReadInt16LittleEndian(code.AsSpan(0x73 + type * 2));
        bool giantBoulder = actor[1] == 132 && descriptor is [6, 0x3b, 0, 0x81] ||
            actor[1] == 133 && descriptor is [6, 0x3b, 0, 0xc1] ||
            actor[1] == 21 && descriptor is [4, 0x3b, 0, 0xa1] ||
            actor[1] is 24 or 135 && descriptor is [6, 0x3b, 0, 0xa1] ||
            actor[1] == 23 && descriptor is [4, 0x3b, 0, 0x81];
        bool freezingAttack = actor[1] == 99 && descriptor is [4, 4, 0, 0x61] ||
            actor[1] == 120 && kind == 4 && damageByte == 0x81 &&
            (flags, hitByte) is (4, 0) or (6, 6);
        bool iceball = (actor[1], flags) is (22, 4) or (134, 6) && kind == 0x3d && hitByte == 0 && damageByte == 0xa1;
        bool elementalBuffet = kind == 0x40 && hitByte == 0 &&
            (actor[1], flags, damageByte) is (109, 4, 0xa1) or (115, 4, 0x81) or (112, 10, 0x61);
        bool globParalysis = actor[1] == 66 && flags == 1 && kind == 0x42 && hitByte == 0 && damageByte == 1;
        bool manticoreSpike = actor[1] == 97 && flags == 2 && kind == 0x3f && hitByte == 0 && damageByte == 0x66;
        bool creeperFlurry = actor[1] == 95 && descriptor is [2, 0, 0, 0x26];
        bool berserkerDoubleAttack = actor[1] == 4 && descriptor is [4, 0, 0, 0x62];
        bool bullManDoubleAttack = actor[1] == 16 && descriptor is [4, 0, 0, 0x52];
        bool twoHeadedGiantDoubleAttack = actor[1] == 25 && descriptor is [6, 0, 0, 0x62];
        bool banditArrow = actor[1] == 2 && flags == 2 && kind == 0x45 && hitByte == 0 && damageByte == 0x61;
        bool gruesomeTrollDoubleAttack = actor[1] == 20 && flags == 4 && kind == 0 && hitByte == 0 && damageByte == 0x42 && repeats == 2;
        bool gruesomeTrollEmptyDescriptor = actor[1] == 20 && flags == 4 && kind == 0x61 && hitByte == 0 && damageByte == 0 && repeats == 0;
        bool attributeTouch = actor[1] == 82 && descriptor is [9, 0x12, 4, 0x11] ||
            actor[1] == 79 && flags == 9 && kind == 0x12 && hitByte == 4 &&
            damageByte is 0x01 or 0x21 or 0x31 ||
            actor[1] == 77 && descriptor is [5, 0x12, 4, 0x01 or 0x21 or 0x31] ||
            actor[1] == 78 && descriptor is [7, 0x12, 4, 0x01 or 0x21 or 0x31] ||
            actor[1] == 81 && descriptor is [7, 0x12, 4, 0x11] ||
            actor[1] == 80 && descriptor is [5, 0x12, 4, 0x11] ||
            actor[1] == 74 && descriptor is [5, 0x12, 2, 0x01 or 0x31];
        bool manaTouch = actor[1] == 82 && descriptor is [7, 0x1c, 0, 0x41] ||
            actor[1] == 81 && descriptor is [5, 0x1c, 2, 0x51] ||
            actor[1] == 80 && descriptor is [3, 0x1c, 2, 0x41];
        bool healthTouch = actor[1] == 76 && descriptor is [5, 0x46, 5, 0x31];
        bool touch = attributeTouch || manaTouch || healthTouch;
        // Native C2 1090:224c case0/1/2 (descriptor indices5..7): a landed hit pushes one type32 record into the
        // day list at DS:040c with remaining = damageByte>>4 and parameter = index-4. It deals no immediate damage.
        bool poisonStrike = type is 5 or 6 or 7;
        bool slimeAcid = actor[1] == 65 && descriptor is [2, 6, 0, 0xa1];
        if (type is not (0 or 1 or 5 or 6 or 7 or 20 or 21 or 22 or 28 or 31) && !(actor[1] == 131 && type is 4 or 36) && !slimeAcid && !freezingAttack && !elementalBuffet && !globParalysis && !giantBoulder && !iceball && !touch && !banditArrow ||
            (flags & 1) != 0 && !globParalysis && !touch ||
            repeats != 1 && (type != 20 || repeats != 2) && !manticoreSpike && !creeperFlurry && !berserkerDoubleAttack && !bullManDoubleAttack && !twoHeadedGiantDoubleAttack && !gruesomeTrollDoubleAttack && !gruesomeTrollEmptyDescriptor ||
            resistanceIndex is < -1 or >= 11)
            throw new NotSupportedException($"C2 creature attack descriptor is outside the recovered ordinary type set: species{actor[1]}, descriptor {Convert.ToHexString(descriptor)}.");

        if (gruesomeTrollEmptyDescriptor) return;

        int hits = 0;
        ushort warning = 0;
        bool perRound = touch || poisonStrike;
        for (int repeat = 0; repeat < repeats; repeat++)
        {
            bool hit = (hitByte & 0xf0) != 0;
            if (!hit)
            {
                int basis = unchecked((short)Word(code, 0xbd + actor[1] * 0x12)) * 10 -
                    unchecked((sbyte)data[0x4e2e]) - unchecked((short)Word(data, 0x4e14)) + 0x109;
                long threshold = (long)basis * basis / 1000 +
                    (long)(Word(data, 0x4d66) - 1) * Word(data, 0x00a4);
                uint random = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4fca));
                RandomStep roll = EpisodeTwoRandomRules.Next(random, 100);
                BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4fca), roll.State);
                hit = unchecked((uint)(threshold < 0 ? 1 : threshold)) > roll.Value;
            }
            if (!hit)
            {
                if (perRound) messages.Add(EpisodeTwoCreatureAttackTextRecovery.Read(image, actor[1], kind, 0, 1));
                continue;
            }

            hits++;
            if (perRound) messages.Add(EpisodeTwoCreatureAttackTextRecovery.Read(image, actor[1], kind, 1, 1));

            if (globParalysis)
            {
                BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x023a), 0x0039);
                BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x023c), 600);
                continue;
            }

            if (poisonStrike)
            {
                TimedDamageQueue.InsertEpisodeTwo(data,
                    items ?? throw new NotSupportedException("C2 poison attacks require the player inventory."),
                    0x040c, new TimedEffect((ushort)(damageByte >> 4), TimedDamageQueue.Damage32, (ushort)(type - 4), 0, 0));
                continue;
            }

            int amount = flags >> 1;
            for (int die = 0; die < flags >> 1; die++)
            {
                RandomStep roll = EpisodeTwoRandomRules.Next(
                    BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4fca)), attributeTouch ? (ushort)3 : (ushort)(damageByte >> 4));
                BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4fca), roll.State);
                amount += roll.Value;
            }
            amount = ApplyResistance(data, resistanceIndex, amount, ref warning);
            if (manaTouch)
            {
                messages.Add(EpisodeTwoEquipmentEffectRules.ApplyImmediate(data, 12, unchecked((ushort)-amount), 0, 0, false)!);
                continue;
            }
            if (attributeTouch)
            {
                messages.AddRange(EpisodeTwoItemUseRules.ApplyCreatureAttributeEffect(data, damageByte >> 4,
                    unchecked((short)-amount), unchecked((ushort)(hitByte & 15)),
                    items ?? throw new NotSupportedException("C2 creature attribute attacks require the player inventory.")));
                continue;
            }

            if (healthTouch)
            {
                // CASTLE2 1090:4823 applies the resisted drain to current, maximum and adjusted HP.
                EpisodeTwoEquipmentEffectRules.ApplyImmediate(data, 10, unchecked((ushort)-amount), (ushort)(hitByte & 15), 1, false);
            }
            else
            {
                short remaining = unchecked((short)(Word(data, 0x4e02) - amount));
                BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(0x4e02), remaining);
            }
            // A fatal drain also needs a death record before the next save.
            if (unchecked((short)Word(data, 0x4e02)) < 1)
            {
                if (!healthTouch) data[0x4fce] = 4;
                RecordDeath(image, data, actor[1]);
            }
            if (data[0x4fce] == 4) break;
        }

        if (!perRound && hits != 0)
        {
            messages.Add(EpisodeTwoCreatureAttackTextRecovery.Read(image, actor[1], kind, hits, repeats));
            if (slimeAcid) messages.Add(OriginalTextRecovery.Read(image, 0x224));
            if (globParalysis) messages.Add("You can't move!");
        }
        else if (!perRound && repeats == 1)
        {
            messages.Add(banditArrow || giantBoulder
                ? EpisodeTwoCreatureAttackTextRecovery.Read(image, actor[1], kind, 0, repeats)
                : EpisodeTwoCreatureAttackTextRecovery.ReadMiss(image, actor[1]));
        }
        if (warning != 0) messages.Add(OriginalTextRecovery.Read(image, warning));
    }

    internal static void ApplyTimedPoisonGas(byte[] data, NeImage image, TimedEffect effect)
    {
        if (effect.Type != 32) throw new NotSupportedException("C2 creature effect is outside the recovered type-32 callback.");
        byte[] code = image.Data(image.Segments[15]);
        short resistanceIndex = unchecked((short)Word(code, 0x73 + 5 * 2));
        if (resistanceIndex is < -1 or >= 11) throw new NotSupportedException("C2 Poison Gas resistance mapping is outside the recovered player table.");
        if (resistanceIndex >= 0 && unchecked((short)Word(data, 0x4a1e + resistanceIndex * 2)) > 0) return;

        short health = unchecked((short)Word(data, 0x4e02));
        short remaining = unchecked((short)(health - unchecked((short)effect.Parameter)));
        BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(0x4e02), remaining);
        if (remaining >= 1) return;
        data[0x4fce] = 4;
        byte[] reason = System.Text.Encoding.Latin1.GetBytes(DeathTextRecovery.ReadReason(image, 0x27d) + "\0");
        if (reason.Length > 80) throw new InvalidDataException("C2 Poison Gas death reason exceeds its native buffer.");
        reason.CopyTo(data.AsSpan(0x4e94));
    }
}
