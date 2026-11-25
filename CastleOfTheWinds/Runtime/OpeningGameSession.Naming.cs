using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

public sealed partial class OpeningGameSession
{
    NameObjectView? nameObject;

    (ushort Owner, bool Ground)? NameObjectSource(ushort handle)
    {
        if (handle == 0) return null;
        for (int slot = 0; slot < 15; slot++)
            if (items.PlayerSlot(slot) == handle) return (items.PlayerHandle, false);
        ushort ground = CurrentGroundContainer();
        foreach (ushort owner in new[] { items.PlayerSlot(13), items.PlayerSlot(4) }
            .Concat(openContainers).Concat(inventoryWindows.Where(view => !view.Ground).Select(view => view.Owner)).Distinct())
            if (owner != 0 && AccessibleContainer(owner) && (items.Record(owner)[9] & 128) != 0 && items.Contents(owner).Contains(handle))
                return (owner, false);
        if (ground != 0 && items.Contents(ground).Contains(handle)) return (ground, true);
        return null;
    }

    bool CanName(ushort handle) => nameObject is null && NameObjectSource(handle) is { } source &&
        (!source.Ground || Word(0x5ae) == ushort.MaxValue) && (items.Record(handle)[8] & 0x20) == 0;

    public OpeningSnapshot BeginNameObject(ushort handle) => BeginNameObject(handle, false);

    internal OpeningSnapshot BeginNameObject(ushort handle, bool selectedStock)
    {
        lock (gate) return AtomicCommand(() =>
        {
            RequireInput();
            var source = NameObjectSource(handle);
            ushort error = source is null ? (ushort)0x30e : (selectedStock || source.Value.Ground) && Word(0x5ae) != ushort.MaxValue ? (ushort)0x30f :
                (items.Record(handle)[8] & 0x20) != 0 ? (ushort)0x310 : (ushort)0;
            if (error != 0) return SnapshotCore(OriginalTextRecovery.Read(image, error));
            nameObject = new(handle, OriginalTextRecovery.Read(image, 0x30d), ItemName(handle));
            ItemStore.Put(Data, 0x3d66, handle);
            return SnapshotCore("");
        });
    }

    public OpeningSnapshot ResolveNameObject(string? text)
    {
        lock (gate) return AtomicCommand(() =>
        {
            if (nameObject is not { } pending) throw new ArgumentException("No object naming dialog is pending.");
            if (text is not null) items.Rename(pending.Handle, text);
            nameObject = null;
            ItemStore.Put(Data, 0x3d66, 0);
            return SnapshotCore("");
        });
    }
}
