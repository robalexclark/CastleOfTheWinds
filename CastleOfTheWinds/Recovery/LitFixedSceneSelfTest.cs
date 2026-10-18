using System.Text.Json;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class LitFixedSceneSelfTest
{
    public static void Run(NeImage[] games)
    {
        string folder = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/lit-fixed-scenes"));
        using var oracle = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "states.json"))); int count = 0, operations = 0;
        byte[] code = games[0].Data(games[0].Segments[20]);
        byte[] markers = Enumerable.Range(0, 256).Select(i => code[0x10d + i * 4]).ToArray(), definitions = Enumerable.Range(0, 256).Select(i => code[0x10e + i * 4]).ToArray();
        foreach (var trace in oracle.RootElement.GetProperty("traces").EnumerateArray())
        {
            byte[] data = Convert.FromHexString(trace.GetProperty("after").GetString()!);
            short height = (short)Word(0x480), width = (short)Word(0x482);
            byte[] before = Convert.FromHexString(trace.GetProperty("before").GetString()!); var target = trace.GetProperty("target");
            LightSpellRules.Apply(before.AsSpan(0xce2, height * 192), width, height, new(before[0x4d1d], before[0x4d1c]), new(target[0].GetInt16(), target[1].GetInt16()), markers, definitions);
            if (!before.AsSpan(0xce2, height * 192).SequenceEqual(data.AsSpan(0xce2, height * 192))) throw new InvalidDataException("Actual fixed-world Light effect differs from native.");
            var objects = new Dictionary<byte, byte[]>();
            for (int index = 1; index < 256; index++)
            {
                ushort handle = Word(0x4960 + index * 2);
                if (handle != 0) objects.Add((byte)index, data.AsSpan(Word(handle), 8).ToArray());
            }
            var world = new RecoveredOpeningGame(new(data, Word(0x4dea), new Dictionary<ushort, byte[]>(), []), width, height, objects);
            var frame = SceneGraphicsRecovery.ReadFixedWorld(games[0], world);
            using var draws = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, trace.GetProperty("draws").GetString()!)));
            var expected = draws.RootElement.GetProperty("operations").EnumerateArray().ToArray();
            if (expected.Length != frame.Operations.Count) throw new InvalidDataException($"Lit fixed scene{count} draw count differs from native.");
            for (int i = 0; i < expected.Length; i++)
            {
                var native = expected[i]; var actual = frame.Operations[i];
                if (actual != new SceneDraw(native[0].GetByte(), native[1].GetUInt16(), native[2].GetInt16(), native[3].GetInt16(), native[4].GetInt16(), native[5].GetInt16()))
                    throw new InvalidDataException($"Lit fixed scene{count} operation{i} differs from native.");
            }
            operations += expected.Length; count++;
            ushort Word(int offset) => System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(offset));
        }
        byte[] lit = File.ReadAllBytes(Path.Combine(folder, "area2.bin"));
        var terrainDraws = new List<SceneDraw>();
        for (short y = 0; y < 40; y++)
        for (short x = 0; x < 48; x++)
        {
            int offset = 0xce2 + (y * 64 + x) * 3;
            terrainDraws.AddRange(SceneGraphicsRecovery.ReadTerrainTile(games[0], new(lit[offset], lit[offset + 1], 0), 2)
                .Select(draw => draw with { X = (short)(draw.X + x * 32), Y = (short)(draw.Y + y * 32) }));
        }
        using var litOracle = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "area2.json")));
        var nativeDraws = litOracle.RootElement.GetProperty("operations").EnumerateArray().Select(draw =>
            new SceneDraw(draw[0].GetByte(), draw[1].GetUInt16(), draw[2].GetInt16(), draw[3].GetInt16(), draw[4].GetInt16(), draw[5].GetInt16())).ToArray();
        if (!terrainDraws.SequenceEqual(nativeDraws)) throw new InvalidDataException("Lit occupied-area terrain differs from native.");
        var litFrame = SceneGraphicsRecovery.Package(games[0], new(48, 40, default, [], [], []), terrainDraws, []);
        foreach (var brush in litFrame.Brushes.Where(brush => brush.BitmapResourceId is not null))
            if (!litFrame.Assets.Any(asset => asset.Kind == 1 && asset.ResourceId == brush.Id))
                throw new InvalidDataException("Pattern brush lacks its original asset.");
        Console.WriteLine($"PASS lit occupied-area terrain: {nativeDraws.Length} native draw operations and complete pattern assets.");
        if (count != 8) throw new InvalidDataException("Lit fixed scenes missing.");
        Console.WriteLine($"PASS lit fixed scenes: {count} actual town/farm Light maps and {operations} native terrain/icon/building draw operations.");
    }
}
