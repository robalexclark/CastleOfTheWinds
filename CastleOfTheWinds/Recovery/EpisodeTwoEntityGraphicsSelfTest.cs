using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class EpisodeTwoEntityGraphicsSelfTest
{
    const string FixtureHash = "ecf40131cdc1f60556853a445ecc23dfdc04d97c04884b9587e81e9fcd7c2ba4";
    const string DrawFixtureHash = "121c9e52b473dc96826a1bd76fa599881fda704877d1e6042ef4c6213852de24";
    const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";

    public static void Run(NeImage image)
    {
        using Stream resource = typeof(EpisodeTwoEntityGraphicsSelfTest).Assembly
            .GetManifestResourceStream("CastleOfTheWinds.EpisodeTwoEntityVisibilityOracle.gz")
            ?? throw new InvalidDataException("C2 entity-visibility oracle is missing.");
        using MemoryStream compressed = new();
        resource.CopyTo(compressed);
        byte[] fixtureBytes = compressed.ToArray();
        if (image.Sha256 != SourceHash || Convert.ToHexStringLower(SHA256.HashData(fixtureBytes)) != FixtureHash)
            throw new InvalidDataException("C2 entity-visibility fixture identity changed.");
        compressed.Position = 0;
        using GZipStream gzip = new(compressed, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip);
        JsonElement root = fixture.RootElement;
        byte[] creatureDefinitions = image.Data(image.Segments[15]);
        byte[] terrainDefinitions = image.Data(image.Segments[17]);
        if (root.GetProperty("sourceSha256").GetString() != SourceHash ||
            root.GetProperty("terrainDefinitionsSha256").GetString() !=
                Convert.ToHexStringLower(SHA256.HashData(terrainDefinitions.AsSpan(0xf5, 256 * 4))) ||
            root.GetProperty("cases").GetArrayLength() != 1024)
            throw new InvalidDataException("C2 entity-visibility fixture source data or case count changed.");

        foreach (JsonProperty property in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement slice = property.Value;
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            if (offset < 0 || length < 0 || offset + length > code.Length ||
                Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) != slice.GetProperty("sha256").GetString())
                throw new InvalidDataException($"C2 visibility instruction slice {property.Name} changed.");
        }

        byte[] data = new byte[65536];
        int baseTerrain = root.GetProperty("baseTerrain").GetByte();
        foreach (JsonElement native in root.GetProperty("cases").EnumerateArray())
        {
            data.AsSpan(0x0cf2, 0x3000).Clear();
            for (int offset = 0x0cf2; offset < 0x0cf2 + 0x3000; offset += 3) data[offset] = (byte)baseTerrain;
            foreach (JsonElement wall in native.GetProperty("walls").EnumerateArray())
            {
                int offset = 0x0cf2 + (wall[1].GetInt32() * 64 + wall[0].GetInt32()) * 3;
                data[offset] = wall[2].GetByte();
            }
            int targetX = native.GetProperty("target")[0].GetInt32();
            int targetY = native.GetProperty("target")[1].GetInt32();
            int targetOffset = 0x0cf2 + (targetY * 64 + targetX) * 3;
            data[targetOffset + 1] = native.GetProperty("targetLit").GetBoolean() ? (byte)4 : (byte)0;
            data[0x4e23] = native.GetProperty("player")[0].GetByte();
            data[0x4e22] = native.GetProperty("player")[1].GetByte();
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4a48), native.GetProperty("reveal").GetBoolean() ? (ushort)1 : (ushort)0);
            JsonElement bounds = native.GetProperty("bounds");
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4cee), bounds[1].GetUInt16());
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x3d92), bounds[0].GetUInt16());
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x3d06), bounds[3].GetUInt16());
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x4ee4), bounds[2].GetUInt16());
            bool actual = EpisodeTwoEntityGraphicsRules.IsVisible(data, new((short)targetX, (short)targetY),
                native.GetProperty("species").GetByte(), creatureDefinitions, terrainDefinitions,
                native.GetProperty("mapMode").GetBoolean());
            if (actual != native.GetProperty("visible").GetBoolean())
                throw new InvalidDataException($"C2 native display visibility differs in case {native.GetProperty("target")}.");
        }
        Console.WriteLine("PASS C2 creature display visibility: all 1024 randomized native viewport, light, range and line-of-sight cases match.");
        CheckActorDrawGate(image);
    }

    static void CheckActorDrawGate(NeImage image)
    {
        using Stream resource = typeof(EpisodeTwoEntityGraphicsSelfTest).Assembly
            .GetManifestResourceStream("CastleOfTheWinds.EpisodeTwoEntityDrawOracle.gz")
            ?? throw new InvalidDataException("C2 actor-draw oracle is missing.");
        using MemoryStream compressed = new();
        resource.CopyTo(compressed);
        byte[] fixtureBytes = compressed.ToArray();
        if (Convert.ToHexStringLower(SHA256.HashData(fixtureBytes)) != DrawFixtureHash)
            throw new InvalidDataException("C2 actor-draw fixture identity changed.");
        compressed.Position = 0;
        using GZipStream gzip = new(compressed, CompressionMode.Decompress);
        using JsonDocument fixture = JsonDocument.Parse(gzip);
        JsonElement root = fixture.RootElement;
        byte[] definitions = image.Data(image.Segments[15]);
        if (root.GetProperty("sourceSha256").GetString() != SourceHash ||
            root.GetProperty("creatureDefinitionsSha256").GetString() !=
                Convert.ToHexStringLower(SHA256.HashData(definitions.AsSpan(0xc2, 256 * 0x12))) ||
            root.GetProperty("cases").GetArrayLength() != 2048 || root.GetProperty("speciesIcons").GetArrayLength() != 256)
            throw new InvalidDataException("C2 actor-draw fixture source data or case count changed.");
        foreach (JsonProperty property in root.GetProperty("instructionSlices").EnumerateObject())
        {
            JsonElement slice = property.Value;
            byte[] code = image.Data(image.Segments[slice.GetProperty("segmentIndex").GetInt32()]);
            int offset = slice.GetProperty("offset").GetInt32(), length = slice.GetProperty("length").GetInt32();
            if (offset < 0 || length < 0 || offset + length > code.Length ||
                Convert.ToHexStringLower(SHA256.HashData(code.AsSpan(offset, length))) != slice.GetProperty("sha256").GetString())
                throw new InvalidDataException($"C2 actor-draw instruction slice {property.Name} changed.");
        }
        byte[] data = new byte[65536], actor = new byte[38];
        foreach (JsonElement native in root.GetProperty("cases").EnumerateArray())
        {
            Array.Clear(actor);
            actor[1] = native.GetProperty("species").GetByte();
            actor[10] = native.GetProperty("flags").GetByte();
            actor[21] = native.GetProperty("heading").GetByte();
            actor[23] = native.GetProperty("actorX").GetByte();
            data[0x4e23] = native.GetProperty("playerX").GetByte();
            bool actual = EpisodeTwoEntityGraphicsRules.ShouldDraw(data, actor, definitions);
            if (actual != native.GetProperty("draw").GetBoolean())
                throw new InvalidDataException($"C2 native actor-draw decision differs for species {actor[1]}.");
        }
        foreach (JsonElement native in root.GetProperty("speciesIcons").EnumerateArray())
            if (EpisodeTwoEntityGraphicsRules.ReadIconResourceId(definitions, native.GetProperty("species").GetByte()) !=
                native.GetProperty("resourceId").GetUInt16())
                throw new InvalidDataException($"C2 native icon resource differs for species {native.GetProperty("species").GetByte()}.");
        foreach (JsonElement native in root.GetProperty("speciesIcons").EnumerateArray().Where(item => item.GetProperty("species").GetByte() <= 136))
        {
            ushort id = native.GetProperty("resourceId").GetUInt16();
            if (id != 0 && !image.Resources.Any(resource => resource.Name == id.ToString() && resource.Type is "icon" or "group-icon"))
                throw new InvalidDataException($"C2 species {native.GetProperty("species").GetByte()} refers to missing icon resource {id}.");
            if (id != 0)
            {
                int index = EpisodeTwoSceneGraphicsRecovery.IconResourceIndex(image, id);
                if (image.Resources[index].Type != "icon")
                    throw new InvalidDataException($"C2 species {native.GetProperty("species").GetByte()} icon group {id} did not resolve to an icon resource.");
            }
        }
        Console.WriteLine("PASS C2 actor graphics: 2048 native draw gates and all 256 species icon-table entries match; playable templates resolve to original icon resources.");
    }
}
