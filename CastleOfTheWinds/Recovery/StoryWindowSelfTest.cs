using CastleOfTheWinds.Runtime;
using CastleOfTheWinds.Game;
using System.Reflection;
using System.Text.Json;

namespace CastleOfTheWinds.Recovery;

public static class StoryWindowSelfTest
{
    public static void Run(NeImage[] games)
    {
        var session = new OpeningGameSession(games[0], [45,45,45,45],timeProvider:new OpeningCastingSelfTest.CastingClock());
        session.PresentStoryWindow(2,3); session.PresentStoryWindow(3,12);
        var windows=session.Snapshot().StoryWindows!;
        Require(windows.Length==2 && windows[0].Remaining==2 && windows[1].Remaining==3,"Native presenters were flattened into pages.");
        uint random=ItemStore.Read32(session.Data,0x4eb2),clock=ItemStore.Read32(session.Data,0x3cfa);
        var escaped=session.CloseStoryText(windows[0].Id,true);
        Require(escaped.StoryWindows is [{Page:12,Remaining:3}] && escaped.StoryMainEnabled && session.Data[0x4d32]==0,"Escape failed to discard the first window's remaining page without marking it.");
        session.NextStoryText(windows[1].Id);
        Require(ItemStore.Read32(session.Data,0x4eb2)==random && ItemStore.Read32(session.Data,0x3cfa)==clock && session.Data[0x4d3b]==0,"Text navigation spent game time/RNG or marked continuation history.");
        var waited=session.MovePlayerInput(40);
        Require(waited.StoryWindows is [{Page:13,Remaining:2}] && waited.Clock==clock+50,"A surviving modeless sibling blocked native-enabled main input.");
        Require(session.EncodeApplicationSave().Length>0 && session.Snapshot().StoryWindows!.Length==1,"Save closed a surviving text window.");
        session.PresentStoryPage(15);
        var winner=session.Snapshot().StoryWindows!.Single(window=>window.Page==15);
        var saving=session.CloseStoryText(winner.Id,true);
        Require(saving.Ending?.Phase=="save" && saving.StoryWindows is [{Page:13,Remaining:2}],"Page15 destruction lost a sibling or refused the native ending.");
        Require(session.EncodeApplicationSave().Length>0 && session.ResolvePartOneEnding(1).DeathReason=="A Total Winner","Shared ending failed with a surviving sibling.");
        Require(session.CloseStoryText(windows[1].Id,true).StoryWindows is [],"Winner state lost the surviving text-window lifecycle.");
        string? output=Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH");
        if (!string.IsNullOrWhiteSpace(output))
        {
            var prepared=new OpeningGameSession(games[0],[45,45,45,45],timeProvider:new OpeningCastingSelfTest.CastingClock());
            var items=(ItemStore)typeof(OpeningGameSession).GetField("items",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(prepared)!;
            uint factoryRandom=0;
            byte[] original=EffectItemFactoryRules.Create(new(6,10,5,8),ItemDataRecovery.ReadBuilderSegment(games[0]),ref factoryRandom);
            byte[] item=new byte[32];original.AsSpan(0,12).CopyTo(item);item[10]=0x20;
            // The same valid two-A6 record already compared by the ordered native descriptor test.
            ItemEffectRecordRules.Append(ref item,0,1,0,0,0xa6,4);
            ItemEffectRecordRules.Append(ref item,0,1,0,0,0xa6,4);
            Require(items.InsertPlayer(7,items.Allocate(item)),"Cannot prepare the original Use-menu free-hand item.");
            File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(output))!,"campaign-story-windows.sav"),prepared.EncodeApplicationSave());
        }
        foreach (ushort page in new ushort[] { 0, 5, 15 })
        {
            var prepared = new OpeningGameSession(games[0], [45,45,45,45], timeProvider:new OpeningCastingSelfTest.CastingClock());
            var levels = (LevelWorld)typeof(OpeningGameSession).GetField("levels",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(prepared)!;
            int cell = Enumerable.Range(0, levels.World.Width * levels.World.Height)
                .Select(i => 0xce2 + (i / levels.World.Width * 64 + i % levels.World.Width) * 3)
                .First(offset => (offset - 0xce2) / 3 % 64 > 0 && prepared.Data[offset + 2] != 0 &&
                    prepared.Data[offset - 1] == 0 && ItemStore.Word(prepared.MapObject(prepared.Data[offset + 2]),0) == 0 &&
                    ItemStore.Word(prepared.MapObject(prepared.Data[offset + 2]),2) == 0);
            byte index = prepared.Data[cell + 2];
            Span<byte> obj = prepared.MapObject(index); obj.Clear(); obj[5] = 9 << 2 | 3; ItemStore.Put(obj,6,page);
            prepared.Data[cell] = 1; prepared.Data[cell + 1] |= 1;
            prepared.Data[cell - 3] = 1; prepared.Data[cell - 2] &= 0xfe;
            int position = (cell - 0xce2) / 3;
            prepared.Data[0x4d1d] = (byte)(position % 64 - 1); prepared.Data[0x4d1c] = (byte)(position / 64);
            if (page == 0)
            {
                string before = JsonSerializer.Serialize(TurnStepDriver.ExportState(prepared));
                string? refusal = null;
                try { prepared.MovePlayerInput(3); } catch (NotSupportedException error) { refusal = error.Message; }
                Require(refusal?.Contains("Native1088:1aee/1c4a missing-resource", StringComparison.Ordinal) == true &&
                    JsonSerializer.Serialize(TurnStepDriver.ExportState(prepared)) == before,
                    "Unrecovered missing-resource story creation did not refuse atomically.");
                continue;
            }
            if (!string.IsNullOrWhiteSpace(output))
                File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(output))!, $"ordinary-story-event-{page}.sav"), prepared.EncodeApplicationSave());
            var entered = prepared.MovePlayerInput(3);
            Require(entered.StoryWindows is [{Remaining:1}] && entered.StoryWindows[0].Page == page && !entered.StoryMainEnabled,
                "Ordinary event9 did not present its live page through player input.");
            Require(prepared.Data[0x4d2e + page] == 1 && (prepared.Data[cell + 1] & 1) == 0 && prepared.Data[cell + 2] == 0,
                "Ordinary event9 did not preserve history and clear its empty object after presentation.");
            var closed = prepared.CloseStoryText(entered.StoryWindows![0].Id,true);
            if (page == 15)
            {
                Require(closed.Ending?.Phase == "save" && prepared.EncodeApplicationSave().Length > 0 &&
                    prepared.ResolvePartOneEnding(1).DeathReason == "A Total Winner", "Ordinary event9 page15 did not enter the ending/save flow.");
            }
            else
            {
                prepared.MovePlayerInput(7);
                Require(prepared.MovePlayerInput(3).StoryWindows is [], "Cleared ordinary event9 reopened on revisit.");
            }
        }
        Console.WriteLine("PASS story text windows and ordinary event9: ownership, close/revisit, history, save and page15 ending.");
    }
    static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
}
