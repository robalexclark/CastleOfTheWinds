using System.Text;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class TimedPoisonDamage
{
    internal static short Apply(byte[] data, NeImage image, ushort amount, short health)
    {
        short[] mapping = CombatDataRecovery.ReadResistanceMapping(image);
        short[] resistances = Enumerable.Range(0, 11).Select(i => unchecked((short)ItemStore.Word(data, 0x4918 + i * 2))).ToArray();
        short resistance = AttackClassificationRules.MappedResistance(5, mapping, resistances) ?? 0;
        var damage = CombatRules.ApplyTimedDamage32(health, amount, resistance);
        ItemStore.Put(data, 0x4cfc, unchecked((ushort)damage.Remaining));
        if (!damage.DeathRequested) return damage.Remaining;
        byte[] reason = Encoding.Latin1.GetBytes(DeathTextRecovery.ReadReason(image, 0x27d) + "\0");
        if (reason.Length > 80) throw new InvalidDataException("Timed poison death reason exceeds the native buffer.");
        data[0x4eb6] = 4; reason.CopyTo(data, 0x4d8e);
        return damage.Remaining;
    }
}
