using System.Buffers.Binary;

namespace CastleOfTheWinds.Game;

public enum ExperienceCall : byte { RefreshStatus, LevelMessage, ChooseSpell, LearnMessage, RefreshMenu }
public readonly record struct ExperienceRequest(ExperienceCall Kind, ushort Value = 0, int[]? Choices = null);

public static class ExperienceRules
{
    // Native1090:2d0a truncates the product before dividing, not after.
    public static ushort KillAward(ushort basis, ushort pricingLevel, ushort discount) =>
        (ushort)(unchecked((ushort)(basis * unchecked((ushort)(100 - pricingLevel * discount)))) / 100);

    // Native1058:12a4 returns a32-bit threshold; the initial product and additions are16-bit.
    public static uint Threshold(ushort level, ushort pricingLevel, ushort difficulty)
    {
        ushort factor = unchecked((ushort)((pricingLevel - 1) * difficulty));
        uint threshold = unchecked((ushort)(factor + 30));
        for (int i = 0; i < (byte)level; i++) threshold = unchecked(threshold << 1);
        return unchecked(threshold - unchecked((ushort)(factor + 40)));
    }
    // Native1058:1398 through1459; dialog and learned-spell cost refresh are separate stages.
    public static void GainLevelStatistics(Span<byte> data)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected original data segment.", nameof(data));
        var healthRoll = OriginalRandomRules.Next(BinaryPrimitives.ReadUInt32LittleEndian(data[0x4eb2..]), 5);
        var manaRoll = OriginalRandomRules.Next(healthRoll.State, 4);
        int constitution = unchecked((sbyte)data[0x4cee]), intelligence = unchecked((sbyte)data[0x4ced]);
        int health = healthRoll.Value + 4 + (constitution > 56 ? (constitution - 56) / 4 : constitution < 32 ? (constitution - 32) / 4 : 0);
        int mana = manaRoll.Value + 2 + (intelligence > 64 ? (intelligence - 64) / 3 : intelligence < 32 ? (intelligence - 32) / 4 : 0);
        health = Math.Max(1, health); mana = Math.Max(1, mana);
        BinaryPrimitives.WriteUInt16LittleEndian(data[0x4cfc..], unchecked((ushort)(Word(data, 0x4cfc) + health)));
        BinaryPrimitives.WriteUInt16LittleEndian(data[0x4cfe..], unchecked((ushort)(Word(data, 0x4cfe) + health)));
        ushort maximumMana = unchecked((ushort)(Word(data, 0x4d02) + mana));
        BinaryPrimitives.WriteUInt16LittleEndian(data[0x4d00..], maximumMana); BinaryPrimitives.WriteUInt16LittleEndian(data[0x4d02..], maximumMana);
        BinaryPrimitives.WriteUInt16LittleEndian(data[0x4d04..], unchecked((ushort)(Word(data, 0x4d04) + 1)));
        BinaryPrimitives.WriteUInt32LittleEndian(data[0x4eb2..], manaRoll.State);
    }

    // Native1320/1398: callbacks represent synchronous presentation and the source spell dialog.
    public static void Award(byte[] data, uint award, Func<ExperienceRequest, int> call)
    {
        ArgumentNullException.ThrowIfNull(call);
        var progress = new ExperienceProgress(data, award, request => call(request));
        while (!progress.IsComplete)
            progress.Choose(call(new(ExperienceCall.ChooseSpell, progress.Level, progress.Choices.ToArray())));
    }

    public static bool CanAwardNextLevelsWithoutSpellChoice(ReadOnlySpan<byte> data, int awards)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected original data segment.", nameof(data));
        if (awards < 0) throw new ArgumentOutOfRangeException(nameof(awards));
        byte[] state = data.ToArray();
        var trace = OriginalRandomRules.Trace;
        OriginalRandomRules.Trace = null;
        try
        {
            for (int i = 0; i < awards; i++)
            {
                uint award = unchecked(Threshold(Word(state, 0x4d04), Word(state, 0x4c60), Word(state, 0xae)) -
                    BinaryPrimitives.ReadUInt32LittleEndian(state.AsSpan(0x4d06)));
                if (!new ExperienceProgress(state, award, _ => { }).IsComplete) return false;
            }
            return true;
        }
        finally { OriginalRandomRules.Trace = trace; }
    }

    public static void AwardToNextLevelWithoutSpellChoice(byte[] data, Action<ExperienceRequest> notify)
    {
        ArgumentNullException.ThrowIfNull(notify);
        if (!CanAwardNextLevelsWithoutSpellChoice(data, 1))
            throw new NotSupportedException("This level-up requires a pending spell-choice scheduler continuation."); // recovery-guard: e1-effect-103
        uint award = unchecked(Threshold(Word(data, 0x4d04), Word(data, 0x4c60), Word(data, 0xae)) -
            BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4d06)));
        Award(data, award, request => { notify(request); return 0; });
    }

    public static bool CanAwardWithoutLevelUp(ReadOnlySpan<byte> data, ushort award)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected original data segment.", nameof(data));
        uint total = unchecked(BinaryPrimitives.ReadUInt32LittleEndian(data[0x4d06..]) + award);
        return unchecked((short)Word(data, 0x4d04)) >= 29 || (int)total < (int)Threshold(Word(data, 0x4d04), Word(data, 0x4c60), Word(data, 0xae));
    }
    public static void AwardWithoutLevelUp(Span<byte> data, ushort award)
    {
        if (!CanAwardWithoutLevelUp(data, award)) throw new NotSupportedException("This experience award requires level-up integration."); // recovery-guard: e1-effect-103
        uint total = unchecked(BinaryPrimitives.ReadUInt32LittleEndian(data[0x4d06..]) + award);
        BinaryPrimitives.WriteUInt32LittleEndian(data[0x4d06..], total);
        if ((int)total > BinaryPrimitives.ReadInt32LittleEndian(data[0x4d0a..])) BinaryPrimitives.WriteUInt32LittleEndian(data[0x4d0a..], total);
    }

    // Native1090:224c effect8 and1058:14f8/155c drain current experience and reduce levels synchronously.
    internal static ushort[] DrainLifeExperience(Span<byte> data, int amount)
    {
        if (data.Length != 65536) throw new ArgumentException("Expected original data segment.", nameof(data));
        uint experience = unchecked(BinaryPrimitives.ReadUInt32LittleEndian(data[0x4d06..]) - unchecked((uint)amount));
        BinaryPrimitives.WriteUInt32LittleEndian(data[0x4d06..], experience);
        if ((int)experience <= 0) { data[0x4eb6] = 4; return []; }
        var levels = new List<ushort>();
        while (unchecked((short)Word(data, 0x4d04)) > 1 && (int)experience < (int)LevelLossThreshold(Word(data, 0x4d04), Word(data, 0x4c60), Word(data, 0xae)))
        {
            var health = OriginalRandomRules.Next(BinaryPrimitives.ReadUInt32LittleEndian(data[0x4eb2..]), 5);
            var mana = OriginalRandomRules.Next(health.State, 4);
            int healthLoss = health.Value + 4, manaLoss = mana.Value + 1;
            int constitution = unchecked((sbyte)data[0x4cee]), intelligence = unchecked((sbyte)data[0x4ced]);
            if (constitution > 56) healthLoss += (constitution - 56) / 4;
            if (intelligence > 64) manaLoss += (intelligence - 64) / 4;
            BinaryPrimitives.WriteUInt16LittleEndian(data[0x4cfc..], unchecked((ushort)(Word(data, 0x4cfc) - healthLoss)));
            BinaryPrimitives.WriteUInt16LittleEndian(data[0x4cfe..], unchecked((ushort)(Word(data, 0x4cfe) - healthLoss)));
            BinaryPrimitives.WriteUInt16LittleEndian(data[0x4d00..], unchecked((ushort)(Word(data, 0x4d00) - manaLoss)));
            BinaryPrimitives.WriteUInt16LittleEndian(data[0x4d02..], unchecked((ushort)(Word(data, 0x4d02) - manaLoss)));
            ushort level = unchecked((ushort)(Word(data, 0x4d04) - 1));
            BinaryPrimitives.WriteUInt16LittleEndian(data[0x4d04..], level);
            BinaryPrimitives.WriteUInt32LittleEndian(data[0x4eb2..], mana.State);
            StartingSpellRules.RefreshLearnedCosts(data.Slice(0x63a, 432), level);
            levels.Add(level);
            if (unchecked((short)Word(data, 0x4cfc)) < 1) data[0x4eb6] = 4;
        }
        return levels.ToArray();
    }

    internal static ushort[] DrainLifeExperienceToThreshold(Span<byte> data)
    {
        uint experience = BinaryPrimitives.ReadUInt32LittleEndian(data[0x4d06..]);
        uint threshold = LevelLossThreshold(Word(data, 0x4d04), Word(data, 0x4c60), Word(data, 0xae));
        return DrainLifeExperience(data, unchecked((int)(experience - threshold - 1)));
    }

    // Native1058:12e2 shifts level-1 times, unlike the separate level-up threshold.
    static uint LevelLossThreshold(ushort level, ushort pricingLevel, ushort difficulty)
    {
        ushort factor = unchecked((ushort)((pricingLevel - 1) * difficulty));
        uint threshold = unchecked((ushort)(factor + 30));
        for (int i = 1; i < (byte)level; i++) threshold = unchecked(threshold << 1);
        return unchecked(threshold - unchecked((ushort)(factor + 40)));
    }
    static ushort Word(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
}
