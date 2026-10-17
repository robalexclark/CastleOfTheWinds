using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public static class EntityTurnRules
{
    // Native1090:0874 mode1. Actions own movement/combat; perception is fixed for this call, distance is refreshed per action.
    public static bool Run(byte[] data, byte[] entity, byte awarenessRange, byte[] definitions,
        Func<ushort, ushort> random, Action<EntityActionRoutine> action, Action<MapPosition> redraw)
    {
        if (data.Length != 65536 || definitions.Length != 256) throw new ArgumentException("Expected original data and terrain definitions.");
        ArgumentNullException.ThrowIfNull(action); ArgumentNullException.ThrowIfNull(redraw);
        uint Now() => BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x3cfa));
        uint Clock() => BinaryPrimitives.ReadUInt32LittleEndian(entity.AsSpan(14));
        MapPosition Player() => new(data[0x4d1d], data[0x4d1c]);
        MapPosition Position() => new(entity[23], entity[22]);
        ushort Word(int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(offset));
        byte CellFlags(MapPosition p) => data[0xce3 + (p.Y * 64 + p.X) * 3];
        MapPosition origin = Position(), player = Player();
        bool sight = VisibilityRules.HasLineOfSight(origin, player, p => (definitions[data[0xce2 + (p.Y * 64 + p.X) * 3]] & 64) == 0);
        var activation = EntityActivationRules.Prepare(entity, awarenessRange, (ushort)MovementRules.GetDistance(origin, player), sight, CellFlags(player), player, Now(), random);
        bool active = false;
        if ((entity[10] & 1) != 0)
        {
            bool viewport = origin.X >= Word(0x3d84) && origin.X <= Word(0x4dde) && origin.Y >= Word(0x4be8) && origin.Y <= Word(0x3cf6);
            bool capable = EntityActivationRules.HasSpecialAttack(entity, viewport);
            while (Clock() < Now())
            {
                entity[26] = 0;
                ushort distance = (ushort)MovementRules.GetDistance(Position(), Player());
                var decision = EntityDecisionRules.Choose(entity[10], entity[11], distance, activation.Visible, capable, entity[24], entity[21], CellFlags(origin), 0);
                if (decision.RandomRequested)
                    decision = EntityDecisionRules.Choose(entity[10], entity[11], distance, activation.Visible, capable, entity[24], entity[21], CellFlags(origin), random(2));
                entity[11] = decision.Flags11;
                if (decision.SynchronizeClock) BinaryPrimitives.WriteUInt32LittleEndian(entity.AsSpan(14), Now());
                else if (decision.Routine == EntityActionRoutine.ScaleDelay)
                    BinaryPrimitives.WriteUInt32LittleEndian(entity.AsSpan(14), unchecked(Clock() + ActionCostRules.ScaleEntity(50, entity[7], entity[6])));
                else
                {
                    action(decision.Routine);
                    if (decision.Routine is EntityActionRoutine.AdjacentAction or EntityActionRoutine.Routine1e62) active = true;
                }
            }
        }
        redraw(origin);
        return active;
    }
}
