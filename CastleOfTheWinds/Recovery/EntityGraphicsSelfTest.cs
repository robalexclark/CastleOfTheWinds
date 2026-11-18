using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class EntityGraphicsSelfTest
{
    public static void Run(NeImage[] games)
    {
        var offView = new byte[65536];
        ItemStore.Put(offView,0x4dde,63); ItemStore.Put(offView,0x3cf6,63);
        ItemStore.Put(offView,0x4942,1); // Even reveal mode follows1268 before returning true.
        if (EntityGraphicsRules.IsVisible(offView,new(5,255),255,new byte[256]))
            throw new InvalidDataException("Unplaced off-viewport actor bypassed native1268.");
        bool invalidMapMode = false;
        try { EntityGraphicsRules.IsVisible(offView,new(5,255),255,new byte[256],true); }
        catch (ArgumentOutOfRangeException) { invalidMapMode=true; }
        if (!invalidMapMode) throw new InvalidDataException("Map-mode out-of-allocation actor did not retain validation.");
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../..", "CastleOfTheWinds/evidence/ghidra/entity-graphics-episode-1.json"));
        using var oracle = JsonDocument.Parse(File.ReadAllText(path));
        byte[] data = new byte[65536], code = games[0].Data(games[0].Segments[18]), graphics = games[0].Data(games[0].Segments[20]);
        Convert.FromHexString(oracle.RootElement.GetProperty("map").GetString()!).CopyTo(data, 0xce2);
        byte[] definitions = Enumerable.Range(0, 256).Select(i => graphics[0x10e + i * 4]).ToArray();
        int count = 0; var missing = new HashSet<byte>();
        foreach (var row in oracle.RootElement.GetProperty("rows").EnumerateArray())
        {
            int Number(string name) => row.GetProperty(name).GetInt32();
            void Put(int offset, int value) { data[offset] = (byte)value; data[offset + 1] = (byte)(value >> 8); }
            byte species = (byte)Number("species"); var position = new MapPosition((short)Number("x"), (short)Number("y"));
            data[0x4d1c] = (byte)Number("playerY"); data[0x4d1d] = (byte)Number("playerX");
            Put(0x3d84, Number("left")); Put(0x4be8, Number("top")); Put(0x4dde, Number("right")); Put(0x3cf6, Number("bottom")); Put(0x4942, row.GetProperty("reveal").GetBoolean() ? 1 : 0);
            data[0xce3 + (position.Y * 64 + position.X) * 3] = (byte)Number("flags");
            bool visible = EntityGraphicsRules.IsVisible(data, position, EntityDataRecovery.ReadDisplayRange(games[0], species), definitions, Number("mode") != 0);
            var entity = new byte[38]; entity[10] = (byte)Number("active"); entity[21] = (byte)Number("heading"); entity[23] = (byte)position.X;
            ushort traits = (ushort)(code[0xc9 + species * 18] | code[0xca + species * 18] << 8);
            bool mirrored = EntityGraphicsRules.IsMirrored(entity, traits, data[0x4d1d]);
            ushort icon = EntityDataRecovery.ReadIcon(games[0], species);
            if (visible != row.GetProperty("visible").GetBoolean() || mirrored != row.GetProperty("mirror").GetBoolean() || icon != Number("icon"))
                throw new InvalidDataException($"Creature graphics case{count} differs from native visibility, facing or resource selection.");
            if (games[0].Resources.Any(resource => resource.Type == "group-icon" && resource.Name == icon.ToString(System.Globalization.CultureInfo.InvariantCulture))) _ = Images.GroupIconIndex(games[0], icon);
            else missing.Add(species);
            count++;
        }
        if (!missing.SetEquals(new byte[] { 25, 26, 27, 28, 29, 30, 31, 32, 69 })) throw new InvalidDataException("Original creature icon availability changed.");
        Console.WriteLine($"PASS creature graphics: {count} native visibility, viewport, lighting, facing and icon cases across all51 species; shipped icons resolve and nine source templates retain absent-resource results.");
    }
}
