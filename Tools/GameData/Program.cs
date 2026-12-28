using CastleOfTheWinds.Recovery;
using System.Text.Json;

if (args.Length != 2) throw new ArgumentException("Expected the castwind folder and destination directory.");
Directory.CreateDirectory(args[1]);
for (int episode = 1; episode <= 2; episode++)
{
    string path = Path.Combine(args[0], $"castle{episode}", $"CASTLE{episode}.EXE");
    if (!NeImage.IsGameFile(path, episode)) throw new InvalidDataException($"Unsupported game file: {path}");
    var image = new NeImage(path);
    using var pack = new MemoryStream();
    using var writer = new BinaryWriter(pack);
    writer.Write("COTW1"u8);
    writer.Write(JsonSerializer.Serialize(new {
        image.FileName, image.Sha256, image.HeaderOffset, image.EntrySegment, image.EntryOffset,
        image.Imports, image.Exports, image.Entries, image.Segments, image.Resources
    }));
    // Preserve original offsets for tables referenced by the engine. No executable headers or loader.
    foreach (var segment in image.Segments)
    {
        writer.Write(image.Data(segment));
        writer.Write(image.Relocations(segment));
    }
    foreach (var resource in image.Resources) writer.Write(image.Data(resource));
    var data = pack.ToArray();
    var restored = new NeImage(data, "pack");
    if (JsonSerializer.Serialize(image.Manifest()) != JsonSerializer.Serialize(restored.Manifest()) ||
        image.Resources.Any(r => !image.Data(r).SequenceEqual(restored.Data(r))) ||
        image.Segments.Any(s => !image.Data(s).SequenceEqual(restored.Data(s)) ||
            !image.Relocations(s).SequenceEqual(restored.Relocations(s))))
        throw new InvalidDataException($"Data mismatch for episode {episode}.");
    Console.WriteLine($"Verified episode {episode}: {image.Resources.Count} resources and {image.Segments.Count} segments.");
    File.WriteAllBytes(Path.Combine(args[1], $"episode{episode}.cotw"), data);
}
