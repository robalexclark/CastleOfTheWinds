using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Runtime;

internal sealed partial class LevelWorld
{
    //1050:1b22 ->1088:0196. Only map-owned actors are released; the registry is not an additional ownership list.
    void ReleaseSourceWorldRecords()
    {
        var objects=World.MapObjects.ToDictionary(pair=>pair.Key,pair=>pair.Value);
        World = World with { MapObjects = objects };
        foreach (var (index,obj) in objects.OrderBy(pair=>pair.Key).ToArray())
        {
            ushort handle=handles[index];
            ItemStore.Put(Data,0x4960+index*2,0);
            ushort actor=ItemStore.Word(obj,0),contents=ItemStore.Word(obj,2);
            if (actor != 0)
            {
                ushort loot=ItemStore.Word(items.Record(actor),8);
                if (loot != 0) items.FreeInventory(loot);
                items.UnregisterEntity(actor);
                items.Free(actor);
            }
            if (contents != 0) items.FreeInventory(contents);
            objects.Remove(index); handles.Remove(index);
            if (Word(0x4960) == 0)
            {
                ItemStore.Put(Data,0x4960,handle); freeObjectRecord=new byte[8];
            }
            else items.ObserveExternalFree(handle);
        }
        if (Word(0x4960) != 0) items.ObserveExternalFree(Word(0x4960));
        ItemStore.Put(Data,0x4960,0); freeObjectRecord=new byte[8];
        FreeAt(0x4eba);
        FreeAt(0x4154);
    }
    void FreeAt(int offset, bool inventory=false)
    {
        ushort handle=Word(offset);
        if (handle == 0) return;
        if (inventory) items.FreeInventory(handle); else items.Free(handle);
        ItemStore.Put(Data,offset,0);
    }

    //1008:336c only; caller1000:1e96 owns phase changes, and35b8 owns scores/wealth/acknowledgement.
    internal void ReleaseGameResources()
    {
        if (Word(0x4d88) != 0 && destroyInventoryHost is null)
            throw new NotSupportedException("Native1018:0000 parent destruction requires its owned inventory-window host callbacks."); // recovery-guard: e1-run-scroll-paint
        ItemStore.Put(Data,0x98,0);
        ReleaseSourceWorldRecords();
        Data.AsSpan(0xce2,0x3000).Clear();
        Data.AsSpan(0x4962,0x1fe).Clear();
        for (byte level=0;level<22;level++)
        {
            int entry=0x3d86+level*36;
            if (Word(entry+6) != 0) { cache.Remove(level); ItemStore.Put(Data,entry+6,0); }
        }
        for (int entry=0x3d86;entry<0x409e;entry+=36)
        {
            ushort token=Word(entry+8);
            if (token != 0) { diskCache.Remove(token); ItemStore.Put(Data,entry+8,0); }
        }
        Data.AsSpan(0x4dee,48).Clear();
        ItemStore.Put(Data,0x96,ushort.MaxValue);
        Data[0x4eb7] &= 0xe6;
        FreeAt(0x4dea,inventory:true);
        ItemStore.Put(Data,0x90,2); ItemStore.Put(Data,0x92,1); ItemStore.Put(Data,0x94,0);
        ItemStore.Put(Data,0x4d26,0);
        Data.AsSpan(0x4100,3).Clear(); Data.AsSpan(0x3d7c,5).Clear();
        Data[0x3d81]=0; Data.AsSpan(0x3d6c,6).Clear();
        // Actual1018 parent WM_DESTROY precedes1020 child WM_DESTROY ->1028:03f0.
        if (Word(0x4d88) != 0)
            destroyInventoryHost!();
        Data.AsSpan(0x4b60,0x88).Clear();
        invalidateMap?.Invoke();
        for (int row=0x522;row<0x522+10*14;row+=14)
        {
            FreeAt(row+10); FreeAt(row+12,inventory:true);
        }
        FreeAt(0x4ce6); ItemStore.Put(Data,0x4e1e,0);
        FreeAt(0x4154); ItemStore.Put(Data,0x4de0,0);
        FreeAt(0x504); FreeAt(0x506); ItemStore.Put(Data,0x508,0);
        for (int spell=0x63a;spell<0x7ea;spell+=12)
            if (Data[spell+4] != 0xfe) Data[spell+4]=0xff;
        Data.AsSpan(0x81c,20).Fill(0xff); ItemStore.Put(Data,0x81a,0);
        if (Data[0x4d23] != 0) ItemStore.Put(Data,0x4d24,0);
    }
}
