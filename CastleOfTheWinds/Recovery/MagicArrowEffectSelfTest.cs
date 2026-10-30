using System.Text.Json;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class MagicArrowEffectSelfTest
{
    public static void Run(NeImage[] games)
    {
        RunFixture(games, "magic-arrow-effect-episode-1.json.gz", 192, "Magic Arrow effect");
        RunFixture(games, "magic-arrow-population-episode-1.json.gz", 27, "Magic Arrow generated population");
        RunFixture(games, "magic-arrow-species-episode-1.json.gz", 102, "Magic Arrow all-template target and kill cases");
        RunFixture(games, "fire-bolt-effect-episode-1.json.gz", 192, "Fire Bolt effect", 3);
        RunFixture(games, "fire-bolt-species-episode-1.json.gz", 102, "Fire Bolt all-template target and kill cases", 3);
        RunFixture(games, "lightning-bolt-effect-episode-1.json.gz", 192, "Lightning Bolt effect", 2);
        RunFixture(games, "lightning-bolt-species-episode-1.json.gz", 102, "Lightning Bolt all-template target and kill cases", 2);
        RunFixture(games, "cold-ball-effect-episode-1.json.gz", 134, "Cold Ball area, player splash and all-template cases", 4);
    }

    static void RunFixture(NeImage[] games, string filename, int expectedCount, string label, int projectileKind = 0)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra", filename));
        byte[] fixtureBytes = File.ReadAllBytes(path);
        if (label is "Magic Arrow all-template target and kill cases" or "Fire Bolt all-template target and kill cases" or "Lightning Bolt all-template target and kill cases" or "Cold Ball area, player splash and all-template cases")
        {
            string expectedHash = projectileKind switch
            {
                4 => "dcd7f49d09df91ed7435fb675773ecd8bd588d0af9d614755bf681b6b913a6cb",
                2 => "14e70e570ae8fb2d242d9133eec33bae33d9cd39e48868800d3f339c3bf4cecf",
                3 => "b53731725c57602353bd931ca66f0163fe029013f1d8e0f5f28e3591d9b8f720",
                _ => "4bed069c0f32df1ce38756bfe6134cc2851b2d52f6eee75a50a8e15f46407c21"
            };
            if (Convert.ToHexStringLower(SHA256.HashData(fixtureBytes)) != expectedHash)
                throw new InvalidDataException($"{label} fixture bytes changed.");
        }
        using var file = new MemoryStream(fixtureBytes); using var input = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(input);
        if (oracle.RootElement.GetProperty("sourceSha256").GetString() != games[0].Sha256)
            throw new InvalidDataException($"{label} native fixture belongs to another executable.");
        if ((label is "Magic Arrow all-template target and kill cases" or "Fire Bolt all-template target and kill cases" or "Lightning Bolt all-template target and kill cases") &&
            !oracle.RootElement.GetProperty("species").EnumerateArray().Select(value => value.GetByte())
                .SequenceEqual(EntityDataRecovery.ReadTemplates(games[0]).Keys.Order()))
                throw new InvalidDataException($"{label} fixture does not cover every recovered creature template.");
        if (projectileKind == 4 && !oracle.RootElement.GetProperty("primarySpecies").EnumerateArray().Select(value => value.GetByte())
            .SequenceEqual(EntityDataRecovery.ReadTemplates(games[0]).Keys.Order()))
            throw new InvalidDataException("Cold Ball fixture does not cover every recovered creature template.");
        JsonElement[] traces = oracle.RootElement.GetProperty("traces").EnumerateArray().ToArray();
        if (projectileKind == 4) traces = traces.Concat(oracle.RootElement.GetProperty("primaryTraces").EnumerateArray()).ToArray();
        int count = 0;
        foreach (var trace in traces)
        {
            var before = trace.GetProperty("before"); byte[] data = Convert.FromHexString(before.GetProperty("data").GetString()!);
            var records = before.GetProperty("records").EnumerateObject().ToDictionary(pair => ushort.Parse(pair.Name), pair => Convert.FromHexString(pair.Value.GetString()!));
            var objects = new Dictionary<byte, byte[]>(); var handles = new Dictionary<byte, ushort>();
            for (int index = 1; index < 256; index++)
            {
                ushort handle = ItemStore.Word(data, 0x4960 + index * 2);
                if (handle != 0) { objects.Add((byte)index, records[handle]); handles.Add((byte)index, handle); records.Remove(handle); }
            }
            var player = new RecoveredStartingPlayer(data, ItemStore.Word(data, 0x4dea), records, []);
            var world = new RecoveredOpeningGame(player, (short)ItemStore.Word(data, 0x482), (short)ItemStore.Word(data, 0x480), objects);
            var items = new ItemStore(world, games[0]); var levels = new LevelWorld(world, items, games[0], handles);
            var target = trace.GetProperty("target");
            if ((label is "Magic Arrow generated population" or "Magic Arrow all-template target and kill cases" or "Fire Bolt all-template target and kill cases" or "Lightning Bolt all-template target and kill cases") && count == 0)
            {
                byte[] actor = items.Record(trace.GetProperty("actor").GetUInt16()), originalActor = actor.ToArray();
                actor[1] = 0xff;
                byte[] beforeRefusal = data.ToArray();
                var recordsBeforeRefusal = items.Records.Concat(levels.ObjectHandles.Select(pair =>
                    new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key])))
                    .ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
                bool refused = false;
                try { Apply(new(target[0].GetInt16(), target[1].GetInt16())); }
                catch (NotSupportedException error) when (error.Message.Contains("no recovered creature template", StringComparison.Ordinal)) { refused = true; }
                var recordsAfterRefusal = items.Records.Concat(levels.ObjectHandles.Select(pair =>
                    new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key])))
                    .ToDictionary(pair => pair.Key, pair => pair.Value);
                if (!refused || !data.SequenceEqual(beforeRefusal) || levels.Messages.Count != 0 ||
                    recordsBeforeRefusal.Count != recordsAfterRefusal.Count || recordsBeforeRefusal.Any(pair =>
                        !recordsAfterRefusal.TryGetValue(pair.Key, out byte[]? raw) || !raw.SequenceEqual(pair.Value)))
                    throw new InvalidDataException($"{label} accepted or mutated a species without a recovered template.");
                originalActor.CopyTo(actor, 0);
            }
            Apply(new(target[0].GetInt16(), target[1].GetInt16()));
            Check(trace.GetProperty("after"), "completed"); Texts("texts"); count++;

            void Texts(string key)
            {
                string[] expected = trace.GetProperty(key).EnumerateArray().Select(text => text.GetString()!).ToArray();
                if (!levels.Messages.SequenceEqual(expected))
                    throw new InvalidDataException($"Magic Arrow case{count} {key} message order differs: [{string.Join(" | ", levels.Messages)}] / [{string.Join(" | ", expected)}].");
            }
            void Apply(MapPosition point)
            {
                if (projectileKind == 3) levels.ApplyFireBolt(point);
                else if (projectileKind == 2) levels.ApplyLightningBolt(point);
                else if (projectileKind == 4) levels.ApplyColdBall(point);
                else levels.ApplyMagicArrow(point);
            }
            void Check(JsonElement state, string stage)
            {
                byte[] expected = Convert.FromHexString(state.GetProperty("data").GetString()!);
                foreach (var (offset, length) in new (int, int)[] { (0x98, 2), (0x3d84, 2), (0x4be8, 2), (0x4dde, 2), (0x3cf6, 2), (0x32a, 10), (0x830, 2), (0xce2, 0x3000), (0x4960, 512), (0x3cfa, 4), (0x4c52, 7), (0x4ce6, 0xf8), (0x4d04, 8), (0x4e1e, 10), (0x4eac, 2), (0x4eb2, 10) })
                {
                    int mismatch = data.AsSpan(offset, length).SequenceEqual(expected.AsSpan(offset, length)) ? -1 : Enumerable.Range(offset, length).First(i => data[i] != expected[i]);
                    if (mismatch >= 0)
                    {
                        string detail = projectileKind == 4
                            ? $" messages=[{string.Join(" | ", levels.Messages)}] actorPresent={(trace.TryGetProperty("actor", out var actorValue) && items.Records.TryGetValue(actorValue.GetUInt16(), out var actorRecord))}" : "";
                        throw new InvalidDataException($"{label} case{count} {stage} state{mismatch:x} is {data[mismatch]:x2}, native {expected[mismatch]:x2}.{detail}");
                    }
                }
                var actual = items.Records.Concat(levels.ObjectHandles.Select(pair => new KeyValuePair<ushort, byte[]>(pair.Value, levels.World.MapObjects[pair.Key]))).ToDictionary(pair => pair.Key, pair => pair.Value);
                if (levels.FreeObjectHandle != 0) actual.Add(levels.FreeObjectHandle, new byte[8]);
                if (actual.Count != state.GetProperty("records").EnumerateObject().Count()) throw new InvalidDataException("Magic Arrow heap count differs from native.");
                foreach (var pair in state.GetProperty("records").EnumerateObject())
                    if (!actual.TryGetValue(ushort.Parse(pair.Name), out var raw) || !raw.SequenceEqual(Convert.FromHexString(pair.Value.GetString()!))) throw new InvalidDataException($"{label} case{count} {stage} heap record{pair.Name} differs from native.");
            }
        }
        if (count != expectedCount) throw new InvalidDataException($"{label} native cases missing.");
        Console.WriteLine(label switch
        {
            "Magic Arrow generated population" => $"PASS {label}: {count} native level3-5 creature targets, one linked-group hit, exact state/RNG and full heap.",
            "Cold Ball area, player splash and all-template cases" => $"PASS {label}: {count} native primary/neighbor/player-cell effects, all eight directions, damage/death/resistance state and full heap.",
            "Magic Arrow all-template target and kill cases" or "Fire Bolt all-template target and kill cases" or "Lightning Bolt all-template target and kill cases" => $"PASS {label}: {count} native casts across all Episode I creature templates at1000 HP and1 HP, exact state/map/heap and messages.",
            _ => $"PASS {label}: {count} native clipping/accuracy/hostility, damage/kill/loot/experience, exact RNG and full heap."
        });
    }
}
