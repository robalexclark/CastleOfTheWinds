using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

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

    public static bool IsConnectorEntry(RecoveredEpisodeTwoStartWorld world, ushort action)
    {
        byte[] data = world.Player.Data;
        if (action != 1 || Word(data, 0x0096) != 0 || world.Width != 48 || world.Height != 48 ||
            data[0x4E23] != 20 || data[0x4E22] != 1) return false;
        int cell = 0x0CF2 + 20 * 3;
        return data[cell] == 0x8C && data[cell + 1] == 7 && data[cell + 2] == 29;
    }

    public static bool IsLevelTwoConnectorEntry(RecoveredEpisodeTwoStartWorld world, ushort action)
    {
        byte[] data = world.Player.Data;
        if (action != 1 || Word(data, 0x0096) != 1 || world.Width != 64 || world.Height != 40 ||
            data[0x4E23] != 12 || data[0x4E22] != 1) return false;
        int cell = 0x0CF2 + 12 * 3;
        return data[cell] == 0x8E && data[cell + 1] == 7 &&
            (data[cell + 2] == 34 || data[0x4FCE] == 1 && data[cell + 2] == 1);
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
                                    mapHash == FourthDescentLevelOneMapHash && data[cell + 2] == 140));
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
                action == 5 && x == 51 && y == 39 && data[stair] == 0x8C && data[stair + 1] == 7 && data[stair + 2] == 140;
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
            _ => 0
        };
        if (returns == 0 || world.MapObjects.Count != 33 + returns * 35 || world.ObjectHandles.Count != 33 + returns * 35)
            return false;
        int x = data[0x4E23], y = data[0x4E22];
        int cell = 0x0CF2 + 20 * 3;
        return (action == 5 && x == 20 && y == 0 || action == 1 && x == 20 && y == 1 ||
                returns == 3 && action == 1 && x == 20 && y == 0) &&
            data[cell] == 0x8C && data[cell + 1] == 7 && data[cell + 2] == 29 + returns * 35;
    }

    public static bool IsUnrecoveredFourthReturnDescentEntry(RecoveredEpisodeTwoStartWorld world, ushort action)
    {
        byte[] data = world.Player.Data;
        if (Word(data, 0x0096) != 0 || data[0x4FCE] != 0 || world.Width != 48 || world.Height != 48 ||
            world.MapObjects.Count != 173 || world.ObjectHandles.Count != 173 ||
            Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000))) != FourthReturnLevelZeroMapHash)
            return false;
        int stair = 0x0CF2 + 20 * 3;
        return data[stair] == 0x8C && data[stair + 1] == 7 && data[stair + 2] == 169 &&
            (action == 1 && data[0x4E23] == 20 && data[0x4E22] == 0 ||
             action == 5 && data[0x4E23] == 20 && data[0x4E22] == 1);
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

    public static void RequireFreshConnectorSource(NeImage image, RecoveredEpisodeTwoStartWorld world)
    {
        byte[] data = world.Player.Data;
        RecoveredEpisodeTwoStartArea start = EpisodeTwoStartAreaRecovery.Read(image, 0);
        if (image.Sha256 != SourceHash || Word(data, 0x0096) != 0 || data[0x4FCE] != 0 ||
            Word(data, 0x4FD2) != 0 || world.Width != 48 || world.Height != 48 ||
            world.Player.Items.Count != 8 || world.MapObjects.Count != start.Objects.Length ||
            world.ObjectHandles.Count != start.Objects.Length ||
            !data.AsSpan(0x0CF2, 0x3000).SequenceEqual(start.Map))
            throw new NotSupportedException("The fresh Episode Two connector transition is recovered only from the unchanged mode0 start area.");

        foreach (SceneObject item in start.Objects)
        {
            ushort handle = checked((ushort)(world.Player.PlayerHandle + (world.Player.Items.Count + item.Index - 1) * 2));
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
            data[0x4E23] != 20 || data[0x4E22] != 1 || data[0x0CF2 + 20 * 3 + 2] != 29)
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
            _ => 0
        };
        int x = data[0x4E23], y = data[0x4E22];
        if (image.Sha256 != SourceHash || Word(data, 0x0096) != 0 || data[0x4FCE] != 0 || Word(data, 0x4FD2) != 0 ||
            world.Width != 48 || world.Height != 48 || world.Player.PlayerHandle != 0x6000 || world.Player.Items.Count != 8 ||
            !((x == 20 && y == 0) || (x == 20 && y == 1)) || returns is < 1 or > 3 ||
            world.MapObjects.Count != 33 + returns * 35 || world.ObjectHandles.Count != 33 + returns * 35)
            throw new NotSupportedException("C2 repeated level-one entry is recovered only from the captured fresh return map.");

        for (int entry = 0; entry <= returns; entry++)
        {
            foreach (SceneObject item in start.Objects)
                RequireReturnedObject(checked((byte)(item.Index + entry * 35)), item, data, world);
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
            _ => 0
        };
        int x = data[0x4E23], y = data[0x4E22];
        bool capturedPosition = x == 51 && (y == 39 &&
            ((data[0x4E25] == 20 && data[0x4E24] == 0) || (data[0x4E25] == 51 && (data[0x4E24] == 38 || entries >= 3 && data[0x4E24] == 39))) ||
            y == 38 && data[0x4E25] == 51 && data[0x4E24] == 39);
        if (image.Sha256 != SourceHash || Word(data, 0x0096) != 1 || data[0x4FCE] != 0 || Word(data, 0x4FD2) != 0 ||
            Word(data, 0x0388) != 40 || Word(data, 0x038A) != 64 || !capturedPosition ||
            world.Width != 64 || world.Height != 40 || world.Player.PlayerHandle != 0x6000 || world.Player.Items.Count != 8 ||
            entries is < 2 or > 4 || world.MapObjects.Count != entries * 35 || world.ObjectHandles.Count != entries * 35 ||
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

        string expectedMapHash = fourthDescent ? FourthDescentLevelOneMapHash :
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

    public static RecoveredEpisodeTwoStartWorld EnterImportedLevelOne(NeImage image, RecoveredEpisodeTwoStartWorld world)
    {
        byte[] data = world.Player.Data;
        RecoveredEpisodeTwoStartArea source = EpisodeTwoStartAreaRecovery.Read(image, 0);
        if (image.Sha256 != SourceHash || Word(data, 0x0096) != 0 || data[0x4FCE] != 1 ||
            Word(data, 0x4FD2) != 0 || Word(data, 0x3D9C) == 0 || world.Width != 48 || world.Height != 48 ||
            data[0x4E23] != 20 || data[0x4E22] != 0 ||
            !data.AsSpan(0x0CF2, 0x3000).SequenceEqual(source.Map))
            throw new NotSupportedException("The imported Episode Two connector transition is recovered only from the captured mode1 start area.");

        RecoveredEpisodeTwoStartArea area = EpisodeTwoStartAreaRecovery.Read(image, 1);
        ushort handle = checked((ushort)(world.Player.Items.Keys.Concat(world.ObjectHandles.Values).Max() + 2));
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

        data[0x4E24] = data[0x4E22]; data[0x4E25] = data[0x4E23];
        data[0x4E22] = checked((byte)area.Start.Y); data[0x4E23] = checked((byte)area.Start.X);
        Write(data, 0x0096, 1);
        Write(data, 0x0388, area.Height);
        Write(data, 0x038A, area.Width);
        return new(world.Player, area.Width, area.Height, area.Start, objects, handles);
    }

    public static void RequireFreshLevelTwoConnectorSource(NeImage image, RecoveredEpisodeTwoStartWorld world)
    {
        RequireLevelOneMovementSource(image, world);
        byte[] data = world.Player.Data;
        if (data[0x4FCE] != 0 || Word(data, 0x4FD2) != 0 || data[0x4E23] != 12 || data[0x4E22] != 1 ||
            Word(data, 0x4E26) != 1)
            throw new NotSupportedException("C2 level-two connector transition is recovered only from the fresh level-one object34 approach.");
    }

    public static void RequireImportedLevelTwoConnectorSource(NeImage image, RecoveredEpisodeTwoStartWorld world)
    {
        RequireImportedLevelOneMovementSource(image, world);
        byte[] data = world.Player.Data;
        int cell = 0x0CF2 + 12 * 3;
        if (data[0x4E23] != 12 || data[0x4E22] != 1 || data[0x4E25] != 13 || data[0x4E24] != 2 ||
            Word(data, 0x4E26) != 1 || data[cell] != 0x8E || data[cell + 1] != 7 || data[cell + 2] != 1)
            throw new NotSupportedException("C2 imported mode1 level-two entry is recovered only from the captured object1 approach.");
    }

    public static RecoveredEpisodeTwoStartWorld EnterLevelTwo(NeImage image, RecoveredEpisodeTwoStartWorld world) =>
        EpisodeTwoLevelTwoRecovery.Enter(image, world);

    public static RecoveredEpisodeTwoStartWorld ReturnToLevelZero(NeImage image, RecoveredEpisodeTwoStartWorld world)
    {
        byte[] data = world.Player.Data;
        RecoveredEpisodeTwoStartArea area = EpisodeTwoStartAreaRecovery.Read(image, 0);
        RecoveredEpisodeTwoStartArea levelOne = EpisodeTwoStartAreaRecovery.Read(image, 1);
        string mapHash = Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000)));
        bool repeatedReturn = mapHash is ReenteredLevelOneMapHash or ThirdDescentLevelOneMapHash or FourthDescentLevelOneMapHash;
        bool thirdReturn = mapHash == ThirdDescentLevelOneMapHash;
        bool fourthReturn = mapHash == FourthDescentLevelOneMapHash;
        if (repeatedReturn)
        {
            RequireReenteredLevelOneReturnSource(image, world);
            bool expectedHistory = thirdReturn || fourthReturn
                ? data[0x4E25] == 51 && data[0x4E24] == 39
                : data[0x4E25] == 51 && data[0x4E24] == 38;
            if (data[0x4E23] != 51 || data[0x4E22] != 39 || !expectedHistory)
                throw new NotSupportedException("C2 repeated level-one return requires the captured stair arrival.");
        }
        else
        {
            byte[] connector = levelOne.Map.AsSpan((39 * 64 + 51) * 3, 3).ToArray();
            ushort connectorHandle = checked((ushort)(world.Player.PlayerHandle + (world.Player.Items.Count + 34) * 2));
            if (image.Sha256 != SourceHash || Word(data, 0x0096) != 1 || data[0x4FCE] != 0 || world.Width != 64 || world.Height != 40 ||
                data[0x4E23] != 51 || data[0x4E22] != 39 || data[0x4E25] != 51 || data[0x4E24] != 38 ||
                world.Player.Items.Count != 8 || world.MapObjects.Count != 35 || world.ObjectHandles.Count != 35 || mapHash != LevelOneMapHash ||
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
            byte globalIndex = checked((byte)(index + item.Index - 1));
            ushort handle = checked((ushort)(world.Player.PlayerHandle + (world.Player.Items.Count + globalIndex - 1) * 2));
            int cell = (item.Position.Y * 64 + item.Position.X) * 3;
            map[cell + 2] = globalIndex;
            objects.Add(globalIndex, item.State.ToArray());
            handles.Add(globalIndex, handle);
            Write(data, 0x4A66 + globalIndex * 2, handle);
        }

        map.CopyTo(data, 0x0CF2);
        string returnedMapHash = Convert.ToHexStringLower(SHA256.HashData(map));
        string expectedReturnedMapHash = fourthReturn ? FourthReturnLevelZeroMapHash : thirdReturn ? ThirdReturnLevelZeroMapHash : repeatedReturn
            ? RepeatedReturnLevelZeroMapHash : ReturnedLevelZeroMapHash;
        if (returnedMapHash != expectedReturnedMapHash)
            throw new InvalidDataException("C2 level-one return map differs from the captured native stair result.");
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
            world.Player.Items.Count != 8 || world.MapObjects.Count != 35 || world.ObjectHandles.Count != 35 ||
            Convert.ToHexStringLower(SHA256.HashData(data.AsSpan(0x0CF2, 0x3000))) != LevelOneMapHash ||
            !data.AsSpan(0x3D96, 0x3F0).SequenceEqual(levelTable.AsSpan(0x9B, 0x3F0)))
            throw new NotSupportedException("C2 level-one movement requires the unchanged fresh mode0 connector result.");

        foreach (SceneObject item in start.Objects) RequireObject(item.Index, item);
        foreach (SceneObject item in area.Objects) RequireObject(checked((byte)(33 + item.Index)), item);

        void RequireObject(byte index, SceneObject item)
        {
            ushort handle = checked((ushort)(world.Player.PlayerHandle + (world.Player.Items.Count + index - 1) * 2));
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

    static void RequireReturnedObject(byte index, SceneObject item, byte[] data, RecoveredEpisodeTwoStartWorld world)
    {
        ushort handle = checked((ushort)(world.Player.PlayerHandle + (world.Player.Items.Count + index - 1) * 2));
        if (!world.MapObjects.TryGetValue(index, out byte[]? state) || !state.AsSpan().SequenceEqual(item.State.ToArray()) ||
            !world.ObjectHandles.TryGetValue(index, out ushort actualHandle) || actualHandle != handle ||
            Word(data, 0x4A66 + index * 2) != handle)
            throw new NotSupportedException("C2 repeated level-one entry is recovered only from the captured fresh return map.");
    }

    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
    static void Write(Span<byte> data, int offset, int value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(data[offset..], checked((ushort)value));
}
