using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class LevelTransitionSelfTest
{
    public static void Run(NeImage[] games)
    {
        var source = games[0].Data(games[0].Segments[10]);
        Require(Convert.ToHexStringLower(SHA256.HashData(source.AsSpan(0x494, 0x200))) == "172b9d0e73707f268aff580c6e5936abfdd444c1ea62172067ebac863f91b6ad", "Level loader source changed.");
        uint seed = 0x12345678;
        int Rand(int n) { seed = unchecked(seed * 1664525 + 1013904223); return (int)((seed >> 8) % n); }
        (int Offset, int Length)[] ranges = [(0x90, 8), (0x480, 8), (0xce2, 0x3000), (0x3d86, 72), (0x4962, 0x1fe), (0x4eb0, 8)];
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        byte[] output = new byte[9];
        for (int test = 0; test < 1024; test++)
        {
            byte[] data = new byte[65536]; Array.Fill(data, (byte)test); source.AsSpan(0x63, 72).CopyTo(data.AsSpan(0x3d86));
            int active = Rand(2), disk = Rand(2); ushort level = (ushort)Rand(2), entry = (ushort)Rand(6);
            uint[] results = [(uint)Rand(2), (uint)Rand(3), (uint)Rand(3)];
            data[0x4eb6] = (byte)active; BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4c6e), (ushort)disk);
            var events = new List<LevelTransitionRequest>();
            LevelTransitionRules.Enter(data, level, entry, request =>
            {
                events.Add(request);
                return request.Kind switch { LevelTransitionCall.SaveMemory => results[0], LevelTransitionCall.LoadMemory => results[1], LevelTransitionCall.LoadDisk => results[2], _ => 0 };
            });
            foreach (var range in ranges) hash.AppendData(data.AsSpan(range.Offset, range.Length));
            output[0] = (byte)events.Count; hash.AppendData(output.AsSpan(0, 1));
            foreach (var request in events)
            {
                output[0] = (byte)request.Kind; BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(1), request.A);
                BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(3), request.B); BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(5), request.Value);
                hash.AppendData(output);
            }
        }
        Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == "f2ce095453a45ffb3c5c9f67d3494876363346a71968309cbea892f7f2b2a59b", "Level transition boundaries differ from native execution.");
        bool rejected = false;
        try { LevelTransitionRules.Enter(new byte[65536], 22, 0, _ => 0); } catch (ArgumentOutOfRangeException) { rejected = true; }
        Require(rejected, "Unsupported destination level accepted.");
        Console.WriteLine("PASS episode-one level0/1 loader: 1,024 native boundary-order and map-clear cases (storage/story bodies excluded).");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
