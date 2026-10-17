using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class StartingSpellSelfTest
{
    public static void Run(NeImage[] games)
    {
        var image = games[0]; var code = image.Data(image.Segments[21]);
        Require(Hash(code.AsSpan(0xf, 0xd8 - 0xf)) == "2e399523907688b77a8e257a7ced67f564e7339035f24a41de949170c0ce2e15", "Starting-spell source changed.");
        var initial = StartingSpellRecovery.ReadTable(image);
        Require(Hash(initial) == "bb91635bdf7714ebfa8fb2ae0fbd5eb0877708890aaf5e4ee9262649e7fe720e", "Initial spell table changed.");
        var choices = StartingSpellRecovery.ReadChoices(image);
        Require(choices.Select(c => c.NameId).SequenceEqual(new ushort[] { 512, 514, 675, 510, 513, 323 }) && choices.All(c => !string.IsNullOrWhiteSpace(c.Name)), "Starting-spell choices differ.");
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> output = stackalloc byte[6];
        for (int choice = 0; choice < 6; choice++)
        {
            var table = initial.ToArray(); var slots = StartingSpellRecovery.ReadLearnedSlots(image);
            var result = StartingSpellRules.Learn(table, slots, choice, 1);
            digest.AppendData(table);
            foreach (short slot in slots) { BinaryPrimitives.WriteInt16LittleEndian(output, slot); digest.AppendData(output[..2]); }
            BinaryPrimitives.WriteUInt16LittleEndian(output, result.RefreshMenu ? (ushort)1 : (ushort)0);
            BinaryPrimitives.WriteUInt16LittleEndian(output[2..], result.MessageFormat == 0x2a ? (ushort)1 : (ushort)0);
            BinaryPrimitives.WriteUInt16LittleEndian(output[4..], result.NameId); digest.AppendData(output);
        }
        Require(Convert.ToHexStringLower(digest.GetHashAndReset()) == "ea74e2601e8107bb54946977a07b5abea998180312c231c6b158a8f967d14512", "Starting-spell state differs from original execution.");
        for (int bad = 0; bad < 7; bad++)
        {
            var table = initial.ToArray(); var slots = StartingSpellRecovery.ReadLearnedSlots(image);
            int choice = bad == 0 ? -1 : bad == 1 ? 6 : 0; ushort level = bad == 2 ? (ushort)2 : (ushort)1;
            if (bad == 3) table[4] = 1;
            if (bad == 4) slots[9] = 2;
            if (bad == 5) table[2] = 2;
            if (bad == 6) table = table[..^1];
            var before = table.ToArray(); var beforeSlots = slots.ToArray(); bool rejected = false;
            try { StartingSpellRules.Learn(table, slots, choice, level); } catch (ArgumentException) { rejected = true; }
            Require(rejected && table.SequenceEqual(before) && slots.SequenceEqual(beforeSlots), "Invalid starting-spell state partially changed.");
        }
        Console.WriteLine("PASS episode-one starting spell: all six native learning choices match full table/list/request data; invalid inputs preserve state.");
    }
    static string Hash(ReadOnlySpan<byte> data) => Convert.ToHexStringLower(SHA256.HashData(data));
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
