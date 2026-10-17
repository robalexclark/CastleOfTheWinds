using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class ExperienceFlowSelfTest
{
    public static void Run(NeImage[] games)
    {
        byte[] original = StartingSpellRecovery.ReadTable(games[0]);
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); using var pauses = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); int gains = 0, selections = 0;
        for (int test = 0; test < 1024; test++)
        {
            var data = new byte[65536]; byte[] spells = original.ToArray();
            for (int j = 0; j < 32; j++) if (test % 7 == 0) spells[j * 12 + 4] = 1;
            spells[4] = 1; spells.CopyTo(data, 0x63a);
            for (int j = 0; j < 10; j++) BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(0x81c + j * 2), j < test % 11 ? (short)j : (short)-1);
            foreach (var (offset, value) in new (int, int)[] { (0x4cfc, 12), (0x4cfe, 30), (0x4d00, 3), (0x4d02, 8), (0x4d04, test % 17 == 0 ? 29 : 1 + test % 5), (0x4c60, 1 + test % 3), (0xae, test % 5) })
                BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(offset), (ushort)value);
            data[0x4ced] = (byte)(20 + test * 7 % 53); data[0x4cee] = (byte)(20 + test % 53);
            BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4d0a), 100); BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4eb2), unchecked(0x12345678u + (uint)test * 1234567));
            var events = new List<(byte Kind, ushort Value)>();
            int Callback(ExperienceRequest request)
            {
                switch (request.Kind)
                {
                    case ExperienceCall.RefreshStatus: events.Add((1, request.Value)); break;
                    case ExperienceCall.LevelMessage: events.Add((2, 0x19)); events.Add((6, request.Value)); events.Add((3, 1)); gains++; break;
                    case ExperienceCall.ChooseSpell:
                        var checkpoint = new byte[2]; BinaryPrimitives.WriteUInt16LittleEndian(checkpoint, (ushort)test); pauses.AppendData(checkpoint);
                        pauses.AppendData(data.AsSpan(0x4cfc, 18)); pauses.AppendData(data.AsSpan(0x63a, 432)); pauses.AppendData(data.AsSpan(0x81c, 20)); pauses.AppendData(data.AsSpan(0x4eb2, 4));
                        int choice = request.Choices![(test + request.Value) % request.Choices.Length]; events.Add((4, (ushort)choice)); selections++; return choice;
                    case ExperienceCall.LearnMessage: events.Add((2, 0x2a)); events.Add((6, request.Value)); events.Add((3, 1)); break;
                    case ExperienceCall.RefreshMenu: events.Add((5, 0)); break;
                    default: throw new InvalidDataException("Unexpected progression request.");
                }
                return 0;
            }
            ExperienceRules.Award(data, (uint)(30 + test % 2000), Callback);
            digest.AppendData(data.AsSpan(0x4cfc, 18)); digest.AppendData(data.AsSpan(0x63a, 432)); digest.AppendData(data.AsSpan(0x81c, 20)); digest.AppendData(data.AsSpan(0x4eb2, 4));
            var bytes = new byte[3]; BinaryPrimitives.WriteUInt16LittleEndian(bytes, (ushort)events.Count); digest.AppendData(bytes.AsSpan(0, 2));
            foreach (var e in events) { bytes[0] = e.Kind; BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(1), e.Value); digest.AppendData(bytes); }
        }
        string actual = Convert.ToHexStringLower(digest.GetHashAndReset());
        if (actual != "e2388c7fbdccde498eddc92d57d28cd378d643fb000b18d45b06a228e52034ed" || gains != 1558 || selections != 1331)
            throw new InvalidDataException($"Complete experience flow differs from native1320/1398/3914: {actual}; levels {gains}; choices {selections}.");
        string pauseDigest = Convert.ToHexStringLower(pauses.GetHashAndReset());
        if (pauseDigest != "acd49348472eceb5150bb449c114230c7a287d20a66241dc4c8361b28e51422a") throw new InvalidDataException($"Pending spell-choice state differs from native dialog boundary: {pauseDigest}.");
        var pendingData = new byte[65536]; original.CopyTo(pendingData, 0x63a);
        for (int i = 0; i < 10; i++) BinaryPrimitives.WriteInt16LittleEndian(pendingData.AsSpan(0x81c + i * 2), -1);
        BinaryPrimitives.WriteUInt16LittleEndian(pendingData.AsSpan(0x4d04), 1); BinaryPrimitives.WriteUInt16LittleEndian(pendingData.AsSpan(0x4c60), 1);
        var notifications = new List<ExperienceRequest>(); var progress = new ExperienceProgress(pendingData, 20, notifications.Add);
        if (progress.IsComplete || progress.Level != 2 || progress.Choices.Count != 6 || BinaryPrimitives.ReadUInt32LittleEndian(pendingData.AsSpan(0x4d0a)) != 0)
            throw new InvalidDataException("Experience did not pause before learning/best-experience finalization.");
        byte[] beforeInvalid = pendingData.ToArray(); int notificationCount = notifications.Count; bool rejected = false;
        try { progress.Choose(36); } catch (ArgumentOutOfRangeException) { rejected = true; }
        if (!rejected || !pendingData.SequenceEqual(beforeInvalid) || notifications.Count != notificationCount) throw new InvalidDataException("Invalid pending choice mutated progression state.");
        progress.Choose(progress.Choices[0]);
        if (!progress.IsComplete || progress.Choices.Count != 0 || BinaryPrimitives.ReadUInt32LittleEndian(pendingData.AsSpan(0x4d0a)) != 20)
            throw new InvalidDataException("Experience did not finish after the valid choice.");
        byte[] complete = pendingData.ToArray(); notificationCount = notifications.Count; rejected = false;
        try { progress.Choose(0); } catch (InvalidOperationException) { rejected = true; }
        if (!rejected || !pendingData.SequenceEqual(complete) || notifications.Count != notificationCount) throw new InvalidDataException("Repeated spell choice reapplied progression.");
        Console.WriteLine("PASS resumable experience: all1,331 native dialog checkpoints match; invalid/repeated submissions preserve data, RNG and notifications.");
        Console.WriteLine("PASS complete experience flow: 1,024 native awards match1,558 level gains,1,331 scripted spell selections, all stats/spells/shortcuts/RNG and callback order.");
    }
}
