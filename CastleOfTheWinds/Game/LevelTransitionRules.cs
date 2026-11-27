using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public enum LevelTransitionCall : byte
{
    LeaveStory, SaveMemory, SaveDisk, FreeWorld, ClearMap, FreeGraphics, LoadGraphics,
    LoadMemory, LoadDisk, Construct, Position, EnterStory, Refresh, PlaceCompanion, FindRandomEntry,
    DiscardMemory, DiscardDisk
}
public readonly record struct LevelTransitionRequest(LevelTransitionCall Kind, ushort A = 0, ushort B = 0, uint Value = 0);

public static class LevelTransitionRules
{
    // Episode I 1050:0494, explicit connections; the owner preserves any detached companion through save/free.
    // Storage, graphics and world construction remain callback-owned; this method preserves native loader order.
    public static Action? Enter(Span<byte> data, ushort level, ushort connection, Func<LevelTransitionRequest, uint> call, ushort companion = 0, Func<bool>? suspendAfterEntry = null, uint? regenerationClock = null)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected original data segment.", nameof(data));
        if (level > 21 || connection > 5 && connection != ushort.MaxValue) throw new ArgumentOutOfRangeException(nameof(level));
        bool regenerate = Word(data, 0x3d86 + level * 36) == 2 && Word(data, 0x486) != 0;
        if (regenerate && regenerationClock is null)
            throw new NotSupportedException("Native1050:0494 regeneration requires the inherited caller stack clock."); // recovery-guard: e1-level-cache-transition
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
        uint saved;
        if (regenerate)
        {
            Put(data, 0x486, 0);
            if (Word(data, metadata + 6) != 0)
            {
                call(new(LevelTransitionCall.DiscardMemory, level, Word(data, metadata + 6)));
                Put(data, metadata + 6, 0);
            }
            if (Word(data, metadata + 8) != 0)
            {
                call(new(LevelTransitionCall.DiscardDisk, level, Word(data, metadata + 8)));
                Put(data, metadata + 8, 0);
            }
            saved = regenerationClock!.Value;
            call(new(LevelTransitionCall.Construct, level));
        }
        else
        {
            saved = call(new(LevelTransitionCall.LoadMemory));
            if (saved == 0) saved = call(new(LevelTransitionCall.LoadDisk));
            if (saved == 0) call(new(LevelTransitionCall.Construct, level));
        }
        ushort x, y;
        if (connection == ushort.MaxValue)
        {
            uint point = call(new(LevelTransitionCall.FindRandomEntry, 1));
            x = unchecked((ushort)point); y = unchecked((ushort)(point >> 16));
        }
        else
        {
            int entry = metadata + 12 + connection * 4;
            x = data[entry + 1]; y = data[entry];
        }
        call(new(LevelTransitionCall.Position, x, y));
        call(new(LevelTransitionCall.EnterStory, level, Value: saved));
        void Complete()
        {
            if (companion != 0) call(new(LevelTransitionCall.PlaceCompanion, x, y, companion));
            call(new(LevelTransitionCall.Refresh, 4));
        }
        if (suspendAfterEntry?.Invoke() == true) return Complete;
        Complete();
        return null;
    }
    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
    static void Put(Span<byte> data, int offset, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(data[offset..], value);
}
