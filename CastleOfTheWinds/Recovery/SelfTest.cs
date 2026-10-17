using System.Buffers.Binary;
using System.Security.Cryptography;

namespace CastleOfTheWinds.Recovery;

public static class SelfTest
{
    public static void Run(NeImage[] games, string[] paths)
    {
        int[] expectedIcons = [457, 561], expectedBitmaps = [98, 123], expectedSegments = [32, 28];
        for (int i = 0; i < games.Length; i++)
        {
            var game = games[i];
            Require(game.Resources.Count(r => r.Type == "icon") == expectedIcons[i], "Icon inventory changed.");
            Require(game.Resources.Count(r => r.Type == "bitmap") == expectedBitmaps[i], "Bitmap inventory changed.");
            Require(game.Segments.Count == expectedSegments[i], "Segment count changed.");
            Require(game.Exports.Any(e => e.Name == "DUNGEONWNDPROC"), "Missing exported dungeon handler.");
            foreach (var export in game.Exports.Where(e => e.Ordinal != 0)) Require(game.Entries.Any(e => e.Ordinal == export.Ordinal), "Export does not resolve to entry.");
            foreach (var resource in game.Resources)
            {
                var raw = game.Data(resource);
                Require(Convert.ToHexStringLower(SHA256.HashData(raw)) == resource.Sha256, "Resource hash mismatch.");
                if (resource.Type == "bitmap")
                {
                    var bmp = Images.Bitmap(raw);
                    Require(bmp.AsSpan(14).SequenceEqual(raw), "Bitmap pixels changed.");
                    Require(BinaryPrimitives.ReadInt32LittleEndian(bmp.AsSpan(2)) == bmp.Length, "Invalid BMP length.");
                }
                if (resource.Type == "icon") Require(Images.Icon(raw).AsSpan(22).SequenceEqual(raw), "Icon pixels changed.");
            }
            var menus = game.Resources.Where(r => r.Type == "menu").SelectMany(r => game.Menu(r)).ToArray();
            Require(menus.Any(m => m.Text == "&File" && m.Children.Any(c => c.Command == 117 && c.Text == "&New Game")), "Original New Game command not decoded.");
            var bytes = File.ReadAllBytes(paths[i]);
            foreach (int length in new[] { 0, 1, 63, game.HeaderOffset + 63, bytes.Length / 2 })
                Reject(() => _ = new NeImage(bytes[..length], "truncated.exe"));
            var corrupt = bytes.ToArray();
            BinaryPrimitives.WriteUInt32LittleEndian(corrupt.AsSpan(60), uint.MaxValue);
            Reject(() => _ = new NeImage(corrupt, "corrupt.exe"));
            Console.WriteLine($"PASS episode {i + 1}: hashes, exports, menus, all image payloads, truncated and corrupt input.");
        }
        CharacterCreationSelfTest.Run(games);
        InputSelfTest.Run(games);
        TerrainSelfTest.Run(games);
        BoundarySelfTest.Run(games);
        MovementEntrySelfTest.Run(games);
        RunningSelfTest.Run(games);
        ActionCostSelfTest.Run(games);
        PositionSelfTest.Run(games);
        EntityPeriodicSelfTest.Run(games);
        EntityDecisionSelfTest.Run(games);
        EntityMathSelfTest.Run(games);
        EntityMovementSelfTest.Run(games);
        AdjacentSequenceSelfTest.Run(games);
        EntityRelocationSelfTest.Run(games);
        CombatSelfTest.Run(games);
        AttackClassificationSelfTest.Run(games);
        TimedEffectSelfTest.Run(games);
        ResistanceEffectSelfTest.Run(games);
        ExpiringEffectSelfTest.Run(games);
        AttributeEffectSelfTest.Run(games);
        InventoryCapacitySelfTest.Run(games);
        InventoryTotalSelfTest.Run(games);
        ItemContributionSelfTest.Run(games);
        InventoryEntrySelfTest.Run(games);
        InventorySlotSelfTest.Run(games);
        InventoryNestingSelfTest.Run(games);
        InventoryRemovalSelfTest.Run(games);
        InventoryAppendSelfTest.Run(games);
        InventoryCheckedAppendSelfTest.Run(games);
        InventoryInsertionSelfTest.Run(games);
        InventoryContainerAppendSelfTest.Run(games);
        InventoryContainerInsertionSelfTest.Run(games);
        InventoryStackSelfTest.Run(games);
        SchedulerSelfTest.Run(games);
        SchedulerTurnSelfTest.Run(games);
        SchedulerCompleteSelfTest.Run(games);
        PlayerInitializationSelfTest.Run(games);
        PlayerInventorySelfTest.Run(games);
        ItemEffectRecordSelfTest.Run(games);
        StartingItemSelfTest.Run(games);
        StartingPlayerSelfTest.Run(games);
        OpeningGameSelfTest.Run(games);
        OpeningSessionSelfTest.Run(games);
        MapMessageSelfTest.Run(games);
        StoryTextSelfTest.Run(games);
        ShopStockSelfTest.Run(games);
        ShopEntrySelfTest.Run(games);
        ShopStockOwnershipSelfTest.Run(games);
        PlainItemFactorySelfTest.Run(games);
        MerchantPricingSelfTest.Run(games);
        EquipmentNameSelfTest.Run(games);
        CurrencySelfTest.Run(games);
        QuantityItemSelfTest.Run(games);
        CurrencyFactorySelfTest.Run(games);
        EntityCreationSelfTest.Run(games);
        CurrencyFallbackSelfTest.Run(games);
        EquipmentSelfTest.Run(games);
        StartingSpellSelfTest.Run(games);
        SpellCastingSelfTest.Run(games);
        LevelTransitionSelfTest.Run(games);
        LevelResumeSelfTest.Run();
        EntityActivationSelfTest.Run(games);
        EntityGraphicsSelfTest.Run(games);
        ItemGraphicsSelfTest.Run(games);
        LiveTileGraphicsSelfTest.Run(games);
        LineOfSightSelfTest.Run(games);
        EntityTurnSelfTest.Run(games);
        EntityLiveMovementSelfTest.Run(games);
        PlayerCombatRollSelfTest.Run(games);
        CreatureDamageSelfTest.Run(games);
        ExperienceSelfTest.Run(games);
        SpellLearningSelfTest.Run(games);
        ExperienceFlowSelfTest.Run(games);
        InventoryMergeBoundarySelfTest.Run(games);
        WorldSchedulerBoundarySelfTest.Run(games);
        DirectionFollowingSelfTest.Run(games);
        LevelMapStorageSelfTest.Run(games);
        FirstAreaSelfTest.Run(games);
        StartupClockSelfTest.Run(games);
        ItemStoreSelfTest.Run(games);
        FloorPickupSelfTest.Run(games);
        MerchantSessionSelfTest.Run(games);
        PlayerStepSelfTest.Run(games);
        PlayerMovementSelfTest.Run(games);
        RoomRevealSelfTest.Run(games);
        OpeningMapSelfTest.Run(games);
        SceneSelfTest.Run(games);
        Reject(() => _ = Images.Bitmap(new byte[40]));
        Reject(() => _ = Images.Icon(new byte[40]));
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    static void Reject(Action action)
    {
        try { action(); }
        catch (Exception ex) when (ex is InvalidDataException or OverflowException) { return; }
        throw new InvalidOperationException("Malformed input was accepted.");
    }
}
