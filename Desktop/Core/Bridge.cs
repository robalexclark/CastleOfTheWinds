using CastleOfTheWinds.Recovery;
namespace CastleOfTheWinds.Runtime;

public sealed partial class OpeningGameSession
{
    public static OpeningGameSession LoadDesktop(string root, string file) =>
        RestoreApplicationSave(new NeImage(Path.Combine(root, "castwind/castle1/CASTLE1.EXE")), File.ReadAllBytes(file), 42);
    public OpeningSnapshot Step(int direction) => MovePlayerInput(checked((ushort)direction));
    public byte[] SaveDesktop() => EncodeApplicationSave();
    public IEnumerable<(int x, int y, int species)> Actors()
    {
        var tiles = new LiveTileGraphics(image);
        if (Word(0x4eba) == 0) yield break;
        byte[] list = items.Record(Word(0x4eba));
        for (int i = 0; i < ItemStore.Word(list, 0); i++)
        {
            var actor = items.Record(ItemStore.Word(list, 4 + i * 2));
            if (tiles.IsVisible(world.Player.Data, new(actor[23], actor[22]), actor))
                yield return (actor[23], actor[22], actor[1]);
        }
    }
    public static EpisodeTwoStartSession ContinueCampaign(string root, byte[] winner)
    {
        var first = new NeImage(Path.Combine(root, "castwind/castle1/CASTLE1.EXE"));
        var second = new NeImage(Path.Combine(root, "castwind/castle2/CASTLE2.EXE"));
        var imported = EpisodeTwoPartOneImportRecovery.Create(first, second, winner);
        return new EpisodeTwoStartSession(second, imported, importedPartOne: true, showPartOneStory: true);
    }
    public (byte Kind, byte Variant) ItemStyle(ushort handle)
    {
        var item = items.Record(handle);
        return (item[0], item[1]);
    }
    public string Species(int id) => EntityDataRecovery.ReadName(image, checked((byte)id));
    public static OpeningGameSession Encounter(string root)
    {
        var game = LoadDesktop(root, Path.Combine(root, "CastleOfTheWinds/evidence/ghidra/application-save-generated-level6-episode-1.bin"));
        // Demo loadout only. Restored characters keep their own learned spells.
        foreach (ushort spell in new ushort[] { 3, 0, 1, 2, 4, 5, 7 })
            WorldEffectQueue.LearnSpell(game.world.Player.Data, game.image, spell, game.levels.AppendMessage);
        game.Scene();
        game.Step(5); // The fixture starts before the first exploration reveal.
        return game;
    }
    public bool Wall(byte terrain) => (definitions[terrain] & 64) != 0;
}

public static class DesktopContent
{
    public static IEnumerable<string> Names(string root)
    {
        for (int act = 1; act <= 2; act++)
        {
            var image = new NeImage(Path.Combine(root, $"castwind/castle{act}/CASTLE{act}.EXE"));
            var spells = act == 1 ? StartingSpellRecovery.ReadTable(image) : null;
            for (int i = 0; i < 36; i++)
            {
                string name = spells == null ? EpisodeTwoTableItemNameRecovery.ReadSpellName(image, i) :
                    OriginalTextRecovery.Read(image, ItemStore.Word(spells, i * 12));
                yield return $"{act}\tspell\t{i}\t{name}";
            }
            byte[] item = new byte[32];
            item[9] = 1;
            for (item[0] = 6; item[0] <= 11; item[0]++)
                for (item[1] = 0; EquipmentNameRecovery.IsSupported(image, item); item[1]++)
                    yield return $"{act}\tequipment\t{item[0]}.{item[1]}\t{EquipmentNameRecovery.ReadBaseName(image, item)}";
            if (act == 1)
            {
                foreach (var id in EntityDataRecovery.ReadTemplates(image).Keys)
                    yield return $"1\tentity\t{id}\t{EntityDataRecovery.ReadName(image, id)}";
            }
            else
            {
                var data = image.Data(image.Segments[15]);
                // EpisodeTwoCreatureAttackTextRecovery name table ends before the graphics masks.
                for (int i = 0; i < 141; i++)
                {
                    ushort id = (ushort)(ItemStore.Word(data, 0xc32 + 2 * i) & 0x3fff);
                    if (id != 0) yield return $"2\tentity\t{i}\t{OriginalTextRecovery.Read(image, id)}";
                }
            }
        }
    }
}
