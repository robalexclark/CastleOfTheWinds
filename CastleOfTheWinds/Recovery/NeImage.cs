using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace CastleOfTheWinds.Recovery;

public sealed record Resource(string Type, string Name, int Offset, int Length, ushort Flags, string Sha256);
public sealed record Segment(int Number, int Offset, int Length, ushort Flags, int MinimumAllocation, int? RelocationOffset);
public sealed record Export(string Name, int Ordinal);
public sealed record Entry(int Ordinal, int Segment, int Offset, byte Flags);
public sealed record MenuItem(ushort Flags, ushort? Command, string Text, List<MenuItem> Children);
public sealed record Literal(int Offset, string Text);
public sealed record DialogControl(ushort Id, string Text);
public sealed record DialogTemplate(string Title, List<DialogControl> Controls);

public sealed class NeImage
{
    readonly byte[] bytes;
    public string FileName { get; }
    public string Sha256 { get; }
    public int HeaderOffset { get; }
    public int EntrySegment { get; }
    public int EntryOffset { get; }
    public List<Resource> Resources { get; } = [];
    public List<Segment> Segments { get; } = [];
    public List<Export> Exports { get; } = [];
    public List<Entry> Entries { get; } = [];
    public List<string> Imports { get; } = [];

    static readonly Dictionary<int, string> Types = new()
    {
        [1] = "cursor", [2] = "bitmap", [3] = "icon", [4] = "menu", [5] = "dialog",
        [6] = "string", [7] = "font-directory", [8] = "font", [9] = "accelerator",
        [10] = "raw-data", [12] = "group-cursor", [14] = "group-icon",
        [16] = "version", [260] = "custom-260", [261] = "custom-261"
    };

    sealed record PackedIndex(string FileName, string Sha256, int HeaderOffset, int EntrySegment, int EntryOffset,
        string[] Imports, Export[] Exports, Entry[] Entries, Segment[] Segments, Resource[] Resources);

    static int PackedEpisode(string hash) => hash switch
    {
        "d68558a8682e2a655aae092442d8033ade7f0736fefbb5f326e7b7cc42977c5d" => 1,
        "493f7dba5ead2c7471c843c917d255f907303d147653770315ad47c32b9e5a93" => 2,
        _ => 0
    };

    public static string? PackPath(string directory, int episode)
    {
        string file = Path.Combine(directory, $"episode{episode}.cotw");
        return File.Exists(file) && IsGameFile(file, episode) ? file : null;
    }

    public static bool IsGameFile(string file, int episode)
    {
        try
        {
            if (!File.Exists(file) || episode is not (1 or 2)) return false;
            long size = new FileInfo(file).Length;
            bool packed = size == (episode == 1 ? 959641 : 1131454);
            if (!packed && size != (episode == 1 ? 833456 : 978784)) return false;
            string hash = Hash(File.ReadAllBytes(file));
            if (packed) return PackedEpisode(hash) == episode;
            return hash == (episode == 1
                ? "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0"
                : "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or OverflowException or ArgumentException) { return false; }
    }

    public NeImage(string path) : this(File.ReadAllBytes(path), Path.GetFileName(path)) { }

    public NeImage(byte[] source, string fileName)
    {
        if (source.AsSpan().StartsWith("COTW1"u8))
        {
            // Only parse the known extractor outputs. The index describes offsets into the original data layout.
            int episode = PackedEpisode(Hash(source));
            if (episode == 0) throw new InvalidDataException("Unrecognised game data pack.");
            using var reader = new BinaryReader(new MemoryStream(source) { Position = 5 });
            var index = System.Text.Json.JsonSerializer.Deserialize<PackedIndex>(reader.ReadString())!;
            FileName = index.FileName;
            Sha256 = index.Sha256;
            HeaderOffset = index.HeaderOffset;
            EntrySegment = index.EntrySegment;
            EntryOffset = index.EntryOffset;
            Imports.AddRange(index.Imports);
            Exports.AddRange(index.Exports);
            Entries.AddRange(index.Entries);
            Segments.AddRange(index.Segments);
            Resources.AddRange(index.Resources);
            bytes = new byte[episode == 1 ? 833456 : 978784];
            foreach (var segment in Segments)
            {
                reader.BaseStream.ReadExactly(bytes.AsSpan(segment.Offset, segment.Length));
                if (segment.RelocationOffset is not int offset) continue;
                reader.BaseStream.ReadExactly(bytes.AsSpan(offset, 2));
                reader.BaseStream.ReadExactly(bytes.AsSpan(offset + 2, U16(offset) * 8));
            }
            foreach (var resource in Resources)
                reader.BaseStream.ReadExactly(bytes.AsSpan(resource.Offset, resource.Length));
            return;
        }
        bytes = source.ToArray();
        FileName = fileName;
        Sha256 = Hash(bytes);
        if (U16(0) != 0x5a4d) throw new InvalidDataException("Missing MZ header.");
        HeaderOffset = checked((int)U32(60));
        int n = HeaderOffset;
        if (U16(n) != 0x454e) throw new InvalidDataException("Expected Windows NE executable.");
        Check(n, 64);
        EntryOffset = U16(n + 20);
        EntrySegment = U16(n + 22);
        int alignment = U16(n + 50);
        if (alignment > 16) throw new InvalidDataException("Unsupported segment alignment.");
        int segmentCount = U16(n + 28);
        int table = checked(n + U16(n + 34));
        for (int i = 0; i < segmentCount; i++)
        {
            int p = checked(table + i * 8);
            int sector = U16(p), offset = checked(sector << alignment);
            int length = U16(p + 2); if (length == 0) length = 65536;
            ushort flags = U16(p + 4);
            int allocation = U16(p + 6); if (allocation == 0) allocation = 65536;
            int? relocation = null;
            if (sector != 0)
            {
                Check(offset, length);
                if ((flags & 0x100) != 0)
                {
                    relocation = checked(offset + length);
                    Check(relocation.Value + 2, checked(U16(relocation.Value) * 8));
                }
            }
            Segments.Add(new(i + 1, offset, sector == 0 ? 0 : length, flags, allocation, relocation));
        }
        int r = checked(n + U16(n + 36));
        int resourceEnd = checked(n + U16(n + 38));
        Check(r, resourceEnd - r);
        int shift = U16(r);
        if (shift > 16) throw new InvalidDataException("Unsupported resource alignment.");
        int q = r + 2;
        while (true)
        {
            if (q + 2 > resourceEnd) throw new InvalidDataException("Unterminated resource table.");
            ushort type = U16(q);
            if (type == 0) break;
            int count = U16(q + 2);
            Check(q, checked(8 + count * 12));
            q += 8;
            if (q + count * 12 > resourceEnd) throw new InvalidDataException("Resource records exceed table.");
            string typeName = (type & 0x8000) != 0
                ? Types.GetValueOrDefault(type & 0x7fff, $"type-{type & 0x7fff}") : ResourceName(type, r, resourceEnd);
            for (int i = 0; i < count; i++, q += 12)
            {
                int offset = checked(U16(q) << shift), length = checked(U16(q + 2) << shift);
                Check(offset, length);
                ushort id = U16(q + 6);
                string name = (id & 0x8000) != 0 ? (id & 0x7fff).ToString() : ResourceName(id, r, resourceEnd);
                Resources.Add(new(typeName, name, offset, length, U16(q + 4), Hash(bytes.AsSpan(offset, length))));
            }
        }
        ReadNames(n + U16(n + 38), n + U16(n + 40));
        int nonresident = checked((int)U32(n + 44));
        int nonresidentSize = U16(n + 32);
        if (nonresidentSize > 0) ReadNames(nonresident, checked(nonresident + nonresidentSize));
        int importNames = n + U16(n + 42), moduleTable = n + U16(n + 40);
        for (int i = 0; i < U16(n + 30); i++) Imports.Add(Pascal(importNames + U16(moduleTable + i * 2)));
        ReadEntries(n + U16(n + 4), U16(n + 6));
    }

    void ReadEntries(int start, int length)
    {
        Check(start, length);
        int p = start, end = start + length, ordinal = 1;
        while (p < end)
        {
            int count = bytes[p++];
            if (count == 0) return;
            if (p >= end) throw new InvalidDataException("Truncated entry bundle.");
            int segment = bytes[p++];
            if (segment == 0) { ordinal += count; continue; }
            for (int i = 0; i < count; i++, ordinal++)
            {
                int size = segment == 255 ? 6 : 3;
                if (p + size > end) throw new InvalidDataException("Truncated entry.");
                byte flags = bytes[p];
                int actualSegment = segment == 255 ? bytes[p + 3] : segment;
                int offset = U16(p + (segment == 255 ? 4 : 1));
                if (actualSegment > Segments.Count) throw new InvalidDataException("Invalid entry segment.");
                Entries.Add(new(ordinal, actualSegment, offset, flags));
                p += size;
            }
        }
    }

    void ReadNames(int start, int end)
    {
        Check(start, end - start);
        int p = start;
        while (p < end && bytes[p] != 0)
        {
            int length = bytes[p++];
            if (p + length + 2 > end) throw new InvalidDataException("Truncated name table.");
            Exports.Add(new(Encoding.Latin1.GetString(bytes, p, length), U16(p + length)));
            p += length + 2;
        }
    }

    string ResourceName(int relative, int start, int end)
    {
        int p = checked(start + relative);
        if (p >= end || p < start || p + 1 + bytes[p] > end) throw new InvalidDataException("Invalid resource name.");
        return Pascal(p);
    }
    string Pascal(int p) { Check(p, 1); int length = bytes[p]; Check(p + 1, length); return Encoding.Latin1.GetString(bytes, p + 1, length); }
    public byte[] Data(Resource resource) { Check(resource.Offset, resource.Length); return bytes.AsSpan(resource.Offset, resource.Length).ToArray(); }
    public byte[] Data(Segment segment) { Check(segment.Offset, segment.Length); return bytes.AsSpan(segment.Offset, segment.Length).ToArray(); }
    public byte[] Relocations(Segment segment) => segment.RelocationOffset is int p ? bytes.AsSpan(p, 2 + U16(p) * 8).ToArray() : [];
    // Native loaders apply relocation records to a copy of the segment before execution. The
    // Episode Two oracle harness lays non-data segments out from0x10000 in table order with
    //16-byte alignment, places the initial data segment at0xD0000 and assigns import stubs
    // from0xf000 in first-seen order; reproduce that layout for the requested segment.
    public byte[] Relocated(Segment segment)
    {
        byte[] original = Data(segment);
        var relocated = (byte[])original.Clone();
        var addresses = new int[Segments.Count];
        int next = 0x10000;
        for (int i = 0; i < Segments.Count; i++)
        {
            if (i == Segments.Count - 1) { addresses[i] = 0xD0000; continue; }
            addresses[i] = next;
            next = (next + Math.Max(Segments[i].Length, Segments[i].MinimumAllocation) + 15) & ~15;
        }
        var imports = new Dictionary<(int, int), int>();
        int nextStub = 0;
        for (int i = 0; i < Segments.Count; i++)
        {
            Segment current = Segments[i];
            if ((current.Flags & 0x100) == 0 || current.RelocationOffset is not int table) continue;
            int count = U16(table);
            Check(table + 2, checked(count * 8));
            for (int k = 0; k < count; k++)
            {
                int p = table + 2 + k * 8;
                byte kind = bytes[p], flags = bytes[p + 1];
                int source = U16(p + 2), target = U16(p + 4), value = U16(p + 6), replacement;
                if (flags == 0)
                {
                    if (target < 1 || target > Segments.Count) throw new InvalidDataException("Invalid relocation target.");
                    replacement = addresses[target - 1] >> 4;
                }
                else if (!imports.TryGetValue((target, value), out replacement))
                    imports[(target, value)] = replacement = nextStub++ * 8;
                if (i != Segments.IndexOf(segment)) continue;
                while (source != 0xFFFF)
                {
                    if (source < 0 || source > original.Length - 2) throw new InvalidDataException("Relocation source outside segment.");
                    int following = BinaryPrimitives.ReadUInt16LittleEndian(original.AsSpan(source));
                    if (kind == 3)
                    {
                        if (source > relocated.Length - 4) throw new InvalidDataException("Relocation write outside segment.");
                        BinaryPrimitives.WriteUInt16LittleEndian(relocated.AsSpan(source), (ushort)replacement);
                        BinaryPrimitives.WriteUInt16LittleEndian(relocated.AsSpan(source + 2), 0xF000);
                    }
                    else BinaryPrimitives.WriteUInt16LittleEndian(relocated.AsSpan(source), (ushort)replacement);
                    source = following;
                }
            }
        }
        return relocated;
    }
    public List<Literal> Literals()
    {
        List<Literal> result = [];
        int start = 0;
        for (int i = 0; i <= bytes.Length; i++)
        {
            if (i < bytes.Length && bytes[i] >= 32 && bytes[i] <= 126) continue;
            if (i - start >= 8) result.Add(new(start, Encoding.ASCII.GetString(bytes, start, i - start)));
            start = i + 1;
        }
        return result;
    }

    public DialogTemplate Dialog(Resource resource)
    {
        if (resource.Type != "dialog") throw new InvalidDataException("Not a dialog.");
        byte[] data = Data(resource); int p = 0;
        ReadOnlySpan<byte> Take(int count)
        {
            if (count < 0 || p > data.Length - count) throw new InvalidDataException("Truncated Win16 dialog.");
            var value = data.AsSpan(p,count); p += count; return value;
        }
        string Text(bool controlClass = false)
        {
            byte first = Take(1)[0];
            if (first == 0xff) return "#" + BinaryPrimitives.ReadUInt16LittleEndian(Take(2)).ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (controlClass && first is >= 0x80 and <= 0x85) return "";
            int start = p - 1;
            while (first != 0) first = Take(1)[0];
            return Encoding.Latin1.GetString(data,start,p-start-1);
        }
        uint style = BinaryPrimitives.ReadUInt32LittleEndian(Take(4));
        byte count = Take(1)[0]; Take(8);
        _ = Text(); _ = Text(); string title = Text();
        if ((style & 0x40) != 0) { Take(2); _ = Text(); }
        List<DialogControl> controls = [];
        for (int index = 0; index < count; index++)
        {
            Take(8); ushort id = BinaryPrimitives.ReadUInt16LittleEndian(Take(2)); Take(4);
            _ = Text(controlClass:true); string text = Text();
            Take(Take(1)[0]);
            controls.Add(new(id,text));
        }
        return new(title,controls);
    }

    public List<MenuItem> Menu(Resource resource)
    {
        if (resource.Type != "menu") throw new InvalidDataException("Not a menu.");
        byte[] data = Data(resource);
        if (data.Length < 4 || BinaryPrimitives.ReadUInt16LittleEndian(data) != 0) throw new InvalidDataException("Unsupported menu template.");
        int p = 4 + BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(2));
        List<MenuItem> Read(int depth)
        {
            if (depth > 16) throw new InvalidDataException("Menu nesting limit exceeded.");
            List<MenuItem> items = [];
            ushort flags;
            do
            {
                if (p + 2 > data.Length) throw new InvalidDataException("Truncated menu flags.");
                flags = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(p)); p += 2;
                ushort? command = null;
                if ((flags & 0x10) == 0)
                {
                    if (p + 2 > data.Length) throw new InvalidDataException("Truncated menu command.");
                    command = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(p)); p += 2;
                }
                int start = p;
                while (p < data.Length && data[p] != 0) p++;
                if (p == data.Length) throw new InvalidDataException("Unterminated menu caption.");
                string text = Encoding.Latin1.GetString(data, start, p++ - start);
                items.Add(new(flags, command, text, (flags & 0x10) != 0 ? Read(depth + 1) : []));
            } while ((flags & 0x80) == 0);
            return items;
        }
        return Read(0);
    }

    public object Manifest() => new
    {
        FileName, Sha256, HeaderOffset, EntrySegment, EntryOffset, Imports, Exports, Entries, Segments, Resources,
        Menus = Resources.Where(r => r.Type == "menu").Select(r => new { r.Name, Items = Menu(r) }),
        Limitations = new[] { "Static recovery only. No original code executed.", "Resource lengths include NE alignment padding.", "Custom type 260 resembles story text; its marker semantics are unknown.", "No gameplay rules or original save format recovered." }
    };
    static string Hash(ReadOnlySpan<byte> data) => Convert.ToHexStringLower(SHA256.HashData(data));
    ushort U16(int p) { Check(p, 2); return BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(p)); }
    uint U32(int p) { Check(p, 4); return BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(p)); }
    void Check(int p, int length)
    {
        if (p < 0 || length < 0 || p > bytes.Length - length) throw new InvalidDataException($"Range outside executable: {p}+{length}.");
    }
}
