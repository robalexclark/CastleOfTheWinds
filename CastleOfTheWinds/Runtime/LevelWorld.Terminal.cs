using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Runtime;

internal sealed partial class LevelWorld
{
    //1008:35b8. The caller stages returned file bytes and supplies the owned29e6 window continuation.
    internal HighScoreUpdate CompleteTerminalGame(byte[]? scoreFile, bool writeOpenSuccess, bool readOpenSuccess,
        Action<string,ushort[]> hostCall, Action showScores)
    {
        RequireTerminalInventoryHost();
        uint Wealth()
        {
            var wallet=items.Wallet();
            return unchecked(CurrencyRules.WalletTotal(wallet)+wallet.Bank);
        }
        var updated=new HighScoreUpdate(false,scoreFile,false);
        if (Data[0x4d8e] != 0)
        {
            if ((Data[0x4eb7]&1) == 0) AppendMessage(0x1c9);
            updated=HighScoreRules.Update(Data,scoreFile,Wealth,writeOpenSuccess,readOpenSuccess);
            if (updated.WriteFailed) AppendScoreWriteFailure();
        }
        ItemStore.Put32(Data,0x834,Wealth());
        EnterTerminalPhase((Data[0x4eb7]&1) == 0 ? (byte)5 : (byte)6,hostCall);
        if (updated.Inserted) showScores();
        return updated;
    }
    internal void AppendScoreWriteFailure() =>
        combatMessages.Add(System.Text.Encoding.Latin1.GetString(Data.AsSpan(0x1a4,Data.AsSpan(0x1a4).IndexOf((byte)0))));

    //1000:1e96 terminal cases publish the phase before callbacks and again after cleanup.
    internal void EnterTerminalPhase(byte phase, Action<string,ushort[]> hostCall)
    {
        if (phase is not (5 or 6 or 7)) throw new ArgumentOutOfRangeException(nameof(phase));
        RequireTerminalInventoryHost();
        Data[0x4eb6]=phase;
        hostCall("SetScrollRange",[Word(0x4eae),1,0,0,1]);
        hostCall("SetScrollRange",[Word(0x4eae),0,0,0,1]);
        ReleaseGameResources();
        ushort owner=Word(0x4cc0);
        hostCall("GetMenu",[owner]);
        if (phase is 5 or 6)
        {
            foreach (var (command,flags) in new (ushort,ushort)[] { (0x68,1),(0xbc,1),(0xae,1),(4,0x401),(0x76,1),(6,0x401),(7,0x401) })
                hostCall("EnableMenuItemForWindow",[owner,command,flags]);
            hostCall("EnableWindow",[Word(0x4ea8),0]);
        }
        hostCall("DrawMenuBar",[owner]);
        hostCall("InvalidateRect",[Word(0x4eae),1]);
        invalidateMap?.Invoke();
        if (Word(0x4bea) != 0) hostCall("InvalidateRect",[Word(0x4bea),0]);
        Data[0x4eb6]=phase;
    }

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

    void RequireTerminalInventoryHost()
    {
        if (Word(0x4d88) != 0 && destroyInventoryHost is null)
            throw new NotSupportedException("Native1018:0000 parent destruction requires its owned inventory-window host callbacks."); // recovery-guard: e1-run-scroll-paint
        if (items.HasSharedInventoryName(Word(0x4dea)))
            throw new NotSupportedException("Native1068:0066 terminal cleanup of shared name-handle allocations requires original local-heap ownership."); // recovery-guard: e1-run-scroll-paint
        foreach (var obj in World.MapObjects.Values)
        {
            ushort actor=ItemStore.Word(obj,0), contents=ItemStore.Word(obj,2);
            if (items.HasSharedInventoryName(contents) || actor != 0 && items.HasSharedInventoryName(ItemStore.Word(items.Record(actor),8)))
                throw new NotSupportedException("Native1068:0066 terminal cleanup of shared name-handle allocations requires original local-heap ownership."); // recovery-guard: e1-run-scroll-paint
        }
        for (int row=0x522;row<0x522+10*14;row+=14)
            if (items.HasSharedInventoryName(Word(row+12)))
                throw new NotSupportedException("Native1068:0066 terminal cleanup of shared name-handle allocations requires original local-heap ownership."); // recovery-guard: e1-run-scroll-paint
    }
    //1008:336c only; caller1000:1e96 owns phase changes, and35b8 owns scores/wealth/acknowledgement.
    internal void ReleaseGameResources()
    {
        RequireTerminalInventoryHost();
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
