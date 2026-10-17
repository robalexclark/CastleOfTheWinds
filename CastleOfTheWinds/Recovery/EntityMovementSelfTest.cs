using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class EntityMovementSelfTest
{
    public static void Run(NeImage[] games)
    {
        var code = games[0].Data(games[0].Segments[18]);
        var graphics = games[0].Data(games[0].Segments[20]);
        Require(Hash(code.AsSpan(0x1b29, 0x1c40 - 0x1b29)) == "77df169bc12e91c76c4d2c417c4fe5622dc87f366471d2139e1f100c51ad9d09", "Entity entry source changed.");
        Require(Hash(code.AsSpan(0x2c0c, 0x2c48 - 0x2c0c)) == "b913dfd297df4e01298c946b4b6a46b305ea55e0a8cca39b1b97564cc2a994eb", "Trait helper source changed.");
        Require(Hash(graphics.AsSpan(0x228a, 0x22b3 - 0x228a)) == "7c118fd6287ca2bc51657aad0af4c308001017f0764c0c0a8466fec29fd82c81", "Entry terrain helper changed.");
        byte[] definitions = Enumerable.Range(0, 132).Select(i => graphics[0x10e + i * 4]).ToArray();
        Require(Hash(definitions) == "23925c2336f5f5522beaf578720e4a058fe28082b7727edc57180a7e0c3a6b1c", "Terrain definitions changed.");
        using var entry = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> output = stackalloc byte[7];
        for (int terrain = 0; terrain < 132; terrain++)
        for (int mask = 0; mask < 16; mask++)
        foreach (ushort mode in new ushort[] { 0, 1, 2, 3 })
        foreach (byte origin in new byte[] { 0, 1 })
        foreach (ushort? occupant in new ushort?[] { null, 0, 65535 })
        {
            ushort traits = (ushort)(((mask & 1) != 0 ? 2 : 0) | ((mask & 2) != 0 ? 4 : 0) | ((mask & 4) != 0 ? 32 : 0) | ((mask & 8) != 0 ? 64 : 0));
            output[0] = EntityMovementRules.CanEnter(new(2, 3), 8, 8, new(0, 0), (byte)terrain, definitions[terrain], occupant, traits, origin, mode) ? (byte)1 : (byte)0;
            entry.AppendData(output[..1]);
        }
        Require(Convert.ToHexStringLower(entry.GetHashAndReset()) == "46d470667b06c0618c43fbbebd2f4ef0ee8d01205bb887ac8844148f5a99b14a", "Entity entry differs from native predicate.");
        foreach (var point in new MapPosition[] { new(-1, 3), new(8, 3), new(2, -1), new(2, 8), new(0, 0) })
            Require(!EntityMovementRules.CanEnter(point, 8, 8, new(0, 0), 16, 255, null, 65535, 0, 0), "Entity entered boundary/player cell.");
        Require(Hash(code.AsSpan(0x15e3, 0x17ad - 0x15e3)) == "fb8b592e8cea66045ea15eb1533568a6c6693de8933f53ae6e868f78e134fae4", "Pursuit source changed.");
        using var pursuit = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var trace = new List<MapPosition>();
        foreach (short ox in new short[] { 0, 7, 63 })
        foreach (short oy in new short[] { 0, 7, 63 })
        foreach (short dx in new short[] { -2, 0, 2 })
        foreach (short dy in new short[] { -2, 0, 2 })
        for (int mask = 0; mask < 128; mask++)
        {
            trace.Clear();
            var result = EntityMovementRules.ChooseStep(new(ox, oy), new((short)(ox + dx), (short)(oy + dy)), 12, point =>
            {
                bool allowed = ((mask >> trace.Count) & 1) != 0;
                trace.Add(point);
                return allowed;
            });
            Require(result.DelayRequired == (result.Destination is null), "Pursuit failure delay missing.");
            output[0] = result.Destination.HasValue ? (byte)1 : (byte)0;
            BinaryPrimitives.WriteInt16LittleEndian(output[1..], result.Destination?.X ?? 0);
            BinaryPrimitives.WriteInt16LittleEndian(output[3..], result.Destination?.Y ?? 0);
            output[5] = result.RememberedY;
            output[6] = (byte)trace.Count;
            pursuit.AppendData(output);
            foreach (var point in trace)
            {
                BinaryPrimitives.WriteInt16LittleEndian(output, point.X);
                BinaryPrimitives.WriteInt16LittleEndian(output[2..], point.Y);
                pursuit.AppendData(output[..4]);
            }
        }
        Require(Convert.ToHexStringLower(pursuit.GetHashAndReset()) == "04e6d7667177c19183ad05602a443c86faf6de8ecb2e3aec7a0718582978b890", "Pursuit order differs from native execution.");
        Require(Hash(code.AsSpan(0x190d, 0x19c6 - 0x190d)) == "29cf6adac0c8679cfc43259593fd1eb508785bde95baf26c6d156fae5aa30abc", "Entity door source changed.");
        using var door = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        byte[] encodedDoor = new byte[10];
        foreach (ushort traits in new ushort[] { 0, 2, 4, 6 })
        foreach (byte flags in new byte[] { 0, 6, 255 })
        foreach (uint clock in new uint[] { 0, 65535, uint.MaxValue })
        foreach (byte factor in new byte[] { 0, 1, 100, 255 })
        foreach (byte divisor in new byte[] { 1, 100, 255 })
        foreach (bool visible in new[] { false, true })
        {
            var change = EntityMovementRules.ChangeClosedDoor(flags, 7, traits, clock, factor, divisor, visible);
            encodedDoor[0] = change.Terrain; encodedDoor[1] = change.Flags; encodedDoor[2] = change.ObjectIndex;
            BinaryPrimitives.WriteUInt32LittleEndian(encodedDoor.AsSpan(3), change.Clock);
            encodedDoor[7] = change.Redraw ? (byte)1 : (byte)0;
            BinaryPrimitives.WriteUInt16LittleEndian(encodedDoor.AsSpan(8), change.Message ?? 0);
            door.AppendData(encodedDoor);
        }
        Require(Convert.ToHexStringLower(door.GetHashAndReset()) == "9242ce56c52af0dffa68c75f3c0e254e3a1c3e9342369627ef3b649e508f5fdd", "Entity door branch differs from native execution.");
        Console.WriteLine("PASS episode-one entity door branch: 864 native terrain, cost, clock, redraw and message cases match.");
        Console.WriteLine("PASS episode-one entity movement: 50,688 entry cases, 5 boundaries and 10,368 pursuit choices match original instructions.");
    }
    static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
