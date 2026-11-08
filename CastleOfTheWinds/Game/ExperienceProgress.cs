using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

// Retains the original synchronous dialog boundary while the application waits for a choice.
public sealed class ExperienceProgress
{
    readonly byte[] data;
    readonly Action<ExperienceRequest> notify;
    readonly bool mayGainLevels;
    int[] choices = [];
    public bool IsComplete { get; private set; }
    public ushort Level => Word(0x4d04);
    public IReadOnlyList<int> Choices => Array.AsReadOnly(choices);

    internal (int[] Choices, bool Complete) Checkpoint() => (choices.ToArray(), IsComplete);
    internal void Restore((int[] Choices, bool Complete) checkpoint)
    {
        choices = checkpoint.Choices;
        IsComplete = checkpoint.Complete;
    }

    public ExperienceProgress(byte[] data, uint award, Action<ExperienceRequest> notify)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected original data segment.", nameof(data));
        ArgumentNullException.ThrowIfNull(notify); this.data = data; this.notify = notify;
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4d06), unchecked(BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4d06)) + award));
        mayGainLevels = unchecked((short)Level) < 29; Advance();
    }
    public void Choose(int choice)
    {
        if (IsComplete || choices.Length == 0) throw new InvalidOperationException("No spell choice is pending.");
        if (!choices.Contains(choice)) throw new ArgumentOutOfRangeException(nameof(choice), "Spell is outside the offered choices.");
        choices = [];
        var slots = new short[10];
        for (int i = 0; i < slots.Length; i++) slots[i] = BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(0x81c + i * 2));
        var learned = SpellLearningRules.Learn(data.AsSpan(0x63a, 432), slots, choice, Level);
        for (int i = 0; i < slots.Length; i++) BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(0x81c + i * 2), slots[i]);
        if (learned.RefreshMenu)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(0x81a), (ushort)(Array.FindLastIndex(slots, slot => slot >= 0) + 1));
            notify(new(ExperienceCall.RefreshMenu));
        }
        notify(new(ExperienceCall.LearnMessage, learned.NameId));
        FinishLevel(); Advance();
    }
    void FinishLevel()
    {
        StartingSpellRules.RefreshLearnedCosts(data.AsSpan(0x63a, 432), Level); notify(new(ExperienceCall.RefreshMenu));
    }
    void Advance()
    {
        if (mayGainLevels)
        {
            while (BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(0x4d06)) >= (int)ExperienceRules.Threshold(Level, Word(0x4c60), Word(0xae)))
            {
                ExperienceRules.GainLevelStatistics(data);
                notify(new(ExperienceCall.RefreshStatus, 0)); notify(new(ExperienceCall.RefreshStatus, 1)); notify(new(ExperienceCall.LevelMessage, Level));
                if (StartingSpellRules.HasLevelUpChoice(data.AsSpan(0x63a, 432), Level))
                {
                    choices = SpellLearningRules.Choices(data.AsSpan(0x63a, 432), Level); return;
                }
                FinishLevel();
            }
        }
        uint total = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4d06));
        if ((int)total > BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(0x4d0a))) BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4d0a), total);
        IsComplete = true;
    }
    ushort Word(int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(offset));
}
