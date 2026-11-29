using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class ReviewStorySelfTest
{
    public static void Run(NeImage[] games)
    {
        var session = new OpeningGameSession(games[0], [45,45,45,45], timeProvider:new OpeningCastingSelfTest.CastingClock());
        session.Data[0x4d31] = 2; // Native nonzero history need not be normalized until View.
        session.Data[0x4d32] = 1; // Continuation-page count0 table entry must remain visible.
        string? endingPath = Environment.GetEnvironmentVariable("COTW_PREPARED_ENDING_SAVE_PATH");
        if (!string.IsNullOrWhiteSpace(endingPath))
        {
            session.Data[0x4d3d]=1;
            File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(endingPath))!, "review-story.sav"),session.EncodeApplicationSave());
            session.Data[0x4d3d]=0;
        }
        byte[] before = session.Data.ToArray();
        var opened = session.OpenStoryReview().StoryReview!;
        Require(opened.SelectedIndex is null && opened.Entries.Select(entry=>entry.Page).SequenceEqual(new ushort[]{3,4}), "Review filtered a native history row or invented selection.");
        Require(!session.Supports(1) && !session.Supports(9), "Review advertised movement or stairs.");
        session.ViewReviewStory();
        Require(session.Data.SequenceEqual(before), "View without selection changed gameplay.");
        foreach(Action action in new Action[]{()=>session.Move(1),()=>session.EncodeApplicationSave(),()=>session.SelectReviewStory(2)})
        {
            try { action(); throw new InvalidOperationException("Invalid review command accepted."); }
            catch(NotSupportedException) { }
            catch(ArgumentException) { }
            Require(session.Data.SequenceEqual(before) && session.Snapshot().StoryReview is not null,"Review refusal changed state or ownership.");
        }
        session.SelectReviewStory(0);
        var first = session.ViewReviewStory().StoryReview!.Texts.Single();
        var multiple = session.ViewReviewStory().StoryReview!;
        Require(multiple.Texts.Length==2 && !multiple.MainEnabled && session.Data[0x4d31]==1,"Repeated View lost independent windows or native history write.");
        var next = session.NextReviewText(first.Id).StoryReview!;
        Require(next.Texts.Single(text=>text.Id==first.Id) is {Page:4,Remaining:1} && next.Texts.Single(text=>text.Id!=first.Id).Page==3 && session.Data[0x4d32]==1,"Next mutated another window or continuation history.");
        session.CloseReviewText(first.Id,false);
        var remaining = session.Snapshot().StoryReview!;
        Require(!remaining.MainEnabled && remaining.Texts.Length==1,"Raw close invented Done enablement.");
        session.CloseReviewText(remaining.Texts[0].Id,true);
        session.SelectReviewStory(1);
        var zero = session.ViewReviewStory().StoryReview!.Texts.Single();
        Require(zero.Remaining==0,"Zero-count table entry was hidden or replaced.");
        var wrapped = session.NextReviewText(zero.Id).StoryReview!.Texts.Single();
        Require(wrapped is {Page:5,Remaining:65535},"Native count0 Next failed word wrapping.");
        session.CloseStoryReview();
        Require(session.Snapshot().StoryReview is null,"Owner close left the review dialog open.");
        session.Data[0x4d3d]=1;
        session.OpenStoryReview(); session.SelectReviewStory(2);
        var ending = session.ViewReviewStory().StoryReview!.Texts.Single();
        var saving = session.CloseReviewText(ending.Id,true);
        Require(saving.Ending?.Phase=="save" && saving.StoryReview is not null,"Review page15 lost owned ending save flow.");
        byte[] save = session.EncodeApplicationSave();
        Require(save.Length>0 && session.ResolvePartOneEnding(1).DeathReason=="A Total Winner","Review ending did not save/resolve the shared winner flow.");
        session.CloseStoryReview();
        var queued = new OpeningGameSession(games[0], [45,45,45,45], timeProvider:new OpeningCastingSelfTest.CastingClock());
        queued.Data[0x4d3d] = 1;
        queued.OpenStoryReview(); queued.SelectReviewStory(0); queued.ViewReviewStory();
        queued.Data[0x32c] = 11;
        byte[] beforeRefusal = queued.Data.ToArray();
        try { queued.CloseStoryReview(); throw new InvalidOperationException("Unrecovered nonmovement queue accepted."); }
        catch (NotSupportedException) { }
        Require(queued.Data.SequenceEqual(beforeRefusal) && queued.Snapshot().StoryReview is not null,
            "Queued nonmovement refusal changed the review state.");
        queued.Data[0x32c] = 40; queued.Data[0x330] = 1;
        beforeRefusal = queued.Data.ToArray();
        try { queued.CloseStoryReview(); throw new InvalidOperationException("Unrecovered repeated Wait accepted."); }
        catch (NotSupportedException) { }
        Require(queued.Data.SequenceEqual(beforeRefusal) && queued.Snapshot().StoryReview is not null,
            "Repeated Wait refusal changed the review state.");
        queued.Data[0x330] = 0;
        int cell = 0xce2 + (queued.Data[0x4d1c] * 64 + queued.Data[0x4d1d]) * 3;
        byte[] previousCell = queued.Data.Slice(cell, 3).ToArray();
        queued.Data[cell] = 19; queued.Data[cell + 2] = 0; queued.Data[0x32c] = 10;
        beforeRefusal = queued.Data.ToArray();
        try { queued.CloseStoryReview(); throw new InvalidOperationException("Unrecovered queued stair transition accepted."); }
        catch (NotSupportedException) { }
        Require(queued.Data.SequenceEqual(beforeRefusal) && queued.Snapshot().StoryReview is not null,
            "Queued stair transition refusal changed the review state.");
        previousCell.CopyTo(queued.Data.Slice(cell, 3));
        queued.Data[0x32c] = 1;
        Require(queued.CloseStoryReview().Ending?.Phase == "save", "Review owner close skipped Save As.");
        Require(queued.ResolvePartOneEnding(0).Ending?.Phase == "confirm" && queued.Data[0x32c] == 1,
            "Failed Save As consumed the queued command before confirmation.");
        Require(queued.ResolvePartOneEnding(6).DeathReason == "A Total Winner" && queued.Data[0x32c] == 0,
            "Confirmed ending did not dispatch the queued movement.");
        Console.WriteLine("PASS Review Story: live history, independent windows, word wrapping, atomic modal refusal and shared ending.");
    }
    static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
}
