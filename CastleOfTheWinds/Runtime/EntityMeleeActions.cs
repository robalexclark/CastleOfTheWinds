using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class EntityMeleeActions
{
    internal static void RequireSupported(byte[] data, byte[] entity, NeImage image)
    {
        short[] mapping = CombatDataRecovery.ReadResistanceMapping(image);
        short[] resistances = Enumerable.Range(0, 11).Select(i => unchecked((short)ItemStore.Word(data, 0x4918 + i * 2))).ToArray();
        int entries = entity[18];
        if (entries == 0 || entity.Length < 34 + entries * 4) throw new InvalidDataException("Creature has no complete attack descriptors.");
        for (int i = 0; i < entries; i++)
        {
            if (!EntityAttackTextRecovery.IsRecovered(entity[35 + i * 4])) throw new NotSupportedException("This creature attack needs additional message recovery.");
            if (AttackClassificationRules.Classify(entity[34 + i * 4], entity[35 + i * 4], mapping, resistances).Route != AttackDamageRoute.Ordinary)
                throw new NotSupportedException("This creature requires special attack or immunity integration.");
        }
    }
    // shortcut: summary-style attacks whose1048:0f08 verb is recovered; per-round style and1090:224c effects
    // refuse until they are integrated.
    public static void Run(byte[] data, byte[] entity, NeImage image, List<string> messages)
    {
        byte[] code = image.Data(image.Segments[18]); short[] mapping = CombatDataRecovery.ReadResistanceMapping(image);
        short[] resistances = Enumerable.Range(0, 11).Select(i => unchecked((short)ItemStore.Word(data, 0x4918 + i * 2))).ToArray();
        RequireSupported(data, entity, image);
        int entries = entity[18];
        int actions = entity[20]; ItemStore.Put(data, 0x330, 0);
        for (int action = 0; action < actions; action++)
        {
            entity[19]++; if (entity[19] == entries) entity[19] = 0;
            int offset = 34 + entity[19] * 4; int repeats = entity[offset + 3] & 15;
            var classification = AttackClassificationRules.Classify(entity[offset], entity[offset + 1], mapping, resistances);
            int hits = 0; ushort warning = 0;
            for (int repeat = 0; repeat < repeats; repeat++)
            {
                var hit = CombatRules.CheckHit(entity[offset + 2], unchecked((short)ItemStore.Word(code, 0xbd + entity[1] * 18)), unchecked((sbyte)data[0x4d28]),
                    unchecked((short)ItemStore.Word(data, 0x4d0e)), ItemStore.Word(data, 0x4c60), ItemStore.Word(data, 0xa4), ItemStore.Read32(data, 0x4eb2));
                ItemStore.Put32(data, 0x4eb2, hit.RandomState);
                if (hit.Hit)
                {
                    hits++;
                    warning = classification.Resistance is < 0 ? (ushort)0x316 : classification.Resistance is > 0 ? (ushort)0x159 : (ushort)0;
                    var damage = CombatRules.RollOrdinaryDamage((byte)(entity[offset] >> 1), (byte)(entity[offset + 3] >> 4), classification.Resistance.HasValue,
                        classification.Resistance ?? 0, ItemStore.Read32(data, 0x4eb2));
                    ItemStore.Put32(data, 0x4eb2, damage.RandomState);
                    var health = CombatRules.ApplyHealthDamage(unchecked((short)ItemStore.Word(data, 0x4cfc)), unchecked((short)damage.Amount));
                    ItemStore.Put(data, 0x4cfc, unchecked((ushort)health.Remaining));
                    if (health.DeathRequested)
                    {
                        string reason = DeathTextRecovery.ReadCreatureReason(image, entity[1]);
                        byte[] reasonBytes = System.Text.Encoding.Latin1.GetBytes(reason + "\0");
                        if (reasonBytes.Length > 80) throw new InvalidDataException("Creature death reason exceeds the native buffer.");
                        data[0x4eb6] = 4; reasonBytes.CopyTo(data, 0x4d8e);
                    }
                }
                if (data[0x4eb6] == 4) break;
            }
            if (repeats != 0) messages.Add(EntityAttackTextRecovery.Read(image, entity[1], entity[offset + 1], hits, repeats));
            if (warning != 0) messages.Add(OriginalTextRecovery.Read(image, warning));
            if (action == actions - 1)
            {
                ItemStore.Put32(entity, 14, unchecked(ItemStore.Read32(entity, 14) + ActionCostRules.ScaleEntity(50, entity[7], entity[6])));
                data[0x4d28] = unchecked((byte)(data[0x4d28] - 10));
            }
            int dx = Math.Clamp(data[0x4d1d] - entity[23] + 3, 0, 6), dy = Math.Clamp(data[0x4d1c] - entity[22] + 3, 0, 6);
            entity[21] = code[0x627 + dy * 7 + dx];
        }
    }
}
