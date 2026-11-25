using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class InputSelfTest
{
    public static void Run(NeImage[] games)
    {
        // Golden digests were produced by analysis/check_input.py from both original executables.
        string[][] sliceHashes = [
            ["f949aeffe4e8bf22da529f8617d853f5dd7bf578fecc741e355c99b20c9cc4dd", "87bb340127c63c6f0b1ce9b8dd9de68f1167899b4e60367a909541764b8e8a3f", "dbec8bd9f2f6fa01d3454bca50f8afa1a8d92103444a634d37de79dca575625d"],
            ["f94e197fc2ef1313450eacb148338cbd662ae80aed874b43e2fc9aeb773e895a", "d6b65b33099e964d4a40e766ce8cc47f3e8cde437611be66180a81fdfd621c87", "08b1da8d043f4dd7bed3f34a3752b6f7af75672d5c9019dfbec947077fa8834c"]
        ];
        for (int episode = 0; episode < 2; episode++)
        {
            byte[] input = games[episode].Data(games[episode].Segments[episode == 0 ? 7 : 4]);
            byte[] movement = games[episode].Data(games[episode].Segments[episode == 0 ? 11 : 8]);
            Require(Hash(input.AsSpan(0x0d, 0x31d - 0x0d)) == sliceHashes[episode][0], "Character decoder source changed.");
            Require(Hash(input.AsSpan(0x33f, 0x499 - 0x33f)) == sliceHashes[episode][1], "Navigation decoder source changed.");
            Require(Hash(movement.AsSpan(episode == 0 ? 0x11bb : 0x11b9, 163)) == sliceHashes[episode][2], "Destination helper source changed.");
        }
        int[] modes = [.. Enumerable.Range(0, 81), 0x80, 0xff, 0x100, 0x11a, 0x8000, 0xffff];
        int[] keys = [.. Enumerable.Range(0, 256), 0x100, 0x179, 0xff79, 0xffff];
        InputState[] flags = [default, new(0, 7, 11, 13)];
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> encoded = stackalloc byte[10];
        foreach (bool navigation in new[] { false, true })
        {
            int count = 0;
            foreach (int mode in modes)
            foreach (var flag in flags)
            foreach (int key in keys)
            for (int shift = 0; shift < (navigation ? 2 : 1); shift++)
            {
                InputState state = flag with { PendingAction = (ushort)mode };
                var result = navigation ? InputRules.DecodeNavigationKey((ushort)key, shift != 0, state) : InputRules.DecodeCharacter((ushort)key, state);
                Encode(result, encoded);
                hash.AppendData(encoded);
                count++;
            }
            if (!navigation)
            {
                foreach (int mode in new[] { 0, 11, 39 })
                for (int key = 0; key <= ushort.MaxValue; key++)
                {
                    Encode(InputRules.DecodeCharacter((ushort)key, new((ushort)mode, 7, 11, 13)), encoded);
                    hash.AppendData(encoded);
                    count++;
                }
            }
            string expected = navigation ? "7f2513e2ab3a4a1903f098e860bea64ff5cb41877cf601783b3a737c5afca72e" : "b0689035b7e666647f4689004a800f26e8511469215307f16aefa128df2934d9";
            Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == expected, $"{(navigation ? "Navigation" : "Character")} decoding differs from original x86.");
            Console.WriteLine($"PASS recovered {(navigation ? "navigation" : "character")} input: {count:N0} cases match both episodes.");
        }
        int destinationCases = 0;
        Span<byte> destinationBytes = stackalloc byte[5];
        for (int action = 0; action <= ushort.MaxValue; action++)
        {
            EncodeDestination((ushort)action, new(10, 20), destinationBytes);
            hash.AppendData(destinationBytes);
            destinationCases++;
        }
        short[] coordinates = [short.MinValue, -1, 0, 1, 31, 63, short.MaxValue];
        foreach (int action in keys)
        foreach (short x in coordinates)
        foreach (short y in coordinates)
        {
            EncodeDestination((ushort)action, new(x, y), destinationBytes);
            hash.AppendData(destinationBytes);
            destinationCases++;
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "15f2c4ab28e7059dcd3cb870edd3eef87c66188a29e93857ffc109dc87b3cebb", "Destination calculation differs from original x86.");
        Console.WriteLine($"PASS recovered destinations: {destinationCases:N0} cases match both episodes, including invalid actions and 16-bit wrapping.");
        CheckTargetCursor(games[0]);
    }

    static void CheckTargetCursor(NeImage image)
    {
        var session = new OpeningGameSession(image, [45,45,45,45], timeProvider: new CursorClock());
        var pending = session.BeginExamine();
        Require(pending.Cursor is { ClientX: null, ClientY: null }, "Examine invented a current host pointer.");
        byte[] before = session.Data.ToArray();
        var view = pending.Cursor!;
        short x = unchecked((short)((pending.X - view.Left) * 32 + 16));
        short y = unchecked((short)((pending.Y - view.Top) * 32 + 16));
        var moved = session.MoveTargetCursor(0x0f, x, y);
        Require(moved.Examine is not null && moved.Clock == pending.Clock && before.AsSpan().SequenceEqual(session.Data) &&
            moved.Cursor is { } cursor && cursor.ClientX == unchecked((short)(x + 32)) && cursor.ClientY == y,
            "Pointer movement resolved Examine, changed gameplay or lost its native client position.");
        var invalid = session.MoveTargetCursor(0x1b, -1, y);
        Require(invalid.Examine is not null && invalid.Cursor?.ClientX == -1 && before.AsSpan().SequenceEqual(session.Data),
            "Center command bypassed the current-pointer bounds check.");
        _ = session.MoveTargetCursor(0x1a, x, y);
        Require(session.Snapshot().Examine is null, "Explicit queued confirmation did not finish Examine.");
        Require(session.BeginExamine().Cursor is { ClientX: null, ClientY: null }, "New target host reused an earlier pointer sample.");
        _ = session.CancelExamine();
        uint clock = session.Snapshot().Clock;
        var door = session.MovePlayerInput(12);
        Require(door.Door?.Action == 11 && door.Spells.All(spell => !spell.CanCast) && door.Cursor?.ClientX == x && door.Cursor?.ClientY == y &&
            ItemStore.Word(session.Data, 0x98) == 6 && ItemStore.Word(session.Data, 0x4eac) == ItemStore.Word(session.Data, 0x3d74),
            "Open Door did not create its native capture and centered pointer.");
        byte[] pendingDoor = session.Data.ToArray(); bool movementRefused = false, saveRefused = false;
        try { session.MovePlayerInput(1); } catch (NotSupportedException) { movementRefused = true; }
        try { session.EncodeApplicationSave(); } catch (NotSupportedException) { saveRefused = true; }
        Require(movementRefused && saveRefused && pendingDoor.AsSpan().SequenceEqual(session.Data), "Door target ownership leaked another command/save.");
        var cancelled = session.MoveTargetCursor(21, -1, -1);
        Require(cancelled.Door is null && cancelled.Clock == clock && ItemStore.Word(session.Data, 0x98) == 0 &&
            ItemStore.Word(session.Data, 0x4eac) == ItemStore.Word(session.Data, 0x3d72), "Door cancellation did not restore its native cursor/capture.");
        _ = session.MovePlayerInput(23);
        var closedSelf = session.MoveTargetCursor(22, x, y);
        Require(closedSelf.Door is null && closedSelf.Clock == clock && ItemStore.Word(session.Data, 0x98) == 0 &&
            ItemStore.Word(session.Data, 0x4eac) == ItemStore.Word(session.Data, 0x3d72) &&
            closedSelf.Message.Contains(OriginalTextRecovery.Read(image, 0x1d3), StringComparison.Ordinal), "Close-self refusal did not complete the door command.");
    }
    sealed class CursorClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(1993,8,7,14,22,9,TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    static void Encode(DecodedCommand result, Span<byte> bytes)
    {
        BinaryPrimitives.WriteUInt16LittleEndian(bytes, result.Action);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes[2..], result.State.PendingAction);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes[4..], result.State.Repeat);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes[6..], result.State.FirstRepeat);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes[8..], result.State.StairModifier);
    }
    static void EncodeDestination(ushort action, MapPosition origin, Span<byte> bytes)
    {
        MapPosition? result = MovementRules.GetDestination(action, origin);
        bytes[0] = result.HasValue ? (byte)1 : (byte)0;
        BinaryPrimitives.WriteInt16LittleEndian(bytes[1..], result?.X ?? 0x1357);
        BinaryPrimitives.WriteInt16LittleEndian(bytes[3..], result?.Y ?? 0x2468);
    }
    static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
