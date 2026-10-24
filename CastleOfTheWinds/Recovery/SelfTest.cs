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
        FixedCampaignDungeonSelfTest.Run(games);
        SecretDoorSearchSelfTest.Run(games);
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
        ShieldQueueSelfTest.Run(games);
        ShieldSchedulerSelfTest.Run(games);
        DungeonSchedulerSpawningSelfTest.Run(games);
        DefaultCreatureSchedulerSelfTest.Run(games);
        AttributeEffectSelfTest.Run(games);
        LastingAttributeEffectSelfTest.Run(games);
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
        ApplicationSaveSelfTest.Run(games);
        EpisodeTwoImportGateSelfTest.Run(games);
        EpisodeTwoImportInventorySelfTest.Run(games);
        EpisodeTwoImportStateSelfTest.Run(games);
        EpisodeTwoPartOneImportSelfTest.Run(games);
        EpisodeTwoNewPlayerSelfTest.Run(games);
        EpisodeTwoStartWorldSelfTest.Run(games);
        EpisodeTwoFloorPickupSelfTest.Run(games);
        EpisodeTwoDormantActorSelfTest.Run(games);
        EpisodeTwoItemUseSelfTest.Run(games);
        EpisodeTwoPlayerMovementSelfTest.Run(games);
        MapObjectReclaimSelfTest.Run(games);
        EpisodeTwoGeneratedLevelMovementSelfTest.Run(games);
        EpisodeTwoCreatureMovementSelfTest.Run(games);
        EpisodeTwoCreaturePassabilitySelfTest.Run(games);
        EpisodeTwoCreatureRelocationSelfTest.Run(games);
        EpisodeTwoImportCoreBlocksSelfTest.Run(games);
        EpisodeTwoStartAreaSelfTest.Run(games);
        OpeningSessionSelfTest.Run(games);
        BurnedTownEntryStorySelfTest.Run(games);
        MapMessageSelfTest.Run(games);
        StoryTextSelfTest.Run(games);
        ShopStockSelfTest.Run(games);
        ShopEntrySelfTest.Run(games);
        ShopStockOwnershipSelfTest.Run(games);
        PlainItemFactorySelfTest.Run(games);
        ShopFourStockSelfTest.Run(games);
        ShopSevenStockSelfTest.Run(games);
        ShopFiveStockSelfTest.Run(games);
        ShopSixStockSelfTest.Run(games);
        MerchantPricingSelfTest.Run(games);
        EquipmentNameSelfTest.Run(games);
        EpisodeTwoTableItemNameSelfTest.Run(games);
        FixedItemNameSelfTest.Run(games);
        TableItemNameSelfTest.Run(games);
        CurrencySelfTest.Run(games);
        QuantityItemSelfTest.Run(games);
        CurrencyFactorySelfTest.Run(games);
        ItemEnchantmentSelfTest.Run();
        EffectItemFactorySelfTest.Run(games);
        WeaponFactorySelfTest.Run(games);
        ChargedItemFactorySelfTest.Run(games);
        ConsumableItemFactorySelfTest.Run(games);
        HealingItemUseSelfTest.Run(games);
        ChargedItemUseSelfTest.Run(games);
        RuneOfReturnSelfTest.Run(games);
        ContainerFactorySelfTest.Run(games);
        ContainerContentSelfTest.Run(games);
        ItemStoreNestedAppendSelfTest.Run(games);
        ItemStoreFixedInsertionSelfTest.Run(games);
        GeneratedItemFactorySelfTest.Run(games);
        DungeonItemPopulationSelfTest.Run(games);
        DungeonTrapPopulationSelfTest.Run(games);
        DungeonTrapDispatchSelfTest.Run(games);
        DungeonCreatureCountSelfTest.Run();
        EntitySpeciesSelectionSelfTest.Run(games);
        DungeonCreaturePopulationSelfTest.Run(games);
        DungeonPopulationCombinedSelfTest.Run(games);
        DungeonLevelBuilderSelfTest.Run(games);
        EntityCreationSelfTest.Run(games);
        EntityDefaultCreationSelfTest.Run(games);
        CurrencyFallbackSelfTest.Run(games);
        EquipmentSelfTest.Run(games);
        StartingSpellSelfTest.Run(games);
        SpellCastingSelfTest.Run(games);
        SpellAnimationSelfTest.Run(games);
        DetectAnimationSelfTest.Run();
        HealingCastSelfTest.Run(games);
        ShieldCastSelfTest.Run(games);
        DetectCastSelfTest.Run(games);
        DetectMonstersSpellCastSelfTest.Run(games);
        LevitationSpellCastSelfTest.Run(games);
        NeutralizePoisonCastSelfTest.Run(games);
        ResistanceSpellCastSelfTest.Run(games);
        LightCastSelfTest.Run(games);
        OpeningCastingSelfTest.Run(games);
        OpeningShieldSelfTest.Run(games);
        OpeningDetectSelfTest.Run(games);
        OpeningLightSelfTest.Run(games);
        LevelTransitionSelfTest.Run(games);
        DungeonTransitionSelfTest.Run(games);
        CompanionTransitionSelfTest.Run(games);
        StairEntrySelfTest.Run();
        StairCompanionSelfTest.Run(games);
        StairArrivalSelfTest.Run(games);
        LevelResumeSelfTest.Run();
        DungeonResumeSelfTest.Run();
        DungeonResumeWorldSelfTest.Run(games);
        EntityActivationSelfTest.Run(games);
        EntityGraphicsSelfTest.Run(games);
        ItemGraphicsSelfTest.Run(games);
        LiveTileGraphicsSelfTest.Run(games);
        LineOfSightSelfTest.Run(games);
        EntityTurnSelfTest.Run(games);
        EntityLiveMovementSelfTest.Run(games);
        EntityMessageBoundarySelfTest.Run(games);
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
        StartupClockTimezoneSelfTest.Run();
        ClockSamplingSelfTest.Run();
        ItemStoreSelfTest.Run(games);
        FloorPickupSelfTest.Run(games);
        PlayerItemDropSelfTest.Run(games);
        FountainDrinkSelfTest.Run(games);
        MerchantSessionSelfTest.Run(games);
        PlayerStepSelfTest.Run(games);
        PlayerMovementSelfTest.Run(games);
        RoomRevealSelfTest.Run(games);
        ObjectDetectionSelfTest.Run(games);
        SpellClippingSelfTest.Run(games);
        ProjectileClippingSelfTest.Run(games);
        RoomLightingSelfTest.Run(games);
        LightEffectSelfTest.Run(games);
        PhaseDoorSelfTest.Run();
        MagicArrowSelfTest.Run();
        DungeonRoomSelfTest.Run();
        EpisodeTwoGeneratedRoomSelfTest.Run(games);
        FloorPlacementSelfTest.Run();
        DungeonCorridorSelfTest.Run();
        DungeonRoomExitSelfTest.Run();
        DungeonRoomConnectionSelfTest.Run();
        SpecialRoomSelfTest.Run(games);
        SpecialRoomApplicationSelfTest.Run(games);
        SpecialRoomPlacementSelfTest.Run(games);
        DungeonTerrainSelfTest.Run(games);
        DungeonEntrySelfTest.Run(games);
        ItemPopulationRulesSelfTest.Run(games);
        MagicArrowEffectSelfTest.Run(games);
        MagicArrowCastSelfTest.Run(games);
        OpeningMagicArrowSelfTest.Run(games);
        ProjectileAnimationSelfTest.Run(games);
        PhaseDoorCastSelfTest.Run(games);
        PhaseDoorAnimationSelfTest.Run();
        OpeningPhaseDoorSelfTest.Run(games);
        LitFixedSceneSelfTest.Run(games);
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
