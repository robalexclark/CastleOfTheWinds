using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoCustomCreatureClockSelfTest
{
    const string FixtureHash = "76e64660e7fac308c3a12061d07376d18e77c5498b350d0657559d77876026c1";

    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-custom-species-clock-oracle.json.gz"));
        if (Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))) != FixtureHash)
            throw new InvalidDataException("C2 custom-species clock fixture bytes changed.");
        using var file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var oracle = JsonDocument.Parse(gzip);
        JsonElement root = oracle.RootElement;
        if (games[1].Sha256 != root.GetProperty("sourceSha256").GetString() ||
            root.GetProperty("resultSha256").GetString() != "54f599a6205531f36f00ac02af03d821087e7e31bea94b305ee4989ec8b8a50d")
            throw new InvalidDataException("C2 custom-species clock fixture targets a different executable or result.");
        foreach (JsonProperty property in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement slice = property.Value;
            byte[] code = games[1].Data(games[1].Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            if (Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) != slice.GetProperty("sha256").GetString())
                throw new InvalidDataException($"C2 custom-species {property.Name} instructions changed.");
        }

        string movementPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..",
            "CastleOfTheWinds/evidence/ghidra/episode-2-generated-level-movement-oracle.json.gz"));
        using var movementFile = File.OpenRead(movementPath);
        using var movementGzip = new GZipStream(movementFile, CompressionMode.Decompress);
        using var movement = JsonDocument.Parse(movementGzip);
        byte[] data = Convert.FromHexString(movement.RootElement.GetProperty("initial")
            .GetProperty("dataSegment").GetString()!);
        byte[] creatures = games[1].Data(games[1].Segments[15]);
        byte[] terrain = games[1].Data(games[1].Segments[17]);
        int count = 0;
        foreach (JsonElement trace in root.GetProperty("cases").EnumerateArray())
        {
            byte[] state = data.ToArray();
            byte[] actor = Convert.FromHexString(trace.GetProperty("inputActor").GetString()!);
            BinaryPrimitives.WriteUInt32LittleEndian(state.AsSpan(0x3d0a), trace.GetProperty("worldClock").GetUInt32());
            state[0x4e23] = trace.GetProperty("playerX").GetByte();
            state[0x4e22] = trace.GetProperty("playerY").GetByte();
            if (trace.GetProperty("opaqueCell").ValueKind != JsonValueKind.Null)
                state[0x0cf2 + trace.GetProperty("opaqueCell").GetInt32() * 3] = trace.GetProperty("opaqueTerrain").GetByte();
            uint random = trace.GetProperty("inputRandom").GetUInt32();
            byte species = trace.GetProperty("species").GetByte();
            bool visibleMessage = trace.GetProperty("name").GetString() == "visible-distance-two-one-time-message";
            bool ran = species == 136
                ? visibleMessage
                    ? EpisodeTwoCreatureMovementRules.IsSpecies136VisibleMessageTurn(state, actor, terrain)
                    : EpisodeTwoCreatureMovementRules.IsSpecies136ClockOnlyTurn(state, actor, terrain)
                : EpisodeTwoCreatureMovementRules.TryRunCustomClockOnlyTurn(state, actor, creatures, terrain, ref random);
            if (ran && species == 136)
            {
                if (visibleMessage) BinaryPrimitives.WriteUInt16LittleEndian(actor.AsSpan(30), 1);
                BinaryPrimitives.WriteUInt32LittleEndian(actor.AsSpan(14), trace.GetProperty("worldClock").GetUInt32());
            }
            if (!ran || !actor.AsSpan().SequenceEqual(Convert.FromHexString(trace.GetProperty("outputActor").GetString()!)) ||
                random != trace.GetProperty("outputRandom").GetUInt32())
                throw new InvalidDataException($"C2 species{species} clock case {trace.GetProperty("name").GetString()} differs from native.");
            JsonElement calls = trace.GetProperty("randomCalls");
            bool visibleWake = trace.GetProperty("name").GetString() is "visible-wake-not-due" or "sleep-bit9-visible-wake-not-due";
            int handler = species switch { 1 => 0x2206, 66 => 0x200e, 136 => 0x34b2, _ => throw new InvalidDataException("Unexpected C2 custom species.") };
            if (calls.GetArrayLength() != (visibleWake ? 1 : 0) ||
                calls.EnumerateArray().Any(call => call.GetProperty("bound").GetUInt16() != 2 ||
                    call.GetProperty("before").GetUInt32() != trace.GetProperty("inputRandom").GetUInt32()) ||
                !trace.GetProperty("enteredHandler").EnumerateArray().Select(entry => entry.GetInt32()).SequenceEqual([handler]))
                throw new InvalidDataException($"C2 species{species} clock fixture missed the native dispatcher or wake draw.");
            JsonElement boxes = trace.GetProperty("messageBoxArguments");
            if (boxes.GetArrayLength() != (visibleMessage ? 1 : 0) || visibleMessage &&
                !boxes[0].EnumerateArray().Select(value => value.GetUInt16()).SequenceEqual(new ushort[]
                    { 0, 0x3a6, 0x3a5, BinaryPrimitives.ReadUInt16LittleEndian(state.AsSpan(0x4fc6)) }))
                throw new InvalidDataException("C2 species136 MessageBox arguments differ from native text/title routing.");
            count++;
        }
        if (count != 8 || string.IsNullOrEmpty(OriginalTextRecovery.Read(games[1], 0x3a6)) ||
            string.IsNullOrEmpty(OriginalTextRecovery.Read(games[1], 0x3a5)))
            throw new InvalidDataException("C2 custom-species clock fixture cases or species136 text resources changed.");
        Console.WriteLine("PASS C2 custom-species clock: native dispatch confirms species1/66 wake gates and both species136 distance-two branches, including one-time MessageBox text/title IDs.");
    }
}
