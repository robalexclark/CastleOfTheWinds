using System.Text.Json;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class TableItemNameSelfTest
{
    public static void Run(NeImage[] games)
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/non-equipment-table-names-episode-1.json"));
        using var oracle = JsonDocument.Parse(File.ReadAllText(path)); int count = 0;
        byte[] data = new byte[65536]; games[0].Data(games[0].Segments[31]).CopyTo(data, 0); data.AsSpan(0x3d6c, 0x15).Clear();
        foreach (var row in oracle.RootElement.GetProperty("names").EnumerateArray())
        {
            var item = new byte[22]; item[0] = row.GetProperty("kind").GetByte(); item[1] = row.GetProperty("subtype").GetByte(); item[9] = row.GetProperty("flags").GetByte();
            if (item[0] is 1 or 2)
            {
                int knowledge = (item[0] == 1 ? 0x3d6c : 0x3d7c) + (item[1] >> 3);
                data[knowledge] = row.TryGetProperty("knowledgeKnown", out var known) && known.GetBoolean() ? (byte)(1 << (item[1] & 7)) : (byte)0;
            }
            else if (item[0] == 3)
            {
                data.AsSpan(0x4100, 3).Clear();
                if (row.TryGetProperty("knowledgeKnown", out var known) && known.GetBoolean()) data[0x4100 + (item[1] >> 3)] = (byte)(1 << (item[1] & 7));
            }
            item[11] = row.GetProperty("selector").GetByte();
            ushort countWord = row.GetProperty("countWord").GetUInt16(); item[14] = (byte)countWord; item[15] = (byte)(countWord >> 8);
            if (row.TryGetProperty("spellIndex", out var spellIndex))
            {
                ushort spell = spellIndex.GetUInt16(); item[16] = (byte)spell; item[17] = (byte)(spell >> 8);
                data[0x63e + spell * 12] = row.GetProperty("spellState").GetByte();
            }
            string actual = TableItemNameRecovery.ReadBaseName(games[0], item, data), expected = row.GetProperty("text").GetString()!;
            if (actual != expected) throw new InvalidDataException($"Table name differs from native: kind {item[0]}, subtype {item[1]}, flags {item[9]}, selector {item[11]}, expected '{expected}', got '{actual}'.");
            count++;
        }
        if (count != oracle.RootElement.GetProperty("cases").GetInt32() || count < 3800) throw new InvalidDataException("Table item-name cases missing.");

        CheckModeZeroNames(games[0]);
        CheckPublicNames(games[0]);

        var unknown = new byte[22]; unknown[0] = 99;
        try { TableItemNameRecovery.ReadBaseName(games[0], unknown, data); throw new InvalidDataException("Unsupported item kind received a table name."); }
        catch (ArgumentException error) when (error.GetType() == typeof(ArgumentException)) { }
        unknown[0] = 14; unknown[1] = 10; unknown[9] = 1; unknown[11] = 0;
        try { TableItemNameRecovery.ReadBaseName(games[0], unknown, data); }
        catch (ArgumentOutOfRangeException) { Console.WriteLine($"PASS table non-equipment names:{count} native subtype/quality/spell cases, including unflagged fallback names, kind13 rings and kind12 selectors; unknown wands and unrecovered paths match their native routes."); return; }
        throw new InvalidDataException("Invalid subtype received a table name.");
    }

    static void CheckModeZeroNames(NeImage image)
    {
        byte[] data = new byte[65536]; image.Data(image.Segments[31]).CopyTo(data, 0);
        var records = new Dictionary<ushort, byte[]> { [0x6000] = System.Text.Encoding.Latin1.GetBytes("Rune 9 of 2\0") };
        for (byte kind = 1; kind <= 16; kind++)
        foreach (byte flags in new byte[] { 0, 1, 3, 5, 7 })
        {
            byte[] item = new byte[22]; item[0] = kind; item[6] = 0; item[7] = 0x60; item[9] = flags;
            data[0x4100] = 1; data[0x3d81] = 1;
            string expected = kind == 3 && flags == 0 ? "Rune " : "Rune 9 of 2";
            byte[] before = data.ToArray(), recordBefore = item.ToArray();
            if (ItemNameRecovery.Read(image, item, data, records) != expected ||
                !data.AsSpan().SequenceEqual(before) || !item.AsSpan().SequenceEqual(recordBefore))
                throw new InvalidDataException($"Native mode0 custom naming differs for kind{kind}/flags{flags}.");
        }
        byte[] wand = new byte[22]; wand[0] = 3; wand[7] = 0x60;
        data[0x4100] = 0;
        if (ItemNameRecovery.Read(image, wand, data, records) != OriginalTextRecovery.Read(image, 0x141))
            throw new InvalidDataException("Unknown wand custom name bypassed the original knowledge tail.");
        records[0x6000] = [0]; data[0x4100] = 1;
        if (ItemNameRecovery.Read(image, wand, data, records) != "") throw new InvalidDataException("Empty custom name was replaced.");
        records.Clear();
        try { ItemNameRecovery.Read(image, wand, data, records); }
        catch (NotSupportedException error) when (error.Message.Contains("DS-heap alias")) { return; }
        throw new InvalidDataException("Unresolved custom-name storage was admitted.");
    }

    static void CheckPublicNames(NeImage image)
    {
        var session = new OpeningGameSession(image, [45,45,45,45], timeProvider: new NamingClock());
        var items = (ItemStore)typeof(OpeningGameSession).GetField("items",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(session)!;
        var factory = new GeneratedItemFactory(items, image, session.Data.ToArray());
        uint random = 0;
        ushort Add(ushort kind, string name)
        {
            ushort handle = factory.Create(new(2, 1, kind, 8), ref random);
            ItemStore.Put(items.Record(handle), 6, items.Allocate(System.Text.Encoding.Latin1.GetBytes(name + "\0")));
            items.Record(handle)[9] |= 7;
            if (!items.Append(items.PlayerSlot(13), handle)) throw new InvalidDataException("Named factory item did not fit bag.");
            if (session.Snapshot().Bag.Single(item => item.Handle == handle).Name != name)
                throw new InvalidDataException("Public bag ignored native custom name or added a quality prefix.");
            return handle;
        }
        ushort ring = Add(13, "Named ring 9");
        session.Drop(ring);
        if (session.Snapshot().Ground!.Single(item => item.Handle == ring).Name != "Named ring 9")
            throw new InvalidDataException("Public ground view lost the original custom name.");
        var picked = session.Pickup();
        if (!picked.Message.Contains("Named ring 9") || picked.Bag.Single(item => item.Handle == ring).Name != "Named ring 9")
            throw new InvalidDataException("Native Get and public inventory used different item names.");
        ushort wand = Add(3, "Named wand 2");
        session.Drop(wand);
        var held = session.TakeFloorItemToFreeHand();
        if (held.Message != "Named wand 2" || held.UseMenu!.Single(item => item.Handle == wand).Name != "Named wand 2")
            throw new InvalidDataException("Free Hand and the public Use menu used different item names.");
    }
    sealed class NamingClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(1993,8,7,14,22,9,TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

}
