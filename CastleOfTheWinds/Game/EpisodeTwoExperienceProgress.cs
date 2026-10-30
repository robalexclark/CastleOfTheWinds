using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public sealed class EpisodeTwoExperienceProgress
{
    readonly byte[] data;
    readonly Action<ExperienceRequest> notify;
    int[] choices = [];
    public bool IsComplete { get; private set; }
    public ushort Level => Word(0x4e0a);
    public IReadOnlyList<int> Choices => Array.AsReadOnly(choices);

    public EpisodeTwoExperienceProgress(byte[] data, uint award, Action<ExperienceRequest>? notify = null)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected original data segment.", nameof(data));
        this.data = data;
        this.notify = notify ?? (_ => { });
        Put32(0x4e0c, unchecked(Read32(0x4e0c) + award));
        Advance();
    }

    public void Choose(int choice)
    {
        if (IsComplete || choices.Length == 0) throw new InvalidOperationException("No spell choice is pending.");
        if (!choices.Contains(choice)) throw new ArgumentOutOfRangeException(nameof(choice), "Spell is outside the offered choices.");
        choices = [];
        var learnedSlots = new short[10];
        for (int i = 0; i < learnedSlots.Length; i++)
            learnedSlots[i] = BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(0x73a + i * 2));
        SpellLearning learning = SpellLearningRules.Learn(data.AsSpan(0x558, 432), learnedSlots, choice, Level);
        for (int i = 0; i < learnedSlots.Length; i++)
            BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(0x73a + i * 2), learnedSlots[i]);
        if (learning.RefreshMenu) notify(new(ExperienceCall.RefreshMenu));
        notify(new(ExperienceCall.LearnMessage, learning.NameId));
        FinishLevel();
        Advance();
    }

    void Advance()
    {
        while (unchecked((short)Level) < 29 && (int)Read32(0x4e0c) >= (int)ExperienceRules.Threshold(
                   Level, Word(0x4d66), Word(0x00ae)))
        {
            GainLevelStatistics();
            notify(new(ExperienceCall.RefreshStatus, 0));
            notify(new(ExperienceCall.RefreshStatus, 1));
            notify(new(ExperienceCall.LevelMessage, Level));
            if (StartingSpellRules.HasLevelUpChoice(data.AsSpan(0x558, 432), Level))
            {
                choices = SpellLearningRules.Choices(data.AsSpan(0x558, 432), Level);
                return;
            }
            FinishLevel();
        }
        uint total = Read32(0x4e0c);
        if ((int)total > (int)Read32(0x4e10)) Put32(0x4e10, total);
        IsComplete = true;
    }

    void GainLevelStatistics()
    {
        uint random = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4fca));
        RandomStep healthRoll = EpisodeTwoRandomRules.Next(random, 5);
        RandomStep manaRoll = EpisodeTwoRandomRules.Next(healthRoll.State, 4);
        int constitution = unchecked((sbyte)data[0x4df4]);
        int intelligence = unchecked((sbyte)data[0x4df3]);
        int health = healthRoll.Value + 4 + (constitution > 56 ? (constitution - 56) >> 2 : constitution < 32 ? (constitution - 32) >> 2 : 0);
        int mana = manaRoll.Value + 2 + (intelligence > 64 ? (intelligence - 64) / 3 : intelligence < 32 ? (intelligence - 32) >> 2 : 0);
        health = Math.Max(1, health);
        mana = Math.Max(1, mana);
        Put(0x4e02, unchecked((ushort)(Word(0x4e02) + health)));
        Put(0x4e04, unchecked((ushort)(Word(0x4e04) + health)));
        ushort maximumMana = unchecked((ushort)(Word(0x4e08) + mana));
        Put(0x4e06, maximumMana);
        Put(0x4e08, maximumMana);
        Put(0x4e0a, unchecked((ushort)(Level + 1)));
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4fca), manaRoll.State);
    }

    void FinishLevel()
    {
        StartingSpellRules.RefreshLearnedCosts(data.AsSpan(0x558, 432), Level);
        int menuCount = 10;
        while (menuCount > 0 && BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(0x73a + (menuCount - 1) * 2)) == -1)
            menuCount--;
        Put(0x738, (ushort)menuCount);
        notify(new(ExperienceCall.RefreshMenu));
    }

    ushort Word(int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(offset));
    uint Read32(int offset) => BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(offset));
    void Put(int offset, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(offset), value);
    void Put32(int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(offset), value);
}
