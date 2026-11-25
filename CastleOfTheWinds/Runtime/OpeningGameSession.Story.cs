using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

public sealed record StoryTextWindow(Guid Id, ushort Page, ushort Remaining, string Text);

public sealed partial class OpeningGameSession
{
    StoryView? modalStory;
    StoryTextWindow[] storyWindows = [];
    bool storyMainEnabled = true;
    StoryView? story => modalStory ?? (storyWindows.Length == 0 ? null : new(storyWindows[0].Page, storyWindows[0].Text));
    bool HasBlockingStory => modalStory is not null || !storyMainEnabled;

    string? ReadAvailableStoryText(ushort page) =>
        image.Resources.Any(resource => resource.Type == "custom-260" && resource.Name == page.ToString(System.Globalization.CultureInfo.InvariantCulture))
            ? StoryTextRecovery.Read(image, page, female) : null;
    StoryTextWindow? CreateStoryText(ushort count, ushort page)
    {
        if (page >= 16)
            throw new NotSupportedException("Native1088:1aee history writes outside its mapped16-slot history require the DS-address alias operation."); // recovery-guard: e1-story-review
        Data[0x4d2e + page] = 1;
        string? text = ReadAvailableStoryText(page);
        return text is null ? null : new(Guid.NewGuid(), page, count, text);
    }
    StoryTextWindow AdvanceStoryText(StoryTextWindow window)
    {
        if (window.Remaining == 1) throw new ArgumentException("This text window has reached Done.");
        ushort page = unchecked((ushort)(window.Page + 1));
        return window with { Page = page, Remaining = unchecked((ushort)(window.Remaining - 1)), Text = ReadAvailableStoryText(page) ?? window.Text };
    }
    void RequireStoryTextInput()
    {
        if (spellMenuOpen)
            throw new NotSupportedException("Native1030:27ca modal story-window routing requires the spell menu dialog to return."); // recovery-guard: e1-spell-menu
        if (characterDetailsOpen)
            throw new NotSupportedException("Native1030:1b90 active character-dialog message routing must finish before story-window input."); // recovery-guard: e1-character-details
        if (modalStory is not null || partOneEndingPhase is not null || levels.HasSpellChoice || casting is { Phase: "item-selection" })
            throw new NotSupportedException("Resolve the modal prompt before using a story text window."); // recovery-guard: e1-hrungnir-amulet-use
    }
    public OpeningSnapshot NextStoryText(Guid id)
    {
        lock (gate) return AtomicCommand(() =>
        {
            RequireStoryTextInput();
            var window = storyWindows.SingleOrDefault(window => window.Id == id) ?? throw new ArgumentException("Choose an open story text window.");
            var next = AdvanceStoryText(window);
            storyWindows = storyWindows.Select(window => window.Id == id ? next : window).ToArray();
            return SnapshotCore("");
        });
    }
    public OpeningSnapshot CloseStoryText(Guid id, bool enableMain)
    {
        lock (gate) return AtomicCommand(() =>
        {
            RequireStoryTextInput();
            CloseStoryTextCore(id, enableMain);
            return SnapshotCore("");
        });
    }
    void CloseStoryTextCore(Guid id, bool enableMain)
    {
        var window = storyWindows.SingleOrDefault(window => window.Id == id) ?? throw new ArgumentException("Choose an open story text window.");
        storyWindows = storyWindows.Where(window => window.Id != id).ToArray();
        if (enableMain) storyMainEnabled = true;
        if (window.Page == 15) BeginPartOneEnding();
    }
    internal void PresentStoryPage(ushort page) => PresentStoryWindow(1, page);
    internal void PresentStoryWindow(ushort pageCount, ushort firstPage)
    {
        if (CreateStoryText(pageCount, firstPage) is not { } window) return;
        storyWindows = [.. storyWindows, window];
        storyMainEnabled = false;
    }
    void PresentMessageBox(ushort titleId, ushort textId) => PresentAcknowledgement(titleId, textId, () => { });
    void PresentAcknowledgement(ushort titleId, ushort textId, Action complete)
    {
        if (modalStory is not null)
            throw new NotSupportedException("Native1058:1d72 nested modal acknowledgement requires its owning window continuation."); // recovery-guard: e1-level-cache-transition
        modalStory = new(textId, OriginalTextRecovery.Read(image, textId), OriginalTextRecovery.Read(image, titleId));
        finishStory = complete;
    }
    void BeginPartOneEnding()
    {
        if ((Data[0x4eb7] & 1) != 0) return;
        Data[0x4eb7] |= 1;
        Data[0x4d1a] |= 2;
        partOneEndingPhase = "save";
    }
}
