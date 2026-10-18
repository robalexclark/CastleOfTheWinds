using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class LevelResumeRules
{
    public static (ushort SpawnAttempts, ushort EffectTicks) DungeonCatchUp(uint savedClock, uint currentClock,
        ushort depth, ushort difficulty, ushort creatureCount, bool registryPresent)
    {
        if (savedClock == 0) return (0, 0);
        uint elapsed = currentClock - Math.Min(savedClock, currentClock);
        ushort target = Math.Min(unchecked((ushort)(depth + 10)), unchecked((ushort)((difficulty + 10) * 2)));
        ushort attempts = registryPresent && creatureCount < target
            ? Math.Min((ushort)(target - creatureCount), unchecked((ushort)(elapsed / 18000))) : (ushort)0;
        return (attempts, unchecked((ushort)(elapsed / 600)));
    }

    // Native1050:0714 fixed-area creature branch; effect expiry and generated-area replenishment belong to the caller.
    public static void ResumeEntity(Span<byte> entity, uint savedClock, uint currentClock)
    {
        if (entity.Length < 38) throw new ArgumentException("Expected a complete creature record.", nameof(entity));
        if (savedClock == 0) return;
        uint elapsed = currentClock - Math.Min(savedClock, currentClock);
        ushort ticks = unchecked((ushort)(elapsed / 600));
        short health = BinaryPrimitives.ReadInt16LittleEndian(entity[2..]);
        short maximum = BinaryPrimitives.ReadInt16LittleEndian(entity[4..]);
        if (ticks / 10 != 0 && health < maximum)
        {
            health = unchecked((short)(health + ticks / 10));
            BinaryPrimitives.WriteInt16LittleEndian(entity[2..], Math.Min(health, maximum));
        }
        BinaryPrimitives.WriteUInt32LittleEndian(entity[14..], currentClock);
    }
}
