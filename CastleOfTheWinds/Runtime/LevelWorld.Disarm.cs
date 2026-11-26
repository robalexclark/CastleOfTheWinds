using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Runtime;

internal sealed partial class LevelWorld
{
    internal MapPosition BeginDisarm(MapPosition? cursor)
    {
        MapPosition target = DisarmTrapRules.InitialTarget(Data, new(Data[0x4d1d], Data[0x4d1c]), cursor);
        AppendMessage(0x27e);
        ItemStore.Put(Data, 0x4eac, Word(0x3d74)); ItemStore.Put(Data, 0x32a, 0x35); ItemStore.Put(Data, 0x98, 6);
        return target;
    }

    internal void CancelDisarm()
    {
        AppendMessage(0x207);
        ItemStore.Put(Data, 0x4eac, Word(0x3d72)); ItemStore.Put(Data, 0x32a, 0);
        ItemStore.Put(Data, 0x830, ushort.MaxValue); ItemStore.Put(Data, 0x98, 0);
    }

    internal void DisarmTrap(MapPosition target)
    {
        ItemStore.Put(Data, 0x98, 0);
        var player = new MapPosition(Data[0x4d1d], Data[0x4d1c]);
        int cell = 0xce2 + (target.Y * 64 + target.X) * 3;
        if (DisarmTrapRules.Refusal(player, target, Data[cell]) is ushort message)
        {
            AppendMessage(message); Complete(); return;
        }
        ushort cost = ActionCostRules.ScaleRatio(600, Word(0x4d16), Word(0x4d14));
        SchedulerAdvance advance;
        deferredQueuedInputDepth++;
        try { advance = WorldScheduler.Advance(this, items, cost, true, DispatchQueuedTime); }
        finally { deferredQueuedInputDepth--; }
        if (schedulerContinuation is not null) finishActionAfterScheduler = Resolve;
        else Resolve(advance.NativeResult);

        void Resolve(bool completed)
        {
            if (!completed) { AppendMessage(0x27f); Complete(); return; }
            byte index = Data[cell + 2];
            if (index == 0 || !World.MapObjects.TryGetValue(index, out byte[]? trap))
                throw new NotSupportedException("Native1040:0daf disarm target requires its live trap record after the scheduler."); // recovery-guard: e1-disarm-trap
            byte difficulty = Data[0x33c + (trap[4] & 0x7f)];
            RandomStep roll = OriginalRandomRules.Next(ItemStore.Read32(Data, 0x4eb2), 100);
            ItemStore.Put32(Data, 0x4eb2, roll.State);
            if (DisarmTrapRules.Succeeds(unchecked((sbyte)Data[0x4cef]), Word(0x4d04), difficulty, roll.Value))
            {
                Data[cell] = DisarmTrapRules.ClearedTerrain(Data[cell]); Data[cell + 1] &= 0xfe; trap[4] &= 0x80;
                if (RemoveIfEmpty(index)) Data[cell + 2] = 0;
                AppendMessage(0x252);
                AwardExperience(DisarmTrapRules.Experience(difficulty), Complete);
            }
            else
            {
                if (roll.Value > 94)
                {
                    int y = Math.Sign(target.Y - Data[0x4d1c]) + 1, x = Math.Sign(target.X - Data[0x4d1d]) + 1;
                    ItemStore.Put(Data, 0x32c, Word(0x354 + (y * 3 + x) * 2));
                    AppendMessage(0x254);
                }
                else AppendMessage(0x253);
                Complete();
            }
        }
        void Complete()
        {
            ItemStore.Put(Data, 0x4eac, Word(0x3d72)); ItemStore.Put(Data, 0x32a, 0);
            FinishItemCommandInput();
        }
    }
}
