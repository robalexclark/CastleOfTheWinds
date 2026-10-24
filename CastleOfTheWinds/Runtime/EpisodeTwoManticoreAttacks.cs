using System.Buffers.Binary;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class EpisodeTwoManticoreAttacks
{
    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);

    internal static void Run(byte[] data, byte[] actor, NeImage image, List<string> messages)
    {
        byte[] code = image.Data(image.Segments[15]);
        if (data.Length != 0x10000 || actor.Length != 42 || actor[1] != 97 || actor[18] != 2 || actor[19] >= actor[18] ||
            actor[34] != 2 || actor[35] != 0x28 || actor[36] != 0 || actor[37] != 0x32 ||
            actor[38] != 2 || actor[39] != 0x2a || actor[40] != 0 || actor[41] != 0x81 || code.Length < 0xaa7 + 49)
            throw new NotSupportedException("C2 Manticore attacks are recovered only for the native two-descriptor species97 record.");

        for (int action = 0; action < actor[20]; action++)
        {
            actor[19]++;
            if (actor[19] == actor[18]) actor[19] = 0;
            int offset = 34 + actor[19] * 4;
            byte[] descriptor = actor.AsSpan(offset, 4).ToArray();
            byte flags = descriptor[0], kind = descriptor[1], hitByte = descriptor[2], damageByte = descriptor[3];
            int type = kind >> 1, repeats = damageByte & 15;
            if (type is not (20 or 21) || (flags & 1) != 0 || repeats == 0)
                throw new NotSupportedException("C2 Manticore attack descriptor is outside the recovered ordinary-attack path.");

            data[0x023e] = 0;
            int hits = 0;
            ushort warning = 0;
            for (int repeat = 0; repeat < repeats; repeat++)
            {
                bool hit = (hitByte & 0xf0) != 0;
                if (!hit)
                {
                    int basis = unchecked((short)Word(code, 0xbd + actor[1] * 18)) * 10 -
                        unchecked((short)Word(data, 0x4e2e)) - unchecked((short)Word(data, 0x4e14)) + 0x109;
                    long threshold = (long)basis * basis / 1000 +
                        (long)(Word(data, 0x4d66) - 1) * Word(data, 0x00a4);
                    if (threshold < 0) threshold = 1;
                    var roll = EpisodeTwoRandomRules.Next(BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4fca)), 100);
                    BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4fca), roll.State);
                    hit = threshold > roll.Value;
                }
                if (!hit) continue;

                int damage = flags >> 1;
                for (int die = 0; die < (flags >> 1); die++)
                {
                    var roll = EpisodeTwoRandomRules.Next(BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4fca)),
                        (ushort)(damageByte >> 4));
                    BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4fca), roll.State);
                    damage += roll.Value;
                }
                short resistance = 0;
                short resistanceIndex = BinaryPrimitives.ReadInt16LittleEndian(code.AsSpan(0x73 + type * 2));
                if (resistanceIndex >= 0)
                {
                    if (resistanceIndex >= 11) throw new InvalidDataException("C2 Manticore resistance index exceeds the player table.");
                    resistance = unchecked((short)Word(data, 0x4a1e + resistanceIndex * 2));
                }
                if (resistance != 0)
                {
                    warning = resistance > 0 ? (ushort)0x159 : (ushort)0x316;
                    int shift = resistance > 0 ? resistance & 31 : -resistance & 31;
                    damage = resistance > 0 ? unchecked((short)damage) >> shift : unchecked((ushort)(damage << shift));
                }
                short health = unchecked((short)Word(data, 0x4e02));
                BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(0x4e02), unchecked((short)(health - damage)));
                if (health <= damage)
                {
                    data[0x4fce] = 4;
                    "Killed by a Manticore\0"u8.CopyTo(data.AsSpan(0x4e94));
                }
                hits++;
            }
            if (repeats == 1 && hits == 0 || hits != 0 || repeats > 1)
                messages.Add(EpisodeTwoCreatureAttackTextRecovery.Read(image, actor[1], kind, hits, repeats));
            if (warning != 0) messages.Add(OriginalTextRecovery.Read(image, warning));
            if (action == actor[20] - 1)
            {
                BinaryPrimitives.WriteUInt32LittleEndian(actor.AsSpan(14), unchecked(
                    BinaryPrimitives.ReadUInt32LittleEndian(actor.AsSpan(14)) + ActionCostRules.ScaleEntity(50, actor[7], actor[6])));
                data[0x4e2e] = unchecked((byte)(data[0x4e2e] - 10));
            }
        }
        int dx = Math.Clamp(data[0x4e23] - actor[23] + 3, 0, 6);
        int dy = Math.Clamp(data[0x4e22] - actor[22] + 3, 0, 6);
        actor[21] = code[0xaa7 + dy * 7 + dx];
    }
}
