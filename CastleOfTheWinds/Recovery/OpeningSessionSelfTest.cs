using System.Security.Cryptography;
using System.Buffers.Binary;
using System.Text;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class OpeningSessionSelfTest
{
    public static void Run(NeImage[] games)
    {
        var session = new OpeningGameSession(games[0], [45, 45, 45, 45]);
        uint seed = 0x12345678; int steps = 0, filtered = 0;
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        while (steps < 4096)
        {
            seed = unchecked(1664525 * seed + 1013904223); ushort action = (ushort)(1 + (seed >> 8) % 8);
            var position = session.Snapshot();
            var target = MovementRules.GetBoundedDestination(action, new(position.X, position.Y), 27, 28, 0)!.Value.Position;
            if ((session.Data[0xce2 + (target.Y * 64 + target.X) * 3 + 1] & 1) != 0) { filtered++; continue; }
            session.Move(action);
            hash.AppendData(session.Data.Slice(0x4d1c, 4)); hash.AppendData(session.Data.Slice(0x3cfa, 4));
            hash.AppendData(session.Data.Slice(0x4c52, 7)); hash.AppendData(session.Data.Slice(0x4cfc, 8));
            hash.AppendData(session.Data.Slice(0xce2, 28 * 64 * 3)); steps++;
        }
        Require(filtered == 69 && Convert.ToHexStringLower(hash.GetHashAndReset()) == "bb2e038250d8b4f6d0df70a20230fb71cf8d230ddddd82529ec15e9590ea95d8", "Opening session differs from full native initialization/world/movement/scheduler replay.");
        var originalObjects = OpeningSceneRecovery.Read(games[0]).Objects.ToDictionary(obj => obj.Index, obj => obj.State);
        var signs = new OpeningGameSession(games[0], [45, 45, 45, 45]);
        seed = 0x12345678; steps = 0; filtered = 0; int displayed = 0;
        Span<byte> length = stackalloc byte[2];
        while (steps < 4096)
        {
            seed = unchecked(1664525 * seed + 1013904223); ushort action = (ushort)(1 + (seed >> 8) % 8);
            var snapshot = signs.Snapshot();
            var destination = MovementRules.GetBoundedDestination(action, new(snapshot.X, snapshot.Y), 27, 28, 0)!.Value.Position;
            int cell = 0xce2 + (destination.Y * 64 + destination.X) * 3;
            if ((signs.Data[cell + 1] & 1) != 0 && originalObjects[signs.Data[cell + 2]][5] >> 2 != 8) { filtered++; continue; }
            var state = signs.Move(action);
            hash.AppendData(signs.Data.Slice(0x4d1c, 4)); hash.AppendData(signs.Data.Slice(0x3cfa, 4));
            hash.AppendData(signs.Data.Slice(0x4c52, 7)); hash.AppendData(signs.Data.Slice(0x4cfc, 8));
            hash.AppendData(signs.Data.Slice(0xce2, 28 * 64 * 3));
            bool message = state.Message == "The door to the farm is locked.";
            BinaryPrimitives.WriteUInt16LittleEndian(length, message ? (ushort)1 : (ushort)0); hash.AppendData(length);
            if (message)
            {
                byte[] text = Encoding.Latin1.GetBytes(state.Message); displayed++;
                BinaryPrimitives.WriteUInt16LittleEndian(length, (ushort)text.Length); hash.AppendData(length); hash.AppendData(text);
            }
            steps++;
        }
        Require(filtered == 53 && displayed > 0 && Convert.ToHexStringLower(hash.GetHashAndReset()) == "cb9b95f92ef8ad021223867eac0fc5e1d913a44b1f2932d18de83af58ee00412",
            "Opening persistent-message replay differs from original instructions.");
        Require(OpeningMessageRecovery.Read(games[0])[0x36c] == "The door to the farm is locked.", "Original opening text changed.");
        var guarded = new OpeningGameSession(games[0], [45, 45, 45, 45]);
        var before = guarded.Data.ToArray(); int rejected = 0;
        foreach (ushort action in new ushort[] { 0, 11 }) { try { guarded.Move(action); } catch (ArgumentOutOfRangeException) { rejected++; } }
        Require(rejected == 2 && guarded.Data.SequenceEqual(before), "Unsupported command changed session.");
        Console.WriteLine("PASS episode-one opening session: 4,096 sequential commands match complete original initialization/world/movement/time execution; 69 tile events excluded; a second 4,096-command replay includes persistent messages and excludes 53 other events.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
