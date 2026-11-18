using System.Buffers.Binary;
using CastleOfTheWinds.Runtime;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Game;

public static class EntityHandlerRules
{
    // Native1090:07a4 dispatch. Species0 runs the recovered1090:1140 Thief wrapper; species17 (Gruesome Troll) runs the
    // recovered1090:0c6a regeneration prefix, species36 (Gelatinous Glob) runs the recovered1090:0f48 absorb/acid
    // prefix, species54 (Giant Bat) runs the recovered1090:0b9a wrapper, species55 (Manticore) runs the recovered
    // 1090:0d76 spike prefix and every other creature runs the default1090:0874 AI.
    // Species74 (Hrungnir) mode1 forwards unchanged arguments to0874; its odd boulder descriptor uses the recovered
    // 1090:1e62 executor, while its unique-record interaction modes2/3 are handled below.
    // The dispatcher's fourth argument is1 on the original scheduler turn path,
    // which is the only caller here.
    public static bool Run(byte[] data, byte[] entity, byte awarenessRange, byte[] definitions,
        Func<ushort, ushort> random, Action<EntityActionRoutine> action, Action<MapPosition> redraw,
        Action<byte[], bool> descriptorAttack, Action<byte[]> absorbFloorItems, ThiefTurnActions? thiefActions = null, Action? beforeRangedAnimation = null)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected original data.", nameof(data));
        ArgumentNullException.ThrowIfNull(random); ArgumentNullException.ThrowIfNull(action); ArgumentNullException.ThrowIfNull(redraw);
        ArgumentNullException.ThrowIfNull(descriptorAttack);
        ArgumentNullException.ThrowIfNull(absorbFloorItems);
        if (entity[1] == 0)
            return ThiefTurnRules.Run(data, entity, awarenessRange, definitions, random, action, redraw,
                thiefActions ?? throw new NotSupportedException("The Smirking Sneak Thief turn actions are not connected.")); // recovery-guard: e1-thief
        return entity[1] switch
        {
            17 => RunGruesomeTroll(data, entity, awarenessRange, definitions, random, action, redraw),
            36 => RunGlob(data, entity, awarenessRange, definitions, random, action, redraw, descriptorAttack, absorbFloorItems),
            54 => RunGiantBat(data, entity, awarenessRange, definitions, random, action, redraw),
            55 => RunManticore(data, entity, awarenessRange, definitions, random, action, redraw, descriptorAttack, beforeRangedAnimation),
            _ => EntityTurnRules.Run(data, entity, awarenessRange, definitions, random, action, redraw)
        };
    }

    // Native1090:0cd6 mode2 prints the species-name death message for ordinary records; unique Hrungnir opens page10.
    // Mode3 alerts linked actors, then opens page7 once for the unique record.
    internal static void RunInteraction(byte[] data, byte[] entity, ushort mode, NeImage image,
        Action<string> message, Action turn, Action<byte[]> alert, Action<ushort, ushort> presentStory,
        Action defaultMode3StoryCheck)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected original data.", nameof(data));
        if (entity.Length < 32) throw new ArgumentException("Expected an original entity record.", nameof(entity));
        ArgumentNullException.ThrowIfNull(message); ArgumentNullException.ThrowIfNull(turn); ArgumentNullException.ThrowIfNull(alert);
        ArgumentNullException.ThrowIfNull(presentStory); ArgumentNullException.ThrowIfNull(defaultMode3StoryCheck);
        if (mode == 1) { turn(); return; }
        if (mode == 2 && entity[1] == 74 && entity[0] == 0x10) { presentStory(2, 10); return; }
        if (mode == 2 && entity[0] != 0x10)
        {
            message(PlayerAttackTextRecovery.Read(image, 0x73, entity[1]));
            return;
        }
        if (mode == 3)
        {
            alert(entity);
            if (entity[1] == 74 && entity[0] == 0x10)
            {
                if (data[0x4d35] == 0) presentStory(2, 7);
            }
            else defaultMode3StoryCheck();
        }
        // Native1090:0874 has no action for other modes.
    }

    // Native1090:0c6a. A wounded Gruesome Troll heals one signed health point per twenty time units: a zero
    // offset30 timer is armed at the low time word plus20, a due one adds a point and advances the timer by20.
    // Each branch is independent of the32-bit entity clock, and everything then falls through to the default AI.
    static bool RunGruesomeTroll(byte[] data, byte[] entity, byte awarenessRange, byte[] definitions,
        Func<ushort, ushort> random, Action<EntityActionRoutine> action, Action<MapPosition> redraw)
    {
        short health = (short)BinaryPrimitives.ReadUInt16LittleEndian(entity.AsSpan(2));
        if (health < (short)BinaryPrimitives.ReadUInt16LittleEndian(entity.AsSpan(4)))
        {
            ushort timer = BinaryPrimitives.ReadUInt16LittleEndian(entity.AsSpan(30));
            ushort now = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x3cfa));
            if (timer == 0) BinaryPrimitives.WriteUInt16LittleEndian(entity.AsSpan(30), (ushort)(now + 20));
            else if (timer < now)
            {
                BinaryPrimitives.WriteUInt16LittleEndian(entity.AsSpan(2), unchecked((ushort)(health + 1)));
                BinaryPrimitives.WriteUInt16LittleEndian(entity.AsSpan(30), (ushort)(timer + 20));
            }
        }
        return EntityTurnRules.Run(data, entity, awarenessRange, definitions, random, action, redraw);
    }

    // Native1090:0b9a. An awake, due Giant Bat adjacent to the player draws one gameplay RNG(2); a nonzero value
    // flits instead of acting: clear byte26, run the1090:14b2 random step, redraw the original coordinates and catch
    // the clock up to the current time. Any failed condition falls through to the default AI.
    static bool RunGiantBat(byte[] data, byte[] entity, byte awarenessRange, byte[] definitions,
        Func<ushort, ushort> random, Action<EntityActionRoutine> action, Action<MapPosition> redraw)
    {
        uint Now() => BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x3cfa));
        MapPosition origin = new(entity[23], entity[22]);
        if (BinaryPrimitives.ReadUInt32LittleEndian(entity.AsSpan(14)) < Now() && (entity[10] & 1) != 0 &&
            MovementRules.GetDistance(origin, new MapPosition(data[0x4d1d], data[0x4d1c])) == 1 && random(2) != 0)
        {
            entity[26] = 0;
            action(EntityActionRoutine.RandomStep);
            redraw(origin);
            if (BinaryPrimitives.ReadUInt32LittleEndian(entity.AsSpan(14)) < Now()) BinaryPrimitives.WriteUInt32LittleEndian(entity.AsSpan(14), Now());
            return false;
        }
        return EntityTurnRules.Run(data, entity, awarenessRange, definitions, random, action, redraw);
    }

    // Native1090:0d76. The Manticore keeps the0874 wake gates (word10 bits0/9 set skip, distance below the
    // definition range at CS19:00bd+species*18+4, nonzero line of sight) but always draws1058:0314 RNG(2): there is
    // no byte10 0x80 bypass. An inactive or not-due creature (unsigned32-bit clock14 not below `DS:3cfa`) writes
    // current time to clock14 and returns0 without the0874 exit redraw. A due awake creature clears byte26, then
    // fires a six-hit effect31 "tailspikes" volley from the stack descriptor{02,3f,00,66} when the player is in
    // range with line of sight, the1058:1268 viewport test holds or byte10 0x80 is set, its word30 counter is
    // nonzero and RNG(3) is nonzero, decrements word30 and returns activity1; every other path forwards the
    // unchanged handle and arguments to the default AI. The10a0:1cc2 pre-animation synchronous paint is supplied by the host callback; projectile pixels remain presentation.
    // Only live interaction mode1 uses this turn branch.
    static readonly byte[] ManticoreSpike = [0x02, 0x3f, 0x00, 0x66];
    static bool RunManticore(byte[] data, byte[] entity, byte awarenessRange, byte[] definitions,
        Func<ushort, ushort> random, Action<EntityActionRoutine> action, Action<MapPosition> redraw, Action<byte[], bool> descriptorAttack, Action? beforeRangedAnimation)
    {
        uint Now() => BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x3cfa));
        MapPosition origin = new(entity[23], entity[22]);
        MapPosition player = new(data[0x4d1d], data[0x4d1c]);
        ushort distance = (ushort)MovementRules.GetDistance(origin, player);
        bool sight = VisibilityRules.HasLineOfSight(origin, player, p => (definitions[data[0xce2 + (p.Y * 64 + p.X) * 3]] & 64) == 0);
        if ((BinaryPrimitives.ReadUInt16LittleEndian(entity.AsSpan(10)) & 0x201) == 0 && distance < awarenessRange && sight && random(2) != 0)
            entity[10] |= 1;
        if (BinaryPrimitives.ReadUInt32LittleEndian(entity.AsSpan(14)) >= Now() || (entity[10] & 1) == 0)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(entity.AsSpan(14), Now());
            return false;
        }
        entity[26] = 0;
        bool viewport = origin.X >= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x3d84)) &&
            origin.X <= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4dde)) &&
            origin.Y >= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4be8)) &&
            origin.Y <= BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x3cf6));
        ushort counter = BinaryPrimitives.ReadUInt16LittleEndian(entity.AsSpan(30));
        if (distance < awarenessRange && sight && (viewport || (entity[10] & 0x80) != 0) && counter != 0 && random(3) != 0)
        {
            beforeRangedAnimation?.Invoke(); // Original1090:0ea3 ->10a0:1cc2, not the Glob descriptor path.
            descriptorAttack(ManticoreSpike, true);
            BinaryPrimitives.WriteUInt16LittleEndian(entity.AsSpan(30), unchecked((ushort)(counter - 1)));
            return true;
        }
        return EntityTurnRules.Run(data, entity, awarenessRange, definitions, random, action, redraw);
    }

    // Native1090:0f48. The Glob's wake guard checks only byte10 bit0, range and line of sight, then always draws
    // RNG(2); a due awake Glob clears byte26 and absorbs its own-cell floor list before testing adjacent RNG(3)==0
    // acid, unless DS:4944 marks the delayed-time callback. All other due paths forward to0874.
    static readonly byte[] GlobAcid = [0x01, 0x42, 0x00, 0x01];
    static bool RunGlob(byte[] data, byte[] entity, byte awarenessRange, byte[] definitions,
        Func<ushort, ushort> random, Action<EntityActionRoutine> action, Action<MapPosition> redraw,
        Action<byte[], bool> descriptorAttack, Action<byte[]> absorbFloorItems)
    {
        uint Now() => BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x3cfa));
        MapPosition origin = new(entity[23], entity[22]);
        MapPosition player = new(data[0x4d1d], data[0x4d1c]);
        ushort distance = (ushort)MovementRules.GetDistance(origin, player);
        bool sight = VisibilityRules.HasLineOfSight(origin, player, p => (definitions[data[0xce2 + (p.Y * 64 + p.X) * 3]] & 64) == 0);
        if ((entity[10] & 1) == 0 && distance < awarenessRange && sight && random(2) != 0) entity[10] |= 1;
        if (BinaryPrimitives.ReadUInt32LittleEndian(entity.AsSpan(14)) >= Now() || (entity[10] & 1) == 0)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(entity.AsSpan(14), Now());
            return false;
        }
        entity[26] = 0;
        absorbFloorItems(entity);
        if (distance == 1 && random(3) == 0 && BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x4944)) == 0)
        {
            descriptorAttack(GlobAcid, true);
            return true;
        }
        return EntityTurnRules.Run(data, entity, awarenessRange, definitions, random, action, redraw);
    }
}
