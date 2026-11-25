using CastleOfTheWinds.Runtime;
using CastleOfTheWinds.Game;
using System.Reflection;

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
        Console.WriteLine("PASS campaign text windows: independent ownership, Escape, main-enable latch, save and sibling-preserving ending.");
    }
    static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
}
