using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public readonly record struct CreateTrapPlacement(byte ObjectIndex, byte X, byte Y, byte TrapType);
public sealed record CreateTrapPlan(CreateTrapPlacement[] Placements, uint Random);

public static class EpisodeTwoCreateTrapsRules
{
    // Native C2 table at DS:0412, indexed by trap type. Index zero is never selected.
    static readonly byte[] TrapWeights =
        [0, 1, 1, 1, 1, 1, 2, 2, 3, 3, 4, 4, 4, 4, 5, 5, 5, 5, 5, 6, 7, 7, 0, 0];

    static readonly (int X, int Y)[] Neighbors =
        [(0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1)];

    public static CreateTrapPlan Plan(byte[] data, int width, int height,
        IReadOnlyDictionary<byte, byte[]> mapObjects, uint random)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected the original C2 data segment.", nameof(data));
        if ((uint)width > 64 || (uint)height > 64) throw new ArgumentOutOfRangeException(nameof(width));
        int level = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x0096));
        if (level >= 28) throw new NotSupportedException("C2 Create Traps level index is outside the recovered level table.");
        int descriptor = 0x3D96 + level * 0x24;
        int descriptorType = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(descriptor));
        int trapLevel = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(descriptor + 2));
        if (level == 2 && descriptorType == 3 && trapLevel == 0)
            return new([], random);
        if (descriptorType != 2)
            throw new NotSupportedException("C2 Create Traps is recovered only for a native type-two level descriptor.");
        if (trapLevel < 7)
            throw new NotSupportedException("C2 Create Traps trap-level distribution is outside the recovered dungeon descriptors.");

        int playerX = data[0x4E23], playerY = data[0x4E22];
        var occupied = new bool[256];
        foreach (byte index in mapObjects.Keys) occupied[index] = true;
        var placements = new List<CreateTrapPlacement>();
        foreach ((int dx, int dy) in Neighbors)
        {
            int x = playerX + dx, y = playerY + dy;
            if ((uint)x >= (uint)width || (uint)y >= (uint)height) continue;
            int cell = 0x0CF2 + (y * 64 + x) * 3;
            if (data[cell + 2] != 0 || data[cell] is not (1 or 2)) continue;
            byte trapType = SelectTrapType(ref random, trapLevel);
            if (trapType == 11 && level == 0x1B) trapType = 3;
            byte slot = MapObjectAllocation.FindFreeSlot(occupied);
            if (slot == 0) throw new NotSupportedException("C2 Create Traps has no recovered map-object slot.");
            occupied[slot] = true;
            placements.Add(new(slot, (byte)x, (byte)y, trapType));
        }
        if (placements.Count == 0)
            throw new NotSupportedException("C2 Create Traps requires at least one adjacent recovered floor cell.");
        return new(placements.ToArray(), random);
    }

    static byte SelectTrapType(ref uint random, int trapLevel)
    {
        // 1058:29f8: reject zero weights, then retry with a bound narrowed to the
        // previously selected index while that type's weight exceeds the level value.
        RandomStep step = EpisodeTwoRandomRules.Next(random, (ushort)TrapWeights.Length);
        random = step.State;
        int selected = step.Value;
        for (int guard = 0; guard < 1024; guard++)
        {
            if (TrapWeights[selected] == 0)
            {
                step = EpisodeTwoRandomRules.Next(random, (ushort)TrapWeights.Length);
                random = step.State;
                selected = step.Value;
                continue;
            }
            if (selected == 0 || TrapWeights[selected] <= trapLevel) return (byte)selected;
            step = EpisodeTwoRandomRules.Next(random, (ushort)selected);
            random = step.State;
            selected = step.Value;
        }
        throw new NotSupportedException("C2 Create Traps trap-type selection did not converge.");
    }
}
