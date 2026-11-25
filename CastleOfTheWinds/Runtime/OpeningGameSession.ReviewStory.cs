using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

public sealed record ReviewStoryEntry(ushort Page, string Title);
public sealed record ReviewStoryText(Guid Id, ushort Page, ushort Remaining, string Text);
public sealed record ReviewStoryView(ReviewStoryEntry[] Entries, int? SelectedIndex, ReviewStoryText[] Texts, bool MainEnabled);

public sealed partial class OpeningGameSession
{
    ReviewStoryView? storyReview;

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
            string text = ReadReviewText((ushort)page);
            Data[0x4d2e + page] = 1;
            storyReview = review with { Texts = [.. review.Texts, new(Guid.NewGuid(), (ushort)page, count, text)], MainEnabled = false };
            return SnapshotCore("");
        });
    }

    string ReadReviewText(ushort page)
    {
        if (!image.Resources.Any(resource => resource.Type == "custom-260" && resource.Name == page.ToString(System.Globalization.CultureInfo.InvariantCulture)))
            throw new NotSupportedException("Native1088:1c4a story repaint after a missing resource requires its original failed-resource window continuation."); // recovery-guard: e1-story-review
        return StoryTextRecovery.Read(image, page, female);
    }

    public OpeningSnapshot NextReviewText(Guid id)
    {
        lock (gate) return AtomicCommand(() =>
        {
            var review = RequireStoryReview();
            var window = review.Texts.SingleOrDefault(window => window.Id == id) ?? throw new ArgumentException("Choose an open review text window.");
            if (window.Remaining == 1) throw new ArgumentException("This review text has reached Done.");
            ushort page = unchecked((ushort)(window.Page + 1));
            var next = window with { Page = page, Remaining = unchecked((ushort)(window.Remaining - 1)), Text = ReadReviewText(page) };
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
            if (Word(0x32c) != 0 && review.Texts.Any(window => window.Page == 15) && (Data[0x4eb7] & 1) == 0)
                throw new NotSupportedException("Native1000:0ab7 queued input after a review-owned ending requires its save-loop return continuation."); // recovery-guard: e1-story-review
            // EndDialog destroys owned popups without their Done command; ending is once-only.
            if (review.Texts.Any(window => window.Page == 15)) BeginPartOneEnding();
            storyReview = null;
            if (partOneEndingPhase is null) ContinueQueuedInput();
            return SnapshotCore("");
        });
    }

    void BeginPartOneEnding()
    {
        if ((Data[0x4eb7] & 1) != 0) return;
        Data[0x4eb7] |= 1;
        Data[0x4d1a] |= 2;
        partOneEndingPhase = "save";
    }
}
