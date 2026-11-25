using System.Buffers.Binary;
using System.Security.Cryptography;

namespace CastleOfTheWinds.Recovery;

public static class SelfTest
{
    sealed record Group(string Category, string Name, Action Test);

    public static void List(NeImage[] games, string[] paths, string suite)
    {
        var groups = Select(games, paths, suite, null);
        Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(
            groups.Select(group => new { id = group.Name, category = group.Category })));
    }

    public static void Run(NeImage[] games, string[] paths, string suite = "all", string? selectionPath = null)
    {
        var groups = Select(games, paths, suite, selectionPath);
        var total = System.Diagnostics.Stopwatch.StartNew();
        foreach (var group in groups)
        {
            var timer = System.Diagnostics.Stopwatch.StartNew();
            group.Test();
            Console.WriteLine($"TIMING {group.Category} {group.Name}: {timer.Elapsed.TotalSeconds:F3}s");
            Console.WriteLine("SELF_TEST_RESULT " + System.Text.Json.JsonSerializer.Serialize(
                new { id = group.Name, category = group.Category, elapsedSeconds = timer.Elapsed.TotalSeconds }));
        }
        Console.WriteLine($"SUITE {suite}: {groups.Count} groups, {total.Elapsed.TotalSeconds:F3}s");
    }

    static List<Group> Select(NeImage[] games, string[] paths, string suite, string? selectionPath)
    {
        SelfTestSuites.Validate(suite);
        SelfTestSuites.CheckSelection();
        var groups = Register(games, paths);
        string[]? requested = selectionPath is null ? null :
            System.Text.Json.JsonSerializer.Deserialize<string[]>(File.ReadAllText(selectionPath))
                ?? throw new InvalidDataException("Self-test group selection is null.");
        var selected = SelfTestSuites.Select(groups.Select(group => (group.Name, group.Category)), suite, requested);
        return groups.Where(group => selected.Contains(group.Name)).ToList();
    }

    static List<Group> Register(NeImage[] games, string[] paths)
    {
        var groups = new List<Group>();
        void Run(string category, string name, Action test) => groups.Add(new(category, name, test));
        Run("contract", nameof(RecoveryBoundarySelfTest), () => RecoveryBoundarySelfTest.Run());
        Run("regression", nameof(HighScoreStoreSelfTest), () => HighScoreStoreSelfTest.Run());
        Run("contract", nameof(RecoveryEvidenceSelfTest), () => RecoveryEvidenceSelfTest.Run(games));
        Run("contract", nameof(TurnDriverSelfTest), () => TurnDriverSelfTest.Run(games));
        Run("contract", "SourceAndResources", () =>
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
        });
        Run("regression", nameof(EpisodeTwoLevelFourteenFirstMovementSelfTest), () => EpisodeTwoLevelFourteenFirstMovementSelfTest.Run(games));
        Run("regression", nameof(FixedCampaignDungeonSelfTest), () => FixedCampaignDungeonSelfTest.Run(games));
        Run("regression", nameof(SecretDoorSearchSelfTest), () => SecretDoorSearchSelfTest.Run(games));
        Run("regression", nameof(CharacterCreationSelfTest), () => CharacterCreationSelfTest.Run(games));
        Run("contract", nameof(InputSelfTest), () => InputSelfTest.Run(games));
        Run("regression", nameof(TerrainSelfTest), () => TerrainSelfTest.Run(games));
        Run("contract", nameof(BoundarySelfTest), () => BoundarySelfTest.Run(games));
        Run("regression", nameof(MovementEntrySelfTest), () => MovementEntrySelfTest.Run(games));
        Run("regression", nameof(RunningSelfTest), () => RunningSelfTest.Run(games));
        Run("regression", nameof(DisarmSelfTest), () => DisarmSelfTest.Run(games));
        Run("contract", nameof(ActionCostSelfTest), () => ActionCostSelfTest.Run(games));
        Run("contract", nameof(PositionSelfTest), () => PositionSelfTest.Run(games));
        Run("regression", nameof(EntityPeriodicSelfTest), () => EntityPeriodicSelfTest.Run(games));
        Run("regression", nameof(EntityDecisionSelfTest), () => EntityDecisionSelfTest.Run(games));
        Run("regression", nameof(EntityMathSelfTest), () => EntityMathSelfTest.Run(games));
        Run("regression", nameof(EntityMovementSelfTest), () => EntityMovementSelfTest.Run(games));
        Run("regression", nameof(AdjacentSequenceSelfTest), () => AdjacentSequenceSelfTest.Run(games));
        Run("regression", nameof(EntityRelocationSelfTest), () => EntityRelocationSelfTest.Run(games));
        Run("regression", nameof(CombatSelfTest), () => CombatSelfTest.Run(games));
        Run("regression", nameof(AttackClassificationSelfTest), () => AttackClassificationSelfTest.Run(games));
        Run("regression", nameof(TimedEffectSelfTest), () => TimedEffectSelfTest.Run(games));
        Run("regression", nameof(ResistanceEffectSelfTest), () => ResistanceEffectSelfTest.Run(games));
        Run("regression", nameof(ExpiringEffectSelfTest), () => ExpiringEffectSelfTest.Run(games));
        Run("regression", nameof(WorldEffectContinuationSelfTest), () => WorldEffectContinuationSelfTest.Run(games));
        Run("regression", nameof(ShieldQueueSelfTest), () => ShieldQueueSelfTest.Run(games));
        Run("regression", nameof(ShieldSchedulerSelfTest), () => ShieldSchedulerSelfTest.Run(games));
        Run("regression", nameof(DungeonSchedulerSpawningSelfTest), () => DungeonSchedulerSpawningSelfTest.Run(games));
        Run("regression", nameof(DefaultCreatureSchedulerSelfTest), () => DefaultCreatureSchedulerSelfTest.Run(games));
        Run("regression", nameof(AttributeEffectSelfTest), () => AttributeEffectSelfTest.Run(games));
        Run("regression", nameof(LastingAttributeEffectSelfTest), () => LastingAttributeEffectSelfTest.Run(games));
        Run("contract", nameof(InventoryCapacitySelfTest), () => InventoryCapacitySelfTest.Run(games));
        Run("contract", nameof(InventoryTotalSelfTest), () => InventoryTotalSelfTest.Run(games));
        Run("regression", nameof(ItemContributionSelfTest), () => ItemContributionSelfTest.Run(games));
        Run("contract", nameof(InventoryEntrySelfTest), () => InventoryEntrySelfTest.Run(games));
        Run("contract", nameof(InventorySlotSelfTest), () => InventorySlotSelfTest.Run(games));
        Run("contract", nameof(InventoryNestingSelfTest), () => InventoryNestingSelfTest.Run(games));
        Run("contract", nameof(ContainerInventorySelfTest), () => ContainerInventorySelfTest.Run(games));
        Run("contract", nameof(QuantitySelectionSelfTest), () => QuantitySelectionSelfTest.Run(games));
        Run("contract", nameof(InventoryRemovalSelfTest), () => InventoryRemovalSelfTest.Run(games));
        Run("contract", nameof(InventoryAppendSelfTest), () => InventoryAppendSelfTest.Run(games));
        Run("contract", nameof(InventoryCheckedAppendSelfTest), () => InventoryCheckedAppendSelfTest.Run(games));
        Run("contract", nameof(InventoryInsertionSelfTest), () => InventoryInsertionSelfTest.Run(games));
        Run("contract", nameof(InventoryContainerAppendSelfTest), () => InventoryContainerAppendSelfTest.Run(games));
        Run("contract", nameof(InventoryContainerInsertionSelfTest), () => InventoryContainerInsertionSelfTest.Run(games));
        Run("contract", nameof(InventoryStackSelfTest), () => InventoryStackSelfTest.Run(games));
        Run("regression", nameof(SchedulerSelfTest), () => SchedulerSelfTest.Run(games));
        Run("regression", nameof(SchedulerTurnSelfTest), () => SchedulerTurnSelfTest.Run(games));
        Run("regression", nameof(SchedulerCompleteSelfTest), () => SchedulerCompleteSelfTest.Run(games));
        Run("regression", nameof(PlayerInitializationSelfTest), () => PlayerInitializationSelfTest.Run(games));
        Run("regression", nameof(PlayerInventorySelfTest), () => PlayerInventorySelfTest.Run(games));
        Run("regression", nameof(ItemEffectRecordSelfTest), () => ItemEffectRecordSelfTest.Run(games));
        Run("regression", nameof(StartingItemSelfTest), () => StartingItemSelfTest.Run(games));
        Run("regression", nameof(StartingPlayerSelfTest), () => StartingPlayerSelfTest.Run(games));
        Run("regression", nameof(OpeningGameSelfTest), () => OpeningGameSelfTest.Run(games));
        Run("regression", nameof(ApplicationSaveSelfTest), () => ApplicationSaveSelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoImportGateSelfTest), () => EpisodeTwoImportGateSelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoImportInventorySelfTest), () => EpisodeTwoImportInventorySelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoImportStateSelfTest), () => EpisodeTwoImportStateSelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoPartOneImportSelfTest), () => EpisodeTwoPartOneImportSelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoNewPlayerSelfTest), () => EpisodeTwoNewPlayerSelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoStartWorldSelfTest), () => EpisodeTwoStartWorldSelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoEntityGraphicsSelfTest), () => EpisodeTwoEntityGraphicsSelfTest.Run(games[1]));
        Run("regression", nameof(EpisodeTwoFloorPickupSelfTest), () => EpisodeTwoFloorPickupSelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoDormantActorSelfTest), () => EpisodeTwoDormantActorSelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoItemUseSelfTest), () => EpisodeTwoItemUseSelfTest.Run(games));
        Run("regression", "EpisodeTwoFreshStoryRoute", () =>
        {
            var freshLevelTwo = EpisodeTwoPlayerMovementSelfTest.Run(games);
            EpisodeTwoFreshStoryRouteSelfTest.Run(games, freshLevelTwo.Session, freshLevelTwo.SetClock);
        });
        Run("regression", nameof(MapObjectReclaimSelfTest), () => MapObjectReclaimSelfTest.Run(games));
        Run("evidence", nameof(EpisodeTwoGeneratedLevelMovementSelfTest), () => EpisodeTwoGeneratedLevelMovementSelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoGeneratedExpiryMovementSelfTest), () => EpisodeTwoGeneratedExpiryMovementSelfTest.Run(games[1]));
        Run("regression", nameof(EpisodeTwoGeneratedLevelClockSelfTest), () => EpisodeTwoGeneratedLevelClockSelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoGeneratedPlayerMeleeSelfTest), () => EpisodeTwoGeneratedPlayerMeleeSelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoGeneratedSpiderTurnSelfTest), () => EpisodeTwoGeneratedSpiderTurnSelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoEquipmentEffectSelfTest), () => EpisodeTwoEquipmentEffectSelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoEquipmentTransferSelfTest), () => EpisodeTwoEquipmentTransferSelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoGeneratedSearchSelfTest), () => EpisodeTwoGeneratedSearchSelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoCustomCreatureClockSelfTest), () => EpisodeTwoCustomCreatureClockSelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoLevelTwoSearchSelfTest), () => EpisodeTwoLevelTwoSearchSelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoLevelTwoStairsSelfTest), () => EpisodeTwoLevelTwoStairsSelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoImportedLevelTwoDescentSelfTest), () => EpisodeTwoImportedLevelTwoDescentSelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoGeneratedCreatureMeleeSelfTest), () => EpisodeTwoGeneratedCreatureMeleeSelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoGlobParalysisSelfTest), () => EpisodeTwoGlobParalysisSelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoCreatureMovementSelfTest), () => EpisodeTwoCreatureMovementSelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoCreaturePassabilitySelfTest), () => EpisodeTwoCreaturePassabilitySelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoCreatureRelocationSelfTest), () => EpisodeTwoCreatureRelocationSelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoImportCoreBlocksSelfTest), () => EpisodeTwoImportCoreBlocksSelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoStartAreaSelfTest), () => EpisodeTwoStartAreaSelfTest.Run(games));
        Run("regression", nameof(OpeningSessionSelfTest), () => OpeningSessionSelfTest.Run(games));
        Run("regression", nameof(TownEntryAcknowledgementSelfTest), () => TownEntryAcknowledgementSelfTest.Run(games));
        Run("regression", nameof(StoryWindowSelfTest), () => StoryWindowSelfTest.Run(games));
        Run("regression", nameof(ReviewStorySelfTest), () => ReviewStorySelfTest.Run(games));
        Run("regression", nameof(GameplayOptionsSelfTest), () => GameplayOptionsSelfTest.Run(games));
        Run("regression", nameof(NameObjectSelfTest), () => NameObjectSelfTest.Run(games));
        Run("regression", nameof(BankDepositSelfTest), () => BankDepositSelfTest.Run(games));
        Run("regression", nameof(JunkStoreSelfTest), () => JunkStoreSelfTest.Run(games));
        Run("regression", nameof(RetailSaleSelfTest), () => RetailSaleSelfTest.Run(games));
        Run("regression", nameof(SpellMenuSelfTest), () => SpellMenuSelfTest.Run(games));
        Run("regression", nameof(CharacterDetailsSelfTest), () => CharacterDetailsSelfTest.Run(games));
        Run("regression", nameof(OriginalItemFlowSelfTest), () => OriginalItemFlowSelfTest.Run(games));
        Run("regression", nameof(OpeningManaRestSelfTest), () => OpeningManaRestSelfTest.Run(games));
        Run("regression", nameof(OpeningHealthRestSelfTest), () => OpeningHealthRestSelfTest.Run(games));
        Run("regression", nameof(BurnedTownEntryStorySelfTest), () => BurnedTownEntryStorySelfTest.Run(games));
        Run("regression", nameof(MapMessageSelfTest), () => MapMessageSelfTest.Run(games));
        Run("regression", nameof(StoryTextSelfTest), () => StoryTextSelfTest.Run(games));
        Run("regression", nameof(ShopStockSelfTest), () => ShopStockSelfTest.Run(games));
        Run("regression", nameof(ShopEntrySelfTest), () => ShopEntrySelfTest.Run(games));
        Run("regression", nameof(ShopStockOwnershipSelfTest), () => ShopStockOwnershipSelfTest.Run(games));
        Run("regression", nameof(PlainItemFactorySelfTest), () => PlainItemFactorySelfTest.Run(games));
        Run("regression", nameof(ShopFourStockSelfTest), () => ShopFourStockSelfTest.Run(games));
        Run("regression", nameof(ShopSevenStockSelfTest), () => ShopSevenStockSelfTest.Run(games));
        Run("regression", nameof(ShopFiveStockSelfTest), () => ShopFiveStockSelfTest.Run(games));
        Run("regression", nameof(ShopSixStockSelfTest), () => ShopSixStockSelfTest.Run(games));
        Run("regression", nameof(MerchantPricingSelfTest), () => MerchantPricingSelfTest.Run(games));
        Run("regression", nameof(EquipmentNameSelfTest), () => EquipmentNameSelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoTableItemNameSelfTest), () => EpisodeTwoTableItemNameSelfTest.Run(games));
        Run("regression", nameof(FixedItemNameSelfTest), () => FixedItemNameSelfTest.Run(games));
        Run("regression", nameof(TableItemNameSelfTest), () => TableItemNameSelfTest.Run(games));
        Run("regression", nameof(CurrencySelfTest), () => CurrencySelfTest.Run(games));
        Run("regression", nameof(QuantityItemSelfTest), () => QuantityItemSelfTest.Run(games));
        Run("regression", nameof(CurrencyFactorySelfTest), () => CurrencyFactorySelfTest.Run(games));
        Run("regression", nameof(ItemEnchantmentSelfTest), () => ItemEnchantmentSelfTest.Run());
        Run("regression", nameof(EffectItemFactorySelfTest), () => EffectItemFactorySelfTest.Run(games));
        Run("regression", nameof(WeaponFactorySelfTest), () => WeaponFactorySelfTest.Run(games));
        Run("regression", nameof(ChargedItemFactorySelfTest), () => ChargedItemFactorySelfTest.Run(games));
        Run("regression", nameof(ConsumableItemFactorySelfTest), () => ConsumableItemFactorySelfTest.Run(games));
        Run("regression", nameof(HealingItemUseSelfTest), () => HealingItemUseSelfTest.Run(games));
        Run("regression", nameof(ChargedItemUseSelfTest), () => ChargedItemUseSelfTest.Run(games));
        Run("regression", nameof(RuneOfReturnSelfTest), () => RuneOfReturnSelfTest.Run(games));
        Run("regression", nameof(ContainerFactorySelfTest), () => ContainerFactorySelfTest.Run(games));
        Run("regression", nameof(ContainerContentSelfTest), () => ContainerContentSelfTest.Run(games));
        Run("regression", nameof(ItemStoreNestedAppendSelfTest), () => ItemStoreNestedAppendSelfTest.Run(games));
        Run("regression", nameof(ItemStoreFixedInsertionSelfTest), () => ItemStoreFixedInsertionSelfTest.Run(games));
        Run("regression", nameof(GeneratedItemFactorySelfTest), () => GeneratedItemFactorySelfTest.Run(games));
        Run("regression", nameof(DungeonItemPopulationSelfTest), () => DungeonItemPopulationSelfTest.Run(games));
        Run("regression", nameof(DungeonTrapPopulationSelfTest), () => DungeonTrapPopulationSelfTest.Run(games));
        Run("regression", nameof(DungeonTrapDispatchSelfTest), () => DungeonTrapDispatchSelfTest.Run(games));
        Run("regression", nameof(DungeonCreatureCountSelfTest), () => DungeonCreatureCountSelfTest.Run());
        Run("regression", nameof(EntitySpeciesSelectionSelfTest), () => EntitySpeciesSelectionSelfTest.Run(games));
        Run("regression", nameof(DungeonCreaturePopulationSelfTest), () => DungeonCreaturePopulationSelfTest.Run(games));
        Run("regression", nameof(DungeonPopulationCombinedSelfTest), () => DungeonPopulationCombinedSelfTest.Run(games));
        Run("regression", nameof(DungeonLevelBuilderSelfTest), () => DungeonLevelBuilderSelfTest.Run(games));
        Run("regression", nameof(EntityCreationSelfTest), () => EntityCreationSelfTest.Run(games));
        Run("regression", nameof(EntityDefaultCreationSelfTest), () => EntityDefaultCreationSelfTest.Run(games));
        Run("regression", nameof(CurrencyFallbackSelfTest), () => CurrencyFallbackSelfTest.Run(games));
        Run("regression", nameof(EquipmentSelfTest), () => EquipmentSelfTest.Run(games));
        Run("regression", nameof(StartingSpellSelfTest), () => StartingSpellSelfTest.Run(games));
        Run("regression", nameof(SpellDurationSelfTest), () => SpellDurationSelfTest.Run(games));
        Run("regression", nameof(SpellCastingSelfTest), () => SpellCastingSelfTest.Run(games));
        Run("regression", nameof(SpellAnimationSelfTest), () => SpellAnimationSelfTest.Run(games));
        Run("regression", nameof(DetectAnimationSelfTest), () => DetectAnimationSelfTest.Run());
        Run("regression", nameof(HealingCastSelfTest), () => HealingCastSelfTest.Run(games));
        Run("regression", nameof(SleepMonsterCastSelfTest), () => SleepMonsterCastSelfTest.Run(games));
        Run("regression", nameof(ShieldCastSelfTest), () => ShieldCastSelfTest.Run(games));
        Run("regression", nameof(DetectCastSelfTest), () => DetectCastSelfTest.Run(games));
        Run("regression", nameof(DetectMonstersSpellCastSelfTest), () => DetectMonstersSpellCastSelfTest.Run(games));
        Run("regression", nameof(LevitationSpellCastSelfTest), () => LevitationSpellCastSelfTest.Run(games));
        Run("regression", nameof(NeutralizePoisonCastSelfTest), () => NeutralizePoisonCastSelfTest.Run(games));
        Run("regression", nameof(ResistanceSpellCastSelfTest), () => ResistanceSpellCastSelfTest.Run(games));
        Run("regression", nameof(LightCastSelfTest), () => LightCastSelfTest.Run(games));
        Run("regression", nameof(OpeningCastingSelfTest), () => OpeningCastingSelfTest.Run(games));
        Run("regression", nameof(OpeningShieldSelfTest), () => OpeningShieldSelfTest.Run(games));
        Run("regression", nameof(OpeningDetectSelfTest), () => OpeningDetectSelfTest.Run(games));
        Run("regression", nameof(OpeningLightSelfTest), () => OpeningLightSelfTest.Run(games));
        Run("regression", nameof(OpeningClairvoyanceSelfTest), () => OpeningClairvoyanceSelfTest.Run(games));
        Run("regression", nameof(LevelTransitionSelfTest), () => LevelTransitionSelfTest.Run(games));
        Run("regression", nameof(DungeonTransitionSelfTest), () => DungeonTransitionSelfTest.Run(games));
        Run("regression", nameof(CompanionTransitionSelfTest), () => CompanionTransitionSelfTest.Run(games));
        Run("regression", nameof(StairEntrySelfTest), () => StairEntrySelfTest.Run());
        Run("regression", nameof(StairCompanionSelfTest), () => StairCompanionSelfTest.Run(games));
        Run("regression", nameof(StairArrivalSelfTest), () => StairArrivalSelfTest.Run(games));
        Run("regression", nameof(LevelResumeSelfTest), () => LevelResumeSelfTest.Run());
        Run("regression", nameof(DungeonResumeSelfTest), () => DungeonResumeSelfTest.Run());
        Run("regression", nameof(DungeonResumeWorldSelfTest), () => DungeonResumeWorldSelfTest.Run(games));
        Run("regression", nameof(CachedEntryChoiceSelfTest), () => CachedEntryChoiceSelfTest.Run(games));
        Run("regression", nameof(EntityActivationSelfTest), () => EntityActivationSelfTest.Run(games));
        Run("regression", nameof(EntityGraphicsSelfTest), () => EntityGraphicsSelfTest.Run(games));
        Run("regression", nameof(ItemGraphicsSelfTest), () => ItemGraphicsSelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoItemGraphicsSelfTest), () => EpisodeTwoItemGraphicsSelfTest.Run(games));
        Run("regression", nameof(LiveTileGraphicsSelfTest), () => LiveTileGraphicsSelfTest.Run(games));
        Run("regression", nameof(LineOfSightSelfTest), () => LineOfSightSelfTest.Run(games));
        Run("regression", nameof(EntityTurnSelfTest), () => EntityTurnSelfTest.Run(games));
        Run("regression", nameof(EntityLiveMovementSelfTest), () => EntityLiveMovementSelfTest.Run(games));
        Run("regression", nameof(EntityMessageBoundarySelfTest), () => EntityMessageBoundarySelfTest.Run(games));
        Run("regression", nameof(PlayerCombatRollSelfTest), () => PlayerCombatRollSelfTest.Run(games));
        Run("regression", nameof(CreatureDamageSelfTest), () => CreatureDamageSelfTest.Run(games));
        Run("regression", nameof(ExperienceSelfTest), () => ExperienceSelfTest.Run(games));
        Run("regression", nameof(SpellLearningSelfTest), () => SpellLearningSelfTest.Run(games));
        Run("regression", nameof(ExperienceFlowSelfTest), () => ExperienceFlowSelfTest.Run(games));
        Run("contract", nameof(InventoryMergeBoundarySelfTest), () => InventoryMergeBoundarySelfTest.Run(games));
        Run("contract", nameof(WorldSchedulerBoundarySelfTest), () => WorldSchedulerBoundarySelfTest.Run(games));
        Run("regression", nameof(DirectionFollowingSelfTest), () => DirectionFollowingSelfTest.Run(games));
        Run("regression", nameof(LevelMapStorageSelfTest), () => LevelMapStorageSelfTest.Run(games));
        Run("regression", nameof(FirstAreaSelfTest), () => FirstAreaSelfTest.Run(games));
        Run("regression", nameof(StartupClockSelfTest), () => StartupClockSelfTest.Run(games));
        Run("contract", nameof(StartupClockTimezoneSelfTest), () => StartupClockTimezoneSelfTest.Run());
        Run("contract", nameof(ClockSamplingSelfTest), () => ClockSamplingSelfTest.Run());
        Run("regression", nameof(ItemStoreSelfTest), () => ItemStoreSelfTest.Run(games));
        Run("regression", nameof(FloorPickupSelfTest), () => FloorPickupSelfTest.Run(games));
        Run("regression", nameof(PlayerItemDropSelfTest), () => PlayerItemDropSelfTest.Run(games));
        Run("regression", nameof(FountainDrinkSelfTest), () => FountainDrinkSelfTest.Run(games));
        Run("regression", nameof(MerchantSessionSelfTest), () => MerchantSessionSelfTest.Run(games));
        Run("regression", nameof(PlayerStepSelfTest), () => PlayerStepSelfTest.Run(games));
        Run("regression", nameof(PlayerMovementSelfTest), () => PlayerMovementSelfTest.Run(games));
        Run("regression", nameof(RoomRevealSelfTest), () => RoomRevealSelfTest.Run(games));
        Run("regression", nameof(ObjectDetectionSelfTest), () => ObjectDetectionSelfTest.Run(games));
        Run("regression", nameof(SpellClippingSelfTest), () => SpellClippingSelfTest.Run(games));
        Run("regression", nameof(ProjectileClippingSelfTest), () => ProjectileClippingSelfTest.Run(games));
        Run("regression", nameof(RoomLightingSelfTest), () => RoomLightingSelfTest.Run(games));
        Run("regression", nameof(LightEffectSelfTest), () => LightEffectSelfTest.Run(games));
        Run("regression", nameof(PhaseDoorSelfTest), () => PhaseDoorSelfTest.Run());
        Run("regression", nameof(MagicArrowSelfTest), () => MagicArrowSelfTest.Run());
        Run("regression", nameof(DungeonRoomSelfTest), () => DungeonRoomSelfTest.Run());
        Run("evidence", nameof(EpisodeTwoGeneratedRoomSelfTest), () => EpisodeTwoGeneratedRoomSelfTest.Run(games));
        Run("regression", nameof(FloorPlacementSelfTest), () => FloorPlacementSelfTest.Run());
        Run("regression", nameof(DungeonCorridorSelfTest), () => DungeonCorridorSelfTest.Run());
        Run("regression", nameof(DungeonRoomExitSelfTest), () => DungeonRoomExitSelfTest.Run());
        Run("regression", nameof(DungeonRoomConnectionSelfTest), () => DungeonRoomConnectionSelfTest.Run());
        Run("regression", nameof(SpecialRoomSelfTest), () => SpecialRoomSelfTest.Run(games));
        Run("regression", nameof(SpecialRoomApplicationSelfTest), () => SpecialRoomApplicationSelfTest.Run(games));
        Run("regression", nameof(SpecialRoomPlacementSelfTest), () => SpecialRoomPlacementSelfTest.Run(games));
        Run("regression", nameof(DungeonTerrainSelfTest), () => DungeonTerrainSelfTest.Run(games));
        Run("regression", nameof(DungeonEntrySelfTest), () => DungeonEntrySelfTest.Run(games));
        Run("regression", nameof(ItemPopulationRulesSelfTest), () => ItemPopulationRulesSelfTest.Run(games));
        Run("regression", nameof(MagicArrowEffectSelfTest), () => MagicArrowEffectSelfTest.Run(games));
        Run("regression", nameof(MagicArrowCastSelfTest), () => MagicArrowCastSelfTest.Run(games));
        Run("regression", nameof(ColdBoltCastSelfTest), () => ColdBoltCastSelfTest.Run(games));
        Run("regression", nameof(OpeningMagicArrowSelfTest), () => OpeningMagicArrowSelfTest.Run(games));
        Run("regression", nameof(OpeningColdBoltSelfTest), () => OpeningColdBoltSelfTest.Run(games));
        Run("regression", nameof(OpeningFireBoltSelfTest), () => OpeningFireBoltSelfTest.Run(games));
        Run("regression", nameof(OpeningIdentifySelfTest), () => OpeningIdentifySelfTest.Run(games));
        Run("regression", nameof(ProjectileAnimationSelfTest), () => ProjectileAnimationSelfTest.Run(games));
        Run("regression", nameof(PhaseDoorCastSelfTest), () => PhaseDoorCastSelfTest.Run(games));
        Run("regression", nameof(PhaseDoorAnimationSelfTest), () => PhaseDoorAnimationSelfTest.Run());
        Run("regression", nameof(OpeningPhaseDoorSelfTest), () => OpeningPhaseDoorSelfTest.Run(games));
        Run("regression", nameof(LitFixedSceneSelfTest), () => LitFixedSceneSelfTest.Run(games));
        Run("regression", nameof(OpeningMapSelfTest), () => OpeningMapSelfTest.Run(games));
        Run("regression", nameof(SceneSelfTest), () => SceneSelfTest.Run(games));
        Run("contract", "MalformedImages", () =>
        {
            Reject(() => _ = Images.Bitmap(new byte[40]));
            Reject(() => _ = Images.Icon(new byte[40]));
        });
        Run("regression", nameof(EpisodeTwoLevelFourteenConstructorSelfTest), () => EpisodeTwoLevelFourteenConstructorSelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoLevelFifteenConstructorSelfTest), () => EpisodeTwoLevelFifteenConstructorSelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoLevelSixteenConstructorSelfTest), () => EpisodeTwoLevelSixteenConstructorSelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoLevelSeventeenConstructorSelfTest), () => EpisodeTwoLevelSeventeenConstructorSelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoLevelEighteenConstructorSelfTest), () => EpisodeTwoLevelEighteenConstructorSelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoLevelNineteenConstructorSelfTest), () => EpisodeTwoLevelNineteenConstructorSelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoLevelNineteenFirstMovementSelfTest), () => EpisodeTwoLevelNineteenFirstMovementSelfTest.Run(games));
        Run("regression", nameof(EpisodeTwoLevelTwentyPopulationSelfTest), () => EpisodeTwoLevelTwentyPopulationSelfTest.Run(games));
        return groups;
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    static void Reject(Action action)
    {
        try { action(); }
        catch (Exception ex) when (ex is InvalidDataException or OverflowException) { return; }
        throw new InvalidOperationException("Malformed input was accepted.");
    }
}
