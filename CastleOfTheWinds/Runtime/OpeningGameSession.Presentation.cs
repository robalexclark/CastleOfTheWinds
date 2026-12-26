using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

public readonly record struct TerrainView(byte Id, bool Explored, bool Wall);
public readonly record struct ActorView(int X, int Y, byte Species, string Name);
public readonly record struct ItemKind(byte Kind, byte Variant);
public sealed record TacticalView(OpeningSnapshot State, int Width, int Height, TerrainView[] Cells,
    ActorView[] Actors);

public sealed partial class OpeningGameSession
{
    public static OpeningGameSession Load(NeImage image, ReadOnlySpan<byte> save, uint randomSeed,
        ReadOnlySpan<ushort> additionalSpells = default)
    {
        var session = RestoreApplicationSave(image, save, randomSeed);
        foreach (ushort spell in additionalSpells)
            WorldEffectQueue.LearnSpell(session.world.Player.Data, image, spell, session.levels.AppendMessage);
        return session;
    }

    public OpeningSnapshot Step(int action) => MovePlayerInput(checked((ushort)action));
    public byte[] Save() => EncodeApplicationSave();

    // Native painting can finish pending game actions. Both clients process it once at
    // the command boundary and draw the returned data for as many frames as needed.
    internal (RecoveredSceneGraphics Graphics, OpeningSnapshot State) ResolveScene()
    {
        lock (gate) return (Scene(), Snapshot());
    }

    public TacticalView ResolveTurn()
    {
        lock (gate)
        {
            var (graphics, state) = ResolveScene();
            var scene = graphics.Scene;
            var terrain = scene.Cells.Select(cell => new TerrainView(cell.Terrain,
                (cell.Flags & 2) != 0, (definitions[cell.Terrain] & 64) != 0)).ToArray();
            return new(state, scene.Width, scene.Height, terrain, VisibleActors().ToArray());
        }
    }

    // Spell selectors can expose belt and container items between map updates.
    public ItemKind GetItemKind(ushort handle)
    {
        lock (gate)
        {
            var item = items.Record(handle);
            return new(item[0], item[1]);
        }
    }

    IEnumerable<ActorView> VisibleActors()
    {
        if (Word(0x4eba) == 0) yield break;
        var tiles = new LiveTileGraphics(image);
        byte[] list = items.Record(Word(0x4eba));
        for (int i = 0; i < ItemStore.Word(list, 0); i++)
        {
            var actor = items.Record(ItemStore.Word(list, 4 + i * 2));
            if (tiles.IsVisible(world.Player.Data, new(actor[23], actor[22]), actor))
                yield return new(actor[23], actor[22], actor[1], EntityDataRecovery.ReadName(image, actor[1]));
        }
    }
}
