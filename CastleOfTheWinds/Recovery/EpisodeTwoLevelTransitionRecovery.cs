using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoLevelTransitionRecovery
{
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
    const string LevelOneMapHash = "93d91fc5efcdd90b1f76ad9f7014268ef597877ab378da1141fe79df7b67a3bf";
    const string ImportedLevelOneMapHash = "a183673103b60f4cf60a14bb0396a7e1675980e9ce474b0efc6ddba3cfb7f5ec";
    const string ReturnedLevelZeroMapHash = "cb63b4399a836619c4b293d98435035986e58b7c9073e86d5b4343929ac6bbe3";
    const string ReenteredLevelOneMapHash = "e39f05b057436352cba8a99e105c696018c9f5fb1643b96a567df7d240fe7bfb";
    const string RepeatedReturnLevelZeroMapHash = "8d6a57f1a12b2549f872b8c4293a761cd3d54c3c37b8b9353332808586df47a2";
    const string ThirdDescentLevelOneMapHash = "21add828b556090ce0ce4cc2432b19f60dc090dbb94e492b298bebb7807a0ad6";
    const string ThirdReturnLevelZeroMapHash = "1996615276e3bb7474156773cb67ab674f465cd451d54d7515129e81982021d9";
    const string FourthDescentLevelOneMapHash = "d582f5de692a2fac9e84eb2d9834fac533eb83685de6881a8613c7133082f6c5";
    const string FourthReturnLevelZeroMapHash = "5a6482b2d8478c922c221dbe191c88f53a56ca1b065f5f62623bdd539f05c8ae";
    const string FifthDescentLevelOneMapHash = "717b6237cc1ab264f2ca37492048b953f739b36e22416fabdab33642b4103608";
    const string FifthReturnLevelZeroMapHash = "51a46f54c1c28aa1a3961ddd224603bdb520e92c4d23be995a01f5254ad08341";
    const string SixthDescentLevelOneMapHash = "a7b182aaf73f245d5fb9fddbcc55e0699a3d93b1bfd3a321d4d312ceed7eba7f";
    const string SixthReturnLevelZeroMapHash = "5e78d4d50665e77657c0291856963f095d38f60706f152fec027d1dca7ebc852";
    const string SeventhDescentLevelOneMapHash = "fed592b6b112832922fc38a3e956592a8cf4d8672f6a7f76dfb9c0643fe26a71";
    const string SeventhReturnLevelZeroMapHash = "5f4fb0b4a6a701668ea12b8a8a3b1c4e557c5eb5bdffff3c28d6d3ff89b4ce89";
    const string ReturnedLevelOneMapHash = "6776b7bc56f0acfdbb8249d1a3cfe506c6489f80b6852ec821c2b7a4db4b6ba6";

    public static bool IsConnectorEntry(RecoveredEpisodeTwoStartWorld world, ushort action)
    {
        byte[] data = world.Player.Data;
        if (Word(data, 0x0096) != 0 || world.Width != 48 || world.Height != 48 || data[0x4E22] != 1 ||
            (data[0x4E23], action) is not ((19, 2) or (20, 1) or (21, 8))) return false;
        int cell = 0x0CF2 + 20 * 3;
        return data[cell] == 0x8C && data[cell + 1] == 7 && data[cell + 2] == 29;
    }

    public static bool IsColdStartStep(RecoveredEpisodeTwoStartWorld world, ushort action)
    {
        byte[] data = world.Player.Data;
        return (action is 4 or 5 or 6) && MatchesColdConnectorMap(data, world) && data[0x4E23] == 20 && data[0x4E22] == 0 &&
            data[0x0CF2 + 20 * 3] == 0x8C && data[0x0CF2 + 20 * 3 + 1] == 7 && data[0x0CF2 + 20 * 3 + 2] == 62;
    }

    public static bool IsColdBlockedStartInput(RecoveredEpisodeTwoStartWorld world, ushort action) =>
        (action is 2 or 3 or 7 or 8) && MatchesColdConnectorMap(world.Player.Data, world) &&
        world.Player.Data[0x4E23] == 20 && world.Player.Data[0x4E22] == 0;

    public static bool IsColdWalkedConnectorEntry(RecoveredEpisodeTwoStartWorld world, ushort action)
    {
        byte[] data = world.Player.Data;
        bool approach = action switch
        {
            1 => data[0x4E23] == 20 && data[0x4E22] == 1,
            8 => data[0x4E23] == 21 && data[0x4E22] == 1,
            2 => data[0x4E23] == 19 && data[0x4E22] == 1,
            _ => false,
        };
        return approach && MatchesColdConnectorMap(data, world) &&
            data[0x4E24] == 0 && data[0x4E25] == 20 &&
            data.AsSpan(0x3D0A, 4).SequenceEqual(new byte[] { 0x19, 0, 0, 0 }) &&
            data.AsSpan(0x4D58, 8).SequenceEqual(new byte[] { 0, 0, 0, 0, 0, 2, 5, 0 });
    }

    static bool MatchesColdConnectorMap(byte[] data, RecoveredEpisodeTwoStartWorld world) =>
        Word(data, 0x0096) == 0 && data[0x4FCE] == 1 && world.Width == 48 && world.Height == 48 &&
        world.MapObjects.Count == 66 && world.ObjectHandles.Count == 66 &&
        Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000))) == "e1ab12123e614abee4e4959755e692b40c12d6c93b4c2b19db4900582216487d";

    public static bool IsLevelTwoConnectorEntry(RecoveredEpisodeTwoStartWorld world, ushort action)
    {
        byte[] data = world.Player.Data;
        if (action != 1 || Word(data, 0x0096) != 1 || world.Width != 64 || world.Height != 40 ||
            data[0x4E23] != 12 || data[0x4E22] != 1) return false;
        int cell = 0x0CF2 + 12 * 3;
        return data[cell] == 0x8E && data[cell + 1] == 7 &&
            (data[cell + 2] == 34 || data[0x4FCE] == 1 && data[cell + 2] == 1 ||
             IsReturnedLevelTwoReentry(world, action) && data[cell + 2] == 45);
    }

    public static bool IsReturnedLevelTwoReentry(RecoveredEpisodeTwoStartWorld world, ushort action)
    {
        byte[] data = world.Player.Data;
        return action == 1 && Word(data, 0x0096) == 1 && data[0x4FCE] == 0 && world.Width == 64 && world.Height == 40 &&
            data[0x4E23] == 12 && data[0x4E22] == 1 && data[0x4E24] == 0 && data[0x4E25] == 12 &&
            Read32(data, 0x3D0A) == 0x0cfe && world.MapObjects.Count == 46 && world.ObjectHandles.Count == 46 &&
            Word(data, 0x4FD2) != 0 && Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000))) == ReturnedLevelOneMapHash;
    }

    public static void RequireReturnedLevelTwoReentrySource(NeImage image, RecoveredEpisodeTwoStartWorld world, bool afterMove = false)
    {
        byte[] data = world.Player.Data;
        byte y = afterMove ? (byte)0 : (byte)1;
        uint clock = afterMove ? 0x0d17u : 0x0cfeu;
        ushort listHandle = Word(data, 0x4FD2);
        if (image.Sha256 != SourceHash || Word(data, 0x0096) != 1 || data[0x4FCE] != 0 ||
            world.Width != 64 || world.Height != 40 || data[0x4E23] != 12 || data[0x4E22] != y ||
            data[0x4E24] != (afterMove ? 1 : 0) || data[0x4E25] != 12 || Read32(data, 0x3D0A) != clock ||
            world.MapObjects.Count != 46 || world.ObjectHandles.Count != 46 || listHandle == 0 ||
            Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000))) != ReturnedLevelOneMapHash ||
            !world.Player.Items.TryGetValue(listHandle, out byte[]? list) || list.Length != 10 || Word(list, 0) != 3 ||
            Enumerable.Range(0, 3).Any(i => !world.Player.Items.TryGetValue(Word(list, 4 + i * 2), out byte[]? actor) ||
                actor.Length != 38 || actor[10] != 0x0e || Read32(actor, 14) != clock))
            throw new NotSupportedException("C2 level-two stair re-entry is recovered only from the captured returned-level-one state.");
    }

    public static bool IsLevelTwoReturnEntry(RecoveredEpisodeTwoStartWorld world, ushort action)
    {
        byte[] data = world.Player.Data;
        int origin = 0x0CF2 + (23 * 64 + 12) * 3;
        int destination = 0x0CF2 + (24 * 64 + 12) * 3;
        return action == 5 && Word(data, 0x0096) == 2 && data[0x4FCE] == 0 &&
            world.Width == 25 && world.Height == 25 && data[0x4E23] == 12 && data[0x4E22] == 23 &&
            Read32(data, 0x3D0A) == 0x0cccu && Read32(data, 0x4FCA) == 0x22dc176bu &&
            Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000))) ==
                "a7be2f3c6b27d716053e531af43364ad8032eb54721f58019391253d63a3f4fe" &&
            data[origin] == 0x61 && data[origin + 1] == 7 && data[origin + 2] == 37 &&
            data[destination] == 0x61 && data[destination + 1] == 7 && data[destination + 2] == 36;
    }

    public static void RequireLevelTwoReturnSource(NeImage image, RecoveredEpisodeTwoStartWorld world)
    {
        if (image.Sha256 != SourceHash || !IsLevelTwoReturnEntry(world, 5) || world.MapObjects.Count != 44 ||
            world.ObjectHandles.Count != 44 || !world.ObjectHandles.TryGetValue(36, out ushort firstHandle) ||
            !world.ObjectHandles.TryGetValue(37, out ushort secondHandle) ||
            Word(world.Player.Data, 0x4A66 + 36 * 2) != firstHandle || Word(world.Player.Data, 0x4A66 + 37 * 2) != secondHandle)
            throw new NotSupportedException("C2 return from level two is recovered only on the captured fresh mode0 archway route.");
    }

    public static RecoveredEpisodeTwoStartWorld ReturnFromLevelTwo(NeImage image, RecoveredEpisodeTwoStartWorld world)
    {
        byte[] data = world.Player.Data;
        if (image.Sha256 != SourceHash || Word(data, 0x0096) != 2 || data[0x4FCE] != 0 ||
            world.Width != 25 || world.Height != 25 || data[0x4E23] != 12 || data[0x4E22] != 24 ||
            Read32(data, 0x3D0A) != 0x0ce5u || Read32(data, 0x4FCA) != 0x22dc176bu ||
            world.MapObjects.Count != 44 || world.ObjectHandles.Count != 44 ||
            !world.ObjectHandles.TryGetValue(36, out ushort firstHandle) ||
            !world.ObjectHandles.TryGetValue(37, out ushort secondHandle) ||
            Word(data, 0x4A66 + 36 * 2) != firstHandle || Word(data, 0x4A66 + 37 * 2) != secondHandle)
            throw new NotSupportedException("C2 return from level two is recovered only on the captured fresh mode0 archway route.");

        RecoveredEpisodeTwoStartArea area = EpisodeTwoStartAreaRecovery.Read(image, 1);
        byte[] map = data.AsSpan(0x0CF2, 0x3000).ToArray();
        for (int y = 0; y < area.Height; y++)
        for (int x = 0; x < area.Width; x++)
        {
            int cell = (y * 64 + x) * 3;
            map[cell] = area.Map[cell];
            map[cell + 1] = area.Map[cell + 1];
        }
        map[(12 * 3) + 2] = 45;
        map[(39 * 64 + 51) * 3 + 2] = 46;
        map.CopyTo(data, 0x0CF2);

        var objects = world.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        var handles = world.ObjectHandles.ToDictionary(pair => pair.Key, pair => pair.Value);
        byte[] first = area.Objects[0].State.ToArray(), second = area.Objects[1].State.ToArray();
        objects[37] = second;
        objects.Add(45, first);
        objects.Add(46, second);
        handles.Add(45, firstHandle);
        handles.Add(46, secondHandle);
        Write(data, 0x4A66 + 45 * 2, firstHandle);
        Write(data, 0x4A66 + 46 * 2, secondHandle);
        data[0x4E24] = 24; data[0x4E25] = 12;
        data[0x4E22] = 0; data[0x4E23] = 12;
        Write(data, 0x0096, 1);
        Write(data, 0x0388, area.Height);
        Write(data, 0x038A, area.Width);
        return new(world.Player, area.Width, area.Height, new(12, 0), objects, handles);
    }

    static uint Read32(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(data[offset..]);

    public static bool IsLevelTwoReturnExitStep(RecoveredEpisodeTwoStartWorld world, ushort action)
    {
        byte[] data = world.Player.Data;
        return action == 5 && Word(data, 0x0096) == 1 && data[0x4FCE] == 0 && world.Width == 64 && world.Height == 40 &&
            data[0x4E23] == 12 && data[0x4E22] == 0 && Read32(data, 0x3D0A) == 0x0ce5u &&
            Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000))) == ReturnedLevelOneMapHash;
    }

    public static void RequireLevelTwoReturnExitSource(NeImage image, RecoveredEpisodeTwoStartWorld world)
    {
        byte[] data = world.Player.Data;
        if (image.Sha256 != SourceHash || !IsLevelTwoReturnExitStep(world, 5) || world.MapObjects.Count != 46 ||
            world.ObjectHandles.Count != 46 || !world.ObjectHandles.TryGetValue(45, out ushort firstHandle) ||
            !world.ObjectHandles.TryGetValue(46, out ushort secondHandle) ||
            Word(data, 0x4A66 + 45 * 2) != firstHandle || Word(data, 0x4A66 + 46 * 2) != secondHandle ||
            data[0x0CF2 + 12 * 3] != 0x8e || data[0x0CF2 + 12 * 3 + 2] != 45 ||
            data[0x0CF2 + (64 + 12) * 3] != 3 || data[0x0CF2 + (64 + 12) * 3 + 2] != 0)
            throw new NotSupportedException("C2 movement after the captured level-two return is recovered only for its first southward step.");
    }

    public static bool IsLevelOneReturnEntry(RecoveredEpisodeTwoStartWorld world, ushort action)
    {
        byte[] data = world.Player.Data;
        if (action != 5 || Word(data, 0x0096) != 1 || data[0x4FCE] != 0 || world.Width != 64 || world.Height != 40 ||
            data[0x4E23] != 51) return false;
        string mapHash = Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000)));
        int cell = 0x0CF2 + (39 * 64 + 51) * 3;
        return data[cell] == 0x8C && data[cell + 1] == 7 &&
            (data[0x4E22] == 38 && (mapHash == LevelOneMapHash && data[cell + 2] == 35 ||
                                   mapHash == ReenteredLevelOneMapHash && data[cell + 2] == 70) ||
             data[0x4E22] == 39 && (mapHash == ThirdDescentLevelOneMapHash && data[cell + 2] == 105 ||
                                    mapHash == FourthDescentLevelOneMapHash && data[cell + 2] == 140 ||
                                    mapHash == FifthDescentLevelOneMapHash && data[cell + 2] == 175 ||
                                    mapHash == SixthDescentLevelOneMapHash && data[cell + 2] == 210 ||
                                    mapHash == SeventhDescentLevelOneMapHash && data[cell + 2] == 245));
    }

    public static bool IsReenteredLevelOneReturnStep(RecoveredEpisodeTwoStartWorld world, ushort action)
    {
        byte[] data = world.Player.Data;
        if (Word(data, 0x0096) != 1 || data[0x4FCE] != 0 || world.Width != 64 || world.Height != 40)
            return false;
        string mapHash = Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000)));
        int x = data[0x4E23], y = data[0x4E22];
        int stair = 0x0CF2 + (39 * 64 + 51) * 3;
        return mapHash == ReenteredLevelOneMapHash && world.MapObjects.Count == 70 && world.ObjectHandles.Count == 70 &&
                data[stair] == 0x8C && data[stair + 1] == 7 && data[stair + 2] == 70 &&
                (action == 1 && x == 51 && y == 39 || action == 5 && x == 51 && y == 38) ||
            mapHash == ThirdDescentLevelOneMapHash && world.MapObjects.Count == 105 && world.ObjectHandles.Count == 105 &&
                action == 5 && x == 51 && y == 39 && data[stair] == 0x8C && data[stair + 1] == 7 && data[stair + 2] == 105 ||
            mapHash == FourthDescentLevelOneMapHash && world.MapObjects.Count == 140 && world.ObjectHandles.Count == 140 &&
                action == 5 && x == 51 && y == 39 && data[stair] == 0x8C && data[stair + 1] == 7 && data[stair + 2] == 140 ||
            mapHash == FifthDescentLevelOneMapHash && world.MapObjects.Count == 175 && world.ObjectHandles.Count == 175 &&
                action == 5 && x == 51 && y == 39 && data[stair] == 0x8C && data[stair + 1] == 7 && data[stair + 2] == 175 ||
            mapHash == SixthDescentLevelOneMapHash && world.MapObjects.Count == 210 && world.ObjectHandles.Count == 210 &&
                action == 5 && x == 51 && y == 39 && data[stair] == 0x8C && data[stair + 1] == 7 && data[stair + 2] == 210 ||
            mapHash == SeventhDescentLevelOneMapHash && world.MapObjects.Count == 245 && world.ObjectHandles.Count == 245 &&
                action == 5 && x == 51 && y == 39 && data[stair] == 0x8C && data[stair + 1] == 7 && data[stair + 2] == 245;
    }

    public static bool IsReturnedLevelZeroDescentStep(RecoveredEpisodeTwoStartWorld world, ushort action)
    {
        byte[] data = world.Player.Data;
        if (Word(data, 0x0096) != 0 || data[0x4FCE] != 0 || world.Width != 48 || world.Height != 48)
            return false;
        string mapHash = Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000)));
        int returns = mapHash switch
        {
            ReturnedLevelZeroMapHash => 1,
            RepeatedReturnLevelZeroMapHash => 2,
            ThirdReturnLevelZeroMapHash => 3,
            FourthReturnLevelZeroMapHash => 4,
            FifthReturnLevelZeroMapHash => 5,
            SixthReturnLevelZeroMapHash => 6,
            SeventhReturnLevelZeroMapHash => 7,
            _ => 0
        };
        int expectedObjects = Math.Min(byte.MaxValue, 33 + returns * 35);
        if (returns == 0 || world.MapObjects.Count != expectedObjects || world.ObjectHandles.Count != expectedObjects)
            return false;
        int x = data[0x4E23], y = data[0x4E22];
        int cell = 0x0CF2 + 20 * 3;
        return (action == 5 && x == 20 && y == 0 || action == 1 && x == 20 && y == 1 ||
                returns >= 3 && action == 1 && x == 20 && y == 0) &&
            data[cell] == 0x8C && data[cell + 1] == 7 && data[cell + 2] == 29 + returns * 35;
    }

    public static bool IsRepeatedReturnDescentStep(RecoveredEpisodeTwoStartWorld world, ushort action)
    {
        byte[] data = world.Player.Data;
        if (Word(data, 0x0096) != 0 || data[0x4FCE] != 0 || world.Width != 48 || world.Height != 48 ||
            world.MapObjects.Count != 103 || world.ObjectHandles.Count != 103 ||
            Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000))) != RepeatedReturnLevelZeroMapHash)
            return false;
        int stair = 0x0CF2 + 20 * 3;
        return data[stair] == 0x8C && data[stair + 1] == 7 && data[stair + 2] == 99 &&
            (action == 5 && data[0x4E23] == 20 && data[0x4E22] == 0 ||
             action == 1 && data[0x4E23] == 20 && data[0x4E22] == 1);
    }

    // A reload allocates saved objects before merchant stock. Later trips append objects after it.
    static ushort FreshObjectHandle(RecoveredEpisodeTwoStartWorld world, int index)
    {
        var player = world.Player;
        int handle = player.PlayerHandle + (8 + index - 1) * 2;
        if (index > 33 && player.Items.Count > 8)
            foreach (ushort item in player.Items.Keys.Order())
                if (item >= player.PlayerHandle + (8 + 33) * 2 && item <= handle) handle += 2;
        return checked((ushort)handle);
    }

    static bool FreshInventory(RecoveredEpisodeTwoStartWorld world)
    {
        var player = world.Player;
        if (player.Items.Count == 8)
            return !Enumerable.Range(0, 12).Any(i => ItemStore.Read32(player.Data, 0x42a + i * 14 + 10) != 0);
        var remaining = player.Items.Keys.ToHashSet();
        byte[] Take(ushort handle)
        {
            if (handle < player.PlayerHandle + (8 + 33) * 2 || !remaining.Remove(handle))
                throw new InvalidDataException("Invalid Episode Two merchant ownership.");
            return player.Items[handle];
        }
        for (int i = 0; i < 12; i++)
        {
            int descriptor = 0x42a + i * 14;
            ushort title = Word(player.Data, descriptor + 10), stock = Word(player.Data, descriptor + 12);
            if (title != 0 && Array.IndexOf(Take(title), (byte)0) < 0) return false;
            if (stock == 0) continue;
            var owned = new HashSet<ushort>();
            InventoryStorage.Encode(stock, h => owned.Add(h) ? Take(h) : player.Items[h]);
        }
        return remaining.SetEquals(Enumerable.Range(0, 8).Select(i => (ushort)(player.PlayerHandle + 2 * i)));
    }

    public static void RequireFreshConnectorSource(NeImage image, RecoveredEpisodeTwoStartWorld world)
    {
        byte[] data = world.Player.Data;
        RecoveredEpisodeTwoStartArea start = EpisodeTwoStartAreaRecovery.Read(image, 0);
        if (image.Sha256 != SourceHash || Word(data, 0x0096) != 0 || data[0x4FCE] != 0 ||
            Word(data, 0x4FD2) != 0 || world.Width != 48 || world.Height != 48 ||
            !FreshInventory(world) || world.MapObjects.Count != start.Objects.Length ||
            world.ObjectHandles.Count != start.Objects.Length ||
            !data.AsSpan(0x0CF2, 0x3000).SequenceEqual(start.Map))
            throw new NotSupportedException("The fresh Episode Two connector transition is recovered only from the unchanged mode0 start area.");

        foreach (SceneObject item in start.Objects)
        {
            ushort handle = checked((ushort)(world.Player.PlayerHandle + (8 + item.Index - 1) * 2));
            if (!world.MapObjects.TryGetValue(item.Index, out byte[]? state) || !state.AsSpan().SequenceEqual(item.State.ToArray()) ||
                !world.ObjectHandles.TryGetValue(item.Index, out ushort actualHandle) || actualHandle != handle ||
                Word(data, 0x4A66 + item.Index * 2) != handle)
                throw new NotSupportedException("The fresh Episode Two connector transition is recovered only from the unchanged mode0 start area.");
        }
    }

    public static void RequireImportedConnectorSource(NeImage image, RecoveredEpisodeTwoStartWorld world)
    {
        byte[] data = world.Player.Data;
        RecoveredEpisodeTwoStartArea start = EpisodeTwoStartAreaRecovery.Read(image, 0);
        if (image.Sha256 != SourceHash || Word(data, 0x0096) != 0 || data[0x4FCE] != 1 ||
            Word(data, 0x4FD2) != 0 || Word(data, 0x3D9C) != 0 || world.Width != 48 || world.Height != 48 ||
            world.Player.PlayerHandle != 0x6000 || world.Player.Items.Count != 8 || world.MapObjects.Count != start.Objects.Length ||
            world.ObjectHandles.Count != start.Objects.Length || !data.AsSpan(0x0CF2, 0x3000).SequenceEqual(start.Map) ||
            data[0x4E23] is < 19 or > 21 || data[0x4E22] != 1 || data[0x0CF2 + 20 * 3 + 2] != 29)
            throw new NotSupportedException("The imported Episode Two connector transition is recovered only for the captured mode1 start area.");

        foreach (SceneObject item in start.Objects)
        {
            ushort handle = checked((ushort)(world.Player.PlayerHandle + (world.Player.Items.Count + item.Index - 1) * 2));
            if (!world.MapObjects.TryGetValue(item.Index, out byte[]? state) || !state.AsSpan().SequenceEqual(item.State.ToArray()) ||
                !world.ObjectHandles.TryGetValue(item.Index, out ushort actualHandle) || actualHandle != handle ||
                Word(data, 0x4A66 + item.Index * 2) != handle)
                throw new NotSupportedException("The imported Episode Two connector transition is recovered only for the captured mode1 start area.");
        }
    }

    public static void RequireColdConnectorSource(NeImage image, RecoveredEpisodeTwoStartWorld world, ushort action)
    {
        byte[] data = world.Player.Data;
        bool direct = action == 1 && data[0x4E23] == 20 && data[0x4E22] == 0;
        if (image.Sha256 != SourceHash || !MatchesColdConnectorMap(data, world) ||
            !direct && !IsColdWalkedConnectorEntry(world, action))
            throw new NotSupportedException("The cold Episode Two connector transition is recovered only from the captured save's loaded level-zero map.");
    }

    public static RecoveredEpisodeTwoStartWorld EnterLevelOne(NeImage image, RecoveredEpisodeTwoStartWorld world)
    {
        byte[] data = world.Player.Data;
        if (image.Sha256 != SourceHash || Word(data, 0x0096) != 0 || data[0x4FCE] != 0 ||
            world.Width != 48 || world.Height != 48 || data[0x4E23] != 20 || data[0x4E22] != 0 ||
            !data.AsSpan(0x0CF2, 0x3000).SequenceEqual(EpisodeTwoStartAreaRecovery.Read(image, 0).Map))
            throw new NotSupportedException("The fresh Episode Two connector transition is recovered only from the unchanged mode0 start area.");

        RecoveredEpisodeTwoStartArea area = EpisodeTwoStartAreaRecovery.Read(image, 1);
        byte[] mapObjects = data.AsSpan(0x0CF2, 0x3000).ToArray();
        for (int y = 0; y < area.Height; y++)
        for (int x = 0; x < area.Width; x++)
        {
            int cell = (y * 64 + x) * 3;
            mapObjects[cell] = area.Map[cell];
            mapObjects[cell + 1] = area.Map[cell + 1];
        }

        var objects = world.MapObjects.ToDictionary(item => item.Key, item => item.Value);
        var handles = world.ObjectHandles.ToDictionary(item => item.Key, item => item.Value);
        byte index = checked((byte)(objects.Count + 1));
        foreach (SceneObject item in area.Objects)
        {
            byte globalIndex = checked((byte)(index + item.Index - 1));
            ushort handle = checked((ushort)(world.Player.PlayerHandle + (world.Player.Items.Count + globalIndex - 1) * 2));
            int cell = (item.Position.Y * 64 + item.Position.X) * 3;
            mapObjects[cell + 2] = globalIndex;
            objects.Add(globalIndex, item.State.ToArray());
            handles.Add(globalIndex, handle);
            Write(data, 0x4A66 + globalIndex * 2, handle);
        }

        mapObjects.CopyTo(data, 0x0CF2);
        data[0x4E24] = data[0x4E22]; data[0x4E25] = data[0x4E23];
        data[0x4E22] = checked((byte)area.Start.Y); data[0x4E23] = checked((byte)area.Start.X);
        Write(data, 0x0096, 1);
        Write(data, 0x0388, area.Height);
        Write(data, 0x038A, area.Width);
        return new(world.Player, area.Width, area.Height, area.Start, objects, handles);
    }

    public static void RequireReturnedLevelZeroSource(NeImage image, RecoveredEpisodeTwoStartWorld world)
    {
        byte[] data = world.Player.Data;
        RecoveredEpisodeTwoStartArea start = EpisodeTwoStartAreaRecovery.Read(image, 0);
        RecoveredEpisodeTwoStartArea levelOne = EpisodeTwoStartAreaRecovery.Read(image, 1);
        string mapHash = Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000)));
        int returns = mapHash switch
        {
            ReturnedLevelZeroMapHash => 1,
            RepeatedReturnLevelZeroMapHash => 2,
            ThirdReturnLevelZeroMapHash => 3,
            FourthReturnLevelZeroMapHash => 4,
            FifthReturnLevelZeroMapHash => 5,
            SixthReturnLevelZeroMapHash => 6,
            SeventhReturnLevelZeroMapHash => 7,
            _ => 0
        };
        int x = data[0x4E23], y = data[0x4E22];
        if (image.Sha256 != SourceHash || Word(data, 0x0096) != 0 || data[0x4FCE] != 0 || Word(data, 0x4FD2) != 0 ||
            world.Width != 48 || world.Height != 48 || world.Player.PlayerHandle != 0x6000 || !FreshInventory(world) ||
            x >= world.Width || y >= world.Height || returns is < 1 or > 7 ||
            world.MapObjects.Count != Math.Min(byte.MaxValue, 33 + returns * 35) ||
            world.ObjectHandles.Count != Math.Min(byte.MaxValue, 33 + returns * 35))
            throw new NotSupportedException("C2 repeated level-one entry is recovered only from the captured fresh return map.");

        int cell = 0x0cf2 + (y * 64 + x) * 3;
        byte tile = data[cell], occupant = data[cell + 2];
        int shop = EpisodeTwoPlayerMovementRules.MarketShop(data, cell, world.MapObjects);
        bool visiting = shop >= 0 && Word(data, 0x42a + shop * 14 + 10) != 0 && Word(data, 0x42a + shop * 14 + 12) != 0;
        if (!visiting && !(x == 20 && y == 0) && EpisodeTwoPlayerMovementRules.TownSignTextId(tile, occupant, world.MapObjects) == 0 &&
            (data[cell + 1] != 6 || occupant != 0 || tile is 13 or 16 ||
             !TerrainRules.CanEnter(2, tile, image.Data(image.Segments[17])[0xf6 + tile * 4], data[0x411f + tile], 0)))
            throw new InvalidDataException("Invalid returned Episode Two town position.");

        for (int entry = 0; entry <= returns; entry++)
        {
            foreach (SceneObject item in start.Objects)
            {
                int index = item.Index + entry * 35;
                if (index > byte.MaxValue) continue;
                RequireReturnedObject((byte)index, item, data, world);
            }
            if (entry < returns)
                foreach (SceneObject item in levelOne.Objects)
                    RequireReturnedObject(checked((byte)(33 + item.Index + entry * 35)), item, data, world);
        }
        foreach (SceneObject item in levelOne.Objects)
            RequireReturnedObject(checked((byte)(33 + item.Index)), item, data, world);
    }

    public static void RequireReenteredLevelOneReturnSource(NeImage image, RecoveredEpisodeTwoStartWorld world)
    {
        byte[] data = world.Player.Data;
        RecoveredEpisodeTwoStartArea start = EpisodeTwoStartAreaRecovery.Read(image, 0);
        RecoveredEpisodeTwoStartArea levelOne = EpisodeTwoStartAreaRecovery.Read(image, 1);
        byte[] levelTable = image.Data(image.Segments[7]);
        string mapHash = Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000)));
        int entries = mapHash switch
        {
            ReenteredLevelOneMapHash => 2,
            ThirdDescentLevelOneMapHash => 3,
            FourthDescentLevelOneMapHash => 4,
            FifthDescentLevelOneMapHash => 5,
            SixthDescentLevelOneMapHash => 6,
            SeventhDescentLevelOneMapHash => 7,
            _ => 0
        };
        int x = data[0x4E23], y = data[0x4E22];
        bool capturedPosition = x == 51 && (y == 39 &&
            ((data[0x4E25] == 20 && data[0x4E24] == 0) || (data[0x4E25] == 51 && (data[0x4E24] == 38 || entries >= 3 && data[0x4E24] == 39))) ||
            y == 38 && data[0x4E25] == 51 && data[0x4E24] == 39);
        if (image.Sha256 != SourceHash || Word(data, 0x0096) != 1 || data[0x4FCE] != 0 || Word(data, 0x4FD2) != 0 ||
            Word(data, 0x0388) != 40 || Word(data, 0x038A) != 64 || !capturedPosition ||
            world.Width != 64 || world.Height != 40 || world.Player.PlayerHandle != 0x6000 || !FreshInventory(world) ||
            entries is < 2 or > 7 || world.MapObjects.Count != entries * 35 || world.ObjectHandles.Count != entries * 35 ||
            !data.AsSpan(0x3D96, 0x3F0).SequenceEqual(levelTable.AsSpan(0x9B, 0x3F0)))
            throw new NotSupportedException("C2 return from the repeated level-one entry is recovered only on its captured stair route.");

        for (int entry = 0; entry < entries; entry++)
        {
            foreach (SceneObject item in start.Objects)
                RequireReturnedObject(checked((byte)(item.Index + entry * 35)), item, data, world);
            foreach (SceneObject item in levelOne.Objects)
                RequireReturnedObject(checked((byte)(33 + item.Index + entry * 35)), item, data, world);
        }
    }

    public static RecoveredEpisodeTwoStartWorld ReenterLevelOne(NeImage image, RecoveredEpisodeTwoStartWorld world)
    {
        RequireReturnedLevelZeroSource(image, world);
        byte[] data = world.Player.Data;
        string sourceMapHash = Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000)));
        bool thirdDescent = sourceMapHash == RepeatedReturnLevelZeroMapHash;
        bool fourthDescent = sourceMapHash == ThirdReturnLevelZeroMapHash;
        bool fifthDescent = sourceMapHash == FourthReturnLevelZeroMapHash;
        bool sixthDescent = sourceMapHash == FifthReturnLevelZeroMapHash;
        bool seventhDescent = sourceMapHash == SixthReturnLevelZeroMapHash;
        if (data[0x4E23] != 20 || data[0x4E22] != 0)
            throw new NotSupportedException("C2 repeated level-one entry requires the captured connector arrival.");

        RecoveredEpisodeTwoStartArea area = EpisodeTwoStartAreaRecovery.Read(image, 1);
        byte[] map = data.AsSpan(0x0CF2, 0x3000).ToArray();
        for (int y = 0; y < area.Height; y++)
        for (int x = 0; x < area.Width; x++)
        {
            int cell = (y * 64 + x) * 3;
            map[cell] = area.Map[cell];
            map[cell + 1] = area.Map[cell + 1];
        }

        var objects = world.MapObjects.ToDictionary(item => item.Key, item => item.Value);
        var handles = world.ObjectHandles.ToDictionary(item => item.Key, item => item.Value);
        byte index = checked((byte)(objects.Count + 1));
        foreach (SceneObject item in area.Objects)
        {
            byte globalIndex = checked((byte)(index + item.Index - 1));
            ushort handle = checked((ushort)(world.Player.PlayerHandle + (world.Player.Items.Count + globalIndex - 1) * 2));
            int cell = (item.Position.Y * 64 + item.Position.X) * 3;
            map[cell + 2] = globalIndex;
            objects.Add(globalIndex, item.State.ToArray());
            handles.Add(globalIndex, handle);
            Write(data, 0x4A66 + globalIndex * 2, handle);
        }

        string expectedMapHash = seventhDescent ? SeventhDescentLevelOneMapHash : sixthDescent ? SixthDescentLevelOneMapHash : fifthDescent ? FifthDescentLevelOneMapHash : fourthDescent ? FourthDescentLevelOneMapHash :
            thirdDescent ? ThirdDescentLevelOneMapHash : ReenteredLevelOneMapHash;
        if (Convert.ToHexStringLower(SHA256.HashData(map)) != expectedMapHash)
            throw new InvalidDataException("C2 repeated level-one map differs from the captured native connector result.");
        map.CopyTo(data, 0x0CF2);
        data[0x4E24] = data[0x4E22]; data[0x4E25] = data[0x4E23];
        data[0x4E22] = checked((byte)area.Start.Y); data[0x4E23] = checked((byte)area.Start.X);
        Write(data, 0x0096, 1);
        Write(data, 0x0388, area.Height);
        Write(data, 0x038A, area.Width);
        return new(world.Player, area.Width, area.Height, area.Start, objects, handles);
    }

    public static RecoveredEpisodeTwoStartWorld EnterImportedLevelOne(NeImage image, RecoveredEpisodeTwoStartWorld world,
        bool coldStart = false, bool coldWalkedConnector = false)
    {
        byte[] data = world.Player.Data;
        RecoveredEpisodeTwoStartArea source = EpisodeTwoStartAreaRecovery.Read(image, 0);
        bool coldWalkedSource = coldStart && data[0x4E23] == 20 && data[0x4E22] == 0 &&
            data[0x4E24] == 1 && data[0x4E25] is 19 or 20 or 21 &&
            data.AsSpan(0x3D0A, 4).SequenceEqual(new byte[] { 0x32, 0, 0, 0 });
        if (image.Sha256 != SourceHash || Word(data, 0x0096) != 0 || data[0x4FCE] != 1 ||
            Word(data, 0x4FD2) != 0 || Word(data, 0x3D9C) == 0 || world.Width != 48 || world.Height != 48 ||
            coldWalkedConnector != coldWalkedSource ||
            (data[0x4E23] != 20 || data[0x4E22] != 0) &&
                (!coldStart || !IsColdWalkedConnectorEntry(world, 1)) ||
            (!coldStart && !data.AsSpan(0x0CF2, 0x3000).SequenceEqual(source.Map)) ||
            (coldStart && Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000))) != "e1ab12123e614abee4e4959755e692b40c12d6c93b4c2b19db4900582216487d"))
            throw new NotSupportedException("The imported Episode Two connector transition is recovered only from the captured mode1 start area.");

        RecoveredEpisodeTwoStartArea area = EpisodeTwoStartAreaRecovery.Read(image, 1);
        ushort handle = coldStart
            ? coldWalkedConnector
                ? data[0x4E25] switch { 19 => (ushort)0x6088, 20 => (ushort)0x6080, 21 => (ushort)0x6084, _ => throw new InvalidDataException("Cold Episode Two stair approach has no native object-handle result.") }
                : (ushort)0x6056
            : checked((ushort)(world.Player.Items.Keys.Concat(world.ObjectHandles.Values).Max() + 2));
        var player = world.Player;
        Dictionary<ushort, byte[]>? coldItems = coldStart
            ? player.Items.Where(item => !world.ObjectHandles.Values.Contains(item.Key)).ToDictionary(item => item.Key, item => item.Value)
            : null;
        var objects = new Dictionary<byte, byte[]>(area.Objects.Length);
        var handles = new Dictionary<byte, ushort>(area.Objects.Length);
        data.AsSpan(0x0CF2, 0x3000).Clear();
        data.AsSpan(0x4A66, 512).Clear();
        area.Map.CopyTo(data, 0x0CF2);
        for (int i = 0; i < area.Objects.Length; i++)
        {
            SceneObject item = area.Objects[i];
            ushort objectHandle = checked((ushort)(handle + i * 2));
            objects.Add(item.Index, item.State.ToArray());
            handles.Add(item.Index, objectHandle);
            Write(data, 0x4A66 + item.Index * 2, objectHandle);
        }

        data[0x4E24] = coldStart ? (byte)0 : data[0x4E22]; data[0x4E25] = 20;
        data[0x4E22] = checked((byte)area.Start.Y); data[0x4E23] = checked((byte)area.Start.X);
        Write(data, 0x0096, 1);
        Write(data, 0x0388, area.Height);
        Write(data, 0x038A, area.Width);
        if (coldItems is not null) player = player with { Items = coldItems };
        return new(player, area.Width, area.Height, area.Start, objects, handles);
    }

    public static void RequireFreshLevelTwoConnectorSource(NeImage image, RecoveredEpisodeTwoStartWorld world)
    {
        RequireLevelOneMovementSource(image, world);
        byte[] data = world.Player.Data;
        if (data[0x4FCE] != 0 || Word(data, 0x4FD2) != 0 || data[0x4E23] != 12 || data[0x4E22] != 1 ||
            Word(data, 0x4E26) != 1)
            throw new NotSupportedException("C2 level-two connector transition is recovered only from the fresh level-one object34 approach.");
    }

    public static void RequireImportedLevelTwoConnectorSource(NeImage image, RecoveredEpisodeTwoStartWorld world, bool coldStart = false)
    {
        if (coldStart) RequireColdLevelOneMovementSource(image, world, 1);
        else RequireImportedLevelOneMovementSource(image, world);
        byte[] data = world.Player.Data;
        int cell = 0x0CF2 + 12 * 3;
        if (data[0x4E23] != 12 || data[0x4E22] != 1 || data[0x4E25] != 13 || data[0x4E24] != 2 ||
            Word(data, 0x4E26) != 1 || data[cell] != 0x8E || data[cell + 1] != 7 || data[cell + 2] != 1)
            throw new NotSupportedException("C2 imported mode1 level-two entry is recovered only from the captured object1 approach.");
    }

    public static RecoveredEpisodeTwoStartWorld EnterLevelTwo(NeImage image, RecoveredEpisodeTwoStartWorld world, bool coldStart = false,
        bool returnedReentry = false) => EpisodeTwoLevelTwoRecovery.Enter(image, world, coldStart, returnedReentry);

    public static RecoveredEpisodeTwoStartWorld ReturnToLevelZero(NeImage image, RecoveredEpisodeTwoStartWorld world)
    {
        byte[] data = world.Player.Data;
        RecoveredEpisodeTwoStartArea area = EpisodeTwoStartAreaRecovery.Read(image, 0);
        RecoveredEpisodeTwoStartArea levelOne = EpisodeTwoStartAreaRecovery.Read(image, 1);
        string mapHash = Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000)));
        bool repeatedReturn = mapHash is ReenteredLevelOneMapHash or ThirdDescentLevelOneMapHash or FourthDescentLevelOneMapHash or FifthDescentLevelOneMapHash or SixthDescentLevelOneMapHash or SeventhDescentLevelOneMapHash;
        bool thirdReturn = mapHash == ThirdDescentLevelOneMapHash;
        bool fourthReturn = mapHash == FourthDescentLevelOneMapHash;
        bool fifthReturn = mapHash == FifthDescentLevelOneMapHash;
        bool sixthReturn = mapHash == SixthDescentLevelOneMapHash;
        bool seventhReturn = mapHash == SeventhDescentLevelOneMapHash;
        if (repeatedReturn)
        {
            RequireReenteredLevelOneReturnSource(image, world);
            bool expectedHistory = thirdReturn || fourthReturn || fifthReturn || sixthReturn || seventhReturn
                ? data[0x4E25] == 51 && data[0x4E24] == 39
                : data[0x4E25] == 51 && data[0x4E24] == 38;
            if (data[0x4E23] != 51 || data[0x4E22] != 39 || !expectedHistory)
                throw new NotSupportedException("C2 repeated level-one return requires the captured stair arrival.");
        }
        else
        {
            byte[] connector = levelOne.Map.AsSpan((39 * 64 + 51) * 3, 3).ToArray();
            ushort connectorHandle = FreshObjectHandle(world, 35);
            if (image.Sha256 != SourceHash || Word(data, 0x0096) != 1 || data[0x4FCE] != 0 || world.Width != 64 || world.Height != 40 ||
                data[0x4E23] != 51 || data[0x4E22] != 39 || data[0x4E25] != 51 || data[0x4E24] != 38 ||
                !FreshInventory(world) || world.MapObjects.Count != 35 || world.ObjectHandles.Count != 35 || mapHash != LevelOneMapHash ||
                data[0x0CF2 + (39 * 64 + 51) * 3] != 0x8C || data[0x0CF2 + (39 * 64 + 51) * 3 + 1] != 7 ||
                data[0x0CF2 + (39 * 64 + 51) * 3 + 2] != 35 ||
                !world.MapObjects.TryGetValue(35, out byte[]? connectorObject) || !connectorObject.AsSpan().SequenceEqual(levelOne.Objects[1].State.ToArray()) ||
                !world.ObjectHandles.TryGetValue(35, out ushort actualConnectorHandle) || actualConnectorHandle != connectorHandle ||
                Word(data, 0x4A66 + 35 * 2) != connectorHandle || connector[0] != 0x8C || connector[1] != 7)
                throw new NotSupportedException("The fresh Episode Two level-one return is recovered only from the unchanged mode0 connector route.");
        }

        byte[] map = area.Map.ToArray();
        byte firstRetainedIndex = checked((byte)(world.MapObjects.Count - levelOne.Objects.Length));
        foreach (SceneObject item in levelOne.Objects)
        {
            byte globalIndex = checked((byte)(firstRetainedIndex + item.Index));
            int cell = (item.Position.Y * 64 + item.Position.X) * 3;
            map[cell + 2] = globalIndex;
        }

        var objects = world.MapObjects.ToDictionary(item => item.Key, item => item.Value);
        var handles = world.ObjectHandles.ToDictionary(item => item.Key, item => item.Value);
        byte index = checked((byte)(objects.Count + 1));
        foreach (SceneObject item in area.Objects)
        {
            int globalIndex = index + item.Index - 1;
            int cell = (item.Position.Y * 64 + item.Position.X) * 3;
            if (globalIndex > byte.MaxValue)
            {
                map[cell + 2] = 0;
                continue;
            }
            byte mapIndex = (byte)globalIndex;
            ushort handle = checked((ushort)(world.Player.PlayerHandle + (world.Player.Items.Count + mapIndex - 1) * 2));
            map[cell + 2] = mapIndex;
            // The captured seventh return emits this exact record at the 255th object slot.
            byte[] objectState = ReturnedTownState(item, mapIndex);
            objects.Add(mapIndex, objectState);
            handles.Add(mapIndex, handle);
            Write(data, 0x4A66 + mapIndex * 2, handle);
        }

        map.CopyTo(data, 0x0CF2);
        string returnedMapHash = Convert.ToHexStringLower(SHA256.HashData(map));
        string expectedReturnedMapHash = seventhReturn ? SeventhReturnLevelZeroMapHash : sixthReturn ? SixthReturnLevelZeroMapHash : fifthReturn ? FifthReturnLevelZeroMapHash : fourthReturn ? FourthReturnLevelZeroMapHash : thirdReturn ? ThirdReturnLevelZeroMapHash : repeatedReturn
            ? RepeatedReturnLevelZeroMapHash : ReturnedLevelZeroMapHash;
        if (returnedMapHash != expectedReturnedMapHash)
            throw new InvalidDataException($"C2 level-one return map differs from the captured native stair result ({returnedMapHash} != {expectedReturnedMapHash}).");
        data[0x4E24] = 39; data[0x4E25] = 51;
        data[0x4E22] = 0; data[0x4E23] = 20;
        Write(data, 0x0096, 0);
        Write(data, 0x0388, area.Height);
        Write(data, 0x038A, area.Width);
        return new(world.Player, area.Width, area.Height, new(20, 0), objects, handles);
    }

    public static void RequireLevelOneMovementSource(NeImage image, RecoveredEpisodeTwoStartWorld world)
    {
        byte[] data = world.Player.Data;
        RecoveredEpisodeTwoStartArea start = EpisodeTwoStartAreaRecovery.Read(image, 0);
        RecoveredEpisodeTwoStartArea area = EpisodeTwoStartAreaRecovery.Read(image, 1);
        byte[] levelTable = image.Data(image.Segments[7]);
        if (image.Sha256 != SourceHash || Word(data, 0x0096) != 1 || data[0x4FCE] != 0 ||
            Word(data, 0x4FD2) != 0 || Word(data, 0x0388) != 40 || Word(data, 0x038A) != 64 ||
            data[0x4E23] >= 64 || data[0x4E22] >= 40 || world.Width != 64 || world.Height != 40 ||
            !FreshInventory(world) || world.MapObjects.Count != 35 || world.ObjectHandles.Count != 35 ||
            Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000))) != LevelOneMapHash ||
            !data.AsSpan(0x3D96, 0x3F0).SequenceEqual(levelTable.AsSpan(0x9B, 0x3F0)))
            throw new NotSupportedException("C2 level-one movement requires the unchanged fresh mode0 connector result.");

        foreach (SceneObject item in start.Objects) RequireObject(item.Index, item);
        foreach (SceneObject item in area.Objects) RequireObject(checked((byte)(33 + item.Index)), item);

        void RequireObject(byte index, SceneObject item)
        {
            ushort handle = FreshObjectHandle(world, index);
            if (!world.MapObjects.TryGetValue(index, out byte[]? state) || !state.AsSpan().SequenceEqual(item.State.ToArray()) ||
                !world.ObjectHandles.TryGetValue(index, out ushort actualHandle) || actualHandle != handle ||
                Word(data, 0x4A66 + index * 2) != handle)
                throw new NotSupportedException("C2 level-one movement requires the unchanged fresh mode0 connector result.");
        }
    }

    public static void RequireImportedLevelOneMovementSource(NeImage image, RecoveredEpisodeTwoStartWorld world)
    {
        byte[] data = world.Player.Data;
        RecoveredEpisodeTwoStartArea area = EpisodeTwoStartAreaRecovery.Read(image, 1);
        byte[] levelTable = image.Data(image.Segments[7]);
        ushort handle = checked((ushort)(world.Player.PlayerHandle +
            (world.Player.Items.Count + EpisodeTwoStartAreaRecovery.Read(image, 0).Objects.Length) * 2));
        if (image.Sha256 != SourceHash || Word(data, 0x0096) != 1 || data[0x4FCE] != 1 ||
            Word(data, 0x4FD2) != 0 || Word(data, 0x3D9C) == 0 || Word(data, 0x0388) != 40 || Word(data, 0x038A) != 64 ||
            data[0x4E23] >= 64 || data[0x4E22] >= 40 || world.Width != 64 || world.Height != 40 ||
            world.Player.PlayerHandle != 0x6000 || world.Player.Items.Count != 8 ||
            world.MapObjects.Count != area.Objects.Length || world.ObjectHandles.Count != area.Objects.Length ||
            Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000))) != ImportedLevelOneMapHash ||
            !data.AsSpan(0x3D96, 6).SequenceEqual(levelTable.AsSpan(0x9B, 6)) ||
            !data.AsSpan(0x3D9E, 0x24 - 2).SequenceEqual(levelTable.AsSpan(0x9B + 8, 0x24 - 2)) ||
            !data.AsSpan(0x3DC2, 0x3F0 - 0x2C).SequenceEqual(levelTable.AsSpan(0x9B + 0x24 + 8, 0x3F0 - 0x2C)))
            throw new NotSupportedException("C2 imported mode1 level-one movement requires the captured connector result and its level-zero cache.");

        foreach (SceneObject item in area.Objects)
        {
            ushort objectHandle = checked((ushort)(handle + (item.Index - 1) * 2));
            if (!world.MapObjects.TryGetValue(item.Index, out byte[]? state) || !state.AsSpan().SequenceEqual(item.State.ToArray()) ||
                !world.ObjectHandles.TryGetValue(item.Index, out ushort actualHandle) || actualHandle != objectHandle ||
                Word(data, 0x4A66 + item.Index * 2) != objectHandle)
                throw new NotSupportedException("C2 imported mode1 level-one movement requires the captured connector result and its level-zero cache.");
        }
    }

    public static void RequireColdLevelOneMovementSource(NeImage image, RecoveredEpisodeTwoStartWorld world, ushort action)
    {
        byte[] data = world.Player.Data;
        RecoveredEpisodeTwoStartArea area = EpisodeTwoStartAreaRecovery.Read(image, 1);
        int x = data[0x4E23], y = data[0x4E22];
        bool capturedAction =
            x == 51 && (y == 30 && action is >= 1 and <= 8 || y is >= 31 and <= 39 && action == 1) ||
            action == 8 && x == 51 - (39 - y) && y is >= 25 and <= 39 ||
            action == 7 && x == 36 && y == 24 ||
            action == 8 && x == 35 && y == 24 ||
            action == 8 && x == y + 11 && y is >= 1 and <= 23 ||
            action == 1 && x == 12 && y is 0 or 1;
        ushort daily = Word(data, 0x040c), hourly = Word(data, 0x040e);
        bool HasQueue(ushort handle) => handle >= 0x6010 && world.Player.Items.TryGetValue(handle, out byte[]? queue) &&
            queue.Length >= 14 && Word(queue, 0) <= Word(queue, 2) && queue.Length == 4 + Math.Max(1, (int)Word(queue, 0)) * 10;
        if (image.Sha256 != SourceHash || !capturedAction || Word(data, 0x0096) != 1 || data[0x4FCE] != 1 ||
            Word(data, 0x4FD2) != 0 || Word(data, 0x3D9C) != 0xA000 || Word(data, 0x0388) != 40 || Word(data, 0x038A) != 64 ||
            world.Width != 64 || world.Height != 40 ||
            world.Player.PlayerHandle != 0x6000 || world.Player.Items.Count != 8 + (daily == 0 ? 0 : 1) + (hourly == 0 ? 0 : 1) ||
            daily != 0 && (!HasQueue(daily) || daily == hourly) || hourly != 0 && !HasQueue(hourly) ||
            world.MapObjects.Count != area.Objects.Length ||
            world.ObjectHandles.Count != area.Objects.Length ||
            Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000))) != ImportedLevelOneMapHash ||
            Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x3D96, 0x3F0))) != "27f8d5a5be663720475aaadb2dd9d22f58ed434dba1ef5d44f0d189fe74086a6")
            throw new NotSupportedException($"C2 cold-save level-one movement is recovered only on captured route states; refused action {action} at ({x},{y}), mode={data[0x4FCE]}, cache={Word(data, 0x3D9C):x4}, objects={world.MapObjects.Count}, map={Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000)))}, table={Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x3D96, 0x3F0)))}.");
        foreach (SceneObject item in area.Objects)
        {
            ushort handle = checked((ushort)(0x6056 + (item.Index - 1) * 2));
            if (!world.MapObjects.TryGetValue(item.Index, out byte[]? record) || !record.AsSpan().SequenceEqual(item.State.ToArray()) ||
                !world.ObjectHandles.TryGetValue(item.Index, out ushort actualHandle) || actualHandle != handle ||
                Word(data, 0x4A66 + item.Index * 2) != handle)
                throw new NotSupportedException("C2 cold-save level-one movement is recovered only on its captured north corridor.");
        }
    }

    static byte[] ReturnedTownState(SceneObject item, byte index) =>
        index == byte.MaxValue ? [0, 0, 0, 0, 0, 0x40, 0xf7, 0x03] : item.State.ToArray();

    static void RequireReturnedObject(byte index, SceneObject item, byte[] data, RecoveredEpisodeTwoStartWorld world)
    {
        ushort handle = FreshObjectHandle(world, index);
        if (!world.MapObjects.TryGetValue(index, out byte[]? state) || !state.AsSpan().SequenceEqual(ReturnedTownState(item, index)) ||
            !world.ObjectHandles.TryGetValue(index, out ushort actualHandle) || actualHandle != handle ||
            Word(data, 0x4A66 + index * 2) != handle)
            throw new NotSupportedException("C2 repeated level-one entry is recovered only from the captured fresh return map.");
    }

    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
    static void Write(Span<byte> data, int offset, int value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(data[offset..], checked((ushort)value));
}
