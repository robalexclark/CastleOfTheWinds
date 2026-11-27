using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class OpeningManaRestSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/episode-1-mana-rest-oracle.json.gz"));
        if (Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))) != "f1d8c1e8f5e8478f2f7982a8ac38ef8258e81e5329e9ef04745de00fae7ced97")
            throw new InvalidDataException("Episode I mana-rest fixture bytes changed.");
        using var file = File.OpenRead(path); using var gzip = new GZipStream(file, CompressionMode.Decompress); using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (root.GetProperty("sourceSha256").GetString() != games[0].Sha256 || root.GetProperty("instructionSlices").GetArrayLength() != 4)
            throw new InvalidDataException("Episode I mana-rest oracle source or instruction coverage changed.");
        foreach (JsonElement slice in root.GetProperty("instructionSlices").EnumerateArray())
        {
            int segment = slice.GetProperty("segment").GetInt32() - 1, offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            if (Convert.ToHexStringLower(SHA256.HashData(games[0].Data(games[0].Segments[segment]).AsSpan(offset, length))) != slice.GetProperty("sha256").GetString())
                throw new InvalidDataException("Episode I mana-rest native instruction slice changed.");
        }
        foreach (JsonElement trace in root.GetProperty("traces").EnumerateArray())
        {
            byte[] before = Convert.FromHexString(trace.GetProperty("before").GetString()!);
            byte[] after = Convert.FromHexString(trace.GetProperty("after").GetString()!);
            int manaBefore = ItemStore.Word(before, 0x4d00), maximumMana = ItemStore.Word(before, 0x4d02);
            int steps = 60 * ((maximumMana - manaBefore + 1) / 2);
            if (trace.GetProperty("updates").GetInt32() != steps || trace.GetProperty("messageProbes").GetArrayLength() != steps * 2)
                throw new InvalidDataException("Episode I native mana-rest loop count changed.");
            int probeIndex = 0;
            foreach (JsonElement probe in trace.GetProperty("messageProbes").EnumerateArray())
            {
                ushort[] words = new ushort[7]; byte[] stack = Convert.FromHexString(probe.GetString()!);
                for (int i = 0; i < words.Length; i++) words[i] = BinaryPrimitives.ReadUInt16LittleEndian(stack.AsSpan(i * 2));
                ushort[] filter = probeIndex++ % 2 == 0 ? [0, 0x100, 0x100, 0] : [0, 0x209, 0x201, 0];
                if (!words.AsSpan(0, 4).SequenceEqual(filter) || words[5] != 0xd000 || words[6] != 4)
                    throw new InvalidDataException("Episode I native mana-rest message filters changed.");
            }
            var session = new OpeningGameSession(games[0], [45, 45, 45, 45]);
            if (ItemStore.Word(session.Data, 0x4eba) != 0) throw new InvalidDataException("Episode I mana-rest native fixture requires an empty creature list.");
            BinaryPrimitives.WriteUInt16LittleEndian(session.Data[0x4d00..], ItemStore.Word(before, 0x4d00));
            BinaryPrimitives.WriteUInt16LittleEndian(session.Data[0x4d02..], ItemStore.Word(before, 0x4d02));
            session.Data[0x4eb7] = before[0x4eb7];
            BinaryPrimitives.WriteUInt32LittleEndian(session.Data[0x3cfa..], ItemStore.Read32(before, 0x3cfa));
            before.AsSpan(0x4c52, 7).CopyTo(session.Data[0x4c52..]);
            byte[] managedBefore = session.Data.ToArray();
            var heapBefore = session.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
            var result = session.MovePlayerInput(80);
            byte[] managedAfter = session.Data.ToArray();
            for (int offset = 0; offset < 0x6000; offset++)
            {
                if (before[offset] != after[offset])
                {
                    if (managedBefore[offset] != before[offset] || managedAfter[offset] != after[offset])
                        throw new InvalidDataException($"Episode I rest-for-mana case {trace.GetProperty("name").GetString()} differs at {offset:x}: managed {managedBefore[offset]:x2}->{managedAfter[offset]:x2}, native {before[offset]:x2}->{after[offset]:x2}.");
                }
                else if (managedAfter[offset] != managedBefore[offset])
                    throw new InvalidDataException($"Episode I rest-for-mana changed unchanged native byte {offset:x}.");
            }
            if (result.Message.Length != 0) throw new InvalidDataException("Episode I rest-for-mana unexpectedly emitted a message.");
            if (heapBefore.Count != session.ItemRecords.Count || heapBefore.Any(pair => !session.ItemRecords.TryGetValue(pair.Key, out byte[]? record) || !pair.Value.AsSpan().SequenceEqual(record)))
                throw new InvalidDataException("Episode I rest-for-mana changed an unrelated heap record.");
            var nativeHeapBefore = trace.GetProperty("recordsBefore"); var nativeHeapAfter = trace.GetProperty("records");
            if (nativeHeapBefore.EnumerateObject().Count() != nativeHeapAfter.EnumerateObject().Count() ||
                nativeHeapBefore.EnumerateObject().Any(pair => nativeHeapAfter.GetProperty(pair.Name).GetString() != pair.Value.GetString()))
                throw new InvalidDataException("Episode I native rest-for-mana modified its logical heap.");
        }
        var interruptSession = new OpeningGameSession(games[0], [45, 45, 45, 45]);
        ItemStore.Put(interruptSession.Data, 0x4d00, 0); ItemStore.Put(interruptSession.Data, 0x4d02, 32767);
        Guid restId = Guid.NewGuid();
        if (interruptSession.InterruptRest(restId)) throw new InvalidDataException("An idle session accepted a rest interruption.");
        var rest = Task.Run(() => interruptSession.MoveWithInterruptibleRest(80, restId));
        if (!SpinWait.SpinUntil(() =>
            {
                if (interruptSession.InterruptRest(Guid.NewGuid())) throw new InvalidDataException("Another request interrupted active rest.");
                return interruptSession.InterruptRest(restId);
            }, TimeSpan.FromSeconds(5)))
            throw new InvalidDataException("Active rest did not accept its interruption.");
        var stopped = rest.GetAwaiter().GetResult();
        if (!stopped.Message.Contains("You are interrupted!") || stopped.Mana >= stopped.MaximumMana || interruptSession.InterruptRest(restId))
            throw new InvalidDataException("Interrupted rest did not finish or left its request active.");
        if (interruptSession.InterruptRest(Guid.NewGuid())) throw new InvalidDataException("A stale rest interrupted a later request.");
        Console.WriteLine("PASS Episode I rest for mana: native 0→5, already-full and 4→5 sessions match data, clock and heap; active rest interruption is scoped to its request.");
    }
}
