using CastleOfTheWinds.Recovery;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Runtime;

public sealed record ReviewStoryEntry(ushort Page, string Title);
public sealed record ReviewStoryView(ReviewStoryEntry[] Entries, int? SelectedIndex, StoryTextWindow[] Texts, bool MainEnabled);

public sealed partial class OpeningGameSession
{
    ReviewStoryView? storyReview;
    bool reviewEndingQueuedInput;

    public OpeningSnapshot OpenStoryReview()
    {
        lock (gate) return AtomicCommand(() =>
        {
            RequireInput();
            byte[] table = image.Data(image.Segments[6]);
            var entries = Enumerable.Range(1, 15).Where(page => Data[0x4d2e + page] != 0)
                .Select(page => new ReviewStoryEntry((ushort)page,
                    OriginalTextRecovery.Read(image, (ushort)(ItemStore.Word(table, 0x82 + page * 2) & 0x3fff)))).ToArray();
            storyReview = new(entries, null, [], true);
            return SnapshotCore("");
        });
    }

    ReviewStoryView RequireStoryReview()
    {
        if (storyReview is null) throw new ArgumentException("No review dialog is open.");
        if (partOneEndingPhase is not null)
            throw new NotSupportedException("Resolve the Part One ending before using the review dialog."); // recovery-guard: e1-story-review
        return storyReview;
    }

    public OpeningSnapshot SelectReviewStory(int? index)
    {
        lock (gate) return AtomicCommand(() =>
        {
            var review = RequireStoryReview();
            if (index is int selected && (selected < 0 || selected >= review.Entries.Length))
                throw new ArgumentOutOfRangeException(nameof(index));
            storyReview = review with { SelectedIndex = index };
            return SnapshotCore("");
        });
    }

    public OpeningSnapshot ViewReviewStory()
    {
        lock (gate) return AtomicCommand(() =>
        {
            var review = RequireStoryReview();
            if (review.SelectedIndex is not int index) return SnapshotCore("");
            // Original2930 maps the selected row through live nonzero history, not a captured page list.
            int page = Enumerable.Range(1, 15).Where(page => Data[0x4d2e + page] != 0).Skip(index).FirstOrDefault();
            if (page == 0) return SnapshotCore("");
            byte[] table = image.Data(image.Segments[6]);
            ushort count = (ushort)(ItemStore.Word(table, 0x82 + page * 2) >> 14);
            if (CreateStoryText(count, (ushort)page) is { } window)
                storyReview = review with { Texts = [.. review.Texts, window], MainEnabled = false };
            return SnapshotCore("");
        });
    }

    public OpeningSnapshot NextReviewText(Guid id)
    {
        lock (gate) return AtomicCommand(() =>
        {
            var review = RequireStoryReview();
            var window = review.Texts.SingleOrDefault(window => window.Id == id) ?? throw new ArgumentException("Choose an open review text window.");
            var next = AdvanceStoryText(window);
            storyReview = review with { Texts = review.Texts.Select(window => window.Id == id ? next : window).ToArray() };
            return SnapshotCore("");
        });
    }

    public OpeningSnapshot CloseReviewText(Guid id, bool done)
    {
        lock (gate) return AtomicCommand(() =>
        {
            var review = RequireStoryReview();
            var window = review.Texts.SingleOrDefault(window => window.Id == id) ?? throw new ArgumentException("Choose an open review text window.");
            // Done and Escape explicitly enable the main window; raw WM_CLOSE does not.
            storyReview = review with { Texts = review.Texts.Where(window => window.Id != id).ToArray(), MainEnabled = done || review.MainEnabled };
            if (window.Page == 15) BeginPartOneEnding();
            return SnapshotCore("");
        });
    }

    public OpeningSnapshot CloseStoryReview()
    {
        lock (gate) return AtomicCommand(() =>
        {
            var review = RequireStoryReview();
            bool ending = review.Texts.Any(window => window.Page == 15) && (Data[0x4eb7] & 1) == 0;
            ushort queued = Word(0x32c);
            if (ending && queued != 0 && queued is not (>= 1 and <= 10) && !(queued == 40 && Word(0x330) == 0))
                throw new NotSupportedException("Native1000:0ab7 queued input after a review-owned ending requires its unrecovered caller continuation."); // recovery-guard: e1-story-review
            if (ending && queued is (9 or 10) && EvaluateStair(queued).Route != MovementEntryRoute.Stopped)
                throw new NotSupportedException("Native1000:0ab7 queued stair transition or encounter after a review-owned ending requires its structural heap continuation."); // recovery-guard: e1-story-review
            // EndDialog destroys owned popups without their Done command; ending is once-only.
            if (review.Texts.Any(window => window.Page == 15)) BeginPartOneEnding();
            storyReview = null;
            reviewEndingQueuedInput = ending && queued != 0;
            if (partOneEndingPhase is null) ContinueQueuedInput();
            return SnapshotCore("");
        });
    }

}
