using System.IO.Compression;
using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class OpeningClairvoyanceSelfTest
{
    public static void Run(NeImage[] games)
    {
        string fixture = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/clairvoyance-cast-episode-1.json.gz"));
        using var compressed = File.OpenRead(fixture); using var gzip = new GZipStream(compressed, CompressionMode.Decompress); using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != games[0].Sha256 || root.GetProperty("instructionSlices").GetArrayLength() != 11)
            throw new InvalidDataException("Episode I Clairvoyance oracle source or instruction coverage changed.");
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            byte[] pendingNative = Convert.FromHexString(trace.GetProperty("pending").GetProperty("data").GetString()!);
            if (ItemStore.Word(pendingNative, 0x98) != 6 || ItemStore.Word(pendingNative, 0x830) != 6 ||
                ItemStore.Word(pendingNative, 0x32a) != 0x29 || ItemStore.Word(pendingNative, 0x32e) != 0 ||
                ItemStore.Read32(pendingNative, 0x3cfa) != 12_345_978 || ItemStore.Word(pendingNative, 0x4d00) != 16)
                throw new InvalidDataException("Episode I native Clairvoyance target fixture changed.");
            if (!trace.GetProperty("canceled").GetBoolean())
            {
                byte[] beforeNative = Convert.FromHexString(trace.GetProperty("before").GetProperty("data").GetString()!);
                byte[] afterNative = Convert.FromHexString(trace.GetProperty("after").GetProperty("data").GetString()!);
                byte[] nativeMap = beforeNative.AsSpan(0xce2, 0x3000).ToArray();
                JsonElement point = trace.GetProperty("target");
                EpisodeTwoClairvoyanceRules.Reveal(nativeMap, 64, 64, new(point[0].GetInt16(), point[1].GetInt16()), games[0].Data(games[0].Segments[20]));
                if (!nativeMap.AsSpan().SequenceEqual(afterNative.AsSpan(0xce2, 0x3000)))
                    throw new InvalidDataException("Episode I Clairvoyance native map reveal differs.");
            }
        }
        var session = new OpeningGameSession(games[0], [45, 45, 45, 45], startingSpell: 2, randomSeed: 0x12345678);
        ItemStore.Put(session.Data, 0x4d00, 20);
        session.Data[0x63e + 6 * 12] = 4;
        ItemStore.Put(session.Data, 0x640 + 6 * 12, 300);
        var initial = session.Snapshot();
        if (!initial.Spells.Single(spell => spell.Index == 6).CanCast)
            throw new InvalidDataException("Learned Clairvoyance was hidden from the playable spell list.");
        var pending = session.CastSpell(6); var target = pending.Casting!;
        if (target is not { Phase: "target", SpellIndex: 6, Text: "Command Pending: Magic Spell..." } || pending.Clock != initial.Clock + 300 || pending.Mana != initial.Mana - 4 ||
            ItemStore.Word(session.Data, 0x98) != 6 || ItemStore.Word(session.Data, 0x830) != 6 || ItemStore.Word(session.Data, 0x32e) != 0)
            throw new InvalidDataException("Clairvoyance target entry differs from the native dispatcher state.");
        var canceled = session.CancelTarget(target.Id);
        if (canceled.Casting is not null || canceled.Clock != initial.Clock + 300 || canceled.Mana != initial.Mana - 4 || canceled.Message != "Command Aborted.")
            throw new InvalidDataException("Clairvoyance cancellation differs.");
        pending = session.CastSpell(6); target = pending.Casting!;
        var completed = session.TargetSpell(target.Id, initial.X, initial.Y);
        if (completed.Casting is not null || completed.Clock != initial.Clock + 600 || completed.Mana != initial.Mana - 8 ||
            completed.Message != "You feel clairvoyant!" || ItemStore.Word(session.Data, 0x98) != 0 ||
            ItemStore.Word(session.Data, 0x830) != 0xffff || ItemStore.Word(session.Data, 0x32a) != 0)
            throw new InvalidDataException("Clairvoyance target completion differs.");
        Console.WriteLine("PASS playable Clairvoyance session: native target state and deferred time/effect.");
    }
}
