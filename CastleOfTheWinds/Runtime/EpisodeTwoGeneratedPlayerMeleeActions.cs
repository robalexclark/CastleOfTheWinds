using System.Buffers.Binary;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal readonly record struct EpisodeTwoGeneratedMeleeResult(
    string AttackMessage, string? DeathMessage, bool Killed, ushort ExperienceAward, bool LevelUpPending);

internal static class EpisodeTwoGeneratedPlayerMeleeActions
{
    internal const string SourceHash = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e";
    static readonly byte[] LevelElevenBullMan = Convert.FromHexString(
        "0110390039003232ea650e0000007a090000020001ff2530ffff0000e865000000000400005204000081");
    internal static ushort KillAward(byte[] code, byte[] data, int speciesOffset)
    {
        uint basis = BinaryPrimitives.ReadUInt32LittleEndian(code.AsSpan(0x00C3 + speciesOffset));
        ushort multiplier = unchecked((ushort)(100 - Word(data, 0x4D66) * Word(data, 0x00AC)));
        return unchecked((ushort)(unchecked((ushort)(basis * multiplier)) / 100));
    }

    internal static string DeathMessage(NeImage image, ReadOnlySpan<byte> actor) =>
        EpisodeTwoPlayerAttackTextRecovery.ReadGeneratedMelee(image, actor[1], actor,
            actor[1] is 73 or 74 or 76 or 77 or 81 or 83 ? (ushort)0x72 : actor[1] is 21 or 23 ? (ushort)0x73 : (ushort)0x1d);

    internal static bool IsBrownBear(ReadOnlySpan<byte> actor) =>
        actor.Length == 42 && actor[1] == 100 && actor[18] == 2 &&
        actor[34..] is [2, 0x28, 0, 0x62, 4, 0x2a, 0, 0x61];

    internal static bool SupportsLevelEightCreature(ushort level, ReadOnlySpan<byte> actor) =>
        level == 8 &&
        (actor.Length == 38 && actor[1] == 0 && actor[18] == 1 &&
            actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("02000061")) ||
         actor.Length == 42 && actor[1] == 97 && actor[18] == 2 && actor[34] == 2 && actor[35] == 0x28 && actor[36] == 0 &&
            actor[37] == 0x32 && actor[38] == 2 && actor[39] == 0x2a && actor[40] == 0 && actor[41] == 0x81 ||
         IsBrownBear(actor));

    static bool IsYoungBlueDragon(ReadOnlySpan<byte> actor) =>
        actor.Length == 50 && actor[18] == 4 &&
        actor[1] == 41 && actor.Slice(34, 16).SequenceEqual(Convert.FromHexString("0228003202380071022c0091062a0051"));

    internal static bool SupportsLevelNineCreature(ushort level, ReadOnlySpan<byte> actor) =>
        level == 9 && (IsYoungBlueDragon(actor) || IsManticore(actor) || IsYoungAdultGreenDragon(actor)) ||
        level == 9 && actor.Length == 38 && actor[18] == 1 &&
        (actor[1] == 12 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("04000041")) ||
         actor[1] == 10 && actor[34..] is [2, 0, 0, 0x51] ||
         actor[1] == 65 && actor[34..] is [2, 6, 0, 0xa1] ||
         actor[1] == 83 && actor[34..] is [4, 0, 0, 0x41] ||
         actor[1] == 115 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("04400081")));

    internal static bool SupportsLevelSixTroll(ushort level, ReadOnlySpan<byte> actor) =>
        level == 6 && EpisodeTwoCreatureAttackActions.SupportsLevelSixTroll(actor);

    internal static bool IsTunnelWight(ReadOnlySpan<byte> actor) =>
        actor.Length == 46 && actor[1] == 77 && actor[18] == 3 &&
        actor[34..] is [5, 0x12, 4, 0x31, 5, 0x12, 4, 1, 5, 0x12, 4, 0x21];

    internal static bool SupportsNecromancer(ushort level, ReadOnlySpan<byte> actor) =>
        level is 18 or 21 or 26 or 27 && actor.Length == 38 && actor[1] == 5 && actor[18] == 1 && actor[20] == 1 &&
        actor[34..] is [2, 0, 0, 0x61];

    internal static bool SupportsFireElemental(ushort level, ReadOnlySpan<byte> actor) =>
        level is 21 or 27 && actor.Length == 38 && actor[1] == 111 && actor[18] == 1 && actor[20] == 1 &&
        actor[34..] is [6, 2, 0, 0x81];

    internal static bool SupportsFireGiant(ushort level, ReadOnlySpan<byte> actor) =>
        level == 24 && actor.Length == 42 && actor[1] == 135 && actor[18] == 2 && actor[20] == 1 &&
        actor[34..] is [14, 0, 0, 0x61, 6, 0x3b, 0, 0xa1] ||
        level is 18 or 25 or 27 && actor.Length == 42 && actor[1] == 21 && actor[18] == 2 && actor[20] == 1 &&
        actor[34..] is [10, 0, 0, 0x61, 4, 0x3b, 0, 0xa1];

    internal static bool SupportsSurtur(ushort level, ReadOnlySpan<byte> actor) =>
        level == 27 && actor.Length == 38 && actor[1] == 131 && actor[18] == 1 &&
        actor[34..] is [6, 0, 0, 0xa1];

    internal static bool SupportsSpikedDevil(ushort level, ReadOnlySpan<byte> actor) =>
        level is 16 or 18 or 19 or 25 or 26 or 27 && actor.Length == 42 && actor[1] == 118 && actor[18] == 2 && actor[20] == 2 &&
        actor[34..] is [4, 0x28, 0, 0x62, 6, 0x38, 0, 0xa1];

    internal static bool SupportsAbyssFiend(ushort level, ReadOnlySpan<byte> actor) =>
        level is 21 or 22 or 23 or 25 or 26 or 27 && actor.Length == 42 && actor[1] == 121 && actor[18] == 2 && actor[20] == 2 &&
        actor[34..] is [4, 0, 4, 0x41, 4, 0, 6, 0x61];

    internal static bool SupportsMarbleStatue(ushort level, ReadOnlySpan<byte> actor) =>
        level is 25 or 26 or 27 && actor.Length == 38 && actor[1] == 128 && actor[18] == 1 && actor[34..] is [4, 0, 0, 0x91];

    internal static bool SupportsFreshDeepDragon(ushort level, ReadOnlySpan<byte> actor) =>
        actor.Length == 50 && actor[18] == 4 && actor[20] == 2 &&
        (level == 15 && IsYoungAdultGreenDragon(actor) ||
         level is 17 or 21 or 26 && IsVeryOldRedDragon(actor) ||
         level == 20 && actor[1] == 42 && actor[34..] is [2, 0x28, 0, 0x42, 2, 0x38, 0, 0x81, 2, 0x2c, 0, 0xb1, 8, 0x2a, 0, 0x51] ||
         level is 19 or 26 && actor[1] == 40 && actor[34..] is [4, 0x28, 0, 0x82, 4, 0x38, 0, 0x81, 6, 0x2c, 0, 0x81, 16, 0x2a, 0, 0x61] ||
         level is 15 or 18 && actor[1] == 47 && actor[34..] is [2, 0x28, 0, 0x32, 2, 0x38, 0, 0x61, 2, 0x2c, 0, 0x81, 6, 0x2a, 0, 0x41] ||
         level is 5 or 6 or 16 or 26 && actor[1] == 48 && actor[34..] is [2, 0x28, 0, 0x42, 2, 0x38, 0, 0x81, 2, 0x2c, 0, 0xa1, 8, 0x2a, 0, 0x41] ||
         (level, actor[1]) is (20 or 21 or 25 or 27, 52) or (21 or 22 or 25, 58) && actor[34..] is [4, 0x28, 0, 0x72, 4, 0x38, 0, 0x71, 6, 0x2c, 0, 0x61, 16, 0x2a, 0, 0x51] ||
         level == 27 && actor[1] == 43 && actor[34..] is [2, 0x28, 0, 0x52, 2, 0x38, 0, 0x91, 4, 0x2c, 0, 0x61, 10, 0x2a, 0, 0x51] ||
         level == 27 && actor[1] == 49 && actor[34..] is [2, 0x28, 0, 0x52, 2, 0x38, 0, 0x91, 4, 0x2c, 0, 0x51, 10, 0x2a, 0, 0x41] ||
         level == 27 && actor[1] == 46 && actor[34..] is [4, 0x28, 0, 0x72, 4, 0x38, 0, 0x71, 6, 0x2c, 0, 0x71, 16, 0x2a, 0, 0x51] ||
         level is 12 or 20 or 25 && actor[1] == 37 && actor[34..] is [2, 0x28, 0, 0x62, 2, 0x38, 0, 0xa1, 4, 0x2c, 0, 0x71, 10, 0x2a, 0, 0x61] ||
         level == 24 && actor[1] == 38 && actor[34..] is [4, 0x28, 0, 0x42, 2, 0x38, 0, 0xc1, 4, 0x2c, 0, 0x81, 12, 0x2a, 0, 0x61] ||
         (level, actor[1]) is (15 or 18 or 22 or 27, 45) or (20 or 24 or 26, 51) or (27, 57) && actor[34..] is [4, 0x28, 0, 0x52, 4, 0x38, 0, 0x61, 6, 0x2c, 0, 0x51, 14, 0x2a, 0, 0x51] ||
         level is 20 or 22 && actor[1] == 43 && actor[34..] is [2, 0x28, 0, 0x52, 2, 0x38, 0, 0x91, 4, 0x2c, 0, 0x61, 10, 0x2a, 0, 0x51] ||
         (level, actor[1]) is (15, 50) or (24 or 25, 44) && actor[34..] is [4, 0x28, 0, 0x32, 2, 0x38, 0, 0xb1, 4, 0x2c, 0, 0x71, 12, 0x2a, 0, 0x51]);

    internal static bool SupportsAbyssWraith(ushort level, ReadOnlySpan<byte> actor) =>
        level is 19 or 20 or 25 && actor.Length == 42 && actor[1] == 82 && actor[18] == 2 &&
        actor[34..] is [9, 0x12, 4, 0x11, 7, 0x1c, 0, 0x41];

    internal static bool SupportsFreshLevelNineteenMelee(ushort level, ReadOnlySpan<byte> actor) =>
        level == 19 &&
        (IsHillGiant(actor) || IsBearMan(actor) ||
         actor.Length == 38 && actor[18] == 1 && (actor[1] == 4 && actor[34..] is [4, 0, 0, 0x62] ||
            actor[1] == 75 && actor[34..] is [4, 0, 0, 0x81] ||
            actor[1] == 0 && actor[34..] is [2, 0, 0, 0x61]) ||
         IsVeryOldRedDragon(actor) || IsCarrionCreeper(actor));

    internal static bool SupportsFreshLevelEighteenMelee(ushort level, ReadOnlySpan<byte> actor) =>
        level == 18 && actor.Length == 38 && actor[18] == 1 && actor[1] == 83 && actor[34..] is [4, 0, 0, 0x41] ||
        level == 18 && actor.Length == 42 && actor[18] == 2 &&
        (actor[1] == 132 && actor[34..] is [8, 0, 0, 0x81, 6, 0x3b, 0, 0x81] ||
         actor[1] == 23 && actor[34..] is [4, 0, 0, 0x81, 4, 0x3b, 0, 0x81] ||
         IsBearMan(actor));

    static bool IsWhiteWolf(ReadOnlySpan<byte> actor) =>
        actor.Length == 46 && actor[1] == 99 && actor[18] == 3 &&
        actor[34..] is [2, 0x28, 0, 0x52, 4, 0x2a, 0, 0x51, 4, 4, 0, 0x61];

    internal static bool IsVampire(ReadOnlySpan<byte> actor) =>
        actor.Length == 38 && actor[1] == 76 && actor[18] == 1 && actor[34..] is [5, 0x46, 5, 0x31];

    internal static bool SupportsFreshMidDungeonMelee(ushort level, ReadOnlySpan<byte> actor) =>
        level == 9 && IsBerserker(actor) ||
        level == 15 && EpisodeTwoCreatureAttackActions.SupportsLevelSixTroll(actor) ||
        level is 4 or 16 && actor.Length == 38 && actor[18] == 1 && actor[1] == 31 && actor[34..] is [2, 0x2a, 0, 0xa1] ||
        level == 17 && actor.Length == 38 && actor[18] == 1 && actor[1] == 110 && actor[34..] is [8, 0, 0, 0x81] ||
        level == 13 && actor.Length == 38 && actor[18] == 1 && actor[1] == 65 && actor[34..] is [2, 6, 0, 0xa1] ||
        level is 8 or 12 && IsGoblinFighter(actor) ||
        level == 6 && actor.Length == 38 && actor[1] == 4 && actor[18] == 1 && actor[34..] is [4, 0, 0, 0x62] ||
        level == 9 && (IsWalkingCorpse(actor) || IsWolfMan(actor)) ||
        level is 6 or 10 && IsBandit(actor) ||
        level == 11 && IsRatMan(actor) ||
        level is 11 or 13 && IsViper(actor) ||
        level is 18 or 19 && actor.Length == 42 && actor[1] == 24 && actor[18] == 2 &&
            actor[34..] is [6, 0, 0, 0x61, 6, 0x3b, 0, 0xa1] ||
        level is 7 or 10 or 11 or 17 or 18 && actor.Length == 38 && actor[1] == 3 && actor[18] == 1 && actor[34..] is [6, 0, 0, 0x61] ||
        level is 21 or 22 && actor.Length == 42 && actor[1] == 22 && actor[18] == 2 &&
            actor[34..] is [8, 0, 0, 0x61, 4, 0x3d, 0, 0xa1] ||
        level == 13 && actor.Length == 50 && actor[1] == 55 && actor[18] == 4 &&
            actor[34..] is [2, 0x28, 0, 0x52, 2, 0x38, 0, 0x91, 4, 0x2c, 0, 0x51, 10, 0x2a, 0, 0x41] ||
        level is 7 or 8 or 11 && actor.Length == 38 && actor[1] == 1 && actor[18] == 1 && actor[34..] is [2, 0, 0, 0x81] ||
        level is 4 or 14 or 16 or 22 or 27 && actor.Length == 46 && actor[1] == 78 && actor[18] == 3 &&
            actor[34..] is [7, 0x12, 4, 0x31, 7, 0x12, 4, 1, 7, 0x12, 4, 0x21] ||
        level is 11 or 13 or 20 && IsGelatinousGlob(actor) ||
        level is 11 or 12 or 18 or 22 && actor.Length == 42 && actor[1] == 80 && actor[18] == 2 &&
            actor[34..] is [5, 0x12, 4, 0x11, 3, 0x1c, 2, 0x41] ||
        level == 15 && IsAnimatedIronStatue(actor) ||
        level is 5 or 7 or 9 or 10 or 13 or 16 or 18 or 21 && IsEerieGhost(actor) ||
        level is 6 or 12 or 13 or 17 && IsHillGiant(actor) ||
        level is >= 6 and <= 9 && IsGrayWolf(actor) ||
        level is 2 or 3 or 4 or 5 or 6 or 8 or 9 or 13 && IsBrownBear(actor) ||
        level is 23 or 26 or 27 && IsVampire(actor) ||
        level is 21 or 27 && actor.Length == 38 && actor[18] == 1 && actor[1] == 112 && actor[34..] is [10, 0x40, 0, 0x61] ||
        level == 21 && actor.Length == 38 && actor[18] == 1 &&
            actor[1] == 126 && actor[34..] is [4, 0, 0, 0x71] ||
        level is 18 or 21 && actor.Length == 42 && actor[18] == 2 && actor[1] == 16 && actor[34..] is [4, 0, 0, 0x52, 4, 0, 0, 0x81] ||
        level is 9 or 16 && IsTunnelWight(actor) ||
        level is 9 or 11 or 12 or 13 or 15 or 25 && IsWhiteWolf(actor) ||
        level is 13 or 15 && IsBearMan(actor) ||
        level is 3 or 12 && IsGiantRedAnt(actor) ||
        level is 7 or 12 && IsYoungBlueDragon(actor) ||
        level is 8 or 13 or 18 && actor.Length == 38 && actor[18] == 1 && actor[1] == 114 && actor[34..] is [6, 0, 0, 0x61] ||
        level is 13 or 14 && actor.Length == 38 && actor[18] == 1 && actor[1] == 113 && actor[34..] is [6, 0, 0, 0x71] ||
        level is 12 or 23 or 27 && actor.Length == 38 && actor[1] == 0 && actor[18] == 1 && actor[34..] is [2, 0, 0, 0x61] ||
        level == 12 && actor.Length == 42 && actor[1] == 22 && actor[18] == 2 && actor[34..] is [8, 0, 0, 0x61, 4, 0x3d, 0, 0xa1] ||
        actor.Length >= 38 && actor.Length == 34 + actor[18] * 4 &&
        (level == 12 || level is 10 or 11 or 13 or 16 or 18 or 19 or 23 or 27 && actor[1] == 115 || level is 4 or 10 or 14 or 15 or 18 or 22 or 23 or 24 && actor[1] == 101 ||
         level is 9 or 21 && actor[1] == 109) &&
        (IsViper(actor) || IsGrayWolf(actor) || IsWildDog(actor) ||
         actor[1] == 101 && actor[34..] is [4, 0x28, 0, 0x42, 4, 0x2a, 0, 0x71] ||
         actor[1] == 105 && actor[34..] is [2, 0x2a, 0, 0x81] ||
         actor[1] == 109 && actor[34..] is [4, 0x40, 0, 0xa1] ||
         actor[1] == 8 && actor[34..] is [2, 0, 0, 0x31] || actor[1] == 83 && actor[34..] is [4, 0, 0, 0x41] ||
         actor[1] == 115 && actor[34..] is [4, 0x40, 0, 0x81] ||
         EpisodeTwoCreatureAttackActions.SupportsLevelSixTroll(actor) || IsTunnelWight(actor));

    static bool IsVeryOldRedDragon(ReadOnlySpan<byte> actor) =>
        actor.Length == 50 && actor[1] == 39 && actor[18] == 4 && actor[20] == 2 &&
        actor[34..] is [4, 0x28, 0, 0x62, 4, 0x38, 0, 0x71, 6, 0x2c, 0, 0x61, 14, 0x2a, 0, 0x61];

    static bool IsBerserker(ReadOnlySpan<byte> actor) =>
        actor.Length == 38 && actor[1] == 4 && actor[18] == 1 && actor[34..] is [4, 0, 0, 0x62];

    internal static bool SupportsImportedBerserker(byte[] data, ReadOnlySpan<byte> actor) =>
        data[0x4fce] == 1 && ItemStore.Word(data, 0x96) == 22 && IsBerserker(actor);

    internal static bool SupportsImportedDragon(byte[] data, ReadOnlySpan<byte> actor) =>
        data[0x4fce] == 1 && (ItemStore.Word(data, 0x96) == 17 && IsVeryOldRedDragon(actor) ||
            ItemStore.Word(data, 0x96) == 23 && actor.Length == 50 && actor[1] == 57 && actor[18] == 4 && actor[20] == 2 &&
            actor[34..] is [4, 0x28, 0, 0x52, 4, 0x38, 0, 0x61, 6, 0x2c, 0, 0x51, 14, 0x2a, 0, 0x51]);

    internal static bool SupportsImportedBearMan(byte[] data, ReadOnlySpan<byte> actor) =>
        data[0x4fce] == 1 && ItemStore.Word(data, 0x96) == 15 && IsBearMan(actor);

    static bool IsBearMan(ReadOnlySpan<byte> actor) =>
        actor.Length == 42 &&
        actor[1] == 15 && actor[18] == 2 && actor[34..] is [4, 0x28, 0, 0x42, 4, 0, 0, 0x71];

    internal static bool SupportsImportedIronStatue(byte[] data, ReadOnlySpan<byte> actor) =>
        data[0x4fce] == 1 && ItemStore.Word(data, 0x96) == 14 && IsAnimatedIronStatue(actor);

    static bool IsAnimatedIronStatue(ReadOnlySpan<byte> actor) =>
        actor.Length == 38 &&
        actor[1] == 127 && actor[18] == 1 && actor[34..] is [4, 0, 0, 0x81];

    internal static bool SupportsImportedCreeper(byte[] data, ReadOnlySpan<byte> actor) =>
        data[0x4fce] == 1 && ItemStore.Word(data, 0x96) == 12 && IsCarrionCreeper(actor);

    internal static bool SupportsImportedElemental(byte[] data, ReadOnlySpan<byte> actor) =>
        data[0x4fce] == 1 && actor.Length == 38 && actor[18] == 1 &&
        (ItemStore.Word(data, 0x96) == 13 && actor[1] == 109 && actor[34..] is [4, 0x40, 0, 0xa1] ||
         ItemStore.Word(data, 0x96) == 22 && actor[1] == 112 && actor[34..] is [10, 0x40, 0, 0x61]);

    internal static bool SupportsLevelTenBullMan(ushort level, ReadOnlySpan<byte> actor) =>
        level == 10 && actor.Length == 42 && actor[1] == 16 && actor[18] == 2 &&
        actor[34..] is [4, 0, 0, 0x52, 4, 0, 0, 0x81];

    internal static bool IsGiantRedAnt(ReadOnlySpan<byte> actor) =>
        actor.Length == 38 && actor[18] == 1 && actor[1] == 104 && actor[34..] is [2, 0x2a, 0, 0x81];

    internal static bool IsHillGiant(ReadOnlySpan<byte> actor) =>
        actor.Length == 42 && actor[18] == 2 && actor[1] == 23 && actor[34..] is [4, 0, 0, 0x81, 4, 0x3b, 0, 0x81];

    internal static bool SupportsFreshLevelTenMelee(ushort level, ReadOnlySpan<byte> actor) =>
        level == 10 && (IsViper(actor) || IsTunnelWight(actor) || EpisodeTwoCreatureAttackActions.SupportsLevelSixTroll(actor) ||
        IsHillGiant(actor) ||
        actor.Length == 50 && actor[1] == 35 && actor[18] == 4 &&
            actor[34..] is [2, 0x28, 0, 0x42, 2, 0x38, 0, 0x81, 2, 0x2c, 0, 0xa1, 6, 0x2a, 0, 0x61] ||
        actor.Length == 38 && actor[18] == 1 &&
        (actor[1] == 0 && actor[34..] is [2, 0, 0, 0x61] ||
         actor[1] == 1 && actor[34..] is [2, 0, 0, 0x81] ||
         actor[1] == 19 && actor[34..] is [6, 0, 0, 0x41] ||
         actor[1] == 8 && actor[34..] is [2, 0, 0, 0x31] ||
         actor[1] == 83 && actor[34..] is [4, 0, 0, 0x41] ||
         actor[1] == 104 && actor[34..] is [2, 0x2a, 0, 0x81] ||
         actor[1] == 13 && actor[34..] is [4, 0, 0, 0x51] ||
         actor[1] == 31 && actor[34..] is [2, 0x2a, 0, 0xa1] ||
         actor[1] == 126 && actor[34..] is [4, 0, 0, 0x71] ||
         actor[1] == 73 && actor[34..] is [2, 0, 0, 0x81]));

    internal static bool SupportsLevelSevenMelee(ushort level, ReadOnlySpan<byte> actor) =>
        level == 7 && (IsAnimatedWoodenStatue(actor) || IsBandit(actor) ||
        IsKobold(actor) || IsRatMan(actor) ||
        actor.Length == 38 && actor[1] == 72 && actor[18] == 1 && actor[34..] is [2, 0, 0, 0x61] ||
        actor.Length == 42 && actor[1] == 101 && actor[18] == 2 && actor[34..] is [4, 0x28, 0, 0x42, 4, 0x2a, 0, 0x71] ||
        IsWalkingCorpse(actor));

    internal static bool SupportsFreshSixOpponent(ushort level, ReadOnlySpan<byte> actor) =>
        level == 8 && (IsBandit(actor) || IsWhiteWolf(actor) ||
            actor.Length == 42 && actor[1] == 20 && actor[18] == 2 && actor[34..] is [4, 0, 0, 0x42, 4, 0, 0, 0x61]) ||
        level == 6 && (IsGoblinFighter(actor) || IsViper(actor) || IsWolfMan(actor) || IsTunnelWight(actor)) ||
        level is 6 or 8 && IsCarrionCreeper(actor) ||
        level is 6 or 8 or 11 && actor.Length == 38 && actor[18] == 1 && actor[1] == 19 && actor[34..] is [6, 0, 0, 0x41] ||
        level == 6 && (actor.Length == 38 && actor[18] == 1 &&
                       (actor[1] is 1 or 73 && actor[34..] is [2, 0, 0, 0x81] ||
                        actor[1] == 72 && actor[34..] is [2, 0, 0, 0x61] ||
                        actor[1] == 3 && actor[34..] is [6, 0, 0, 0x61] ||
                        actor[1] == 31 && actor[34..] is [2, 0x2a, 0, 0xa1] ||
                        actor[1] == 106 && actor[34..] is [2, 0x0a, 0, 0x81]) ||
                       actor.Length == 42 && actor[1] == 80 && actor[18] == 2 &&
                       actor[34..] is [5, 0x12, 4, 0x11, 3, 0x1c, 2, 0x41] ||
                       actor.Length == 42 && actor[1] == 97 && actor[18] == 2 &&
                       actor[34..] is [2, 0x28, 0, 0x32, 2, 0x2a, 0, 0x81]);

    internal static bool SupportsLevelSixPlayerMelee(ushort level, ReadOnlySpan<byte> actor) =>
        level == 6 && IsGoblinFighter(actor) ||
        level == 6 && actor.Length is 38 or 42 or 50 && actor[1] is 19 or 31 or 35 or 47 or 83 or 97 or 106 &&
        actor[18] is > 0 and <= 4 && actor.Length >= 34 + actor[18] * 4;

    internal static bool SupportsLevelElevenBullMan(ushort level, ReadOnlySpan<byte> actor) =>
        level == 11 && actor.SequenceEqual(LevelElevenBullMan);

    internal static bool SupportsIceDevil(ReadOnlySpan<byte> actor) =>
        actor.Length == 46 && actor[1] == 120 && actor[18] == 3 && actor[20] == 3 &&
        actor[34..] is [2, 0x28, 0, 0xa2, 4, 0x2a, 1, 0x41, 6, 0x38, 0, 0x51];

    internal static bool SupportsReturningHornedDevil(byte[] data, ReadOnlySpan<byte> actor) =>
        (data[0x4fce], ItemStore.Word(data, 0x96)) is (0, 17 or 19 or >= 21 and <= 27) or (1, 22) &&
        actor.Length == 46 && actor[1] == 119 && actor[18] == 3 && actor[20] == 3 &&
        actor[34..] is [4, 0x28, 0, 0x62, 2, 0x2a, 1, 0x81, 2, 0x38, 0, 0xa1];

    internal static bool SupportsLevelTwentyHornedDevil(ushort level, ReadOnlySpan<byte> actor) =>
        level == 20 && actor.Length == 46 && actor[1] == 119 && actor[18] == 3;

    internal static bool SupportsLevelTwentyStoneGiant(ushort level, ReadOnlySpan<byte> actor) =>
        level == 20 && actor.Length == 42 && actor[1] == 133 && actor[18] == 2 &&
        actor[34..] is [10, 0, 0, 0x61, 6, 0x3b, 0, 0xc1] ||
        level == 20 && actor.Length == 42 && actor[1] == 24 && actor[18] == 2 ||
        level is 20 or 25 && actor.Length == 46 && actor[1] == 79 && actor[18] == 3 &&
        actor.Slice(34, 12).SequenceEqual(Convert.FromHexString("091204310912040109120421"));

    internal static bool SupportsLevelFiveYoungAdultGreenDragon(ushort level, ReadOnlySpan<byte> actor) =>
        level == 5 && IsYoungAdultGreenDragon(actor);

    static bool IsYoungAdultGreenDragon(ReadOnlySpan<byte> actor) =>
        actor.Length == 50 && actor[1] == 54 && actor[18] == 4 &&
        actor.Slice(34, 16).SequenceEqual(Convert.FromHexString("0228004202380081022c00a1082a0041"));

    internal static bool SupportsLevelFiveGiantScorpion(ushort level, ReadOnlySpan<byte> actor) =>
        level == 5 && actor.Length == 38 && actor[1] == 106 && actor[18] == 1 &&
        actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("020a0081"));

    internal static bool SupportsFrostGiantOrMagmaElemental(ushort level, ReadOnlySpan<byte> actor) =>
        level == 22 && actor.Length == 42 && actor[1] == 134 && actor[18] == 2 && actor[34..] is [12, 0, 0, 0x61, 6, 0x3d, 0, 0xa1] ||
        level == 16 && actor.Length == 42 && actor[1] == 22 && actor[18] == 2 ||
        level is 17 or 24 && actor.Length == 38 && actor[1] == 113 && actor[18] == 1 && (level == 17 || actor[34..] is [6, 0, 0, 0x71]);

    internal static bool SupportsLevelFourteenThief(ushort level, ReadOnlySpan<byte> actor) =>
        level == 14 && actor.Length == 38 && actor[1] == 1 && actor[18] == 1 &&
        actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("02000081"));

    internal static bool IsEerieGhost(ReadOnlySpan<byte> actor) =>
        actor.Length == 42 && actor[1] == 74 && actor[18] == 2 && actor[34..] is [5, 0x12, 2, 1, 5, 0x12, 2, 0x31];

    internal static bool SupportsLevelThreeCarrionCreeper(ushort level, ReadOnlySpan<byte> actor) =>
        level == 3 && IsCarrionCreeper(actor);

    internal static bool IsCarrionCreeper(ReadOnlySpan<byte> actor) =>
        actor.Length == 38 && actor[1] == 95 && actor[18] == 1 &&
        actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("02000026"));

    internal static bool SupportsLevelThreeManticore(ushort level, ReadOnlySpan<byte> actor) =>
        level == 3 && IsManticore(actor);

    static bool IsManticore(ReadOnlySpan<byte> actor) =>
        actor.Length == 42 && actor[1] == 97 && actor[18] == 2 &&
        actor.Slice(34, 8).SequenceEqual(Convert.FromHexString("02280032022a0081"));

    internal static bool SupportsLevelThreeViper(ushort level, ReadOnlySpan<byte> actor) =>
        level == 3 && IsViper(actor);

    static bool IsWalkingCorpse(ReadOnlySpan<byte> actor) =>
        actor.Length == 38 && actor[1] == 73 && actor[18] == 1 && actor[34..] is [2, 0, 0, 0x81];

    static bool IsBandit(ReadOnlySpan<byte> actor) =>
        actor.Length == 42 && actor[1] == 2 && actor[18] == 2 &&
        actor[34..] is [4, 0, 0, 0x41, 2, 0x45, 0, 0x61];

    static bool IsWolfMan(ReadOnlySpan<byte> actor) =>
        actor.Length == 42 && actor[18] == 2 && actor[1] == 14 && actor[34..] is [4, 0x28, 0, 0x32, 4, 0, 0, 0x61];

    static bool IsKobold(ReadOnlySpan<byte> actor) =>
        actor.Length == 38 && actor[1] == 9 && actor[18] == 1 && actor[34..] is [2, 0, 0, 0x41];

    static bool IsRatMan(ReadOnlySpan<byte> actor) =>
        actor.Length == 38 && actor[1] == 13 && actor[18] == 1 && actor[34..] is [4, 0, 0, 0x51];

    static bool IsViper(ReadOnlySpan<byte> actor) =>
        actor.Length == 42 && actor[1] == 30 && actor[18] == 2 &&
        actor.Slice(34, 8).SequenceEqual(Convert.FromHexString("022a0061020a0081"));

    internal static bool SupportsLevelThreeGlob(ushort level, ReadOnlySpan<byte> actor) =>
        level == 3 && IsGelatinousGlob(actor);

    static bool IsGelatinousGlob(ReadOnlySpan<byte> actor) =>
        actor.Length == 38 && actor[1] == 66 && actor[18] == 1 &&
        actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("04000041"));

    internal static bool SupportsAdjacentGoblin(byte[] data, ReadOnlySpan<byte> actor) =>
        (ItemStore.Word(data, 0x96), data[0x4fce]) is (7, 1) or (2, 0) && actor.Length == 38 && actor[1] == 8 &&
        actor[18] == 1 && actor[34..] is [2, 0, 0, 0x31] &&
        Math.Abs(actor[22] - data[0x4e22]) <= 1 && Math.Abs(actor[23] - data[0x4e23]) <= 1;

    internal static bool SupportsLevelThreeGoblinFighter(ushort level, ReadOnlySpan<byte> actor) =>
        level == 3 && IsGoblinFighter(actor);

    static bool IsGoblinFighter(ReadOnlySpan<byte> actor) =>
        actor.Length == 38 && actor[1] == 12 && actor[18] == 1 &&
        actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("04000041"));

    internal static bool SupportsLevelThreeWildDog(ushort level, ReadOnlySpan<byte> actor) =>
        level is 3 or 6 or 8 or 10 && IsWildDog(actor);

    static bool IsWildDog(ReadOnlySpan<byte> actor) =>
        actor.Length == 42 && actor[1] == 94 && actor[18] == 2 &&
        actor.Slice(34, 8).SequenceEqual(Convert.FromHexString("02280042022a0061"));

    internal static bool SupportsLevelThreeGrayWolf(ushort level, ReadOnlySpan<byte> actor) =>
        level == 3 && IsGrayWolf(actor);

    static bool IsGrayWolf(ReadOnlySpan<byte> actor) =>
        actor.Length == 42 && actor[1] == 98 && actor[18] == 2 &&
        actor.Slice(34, 8).SequenceEqual(Convert.FromHexString("02280052042a0041"));

    internal static bool SupportsLevelThreeTrapdoorSpider(ushort level, ReadOnlySpan<byte> actor) =>
        level is 3 or 6 && actor.Length == 38 && actor[1] == 105 && actor[18] == 1 &&
        actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("022a0081"));

    internal static bool SupportsLevelThreeAnimatedWoodenStatue(ushort level, ReadOnlySpan<byte> actor) =>
        level == 3 && IsAnimatedWoodenStatue(actor);

    static bool IsAnimatedWoodenStatue(ReadOnlySpan<byte> actor) =>
        actor.Length == 38 && actor[1] == 129 && actor[18] == 1 &&
        actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("04000061"));

    internal static bool SupportsLevelThreeGiantBat(ushort level, ReadOnlySpan<byte> actor) =>
        level is 3 or 5 or 6 or 8 && actor.Length == 38 && actor[1] == 96 && actor[18] == 1 && actor[26] == 0 &&
        actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("022a0021"));

    internal static bool SupportsLevelFourGiantBat(ushort level, ReadOnlySpan<byte> actor) =>
        level == 4 && actor.Length == 38 && actor[1] == 96 && actor[18] == 1 && actor[26] == 0 &&
        actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("022a0021"));

    internal static bool SupportsLevelThreeSneakThief(ushort level, ReadOnlySpan<byte> actor) =>
        level == 3 && actor.Length == 38 && actor[1] == 1 && actor[18] == 1 &&
        actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("02000081"));

    internal static bool SupportsLevelFourSneakThief(ushort level, ReadOnlySpan<byte> actor) =>
        level == 4 && actor.Length == 38 && actor[1] == 1 && actor[18] == 1 &&
        actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("02000081"));

    internal static bool SupportsLevelThreeCapturedMeleeRecords(ushort level, ReadOnlySpan<byte> actor) => level == 3 &&
        (IsKobold(actor) || IsWhiteWolf(actor) || IsRatMan(actor) ||
         actor.Length == 38 && actor[18] == 1 &&
            (actor[1] == 1 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("02000081")) ||
             actor[1] == 3 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("06000061")) ||
             actor[1] == 106 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("020a0081")) ||
             actor[1] == 95 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("02000026")) ||
             actor[1] == 104 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("022a0081")) ||
             actor[1] == 31 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("022a00a1")) ||
             actor[1] == 72 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("02000061")) ||
             actor[1] == 8 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("02000031")) ||
             actor[1] == 10 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("02000051")) ||
             actor[1] == 65 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("020600a1")) ||
             actor[1] == 19 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("06000041")) ||
             actor[1] == 29 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("022a0051")) ||
             actor[1] == 31 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("022a00a1")) ||
             actor[1] == 73 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("02000081")) ||
             actor[1] == 83 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("04000041")) ||
             actor[1] == 93 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("022a0021")) ||
             actor[1] == 106 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("020a0081")) ||
             actor[1] == 104 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("022a0081")) ||
             actor[1] == 115 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("04400081"))) ||
         IsEerieGhost(actor) ||
         actor.Length == 42 && (actor[1] == 2 && actor[18] == 2 && actor.Slice(34, 8).SequenceEqual(Convert.FromHexString("0400004102450061")) ||
                                actor[1] == 80 && actor[18] == 2 && actor[34..] is [5, 0x12, 4, 0x11, 3, 0x1c, 2, 0x41] ||
                                actor[1] == 20 && actor[18] == 2 && actor.Slice(34, 8).SequenceEqual(Convert.FromHexString("0400004204000061")) ||
                                actor[1] == 14 && actor[18] == 2 && actor.Slice(34, 8).SequenceEqual(Convert.FromHexString("0428003204000061")) ||
                                actor[1] == 101 && actor[18] == 2 && actor.Slice(34, 8).SequenceEqual(Convert.FromHexString("04280042042a0071")) ||
                                actor[1] == 100 && actor[18] == 2 && actor.Slice(34, 8).SequenceEqual(Convert.FromHexString("02280062042a0061"))) ||
         actor.Length == 50 && actor[18] == 4 &&
            (actor[1] == 35 && actor.Slice(34, 16).SequenceEqual(Convert.FromHexString("0228004202380081022c00a1062a0061")) ||
             IsYoungBlueDragon(actor) ||
             actor[1] == 47 && actor.Slice(34, 16).SequenceEqual(Convert.FromHexString("0228003202380061022c0081062a0041")) ||
             actor[1] == 53 && actor.Slice(34, 16).SequenceEqual(Convert.FromHexString("0228003202380061022c0081062a0041"))));

    internal static bool SupportsLevelFourCapturedMeleeRecords(ushort level, ReadOnlySpan<byte> actor) => level == 4 &&
        (IsBandit(actor) || IsWhiteWolf(actor) || actor.Length == 38 && actor[18] == 1 &&
            (actor[1] == 1 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("02000081")) ||
             actor[1] == 3 && actor[34..] is [6, 0, 0, 0x61] ||
             actor[1] == 8 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("02000031")) ||
             IsKobold(actor) || IsRatMan(actor) ||
             actor[1] == 12 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("04000041")) ||
             actor[1] == 19 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("06000041")) ||
             actor[1] == 10 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("02000051")) ||
             actor[1] == 29 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("022a0051")) ||
             actor[1] == 73 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("02000081")) ||
             actor[1] == 83 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("04000041")) ||
             actor[1] == 65 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("020600a1")) ||
             actor[1] == 126 && actor[34..] is [4, 0, 0, 0x71] ||
             actor[1] == 129 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("04000061")) ||
             actor[1] == 93 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("022a0021")) ||
             actor[1] == 106 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("020a0081")) ||
             actor[1] == 95 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("02000026")) ||
             actor[1] == 104 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("022a0081")) ||
             actor[1] == 31 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("022a00a1")) ||
             actor[1] == 72 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("02000061")) ||
             actor[1] == 115 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("04400081"))) ||
         actor.Length == 42 && actor[18] == 2 &&
            (actor[1] == 20 && actor.Slice(34, 8).SequenceEqual(Convert.FromHexString("0400004204000061")) ||
             IsWolfMan(actor) ||
             actor[1] == 30 && actor.Slice(34, 8).SequenceEqual(Convert.FromHexString("022a0061020a0081")) ||
             actor[1] == 97 && actor.Slice(34, 8).SequenceEqual(Convert.FromHexString("02280032022a0081")) ||
             actor[1] == 98 && actor.Slice(34, 8).SequenceEqual(Convert.FromHexString("02280052042a0041")) ||
             actor[1] == 100 && actor.Slice(34, 8).SequenceEqual(Convert.FromHexString("02280062042a0061"))) ||
         actor.Length == 38 && actor[1] == 105 && actor[18] == 1 &&
            actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("022a0081")) ||
         actor.Length == 50 && actor[1] == 54 && actor[18] == 4 &&
            actor.Slice(34, 16).SequenceEqual(Convert.FromHexString("0228004202380081022c00a1082a0041")) ||
         actor.Length == 50 && actor[1] == 47 && actor[18] == 4 &&
            actor.Slice(34, 16).SequenceEqual(Convert.FromHexString("0228003202380061022c0081062a0041")));

    internal static bool SupportsLevelFiveCapturedMeleeRecords(ushort level, ReadOnlySpan<byte> actor) => level == 5 &&
        (IsGrayWolf(actor) || IsWhiteWolf(actor) || IsYoungBlueDragon(actor) || IsGiantRedAnt(actor) || IsCarrionCreeper(actor) || actor.Length == 38 && actor[18] == 1 &&
            (actor[1] == 3 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("06000061")) ||
             actor[1] == 1 && actor[34..] is [2, 0, 0, 0x81] ||
             actor[1] == 65 && actor[34..] is [2, 6, 0, 0xa1] ||
             actor[1] == 19 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("06000041")) ||
             IsKobold(actor) || IsRatMan(actor) || IsWalkingCorpse(actor) ||
             actor[1] == 8 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("02000031")) ||
             actor[1] == 12 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("04000041")) ||
             actor[1] == 4 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("04000062")) ||
             actor[1] == 10 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("02000051")) ||
             actor[1] == 31 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("022a00a1")) ||
             actor[1] == 66 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("04000041")) ||
             actor[1] == 29 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("022a0051")) ||
             actor[1] == 93 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("022a0021")) ||
             actor[1] == 106 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("020a0081")) ||
             actor[1] == 73 && actor[34..] is [2, 0, 0, 0x81] ||
             actor[1] == 83 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("04000041")) ||
             actor[1] == 105 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("022a0081")) ||
             actor[1] == 115 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("04400081")) ||
             actor[1] == 126 && actor.Slice(34, 4).SequenceEqual(Convert.FromHexString("04000071"))) ||
         actor.Length == 42 && actor[18] == 2 &&
            (actor[1] == 2 && actor.Slice(34, 8).SequenceEqual(Convert.FromHexString("0400004102450061")) ||
             actor[1] == 80 && actor[34..] is [5, 0x12, 4, 0x11, 3, 0x1c, 2, 0x41] ||
             actor[1] == 14 && actor.Slice(34, 8).SequenceEqual(Convert.FromHexString("0428003204000061")) ||
             actor[1] == 15 && actor.Slice(34, 8).SequenceEqual(Convert.FromHexString("0428004204000071")) ||
             actor[1] == 74 && actor.Slice(34, 8).SequenceEqual(Convert.FromHexString("0512020105120231")) ||
             actor[1] == 94 && actor[34..] is [2, 0x28, 0, 0x42, 2, 0x2a, 0, 0x61] ||
             actor[1] == 100 && actor.Slice(34, 8).SequenceEqual(Convert.FromHexString("02280062042a0061")) ||
             actor[1] == 101 && actor.Slice(34, 8).SequenceEqual(Convert.FromHexString("04280042042a0071"))) ||
         actor.Length == 50 && actor[18] == 4 &&
            (actor[1] == 35 && actor.Slice(34, 16).SequenceEqual(Convert.FromHexString("0228004202380081022c00a1062a0061")) ||
             actor[1] == 47 && actor.Slice(34, 16).SequenceEqual(Convert.FromHexString("0228003202380061022c0081062a0041")) ||
             actor[1] == 53 && actor.Slice(34, 16).SequenceEqual(Convert.FromHexString("0228003202380061022c0081062a0041"))));



    internal static EpisodeTwoGeneratedMeleeResult Run(NeImage image, byte[] data, byte[] actor, ItemStore items)
    {
        ushort level = Word(data, 0x0096);
        bool newPlayerLevelThreeDragon = level == 3 && actor.Length == 50 && actor[1] == 36 &&
            Word(actor, 10) is 0x0f or 0x010f && data[0x4fce] == 0 && Word(data, 0x0092) == 1 &&
            Word(data, 0x0090) == 2 && Word(data, 0x0094) == 0;
        bool levelTwentyHornedDevil = SupportsLevelTwentyHornedDevil(level, actor);
        bool levelTwentyStoneGiant = SupportsLevelTwentyStoneGiant(level, actor);
        bool levelFiveYoungAdultGreenDragon = SupportsLevelFiveYoungAdultGreenDragon(level, actor);
        bool levelFiveGiantScorpion = SupportsLevelFiveGiantScorpion(level, actor);
        bool levelFourteenThief = SupportsLevelFourteenThief(level, actor);
        bool levelThreeCarrionCreeper = SupportsLevelThreeCarrionCreeper(level, actor);
        bool levelThreeManticore = SupportsLevelThreeManticore(level, actor);
        bool levelThreeViper = SupportsLevelThreeViper(level, actor);
        bool levelThreeGlob = SupportsLevelThreeGlob(level, actor);
        bool levelThreeGoblinFighter = SupportsLevelThreeGoblinFighter(level, actor);
        bool levelThreeWildDog = SupportsLevelThreeWildDog(level, actor);
        bool levelThreeGrayWolf = SupportsLevelThreeGrayWolf(level, actor);
        bool levelThreeTrapdoorSpider = SupportsLevelThreeTrapdoorSpider(level, actor);
        bool levelThreeAnimatedWoodenStatue = SupportsLevelThreeAnimatedWoodenStatue(level, actor);
        bool levelThreeGiantBat = SupportsLevelThreeGiantBat(level, actor);
        bool levelFourGiantBat = SupportsLevelFourGiantBat(level, actor);
        bool levelThreeSneakThief = SupportsLevelThreeSneakThief(level, actor);
        bool levelFourSneakThief = SupportsLevelFourSneakThief(level, actor);
        bool levelThreeCapturedMeleeRecord = SupportsLevelThreeCapturedMeleeRecords(level, actor);
        bool levelFourCapturedMeleeRecord = SupportsLevelFourCapturedMeleeRecords(level, actor);
        bool levelFiveCapturedMeleeRecord = SupportsLevelFiveCapturedMeleeRecords(level, actor);
        bool levelNineCreature = SupportsLevelNineCreature(level, actor);
        bool freshTenTarget = data[0x4fce] == 0 && SupportsFreshLevelTenMelee(level, actor);
        bool freshFrostOrMagma = level is 22 or 24 && data[0x4fce] == 0 && SupportsFrostGiantOrMagmaElemental(level, actor);
        bool hornedDevil = SupportsReturningHornedDevil(data, actor);
        bool freshDeepTarget = data[0x4fce] == 0 && (freshFrostOrMagma || level == 11 && (IsHillGiant(actor) || IsGiantRedAnt(actor)) || SupportsFreshMidDungeonMelee(level, actor) ||
            level is 14 or 16 && IsCarrionCreeper(actor) ||
            level is 15 or 16 or >= 21 and <= 27 && SupportsIceDevil(actor) ||
            levelTwentyStoneGiant ||
            SupportsFreshLevelEighteenMelee(level, actor) || SupportsFreshLevelNineteenMelee(level, actor) ||
            hornedDevil || SupportsNecromancer(level, actor) || SupportsFireElemental(level, actor) || SupportsFireGiant(level, actor) || SupportsSurtur(level, actor) || SupportsAbyssWraith(level, actor) || SupportsSpikedDevil(level, actor) || SupportsAbyssFiend(level, actor) || SupportsMarbleStatue(level, actor) || SupportsFreshDeepDragon(level, actor));
        bool importedElemental = SupportsImportedElemental(data, actor);
        bool importedCreeperOrStatue = SupportsImportedCreeper(data, actor) || SupportsImportedIronStatue(data, actor);
        bool importedBerserker = SupportsImportedBerserker(data, actor);
        bool importedBearOrDragon = SupportsImportedBearMan(data, actor) || SupportsImportedDragon(data, actor);
        bool freshSixOpponent = data[0x4fce] == 0 && SupportsFreshSixOpponent(level, actor);
        bool levelSevenMelee = data[0x4fce] == 0 && SupportsLevelSevenMelee(level, actor);
        bool levelSixPlayerMelee = level is 6 or 8 && data[0x4fce] == 0 && levelThreeGiantBat || freshSixOpponent || hornedDevil || importedBerserker || importedBearOrDragon || importedCreeperOrStatue || importedElemental || SupportsLevelTenBullMan(level, actor) || freshTenTarget || freshDeepTarget || level is 26 or 27 && data[0x4fce] == 1 && SupportsAbyssFiend(level, actor) || SupportsLevelSixPlayerMelee(level, actor) || level is 6 or 8 or 10 && (levelThreeWildDog || levelThreeTrapdoorSpider);
        bool adjacentGoblin = SupportsAdjacentGoblin(data, actor);
        bool stairOpponent = level == 4 && data[0x4fce] == 1 && actor.Length == 42 && actor[1] == 2 &&
            actor[18] == 2 && actor[34..] is [4, 0, 0, 0x41, 2, 0x45, 0, 0x61] &&
            actor[22] == data[0x4e22] && actor[23] == data[0x4e23];
        bool supportedSpecies = actor.Length is 38 or 50 &&
            (levelThreeSneakThief || levelFourSneakThief ||
             level == 3 && actor[1] == 36 ||
             levelThreeAnimatedWoodenStatue || levelThreeGiantBat || levelFourGiantBat || levelThreeCapturedMeleeRecord ||
            levelFourCapturedMeleeRecord) || levelFiveCapturedMeleeRecord ||
            SupportsLevelSixTroll(level, actor) || levelSixPlayerMelee || levelNineCreature || levelTwentyHornedDevil || levelTwentyStoneGiant || levelFiveYoungAdultGreenDragon || levelFiveGiantScorpion || levelFourteenThief || levelThreeCarrionCreeper || levelThreeManticore;
        ushort flags = Word(actor, 10), health = Word(actor, 2), maximumHealth = Word(actor, 4);
        bool killed = false;
        bool levelUpPending = false;
        ushort experienceAward = 0;
        bool levelEightCreature = SupportsLevelEightCreature(level, actor);
        bool sleepingTarget = (freshDeepTarget && level == 25 && IsWhiteWolf(actor) ||
            levelThreeManticore && data[0x4fce] == 0 && flags == 0x386) &&
            (flags & ~0x100) is 0x286 or 0x287 && EpisodeTwoStartSession.HasSleepTimer(data, actor);
        bool levelSixTroll = SupportsLevelSixTroll(level, actor) ||
            level is 7 or 8 or 9 or 11 && data[0x4fce] == 0 && EpisodeTwoCreatureAttackActions.SupportsLevelSixTroll(actor);
        bool frostGiantOrElemental = SupportsFrostGiantOrMagmaElemental(level, actor);
        bool iceDevil = SupportsIceDevil(actor);
        supportedSpecies |= adjacentGoblin || stairOpponent || frostGiantOrElemental || iceDevil;
        bool levelElevenBullMan = SupportsLevelElevenBullMan(level, actor);
        if (image.Sha256 != SourceHash || level is not (3 or 4 or 5) && !adjacentGoblin && !iceDevil && !frostGiantOrElemental && !levelFourteenThief && !levelEightCreature && !levelSixTroll && !levelSevenMelee && !levelSixPlayerMelee && !levelNineCreature && !levelElevenBullMan && !levelTwentyHornedDevil && !levelTwentyStoneGiant ||
            !adjacentGoblin && !(levelNineCreature && actor[1] is 10 or 12 or 41 or 54 or 65 or 83 or 97 or 115 && data[0x4fce] == 0) && !freshDeepTarget && !freshTenTarget && !(levelSixTroll && data[0x4FCE] == 0) &&
            data[0x4FCE] != 1 && !levelSevenMelee && !freshSixOpponent && !newPlayerLevelThreeDragon && !levelFiveYoungAdultGreenDragon && !levelFiveGiantScorpion && !levelThreeSneakThief && !levelThreeCarrionCreeper && !levelThreeManticore && !levelThreeViper && !levelThreeGlob && !levelThreeGoblinFighter && !levelThreeWildDog && !levelThreeGrayWolf && !levelThreeTrapdoorSpider && !levelThreeAnimatedWoodenStatue && !levelThreeGiantBat && !levelFourGiantBat && !levelThreeCapturedMeleeRecord && !levelFourCapturedMeleeRecord && !levelFiveCapturedMeleeRecord ||
            !supportedSpecies && !levelFourteenThief && !levelEightCreature && !levelSixTroll && !levelSevenMelee && !levelSixPlayerMelee && !levelNineCreature && !levelElevenBullMan && !levelTwentyHornedDevil && !levelTwentyStoneGiant && !levelThreeSneakThief && !levelFourSneakThief && !levelThreeManticore && !levelThreeViper && !levelThreeGlob && !levelThreeGoblinFighter && !levelThreeWildDog && !levelThreeGrayWolf && !levelThreeTrapdoorSpider && !levelThreeAnimatedWoodenStatue && !levelThreeGiantBat && !levelFourGiantBat && !levelThreeCapturedMeleeRecord && !levelFourCapturedMeleeRecord && !levelFiveCapturedMeleeRecord ||
            !newPlayerLevelThreeDragon && !sleepingTarget && flags is not (0x0e or 0x0f) && !(actor[1] == 65 && flags == 0x05) &&
                !(importedBerserker && flags is 0x10f or 0x87 or 0x187) &&
                !(level == 26 && data[0x4fce] == 1 && flags == 0x10f && SupportsAbyssFiend(level, actor)) &&
                !((importedBearOrDragon || hornedDevil) && flags == 0x10f) &&
                !(importedElemental && flags == 0x10f) &&
                !(SupportsImportedIronStatue(data, actor) && flags == 0x10e) &&
                !(importedCreeperOrStatue && flags is 0x10f or 0x87 or 0x187) &&
                !(levelNineCreature && data[0x4fce] == 0 && actor[1] == 12 && (flags & ~0x100) == 0x87) &&
                !(levelNineCreature && actor[1] == 54 && flags == 0x87) &&
                !(levelFiveYoungAdultGreenDragon && data[0x4fce] == 0 && flags == 0x010f) &&
                !(level is 3 or 4 or 5 or 13 && data[0x4fce] == 0 && actor[1] == 65 && flags is 0x0105 or 0x0185) &&
                !((levelNineCreature || level == 5 && data[0x4fce] == 0) && actor[1] == 65 && flags == 0x85) &&
                !(SupportsLevelTenBullMan(level, actor) && flags is 0x87 or 0x187 or 0x10f) &&
                !((levelNineCreature || freshTenTarget || level == 4 && data[0x4fce] == 0) && actor[1] == 83 && flags is 0x87 or 0x0187) &&
                // Rendering the landing marks visible opponents as seen before the next attack.
                !(freshDeepTarget && level == 11 && actor[1] == 3 && flags == 0x010e) &&
                !(freshDeepTarget && level == 10 && IsBandit(actor) && flags == 0x010e) &&
                !(freshDeepTarget && level == 13 && IsHillGiant(actor) && flags == 0x010e) &&
                !(freshDeepTarget && level is 13 or 24 && actor[1] == 113 && flags == 0x010e) &&
                !(level is 3 or 4 or 5 && data[0x4fce] == 0 && actor[1] == 115 && flags == 0x010f) &&
                !(level == 3 && data[0x4fce] == 0 && IsRatMan(actor) && flags == 0x010e) &&
                !(levelThreeGlob && data[0x4fce] == 0 && flags == 0x010f) &&
                !(level == 3 && data[0x4fce] == 0 && (actor[1] == 19 || IsWalkingCorpse(actor)) && flags is 0x010e or 0x0187) &&
                !(level == 3 && data[0x4fce] == 0 && (IsWalkingCorpse(actor) || actor[1] == 20 || IsWolfMan(actor) || levelThreeAnimatedWoodenStatue) && flags == 0x010f) &&
                !(level == 3 && data[0x4fce] == 0 && (IsKobold(actor) || IsCarrionCreeper(actor) || levelThreeViper) && flags is 0x010f or 0x0187) &&
                !(levelFourSneakThief && data[0x4fce] == 0 && flags is 0x050f or 0x0587) &&
                !(level == 4 && data[0x4fce] == 0 && (IsBandit(actor) && flags is 0x010f or 0x0187 || IsManticore(actor) && flags == 0x0187)) &&
                !(level == 4 && data[0x4fce] == 0 && actor[1] is 3 or 19 or 47 && flags == 0x010f) &&
                !(level == 4 && data[0x4fce] == 0 && IsGoblinFighter(actor) && flags == 0x050f) &&
                !(level == 4 && data[0x4fce] == 0 && (IsRatMan(actor) && flags == 0x050f || IsCarrionCreeper(actor) && flags is 0x050f or 0x0587) &&
                    Word(actor, 22) == Word(data, 0x4e22) && data[0xcf2 + (actor[22] * 64 + actor[23]) * 3] == 18) &&
                !(level == 4 && data[0x4fce] == 0 && actor[1] is 9 or 13 or 104 && flags is 0x010f or 0x0187) &&
                !(level == 4 && data[0x4fce] == 0 && actor[1] is 12 or 14 or 29 or 30 or 73 or 83 or 97 or 98 or 99 or 104 or 106 && flags is 0x010e or 0x010f) &&
                !(level == 4 && data[0x4fce] == 0 && IsAnimatedWoodenStatue(actor) && flags is 0x010f or 0x0187) &&
                !(level == 4 && data[0x4fce] == 0 && actor[1] == 105 && flags is 0x010f or 0x0087 or 0x0187) &&
                !(level == 4 && data[0x4fce] == 0 && (actor[1], flags) is (20 or 29 or 98, 0x0087) or (31, 0x010e) or (93, 0x010f or 0x0187)) &&
                !(level == 4 && data[0x4fce] == 0 && actor[1] is 1 or 106 && (flags & ~0x100) == 0x87) &&
                !(level == 4 && data[0x4fce] == 0 && actor[1] is 12 or 14 or 29 or 30 or 98 && flags == 0x0187) &&
                !(levelSevenMelee && actor[1] == 101 && (flags & ~0x100) is 0x0e or 0x87) &&
                !(levelSevenMelee && (flags == 0x010f || actor[1] is 2 or 9 or 72 && flags == 0x87 || actor[1] is 13 or 129 && flags == 0x010e || actor[1] is 9 or 13 or 72 or 73 or 129 && flags == 0x0187)) &&
                !(data[0x4fce] == 0 && levelThreeGoblinFighter && flags == 0x0087) &&
                !(data[0x4fce] == 0 && (levelThreeGoblinFighter || levelThreeManticore) && flags is 0x010f or 0x0187) &&
                !(data[0x4fce] == 0 && levelThreeGrayWolf && flags is 0x010f or 0x0087) &&
                !(level == 3 && data[0x4fce] == 0 && levelThreeGiantBat && flags == 0x010e) &&
                !(level is 3 or 5 && data[0x4fce] == 0 && levelThreeGiantBat && flags is 0x010f or 0x0187) &&
                !(level == 3 && actor[1] is 2 or 29 or 74 or 93 or 99 && flags is 0x010e or 0x010f) &&
                !(level == 3 && data[0x4fce] == 0 && (actor[1], flags) is (106, 0x010e or 0x010f) or (93, 0x87 or 0x0187) or (31, 0x010e) or (10 or 31, 0x010f or 0x0187) or (83, 0x010f or 0x0187)) &&
                !(adjacentGoblin && (flags & ~0x100) is 0x040f or 0x0487 or 0x0087) &&
                !(stairOpponent && flags is 0x040f or 0x0487) &&
                !(level == 3 && data[0x4fce] == 1 && actor[1] == 10 && flags is 0x010f or 0x87 or 0x187) &&
                !(level == 3 && actor[1] == 2 && flags is 0x87 or 0x187) &&
                !(level == 5 && data[0x4fce] == 0 && actor[1] == 1 && flags is 0x010f or 0x0187) &&
                !(level == 5 && data[0x4fce] == 0 && actor[1] == 2 && flags == 0x87) &&
                !(level == 5 && actor[1] == 2 && flags is 0x010f or 0x0187) &&
                !(level == 3 && actor[1] is 8 or 13 && data[0x4fce] == 0 && flags is 0x87 or 0x10f or 0x187) &&
                !(level == 3 && actor[1] == 36 && flags == 0x87) &&
                !(level is 3 or 5 && actor[1] == 80 && flags is 0x010e or 0x010f or 0x87 or 0x187) &&
                !(level == 21 && data[0x4fce] == 0 && iceDevil && flags == 7 && Word(actor, 30) == 1) &&
                !(iceDevil && flags is 0x010f or 0x87 or 0x187) &&
                !(levelFiveGiantScorpion && flags == 0x87) &&
                !(freshTenTarget && IsViper(actor) && flags == 0x87) &&
                !(freshTenTarget && actor[1] is 0 or 8 or 126 && flags == 0x0187) &&
                !(freshTenTarget && actor[1] == 31 && flags is 0x010e or 0x0187) &&
                !(level is 8 or 10 && data[0x4fce] == 0 && (levelSixTroll || levelThreeWildDog || freshTenTarget) && flags == 0x010f) &&
                !(level is 7 or 8 or 11 && levelSixTroll && flags is 0x040f or 0x050f) &&
                !(freshDeepTarget && SupportsMarbleStatue(level, actor) && flags == 0x010e) &&
                !(freshDeepTarget && level == 12 && actor[1] == 41 && flags == 0x010e) &&
                !(freshDeepTarget && level == 22 && actor[1] == 101 && flags == 0x010e) &&
                !(freshDeepTarget && level == 13 && actor[1] == 115 && flags == 0x010e) &&
                !(freshDeepTarget && level == 22 && actor[1] == 78 && flags == 0x010e) &&
                !(freshDeepTarget && level == 16 && actor[1] is 77 or 78 or 115 && flags == 0x010e) &&
                !(freshDeepTarget && level == 25 && actor[1] == 37 && flags == 0x010e) &&
                !(iceDevil && level == 27 && data[0x4fce] == 0 && flags == 0x010e) &&
                !(freshDeepTarget && level == 27 && (actor[1] is 45 or 112 || SupportsAbyssFiend(level, actor)) && flags == 0x010e) &&
                !(hornedDevil && level == 22 && data[0x4fce] == 0 && flags == 0x010e) &&
                !(freshDeepTarget && level is 15 or 18 or 19 or 20 or 21 or 23 && flags == 0x010e) &&
                !(level == 27 && data[0x4fce] == 1 && flags is 6 or 0x106 && SupportsAbyssFiend(level, actor)) &&
                !(freshDeepTarget && level == 27 && flags is 6 or 0x106 && SupportsFireElemental(level, actor)) &&
                !(freshDeepTarget && level == 27 && flags == 0x106 && (SupportsSurtur(level, actor) || SupportsAbyssFiend(level, actor))) &&
                !(level == 27 && (SupportsFireElemental(level, actor) || SupportsFireGiant(level, actor) || SupportsAbyssFiend(level, actor) || SupportsSurtur(level, actor) || SupportsSpikedDevil(level, actor)) && flags is 7 or 0x107) &&
                !(freshDeepTarget && flags is 0x010f or 0x040f or 0x050f or 0x87 or 0x187 or 0x487 or 0x587) &&
                !(level == 11 && levelSixTroll && flags == 0x010e) &&
                !(level is 9 or 11 && levelSixTroll && flags is 0x87 or 0x187 or 0x010f) &&
                !(freshSixOpponent && level == 6 && IsCarrionCreeper(actor) && flags == 0x0087) &&
                !(freshSixOpponent && level == 6 && (IsViper(actor) || IsCarrionCreeper(actor) || IsTunnelWight(actor)) && flags == 0x0187) &&
                !(freshSixOpponent && level is 6 or 11 && actor[1] == 19 && flags == 0x0187) &&
                !(freshSixOpponent && level == 6 && actor[1] == 72 && (flags & ~0x100) is 0x0e or 0x87) &&
                !(freshSixOpponent && level == 6 && IsGoblinFighter(actor) && flags == 0x87) &&
                !(freshSixOpponent && level == 6 && IsWalkingCorpse(actor) && flags is 0x010e or 0x87 or 0x0187) &&
                !(freshSixOpponent && level == 8 && (flags is 0x0087 or 0x0187 || IsWhiteWolf(actor) && flags == 0x010e)) &&
                !(freshSixOpponent && flags is 0x010f or 0x050f) &&
                !(level == 6 && data[0x4fce] == 0 && actor[1] is 1 or 31 or 80 && flags is 0x010e or 0x0187) &&
                !(level is 6 or 8 && data[0x4fce] == 0 && actor[1] == 96 && (flags is 0x010e or 0x0187 || level == 8 && flags == 0x010f)) &&
                !(level == 6 && (levelThreeWildDog || levelThreeTrapdoorSpider) && flags == 0x010f) &&
                !(level == 6 && data[0x4fce] == 0 && levelThreeTrapdoorSpider && flags == 0x0187) &&
                !(level == 5 && actor[1] == 94 && flags is 0x010f or 0x87 or 0x187) &&
                !(level == 5 && data[0x4fce] == 0 && IsWalkingCorpse(actor) && flags is 0x050f or 0x0587 &&
                    actor[22] < 64 && actor[23] < 64 && data[0xcf2 + (actor[22] * 64 + actor[23]) * 3] == 0x12) &&
                !(level == 5 && data[0x4fce] == 0 && IsRatMan(actor) && flags is 0x010f or 0x0187) &&
                !(level == 5 && data[0x4fce] == 0 && IsRatMan(actor) && flags is 0x050f or 0x0587 &&
                    actor[22] < 64 && actor[23] < 64 && data[0xcf2 + (actor[22] * 64 + actor[23]) * 3] == 0x13) &&
                !(level == 5 && actor[1] == 8 && (flags == 0x87 || data[0x4fce] == 0 && flags is 0x050f or 0x0587)) &&
                !(level == 4 && data[0x4fce] == 0 && IsCarrionCreeper(actor) && flags is 0x010e or 0x010f or 0x0187) &&
                !(level == 5 && data[0x4fce] == 0 && IsKobold(actor) && flags is 0x87 or 0x187) &&
                !(level == 5 && data[0x4fce] == 0 && IsCarrionCreeper(actor) && flags is 0x010f or 0x87) &&
                !(level == 5 && data[0x4fce] == 0 && (IsYoungBlueDragon(actor) || IsGrayWolf(actor) || IsWhiteWolf(actor) || actor[1] is 9 or 47) && flags == 0x010f) &&
                !(level == 5 && data[0x4fce] == 0 && IsGoblinFighter(actor) && flags == 0x010e) &&
                !(level == 5 && data[0x4fce] == 0 && actor[1] is 4 or 8 or 12 or 19 or 29 or 31 or 73 or 83 && flags is 0x010f or 0x0187) &&
                !(level == 5 && data[0x4fce] == 0 && actor[1] is 14 or 29 or 31 or 73 && flags == 0x87) &&
                !(level == 5 && IsGiantRedAnt(actor) && flags is 0x010f or 0x0187) &&
                !(levelFiveCapturedMeleeRecord && actor[1] == 93 && flags == 0x87) &&
                !(levelNineCreature && flags is 0x010f or 0x040f or 0x050f) &&
                !(levelElevenBullMan && flags == 0x0e) &&
                !(frostGiantOrElemental && flags is 0x040f or 0x050f or 0x87 or 0x187) &&
                !(levelTwentyStoneGiant && flags is 0x010f or 0x0187) &&
                !(levelTwentyHornedDevil && flags is 0x040f or 0x0487 or 0x050f or 0x0587) ||
            actor[21] is > 7 and not 0xff || health == 0 || health > maximumHealth ||
            (Word(data, 0x0092) != 0 && Word(data, 0x0090) == 0))
            throw new NotSupportedException($"C2 generated-floor player melee is not recovered for level{level} species{actor[1]} record{actor.Length} flags0x{flags:X4} state0x{data[0x4fce]:X2} damage{Word(data, 0x0092)}d{Word(data, 0x0090)}+{Word(data, 0x0094)}.");

        byte[] code = image.Data(image.Segments[15]);
        int species = actor[1];
        int speciesOffset = species * 0x12;
        short defense = unchecked((short)Word(code, 0x00BF + speciesOffset));
        int conditionalHitBonus = 0, conditionalDamageBonus = 0;
        if (Word(data, 0x4E2C) != 0)
        {
            ushort targetTraits = Word(code, 0x00CB + speciesOffset);
            for (int row = 0x4E76; row < 0x4E8E; row += 6)
                if ((Word(data, row) & targetTraits) != 0)
                {
                    conditionalHitBonus += data[row + 2];
                    conditionalDamageBonus += data[row + 3];
                }
        }
        short threshold = unchecked((short)((Word(data, 0x4E0A) - defense + 9) * 5 - unchecked((sbyte)actor[0x1A]) +
            Word(data, 0x4E16) + conditionalHitBonus + (1 - Word(data, 0x4D66)) * Word(data, 0x00A6)));
        if (threshold < 1) threshold = 1;
        uint random = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(0x4FCA));
        RandomStep hit = EpisodeTwoRandomRules.Next(random, 100);
        random = hit.State;
        ushort traits = Word(code, 0x00CD + speciesOffset);
        ushort weapon = items.PlayerSlot(2);
        byte weaponClass = weapon == 0 ? (byte)2 : image.Data(image.Segments[12])[0x460 + items.Record(weapon)[1] * 13];
        short damage = 0;
        string message;
        string? deathMessage = null;
        if (hit.Value >= threshold)
        {
            var narrative = PlayerAttackNarrativeRules.Choose(false, false, 0, weaponClass, traits,
                code.AsSpan(0x5766, 35 * 5), random, EpisodeTwoRandomRules.Next);
            message = EpisodeTwoPlayerAttackTextRecovery.ReadGeneratedMelee(image, (byte)species, actor, narrative.Message);
            random = narrative.RandomState;
        }
        else
        {
            int amount = unchecked((short)(Word(data, 0x0092) + Word(data, 0x0094) + conditionalDamageBonus));
            for (int die = 0; die < Word(data, 0x0092); die++)
            {
                RandomStep roll = EpisodeTwoRandomRules.Next(random, Word(data, 0x0090));
                random = roll.State;
                amount = unchecked((short)(amount + roll.Value));
            }
            amount = unchecked((short)(amount + unchecked((short)Word(data, 0x4E18))));
            if (amount < 1) amount = 1;
            ushort speciesFlags = Word(code, 0x00C7 + speciesOffset);
            ushort vulnerability = Word(code, 0x00CB + speciesOffset);
            bool immune = CreatureDamageRules.IsImmune(0, speciesFlags, Word(code, 0x00C9 + speciesOffset));
            CreatureDamage modified = CreatureDamageRules.Modify(0, unchecked((ushort)amount), speciesFlags, vulnerability);
            if (!immune && (modified.Amount != amount || modified.Halved))
                throw new NotSupportedException("C2 generated-floor player melee resistance is not recovered.");
            damage = immune ? (short)0 : unchecked((short)modified.Amount);
            killed = !immune && health <= damage;
            if (killed)
            {
                if (Word(data, 0x425A) != 0 || !sleepingTarget && Word(data, 0x4EE6) != 0 && Word(data, 0x4EEA) == Word(actor, 28))
                    throw new NotSupportedException("C2 generated-floor lethal melee with native temporary actor-list state is not recovered.");
                experienceAward = KillAward(code, data, speciesOffset);
                uint total = unchecked(ItemStore.Read32(data, 0x4E0C) + experienceAward);
                ushort characterLevel = Word(data, 0x4E0A);
                levelUpPending = characterLevel < 29 && (int)total >= (int)ExperienceRules.Threshold(
                    characterLevel, Word(data, 0x4D66), Word(data, 0x00AE));
                if (!levelUpPending)
                {
                    ItemStore.Put32(data, 0x4E0C, total);
                    if ((int)total > (int)ItemStore.Read32(data, 0x4E10)) ItemStore.Put32(data, 0x4E10, total);
                }
            }
            var narrative = PlayerAttackNarrativeRules.Choose(true, killed, damage, weaponClass, traits,
                code.AsSpan(0x5815, 40 * 5), random, EpisodeTwoRandomRules.Next);
            message = EpisodeTwoPlayerAttackTextRecovery.ReadGeneratedMelee(image, (byte)species, actor, narrative.Message);
            if (killed)
            {
                deathMessage = DeathMessage(image, actor);
                message += "\n" + deathMessage;
            }
            random = narrative.RandomState;
            if (immune) message += "\n" + EpisodeTwoPlayerAttackTextRecovery.ReadGeneratedMelee(image, (byte)species, actor, 0x47);
        }

        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x4FCA), random);
        if (!sleepingTarget || damage != 0)
            actor[10] = (byte)((actor[10] & 0xF7) | 0x85);
        if (sleepingTarget && damage != 0) actor[11] &= 0xfd;
        if (level == 5 && damage != 0 || !(levelThreeGiantBat || levelFourGiantBat) || actor[26] != 0)
            actor[26] = unchecked((byte)(actor[26] - 10));
        actor[24] = data[0x4E22];
        actor[25] = data[0x4E23];
        if (damage != 0) ItemStore.Put(actor, 2, killed ? (ushort)0 : unchecked((ushort)(Word(actor, 2) - damage)));
        string attackMessage = deathMessage is null ? message : message[..^(deathMessage.Length + 1)];
        return new(attackMessage, deathMessage, killed, experienceAward, levelUpPending);
    }

    static ushort Word(ReadOnlySpan<byte> bytes, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(bytes[offset..]);
}
