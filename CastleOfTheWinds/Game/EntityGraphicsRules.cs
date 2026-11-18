namespace CastleOfTheWinds.Game;

public static class EntityGraphicsRules
{
    // Native1058:1628. Display range includes equality, unlike the creature activation test.
    public static bool IsVisible(byte[] data, MapPosition target, byte displayRange, byte[] definitions, bool mapMode = false)
    {
        if (data.Length != 65536 || definitions.Length != 256) throw new ArgumentException("Expected original world and terrain definitions.");
        ushort Word(int offset) => (ushort)(data[offset] | data[offset + 1] << 8);
        if (!mapMode && (target.X < Word(0x3d84) || target.X > Word(0x4dde) || target.Y < Word(0x4be8) || target.Y > Word(0x3cf6))) return false;
        // Native1628 calls1268 before any map access; unplaced actors can retain byte255 coordinates.
        if (target.X is < 0 or > 63 || target.Y is < 0 or > 63) throw new ArgumentOutOfRangeException(nameof(target));
        if (Word(0x4942) != 0) return true;
        MapPosition player = new(data[0x4d1d], data[0x4d1c]);
        int distance = Math.Max(Math.Abs(target.X - player.X), Math.Abs(target.Y - player.Y));
        if ((data[0xce3 + (target.Y * 64 + target.X) * 3] & 4) == 0 && displayRange < distance) return false;
        return VisibilityRules.HasLineOfSight(target, player, p => (definitions[data[0xce2 + (p.Y * 64 + p.X) * 3]] & 64) == 0);
    }

    // Native1090:2d46 excludes symmetric species and inactive creatures before checking facing.
    public static bool IsMirrored(ReadOnlySpan<byte> entity, ushort traits, byte playerX)
    {
        if (entity.Length < 24) throw new ArgumentException("Expected creature position and facing.", nameof(entity));
        return (traits & 0x8000) == 0 && (entity[10] & 1) != 0 && (entity[21] == 255 ? entity[23] >= playerX : entity[21] >= 4);
    }
}
