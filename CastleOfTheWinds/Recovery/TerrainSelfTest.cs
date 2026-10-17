using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class TerrainSelfTest
{
    public static void Run(NeImage[] games)
    {
        // Original predicate plus both original helper routines, with memory-only far-call fixups.
        // See analysis/check_terrain.py and evidence/ghidra/terrain-oracle-episode-*.json.
        string[] predicateHashes = ["2b9d3c03ec6b273c7eb6c9d31ef25cac485671f9e218db2f40adffd1c8da7697", "f050b9dbca1e5bff5a3dd5adfc6d387a6252a89f84fcdf85303a0f071f0398f8"];
        string[][] helperHashes = [
            ["ee66bf9ce759e6f581ba248c4dac4ceb3af2128c60cfa1ac8b37c813dfae47c1", "7c118fd6287ca2bc51657aad0af4c308001017f0764c0c0a8466fec29fd82c81"],
            ["c064c147e246d8403caacb1033e92cf15338def62b93eafd9a8ec027bbb8d33d", "3de8858e019ea63699d6069e645f45e08af58b9cd91aa57e83ae20d326678edb"]
        ];
        string[] flagHashes = ["8ef0adb9301024b345033ffb01ba83bf617ba5ebbd37a9a2fd25ff2beb55322e", "b5f04fb835eb2a30a3ba204b80262258192d3f95c2bd3fb233a097469256ebc0"];
        string[] resultHashes = ["4d4a67d3a22a2817e0d319d8876ce014676ff27372ff373a730e2f052eb28b75", "7b520251e38ab9980bf4ef4c02f3b1dd2123816e730969fb417fa279b982d255"];
        Span<byte> encoded = stackalloc byte[1];
        byte[] objectIndices = [0, 1, 255];
        for (int episode = 0; episode < 2; episode++)
        {
            byte[] predicate = games[episode].Data(games[episode].Segments[episode == 0 ? 8 : 5]);
            byte[] helpers = games[episode].Data(games[episode].Segments[episode == 0 ? 20 : 17]);
            int definitionTable = episode == 0 ? 0x10e : 0xf6;
            int maximumType = episode == 0 ? 118 : 128;
            Require(Hash(predicate.AsSpan(episode == 0 ? 0x7ef : 0x813, 49)) == predicateHashes[episode], "Terrain predicate source changed.");
            Require(Hash(helpers.AsSpan(episode == 0 ? 0x21ce : 0x224e, 65)) == helperHashes[episode][0], "Terrain appearance helper changed.");
            Require(Hash(helpers.AsSpan(episode == 0 ? 0x228a : 0x230a, 41)) == helperHashes[episode][1], "Terrain flag helper changed.");
            byte[] flags = Enumerable.Range(0, maximumType + 1).Select(type => helpers[definitionTable + type * 4]).ToArray();
            Require(Hash(flags) == flagHashes[episode], "Original terrain definition flags changed.");
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            int count = 0;
            for (int type = 0; type <= maximumType; type++)
            for (int dynamic = 0; dynamic < 256; dynamic++)
            foreach (byte objectIndex in objectIndices)
            {
                encoded[0] = TerrainRules.CanEnter(episode + 1, (byte)type, flags[type], (byte)dynamic, objectIndex) ? (byte)1 : (byte)0;
                hash.AppendData(encoded);
                count++;
            }
            Require(Convert.ToHexStringLower(hash.GetHashAndReset()) == resultHashes[episode], "Terrain entry differs from original x86.");
            Console.WriteLine($"PASS recovered terrain entry, episode {episode + 1}: {count:N0} cases match original predicate/helper execution.");
        }
        foreach (int invalid in new[] { 0, 3 })
        {
            try { TerrainRules.CanEnter(invalid, 0, 0, 0, 0); }
            catch (ArgumentOutOfRangeException) { continue; }
            throw new InvalidOperationException("Unknown episode was accepted.");
        }
    }
    static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
