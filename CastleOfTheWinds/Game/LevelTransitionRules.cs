using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public enum LevelTransitionCall : byte
{
    LeaveStory, SaveMemory, SaveDisk, FreeWorld, ClearMap, FreeGraphics, LoadGraphics,
    LoadMemory, LoadDisk, Construct, Position, EnterStory, Refresh
}
public readonly record struct LevelTransitionRequest(LevelTransitionCall Kind, ushort A = 0, ushort B = 0, uint Value = 0);

public static class LevelTransitionRules
{
    // Episode I 1050:0494, fixed level0/1/2 explicit connections and no accompanying entity.
    // shortcut: LevelWorld supplies the fixed-area callbacks; additional level types and accompanying entities require recovery before extending this loader.
    public static void Enter(Span<byte> data, ushort level, ushort connection, Func<LevelTransitionRequest, uint> call)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected original data segment.", nameof(data));
        if (level > 2 || connection > 5) throw new ArgumentOutOfRangeException(nameof(level));
        ArgumentNullException.ThrowIfNull(call);
        if (data[0x4eb6] == 1)
        {
            call(new(LevelTransitionCall.LeaveStory));
            if (Word(data, 0x4c6e) != 0 || call(new(LevelTransitionCall.SaveMemory)) == 0)
                call(new(LevelTransitionCall.SaveDisk));
            call(new(LevelTransitionCall.FreeWorld));
            call(new(LevelTransitionCall.ClearMap));
            data.Slice(0xce2, 0x3000).Clear(); data.Slice(0x4962, 0x1fe).Clear();
            call(new(LevelTransitionCall.FreeGraphics));
        }
        Put(data, 0x96, level);
        call(new(LevelTransitionCall.LoadGraphics));
        int metadata = 0x3d86 + level * 36;
        Put(data, 0x480, data[metadata + 10]); Put(data, 0x482, data[metadata + 11]);
        uint saved = call(new(LevelTransitionCall.LoadMemory));
        if (saved == 0) saved = call(new(LevelTransitionCall.LoadDisk));
        if (saved == 0) call(new(LevelTransitionCall.Construct, level));
        int entry = metadata + 12 + connection * 4;
        call(new(LevelTransitionCall.Position, data[entry + 1], data[entry]));
        call(new(LevelTransitionCall.EnterStory, level, Value: saved));
        call(new(LevelTransitionCall.Refresh, 4));
    }
    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
    static void Put(Span<byte> data, int offset, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(data[offset..], value);
}
