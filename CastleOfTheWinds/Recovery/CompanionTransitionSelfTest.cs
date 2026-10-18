using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class CompanionTransitionSelfTest
{
    public static void Run(NeImage[] games)
    {
        var source = games[0].Data(games[0].Segments[10]);
        Require(Convert.ToHexStringLower(SHA256.HashData(source.AsSpan(0x494, 0x200))) == "172b9d0e73707f268aff580c6e5936abfdd444c1ea62172067ebac863f91b6ad", "Level loader source changed.");
        uint seed = 0x12345678;
        int Rand(int n) { seed = unchecked(seed * 1664525 + 1013904223); return (int)((seed >> 8) % n); }
        (int Offset, int Length)[] ranges = [(0x90, 8), (0x480, 8), (0xce2, 0x3000), (0x3d86, 0x318), (0x4962, 0x1fe), (0x4eb0, 8)];
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        byte[] output = new byte[9];
        for (int test = 0; test < 4096; test++)
        {
            byte[] data = new byte[65536]; Array.Fill(data, (byte)test); source.AsSpan(0x63, 0x318).CopyTo(data.AsSpan(0x3d86));
            int active = Rand(2), disk = Rand(2); ushort level = (ushort)(3 + Rand(19)), entry = (ushort)Rand(6);
            uint[] values = [0, 1, 2, 65535, 65536, uint.MaxValue];
            uint[] results = [(uint)Rand(2), values[Rand(6)], values[Rand(6)]];
            ushort companion = test % 3 == 0 ? (ushort)0 : (ushort)(0x6000 + Rand(4096) * 2);
            data[0x4eb6] = (byte)active; BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4c6e), (ushort)disk);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x486), BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x3d86 + level * 36)) == 2 ? (ushort)0 : (ushort)(test % 3));
            var events = new List<LevelTransitionRequest>();
            LevelTransitionRules.Enter(data, level, entry, request =>
            {
                events.Add(request);
                if (request.Kind == LevelTransitionCall.EnterStory)
                    for (int i = 0; i < 6; i++)
                    {
                        data[0x3d86 + request.A * 36 + 12 + i * 4] = 199;
                        data[0x3d86 + request.A * 36 + 13 + i * 4] = 198;
                    }
                if (request.Kind == LevelTransitionCall.Construct)
                    for (int i = 0; i < 6; i++)
                    {
                        int metadata = 0x3d86 + request.A * 36;
                        data[metadata + 12 + i * 4] = (byte)((test * 7 + i) % data[metadata + 10]);
                        data[metadata + 13 + i * 4] = (byte)((test * 11 + i) % data[metadata + 11]);
                    }
                return request.Kind switch { LevelTransitionCall.SaveMemory => results[0], LevelTransitionCall.LoadMemory => results[1], LevelTransitionCall.LoadDisk => results[2], _ => 0 };
            }, companion);
            foreach (var range in ranges) hash.AppendData(data.AsSpan(range.Offset, range.Length));
            output[0] = (byte)events.Count; hash.AppendData(output.AsSpan(0, 1));
            foreach (var request in events)
            {
                output[0] = (byte)request.Kind; BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(1), request.A);
                BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(3), request.B); BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(5), request.Value);
                hash.AppendData(output);
            }
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "98d53bfb064f776c3958b0b9446483c2c376a62bf85c8c79ab8a224310963aa5", "Level transition boundaries differ from native execution.");
        byte[] guarded = new byte[65536]; source.AsSpan(0x63, 0x318).CopyTo(guarded.AsSpan(0x3d86));
        BinaryPrimitives.WriteUInt16LittleEndian(guarded.AsSpan(0x486), 1);
        byte[] before = guarded.ToArray(); int calls = 0; bool rejected = false;
        try { LevelTransitionRules.Enter(guarded, 3, 0, _ => { calls++; return 0; }); } catch (NotSupportedException) { rejected = true; }
        Require(rejected && calls == 0 && guarded.SequenceEqual(before), "Unsupported regeneration changed loader state.");
        Console.WriteLine("PASS accompanying-actor loader ordering: 4,096 native level3..21 transitions match post-story placement before refresh, original entry coordinates despite changed story metadata, memory/disk/fresh paths and saved clocks.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
