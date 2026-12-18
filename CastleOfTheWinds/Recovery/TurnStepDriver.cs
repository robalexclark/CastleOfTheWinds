using System.Text.Json;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

// Development-only JSON-lines boundary. It never reads native comparison evidence.
internal static class TurnStepDriver
{
    static readonly AsyncLocal<int> animationClockReads = new();
    static readonly AsyncLocal<SemanticPaintHost?> stepPaintHost = new();
    internal static void Run(NeImage image)
    {
        string? line;
        while ((line = Console.ReadLine()) is not null)
        {
            try
            {
                using var request = JsonDocument.Parse(line);
                Console.WriteLine(JsonSerializer.Serialize(Step(image, request.RootElement)));
            }
            catch (Exception error)
            {
                Console.WriteLine(JsonSerializer.Serialize(new { error = error.Message, errorType = error.GetType().Name }));
            }
        }
    }

    internal static object Step(NeImage image, JsonElement request)
    {
        animationClockReads.Value = 0;
        stepPaintHost.Value = null;
        if (request.TryGetProperty("operation", out var heapOperation) && heapOperation.GetString() == "local-heap-init-experiment")
            return NativeLocalHeapExperimentSelfTest.InitStep(request.GetProperty("input"));
        if (request.TryGetProperty("operation", out heapOperation) && heapOperation.GetString() == "local-heap-experiment")
            return NativeLocalHeapExperimentSelfTest.Step(request.GetProperty("input"));
        if (request.TryGetProperty("operation", out heapOperation) && heapOperation.GetString() == "local-heap-handle-experiment")
            return NativeLocalHeapExperimentSelfTest.HandleStep(request.GetProperty("input"));
        if (request.TryGetProperty("operation", out heapOperation) && heapOperation.GetString() == "local-heap-lifecycle-experiment")
            return NativeLocalHeapExperimentSelfTest.LifecycleStep(request.GetProperty("input"));
        if (request.TryGetProperty("operation", out heapOperation) && heapOperation.GetString() == "local-heap-lock-experiment")
            return NativeLocalHeapExperimentSelfTest.LockStep(request.GetProperty("input"));
        if (request.TryGetProperty("operation", out heapOperation) && heapOperation.GetString() == "local-heap-realloc-experiment")
            return NativeLocalHeapExperimentSelfTest.ReallocStep(request.GetProperty("input"));
        if (request.TryGetProperty("operation", out heapOperation) && heapOperation.GetString() is "consumable-factory-stages" or "charged-factory-stages" or "weapon-factory-stages" or "effect-factory-stages" or "container-factory-stages")
        {
            var input = request.GetProperty("input");
            uint random = input.GetProperty("random").GetUInt32();
            List<object> stages = [];
            var factoryRequest = new ShopItemRequest(input.GetProperty("mode").GetUInt16(),
                input.GetProperty("subtype").GetUInt16(), input.GetProperty("kind").GetUInt16(),
                input.GetProperty("depth").GetUInt16());
            void Observe(byte[] record, int size) => stages.Add(new { record = Convert.ToHexStringLower(record), size });
            byte[] result = heapOperation.GetString() switch
            {
                "charged-factory-stages" => ChargedItemFactoryRules.Create(factoryRequest, ItemDataRecovery.ReadBuilderSegment(image), ref random, beforeGrow: Observe),
                "effect-factory-stages" => EffectItemFactoryRules.Create(factoryRequest, ItemDataRecovery.ReadBuilderSegment(image), ref random, Observe),
                "container-factory-stages" => ContainerFactoryRules.CreateEmpty(factoryRequest, ItemDataRecovery.ReadBuilderSegment(image), ref random, Observe),
                "weapon-factory-stages" => WeaponFactoryRules.Create(factoryRequest, ItemDataRecovery.ReadBuilderSegment(image), ref random, Observe),
                _ => ConsumableItemFactoryRules.Create(factoryRequest, ItemDataRecovery.ReadBuilderSegment(image),
                    StartingSpellRecovery.ReadTable(image), ref random, Observe)
            };
            return new { stages, record = Convert.ToHexStringLower(result), random };
        }
        if (request.TryGetProperty("operation", out heapOperation) && heapOperation.GetString() == "terrain-symbol-experiment")
        {
            var input = request.GetProperty("input");
            return new { draws = SceneGraphicsRecovery.ReadStatefulSymbol(input.GetProperty("glyph").GetByte(),
                input.GetProperty("x").GetInt32(), input.GetProperty("y").GetInt32()) };
        }
        if (request.TryGetProperty("operation", out heapOperation) && heapOperation.GetString() == "starting-player-state")
        {
            var input = request.GetProperty("input");
            byte[] attributes = input.GetProperty("attributes").EnumerateArray().Select(value => value.GetByte()).ToArray();
            RecoveredStartingPlayer player;
            byte[]? nativeHeapData = null;
            if (input.TryGetProperty("nativeHeap", out var geometry))
            {
                byte[] heapData = new byte[65536];
                image.Data(image.Segments[31]).CopyTo(heapData, 0);
                ushort selector = geometry.GetProperty("callbackSelector").GetUInt16();
                if (geometry.TryGetProperty("segmentSize", out var segmentSize))
                    NativeLocalHeap.InitializeImplicit(heapData, segmentSize.GetUInt16(), geometry.GetProperty("heapSize").GetUInt16(), selector);
                else
                    NativeLocalHeap.Initialize(heapData, geometry.GetProperty("start").GetUInt16(), geometry.GetProperty("end").GetUInt16(), selector);
                var heap = new NativeLocalHeap(heapData, ItemStore.Word(heapData, 6));
                player = StartingPlayerRecovery.Create(image, attributes, size => heap.AllocateHandle(size, 0x42),
                    (handle, size) => heap.Reallocate(handle, size, 0x42, "native-default-code1"),
                    (handle, record) => record.CopyTo(heapData, ItemStore.Word(heapData, handle)), heapData);
                nativeHeapData = heapData;
            }
            else player = StartingPlayerRecovery.Create(image, attributes);
            return new { data = Convert.ToHexStringLower(player.Data), player = player.InventoryHandle,
                records = player.Items.ToDictionary(pair => pair.Key.ToString(), pair => Convert.ToHexStringLower(pair.Value)),
                heapData = nativeHeapData is null ? null : Convert.ToHexStringLower(nativeHeapData) };
        }
        if (request.TryGetProperty("paintContext",out _) && request.TryGetProperty("operation",out var paintOperation) &&
            paintOperation.GetString() is "special-room" or "fixed-room-populate" or "application-save-state" or "clean-start-state" or "win16-muldiv" or
                "score-update" or "item-name" or "item-identify" or "container-empty" or "merchant-close-core" or "currency-wallet" or "currency-change" or "bank-deposit" or "random" or "score-update" or
                "creature-melee" or "creature-template-melee" or "equipment-weight-effect" or "spell-learning" or "health-effect" or "quantity-select")
            throw new ArgumentException("This component does not own a replayable window paint host.");

        if (request.TryGetProperty("operation", out var saveOperation) && saveOperation.GetString() == "application-save-state")
        {
            byte[] save = Convert.FromBase64String(request.GetProperty("input").GetProperty("save").GetString()!);
            List<object> loadDraws = [];
            var previousLoadTrace = OriginalRandomRules.Trace;
            OriginalRandomRules.Trace = (before, bound, result) => loadDraws.Add(new { before, bound, after = result.State, value = result.Value });
            try
            {
                ApplicationLoadContext? loadContext = null;
                if (request.GetProperty("input").TryGetProperty("loadHostContext", out var host))
                {
                    ushort[] client = host.GetProperty("clientSize").EnumerateArray().Select(value => value.GetUInt16()).ToArray();
                    if (client.Length != 2) throw new ArgumentException("Expected width and height for the load client.");
                    ushort[] options = host.GetProperty("options").EnumerateArray().Select(value => value.GetUInt16()).ToArray();
                    short[] Pair(string name)
                    {
                        var values = host.GetProperty(name).EnumerateArray().Select(value => value.GetInt16()).ToArray();
                        if (values.Length != 2) throw new ArgumentException("Expected a load-host coordinate pair.");
                        return values;
                    }
                    var origin = Pair("origin"); var span = Pair("viewportSize"); var margins = Pair("margins"); var centers = Pair("centers"); var end = Pair("end");
                    loadContext = new(options, client[0], client[1], host.GetProperty("fontHeight").GetUInt16(), host.GetProperty("randomState").GetUInt32(),
                        new(origin[0], origin[1], span[0], span[1], margins[0], margins[1], centers[0], centers[1]), (ushort)end[0], (ushort)end[1]);
                }
                var session = OpeningGameSession.RestoreApplicationSave(image, save, timeProvider: new DriverClock(), loadContext: loadContext);
                var result = (Dictionary<string, object?>)ExportState(session);
                result["randomDraws"] = loadDraws;
                result["messages"] = session.Snapshot().Message.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
                return result;
            }
            finally { OriginalRandomRules.Trace = previousLoadTrace; }
        }
        if (request.TryGetProperty("operation", out var operationName) && operationName.GetString() == "clean-start-state")
        {
            JsonElement input = request.GetProperty("input");
            byte[] attributes = input.GetProperty("attributes").EnumerateArray().Select(value => value.GetByte()).ToArray();
            var session = OpeningSessionSelfTest.CreateCleanStartFloorSession(image,
                input.GetProperty("seed").GetUInt32(), attributes,
                input.GetProperty("difficulty").GetUInt16(), input.GetProperty("floor").GetUInt16());
            return ExportState(session);
        }
        if (request.TryGetProperty("operation", out var arithmeticOperation) && arithmeticOperation.GetString() == "win16-muldiv")
        {
            JsonElement input = request.GetProperty("input");
            var result = Win16MulDivRules.Evaluate(input.GetProperty("number").GetInt16(), input.GetProperty("numerator").GetInt16(), input.GetProperty("denominator").GetInt16());
            return new { ax = result.Value, dx = result.Success ? 1 : 0 };
        }
        var state = request.GetProperty("state");
        byte[] data = Convert.FromHexString(state.GetProperty("data").GetString()!);
        if (data.Length != 65536) throw new InvalidDataException("Expected a complete 64K data segment.");
        ushort viewportWidth = ItemStore.Word(data, 0x495e), viewportHeight = ItemStore.Word(data, 0x4d68);
        var records = state.GetProperty("records").EnumerateObject().ToDictionary(
            pair => ushort.Parse(pair.Name), pair => Convert.FromHexString(pair.Value.GetString()!));
        if (records.Keys.Any(handle => handle < 0x6000 || (handle & 1) != 0))
            throw new InvalidDataException("Expected aligned logical local handles.");
        ushort next = state.GetProperty("nextHandle").GetUInt16();
        if ((next & 1) != 0 || next < records.Keys.Select(h => (int)h + 2).DefaultIfEmpty(0x6000).Max())
            throw new InvalidDataException("Next handle must be aligned and above retained records.");
        if (request.TryGetProperty("operation", out var cursorOperation) && cursorOperation.GetString() == "cursor-to-map")
        {
            var input = request.GetProperty("input");
            if (input.EnumerateObject().Count() != 2 || ItemStore.Word(data, 0x4eae) != 0x1234)
                throw new ArgumentException("Cursor projection requires the declared HWND and screenPoint/clientOrigin.");
            short[] screen = input.GetProperty("screenPoint").EnumerateArray().Select(v => v.GetInt16()).ToArray();
            short[] origin = input.GetProperty("clientOrigin").EnumerateArray().Select(v => v.GetInt16()).ToArray();
            if (screen.Length != 2 || origin.Length != 2) throw new ArgumentException("Cursor host points must be signed16 pairs.");
            var point = CursorProjectionRules.FromClient(unchecked((short)(screen[0]-origin[0])), unchecked((short)(screen[1]-origin[1])),
                ItemStore.Word(data,0x412c),ItemStore.Word(data,0x412e),ItemStore.Word(data,0x3d84),ItemStore.Word(data,0x4be8));
            return new { result = point is null ? 0 : 1, cursorProjection = point is { } target ? new { x=(int)target.X,y=(int)target.Y } : null,
                state=state.Clone(),randomDraws=Array.Empty<object>(),messages=Array.Empty<string>(),evidenceReads=Array.Empty<string>() };
        }
        var (memoryCaches, diskCaches, nextCacheHandle, nextDiskCacheToken) = ReadStepCaches(state);
        var draws = new List<object>();
        var selectorQuestions = new List<object>();
        void ObserveSelectorQuestion(OpeningSnapshot snapshot)
        {
            if (snapshot.SelectionConfirmation is { } question) selectorQuestions.Add(new { title = question.Title, text = question.Text });
        }
        var evidenceReads = new List<string>();
        var previousEvidenceTrace = RecoveryEvidenceAccess.Trace;
        RecoveryEvidenceAccess.Trace = evidenceReads.Add;
        var previousTrace = OriginalRandomRules.Trace;
        OriginalRandomRules.Trace = (before, bound, result) => draws.Add(new { before, bound, after = result.State, value = result.Value });
        try
        {
            string operation = request.TryGetProperty("operation", out var value) ? value.GetString()! : "turn";
            var input = request.GetProperty("input");
            Func<bool>? restInput = null;
            if (input.TryGetProperty("pendingRestInput", out var pendingRest))
            {
                if (operation is not ("health-rest" or "mana-rest" or "player-rest") || pendingRest.ValueKind != JsonValueKind.Object ||
                    pendingRest.EnumerateObject().Count() != 2 || !pendingRest.TryGetProperty("kind", out var kind) ||
                    kind.GetString() is not ("keyboard" or "mouse") || !pendingRest.TryGetProperty("afterAdvances", out var advances) ||
                    !advances.TryGetInt32(out int target) || target < 1)
                    throw new ArgumentException("Pending rest input requires keyboard/mouse and a positive advance count.");
                int count = 0; restInput = () => ++count >= target;
            }
            (OpeningSnapshot Snapshot, int Identify, int RemoveCurse) CompleteTimedDialogs(
                OpeningGameSession session, OpeningSnapshot snapshot, string? unsupported = null)
            {
                int completedTimedIdentify = 0, completedTimedRemoveCurse = 0;
                var identify = SelectorDecisions(input, "identifySelections", "identifyIndex", "cancelIdentify");
                var removeCurse = SelectorDecisions(input, "removeCurseSelections", "removeCurseIndex", "cancelRemoveCurse");
                var spellChoices = new Queue<int>(input.TryGetProperty("spellChoices", out var queuedChoices)
                    ? queuedChoices.EnumerateArray().Select(choice => choice.GetInt32()) : []);
                for (int frame = 0; unsupported is null && frame < 512; frame++)
                {
                    if (snapshot.SpellChoice is not null && spellChoices.TryDequeue(out int choice))
                        snapshot = session.ChooseSpell(choice);
                    else if (snapshot.Casting is { Phase: "item-selection" } selection &&
                        (selection.SpellIndex == 10 ? identify : removeCurse).TryDequeue(out var decision))
                    {
                        var targets = selection.SpellIndex == 10 ? snapshot.IdentifyTargets : snapshot.RemoveCurseTargets;
                        if (decision.Index is int selected && (targets is null || selected >= targets.Length))
                            throw new ArgumentException("Selection index is not an original resource131 list entry.");
                        ushort? handle = decision.Index is int index ? targets![index].Handle : null;
                        snapshot = selection.SpellIndex == 10
                            ? session.SelectIdentifyItem(selection.Id, handle, decision.Submit, decision.Proceed)
                            : session.SelectRemoveCurseItem(selection.Id, handle, decision.Submit, decision.Proceed);
                        if (decision.Submit && decision.Index is null) ObserveSelectorQuestion(snapshot);
                        if (snapshot.Casting?.Id != selection.Id)
                        {
                            if (selection.SpellIndex == 10) completedTimedIdentify++;
                            else completedTimedRemoveCurse++;
                        }
                    }
                    else break;
                }
                if (unsupported is null && (identify.Count != 0 || removeCurse.Count != 0 || spellChoices.Count != 0))
                    throw new ArgumentException("Unused timed selector or spell-choice decisions.");
                return (snapshot, completedTimedIdentify, completedTimedRemoveCurse);
            }
            object TimedSelectorDialog(OpeningGameSession session, OpeningSnapshot snapshot, int index, int completed)
            {
                bool pending = snapshot.Casting is { Phase: "item-selection" } selection && selection.SpellIndex == index;
                var targets = index == 10 ? snapshot.IdentifyTargets : snapshot.RemoveCurseTargets;
                return new { pending, entries = pending ? targets!.Select(item => item.Name).ToArray() : [],
                    eligibleHandles = pending ? targets!.Select(item => item.Handle).ToArray() : [],
                    mode = pending ? ItemStore.Word(session.Data, 0x3d66) : 0,
                    selectionConfirmation = snapshot.SelectionConfirmation is { } question ? new { title = question.Title, text = question.Text } : null,
                    completedSelectors = completed, wholeCallerCompleted = snapshot.Casting?.Phase != "item-selection" && snapshot.SpellChoice is null };
            }
            if (operation == "item-factory")
            {
                if (input.EnumerateObject().Any(property => property.Name is not ("mode" or "subtype" or "kind" or "depth")))
                    throw new ArgumentException("Managed factory comparison accepts only the native constructor operands.");
                var factoryPlayer = new RecoveredStartingPlayer(data, ItemStore.Word(data, 0x4dea), records, []);
                var factoryWorld = new RecoveredOpeningGame(factoryPlayer, (short)ItemStore.Word(data, 0x482),
                    (short)ItemStore.Word(data, 0x480), new Dictionary<byte, byte[]>());
                var factoryItems = new ItemStore(factoryWorld, image, next);
                List<string> factoryMessages = [];
                uint random = ItemStore.Read32(data, 0x4eb2);
                ushort created = new GeneratedItemFactory(factoryItems, image, data, factoryMessages.Add).Create(new(
                    input.TryGetProperty("mode", out var mode) ? mode.GetUInt16() : (ushort)0,
                    input.GetProperty("subtype").GetUInt16(), input.GetProperty("kind").GetUInt16(),
                    input.TryGetProperty("depth", out var depth) ? depth.GetUInt16() : (ushort)1), ref random);
                ItemStore.Put32(data, 0x4eb2, random);
                object? caches = state.TryGetProperty("levelCaches", out var savedCaches) ? savedCaches.Clone() : null;
                return Result(data, factoryItems.Records, factoryItems.NextHandle, created, factoryMessages, draws, evidenceReads, levelCaches: caches);
            }
            if (operation == "score-update")
            {
                if (input.EnumerateObject().Any(property=>property.Name is not ("scoreFile" or "writeOpenSuccess" or "readOpenSuccess")))
                    throw new ArgumentException("Score update accepts scoreFile and declared open outcomes.");
                byte[]? file = input.GetProperty("scoreFile").ValueKind == JsonValueKind.Null ? null : Convert.FromHexString(input.GetProperty("scoreFile").GetString()!);
                var scorePlayer = new RecoveredStartingPlayer(data, ItemStore.Word(data,0x4dea), records, []);
                var scoreItems = new ItemStore(new RecoveredOpeningGame(scorePlayer, (short)ItemStore.Word(data,0x482),
                    (short)ItemStore.Word(data,0x480), new Dictionary<byte,byte[]>()), image, next);
                uint Wealth() { var wallet=scoreItems.Wallet(); return unchecked(CurrencyRules.WalletTotal(wallet)+wallet.Bank); }
                var updated = HighScoreRules.Update(data,file,Wealth,!input.TryGetProperty("writeOpenSuccess",out var opens) || opens.GetBoolean(),
                    !input.TryGetProperty("readOpenSuccess",out var reads) || reads.GetBoolean());
                string[] messages = updated.WriteFailed ? [System.Text.Encoding.Latin1.GetString(data.AsSpan(0x1a4,data.AsSpan(0x1a4).IndexOf((byte)0)))] : [];
                object? caches = state.TryGetProperty("levelCaches",out var savedCaches) ? savedCaches.Clone() : null;
                return Result(data,records,next,updated.Inserted ? (ushort)1 : (ushort)0,messages,draws,evidenceReads,levelCaches:caches,
                    scoreUpdate:new { file=updated.File is null ? null : Convert.ToHexStringLower(updated.File),
                        table=Convert.ToHexStringLower(data.AsSpan(HighScoreRules.TableOffset,HighScoreRules.TableSize)) });
            }
            if (operation == "item-name")
            {
                ushort handle = input.GetProperty("handle").GetUInt16();
                string name = ItemNameRecovery.Read(image, records[handle], data, records);
                object? caches = state.TryGetProperty("levelCaches", out var savedCaches) ? savedCaches.Clone() : null;
                return Result(data, records, next, 0, [], draws, evidenceReads, levelCaches: caches, itemName: name);
            }
            if (operation == "item-identify")
            {
                ushort handle = input.GetProperty("handle").GetUInt16();
                byte result = MerchantIdentificationRules.Apply(records[handle], data);
                object? caches = state.TryGetProperty("levelCaches", out var savedCaches) ? savedCaches.Clone() : null;
                return Result(data, records, next, result, [], draws, evidenceReads, levelCaches: caches);
            }
            if (operation == "inventory-merge")
            {
                var mergePlayer = new RecoveredStartingPlayer(data, ItemStore.Word(data, 0x4dea), records, []);
                var mergeItems = new ItemStore(new RecoveredOpeningGame(mergePlayer, (short)ItemStore.Word(data, 0x482),
                    (short)ItemStore.Word(data, 0x480), new Dictionary<byte, byte[]>()), image, next);
                List<string> mergeMessages = [];
                bool merged = mergeItems.MergeOrdinaryInventories(input.GetProperty("destination").GetUInt16(), input.GetProperty("source").GetUInt16(),
                    (id, failedContainer) =>
                    {
                        string text = OriginalTextRecovery.Read(image, id);
                        if (id is 0x2bd or 0x2be) text += ItemNameRecovery.Read(image,
                            mergeItems.Record(failedContainer), data, mergeItems.Records);
                        mergeMessages.Add(text);
                    });
                object? caches = state.TryGetProperty("levelCaches", out var savedCaches) ? savedCaches.Clone() : null;
                return Result(data, mergeItems.Records.ToDictionary(pair => pair.Key, pair => pair.Value), mergeItems.NextHandle, merged ? (ushort)1 : (ushort)0,
                    mergeMessages, draws, evidenceReads, levelCaches: caches);
            }
            if (operation == "container-empty")
            {
                var salePlayer = new RecoveredStartingPlayer(data, ItemStore.Word(data, 0x4dea), records, []);
                var saleItems = new ItemStore(new RecoveredOpeningGame(salePlayer, (short)ItemStore.Word(data, 0x482),
                    (short)ItemStore.Word(data, 0x480), new Dictionary<byte, byte[]>()), image, next);
                object? caches = state.TryGetProperty("levelCaches", out var savedCaches) ? savedCaches.Clone() : null;
                return Result(data, records, next, saleItems.IsEmptyForSale(input.GetProperty("handle").GetUInt16()) ? (ushort)1 : (ushort)0,
                    [], draws, evidenceReads, levelCaches: caches);
            }
            if (operation == "currency-wallet")
            {
                var walletPlayer = new RecoveredStartingPlayer(data, ItemStore.Word(data, 0x4dea), records, []);
                var walletItems = new ItemStore(new RecoveredOpeningGame(walletPlayer, (short)ItemStore.Word(data, 0x482),
                    (short)ItemStore.Word(data, 0x480), new Dictionary<byte, byte[]>()), image, next);
                object? caches = state.TryGetProperty("levelCaches", out var savedCaches) ? savedCaches.Clone() : null;
                return Result(data, records, next, CurrencyRules.WalletTotal(walletItems.Wallet()), [], draws, evidenceReads, levelCaches: caches);
            }
            if (operation == "currency-change")
            {
                var currencyPlayer = new RecoveredStartingPlayer(data, ItemStore.Word(data, 0x4dea), records, []);
                var currencyWorld = new RecoveredOpeningGame(currencyPlayer, (short)ItemStore.Word(data, 0x482),
                    (short)ItemStore.Word(data, 0x480), new Dictionary<byte, byte[]>());
                var currencyItems = new ItemStore(currencyWorld, image, next);
                List<string> messages = [];
                ushort result = 0;
                switch (input.GetProperty("mode").GetString())
                {
                    case "pay":
                        if (!currencyItems.Pay(input.GetProperty("amount").GetUInt32())) throw new ArgumentException("Native176a requires affordable payment.");
                        break;
                    case "transfer":
                        result = currencyItems.TransferPurse(currencyItems.PlayerSlot(14), input.GetProperty("handle").GetUInt16(),
                            (id, container) =>
                            {
                                string text = OriginalTextRecovery.Read(image, id);
                                if (id is 0x2bd or 0x2be) text += TableItemNameRecovery.ReadBaseName(image, currencyItems.Record(container), data);
                                messages.Add(text);
                            }) ? (ushort)1 : (ushort)0;
                        break;
                    case "credit":
                        ushort[] ids = currencyItems.CreditQuantity(input.GetProperty("index").GetInt32(), input.GetProperty("amount").GetUInt32());
                        for (int index=0; index<ids.Length; index++)
                        {
                            string text = OriginalTextRecovery.Read(image, ids[index]);
                            if (ids[index] is 0x2bd or 0x2be) text += index == 0 ? OriginalTextRecovery.Read(image, 0x278) :
                                OriginalTextRecovery.Read(image, 0x42).Replace("%i", OriginalTextRecovery.Read(image, 0x1b1), StringComparison.Ordinal);
                            messages.Add(text);
                        }
                        break;
                    case "collect":
                        result = currencyItems.CollectQuantity(input.GetProperty("handle").GetUInt16(), (id, container) =>
                        {
                            string text = OriginalTextRecovery.Read(image, id);
                            if (id is 0x2bd or 0x2be) text += TableItemNameRecovery.ReadBaseName(image, currencyItems.Record(container), data);
                            messages.Add(text);
                        }) ? (ushort)1 : (ushort)0;
                        break;
                    default: throw new ArgumentException("Unknown native currency operation.");
                }
                object? caches = state.TryGetProperty("levelCaches", out var savedCaches) ? savedCaches.Clone() : null;
                return Result(data, currencyItems.Records, currencyItems.NextHandle, result, messages.ToArray(), draws, evidenceReads, levelCaches: caches);
            }
            if (operation == "bank-deposit")
            {
                if (input.EnumerateObject().Any()) throw new ArgumentException("Bank deposit takes no input.");
                var depositPlayer = new RecoveredStartingPlayer(data, ItemStore.Word(data, 0x4dea), records, []);
                var depositWorld = new RecoveredOpeningGame(depositPlayer, (short)ItemStore.Word(data, 0x482),
                    (short)ItemStore.Word(data, 0x480), new Dictionary<byte, byte[]>());
                var depositItems = new ItemStore(depositWorld, image, next);
                depositItems.DepositAllCurrency();
                object? caches = state.TryGetProperty("levelCaches", out var savedCaches) ? savedCaches.Clone() : null;
                return Result(data, depositItems.Records, depositItems.NextHandle, 0, [], draws, evidenceReads, levelCaches: caches);
            }
            if (operation == "random")
            {
                var result = OriginalRandomRules.Next(ItemStore.Read32(data, 0x4eb2), input.GetProperty("bound").GetUInt16());
                ItemStore.Put32(data, 0x4eb2, result.State);
                return Result(data, records, next, result.Value, [], draws, evidenceReads);
            }
            if (operation == "creature-melee")
            {
                ushort playerHandle = ItemStore.Word(data, 0x4dea), actorHandle = input.GetProperty("actor").GetUInt16();
                if (!records.TryGetValue(playerHandle, out _) || !records.TryGetValue(actorHandle, out byte[]? actor))
                    throw new InvalidDataException("Unresolved player inventory or creature record.");
                byte[] descriptor = Convert.FromHexString(input.GetProperty("descriptor").GetString()!);
                if (descriptor.Length != 4 || actor.Length < 38) throw new InvalidDataException("Expected a four-byte descriptor and complete creature record.");
                descriptor.CopyTo(actor, 34);
                var meleePlayer = new RecoveredStartingPlayer(data, playerHandle, records, []);
                var meleeWorld = new RecoveredOpeningGame(meleePlayer, (short)ItemStore.Word(data, 0x482), (short)ItemStore.Word(data, 0x480), new Dictionary<byte, byte[]>());
                var meleeItems = new ItemStore(meleeWorld, image, next);
                List<string> messages = [];
                EntityMeleeActions.Execute(data, meleeItems, actor, image, messages, descriptor,
                    input.GetProperty("charge").GetBoolean());
                return Result(data, meleeItems.Records, meleeItems.NextHandle, 0, messages, draws, evidenceReads);
            }
            if (operation == "creature-template-melee")
            {
                byte species = input.GetProperty("species").GetByte();
                ushort descriptorIndex = input.GetProperty("descriptorIndex").GetUInt16();
                bool charge = input.GetProperty("charge").GetBoolean();
                if (!EntityDataRecovery.ReadTemplates(image).TryGetValue(species, out byte[]? template) || descriptorIndex >= template[18])
                    throw new InvalidDataException("Unknown creature species or attack descriptor.");
                ushort playerHandle = ItemStore.Word(data, 0x4dea);
                if (!records.ContainsKey(playerHandle)) throw new InvalidDataException("Unresolved player inventory record.");
                var meleePlayer = new RecoveredStartingPlayer(data, playerHandle, records, []);
                var meleeWorld = new RecoveredOpeningGame(meleePlayer, (short)ItemStore.Word(data, 0x482), (short)ItemStore.Word(data, 0x480), new Dictionary<byte, byte[]>());
                var meleeItems = new ItemStore(meleeWorld, image, next);
                byte[] actor = template.ToArray(); ushort actorHandle = meleeItems.Allocate(actor);
                ItemStore.Put(actor, 28, actorHandle);
                byte[] descriptor = actor.AsSpan(34 + descriptorIndex * 4, 4).ToArray();
                List<string> messages = [];
                EntityMeleeActions.Execute(data, meleeItems, actor, image, messages, descriptor, charge);
                return Result(data, meleeItems.Records, meleeItems.NextHandle, 0, messages, draws, evidenceReads);
            }
            if (operation == "equipment-weight-effect")
            {
                ushort playerHandle = ItemStore.Word(data, 0x4dea);
                if (!records.TryGetValue(playerHandle, out byte[]? inventory)) throw new InvalidDataException("Unresolved player inventory record.");
                bool subtract = input.GetProperty("subtract").GetBoolean();
                byte[] item = new byte[22]; item[0] = 6; item[8] = 3; item[10] = 1;
                ushort type = input.TryGetProperty("type", out var effectType) ? effectType.GetUInt16() : (ushort)57;
                ItemStore.Put(item, 12, (ushort)(0x0c00 | type)); ItemStore.Put(item, 16, input.GetProperty("parameter").GetUInt16());
                ItemStore.Put(item, 18, input.GetProperty("arg0").GetUInt16()); ItemStore.Put(item, 20, input.GetProperty("arg1").GetUInt16());
                List<string> resistanceNotices = [];
                ushort[] notices = EquipmentRules.ApplyPlain(2, item, data, inventory, !subtract, null, null,
                    notice => resistanceNotices.Add(PlayerExpiryQueue.FormatNotice(image, notice)), CombatDataRecovery.ReadResistanceMessages(image),
                    PlayerExpiryQueue.SupportsEquipmentImmediate, effect => PlayerExpiryQueue.ApplyEquipmentImmediate(data, image,
                        new ItemStore(new RecoveredOpeningGame(new RecoveredStartingPlayer(data, playerHandle, records, []), 0, 0, new Dictionary<byte, byte[]>()), image, next), effect, resistanceNotices.Add));
                return Result(data, records, next, 0, notices.Select(id => OriginalTextRecovery.Read(image, id)).Concat(resistanceNotices).ToArray(), draws, evidenceReads);
            }
            if (operation == "spell-learning")
            {
                if (input.EnumerateObject().Count() != 1) throw new ArgumentException("Spell learning requires only its parameter.");
                List<string> messages = [];
                WorldEffectQueue.LearnSpell(data, image, input.GetProperty("parameter").GetUInt16(), messages.Add);
                return Result(data, records, next, 0, messages, draws, evidenceReads);
            }
            if (operation == "health-effect")
            {
                ushort mode = input.GetProperty("mode").GetUInt16();
                ushort flags = input.GetProperty("flags").GetUInt16();
                ushort parameter = input.GetProperty("parameter").GetUInt16();
                if (mode > 1) throw new ArgumentOutOfRangeException(nameof(mode));
                PlayerExpiryQueue.ApplyHealthEffect(data, mode == 0 ? parameter : unchecked((ushort)-parameter), flags);
                return Result(data, records, next, 0, [], draws, evidenceReads);
            }
            if (operation == "quantity-select")
            {
                var quantityWorld = new RecoveredOpeningGame(new RecoveredStartingPlayer(data, ItemStore.Word(data, 0x4dea), records, []), 0, 0, new Dictionary<byte, byte[]>());
                var quantityItems = new ItemStore(quantityWorld, image, next);
                ushort source = input.GetProperty("sourceContainer").GetUInt16(), handle = input.GetProperty("handle").GetUInt16();
                quantityItems.BeginQuantitySelection(source, handle);
                bool purse = ItemStore.Word(data, 0x3d68) != 0;
                string defaultText = ItemStore.Read32(quantityItems.Record(handle), 18).ToString(System.Globalization.CultureInfo.InvariantCulture);
                bool pending = !input.TryGetProperty("quantityText", out var quantityText);
                if (!pending && quantityText.ValueKind is not (JsonValueKind.String or JsonValueKind.Null))
                    throw new ArgumentException("Quantity text must be a string or null Cancel.");
                var selected = pending ? (Handle: (ushort)0, RemoveOriginal: false) : quantityItems.SelectQuantity(quantityText.GetString());
                ushort quantityResult = selected.Handle;
                List<string> quantityMessages = [];
                if (input.TryGetProperty("restoreToSource", out var restore) && restore.GetBoolean())
                {
                    if (pending || selected.Handle == 0 || selected.RemoveOriginal)
                        throw new ArgumentException("Restoration requires a selected detached split.");
                    int index = Array.IndexOf(quantityItems.Contents(source), handle);
                    void Notice(ushort id) => quantityMessages.Add(OriginalTextRecovery.Read(image, id));
                    quantityResult = ((quantityItems.Record(source)[9] & 64) != 0
                        ? quantityItems.Insert(source, index, selected.Handle, check: false, message: Notice)
                        : quantityItems.Append(source, selected.Handle, false, Notice)) ? (ushort)1 : (ushort)0;
                }
                return Result(data, quantityItems.Records, quantityItems.NextHandle, quantityResult, quantityMessages, draws, evidenceReads,
                    quantityDialog: new { sourceHandle = handle, sourceContainer = source, purseSource = purse, defaultText,
                        selectedHandle = selected.Handle, removeOriginal = selected.RemoveOriginal, pending });
            }
            if (operation is not ("special-room" or "fixed-room-populate" or "cursor-command" or "trap-trigger" or "player-examine-host" or "player-examine" or "sort-pack-command" or "sort-pack" or "terminal-cleanup" or "terminal-phase" or "terminal-complete" or "terminal-window" or "scene" or "normal-paint" or "player-run" or "player-disarm" or "free-hand" or "fountain-drink" or "floor-pickup" or "turn" or "player-door" or "queued-door" or "queued-movement" or "merchant-close" or "merchant-close-core" or "merchant-sale" or "merchant-identify" or "merchant-buy" or "bank-visit" or "church-visit" or "player-search" or "player-wait" or "player-rest" or "health-rest" or "mana-rest" or "spell-phase-door" or "spell-immediate" or "spell-magic-arrow" or "spell-sleep-monster" or "spell-slow-monster" or "spell-haste-monster" or "spell-fireball" or "spell-ball-lightning" or "spell-cold-ball" or "spell-teleport-away" or "spell-clone-monster" or "spell-transmogrify" or "item-use" or "item-use-selection" or "item-use-command" or "item-name-command" or "gameplay-options-command" or "character-details-command" or "spell-menu-command" or "review-story-command" or "story-text-command" or "item-drop" or "player-expiry" or "rune-begin" or "creature-melee" or "creature-effect-cleanup" or "queue-effect-insert" or "level-enter" or "container-open" or "container-take" or "inventory-transfer")) throw new ArgumentException("Unknown step operation.");
            var objects = new Dictionary<byte, byte[]>();
            var handles = new Dictionary<byte, ushort>();
            for (int index = 1; index < 256; index++)
            {
                ushort handle = ItemStore.Word(data, 0x4960 + index * 2);
                if (handle == 0) continue;
                if (!records.Remove(handle, out byte[]? record)) throw new InvalidDataException("Unresolved map-object handle.");
                if (record.Length != 8) throw new InvalidDataException("Expected an eight-byte map-object record.");
                objects.Add((byte)index, record); handles.Add((byte)index, handle);
            }
            ushort freeHandle = ItemStore.Word(data, 0x4960);
            byte[]? freeRecord = new byte[8];
            if (freeHandle != 0 && (!records.Remove(freeHandle, out freeRecord) || freeRecord.Length != 8))
                throw new InvalidDataException("Unresolved free map-object handle.");
            var player = new RecoveredStartingPlayer(data, ItemStore.Word(data, 0x4dea), records, []);
            var world = new RecoveredOpeningGame(player, (short)ItemStore.Word(data, 0x482), (short)ItemStore.Word(data, 0x480), objects);
            if (operation is "special-room" or "fixed-room-populate")
            {
                var roomItems = new ItemStore(world, image, next);
                (byte Index, byte[] Record) AllocateRoomObject()
                {
                    var occupied = new bool[256]; foreach (byte index in objects.Keys) occupied[index] = true;
                    byte slot = MapObjectAllocation.FindFreeSlot(occupied);
                    if (slot == 0) throw new NotSupportedException("Native1088:0000 special-room object-slot exhaustion requires its caller pointer provenance."); // recovery-guard: e1-level-cache-transition
                    ushort handle = ItemStore.Word(data, 0x4960);
                    byte[] raw;
                    if (handle == 0) { handle = roomItems.ReserveHandle(); raw = new byte[8]; }
                    else { raw = freeRecord!; freeRecord = new byte[8]; ItemStore.Put(data, 0x4960, 0); }
                    objects.Add(slot, raw); handles.Add(slot, handle); ItemStore.Put(data, 0x4960 + slot * 2, handle);
                    return (slot, raw);
                }
                byte CreateRoomTrap(MapPosition point, byte kind)
                {
                    var allocated = AllocateRoomObject(); allocated.Record[4] = kind; return allocated.Index;
                }
                List<string> roomMessages = [];
                uint roomRandom = ItemStore.Read32(data, 0x4eb2);
                (MapPosition Origin, short Width, short Height)? placed = null;
                if (operation == "special-room")
                {
                    if (input.EnumerateObject().Count() != 2 || !input.TryGetProperty("definition", out var definition) ||
                        !input.TryGetProperty("lit", out var lit) || lit.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                        throw new ArgumentException("Special room requires its original definition index and lighting flag.");
                    placed = SpecialRoomBuilder.TryPlace(image, data, lit.GetBoolean(), definition.GetInt32(), 255 - objects.Count,
                        AllocateRoomObject, CreateRoomTrap, ref roomRandom);
                }
                else
                {
                    byte[] descriptor = Convert.FromHexString(input.GetProperty("descriptor").GetString()!);
                    short[] bounds = input.GetProperty("room").EnumerateArray().Select(value => value.GetInt16()).ToArray();
                    if (descriptor.Length != 27 || bounds.Length != 4 || bounds[0] < 0 || bounds[1] < 0 ||
                        bounds[2] < 1 || bounds[3] < 1 || bounds[0] + bounds[2] > ItemStore.Word(data, 0x482) ||
                        bounds[1] + bounds[3] > ItemStore.Word(data, 0x480))
                        throw new ArgumentException("Fixed room requires a27-byte descriptor and bounded left/top/width/height.");
                    placed = (new MapPosition(bounds[0], bounds[1]), bounds[2], bounds[3]);
                    FixedDungeonRoomBuilder.Populate(image, data, roomItems, objects, handles, descriptor, placed.Value,
                        AllocateRoomObject, ref roomRandom, roomMessages.Add);
                }
                ItemStore.Put32(data, 0x4eb2, roomRandom);
                var exported = roomItems.Records.ToDictionary(pair => pair.Key, pair => pair.Value);
                foreach (var pair in handles) exported.Add(pair.Value, objects[pair.Key]);
                if (ItemStore.Word(data, 0x4960) != 0) exported.Add(ItemStore.Word(data, 0x4960), freeRecord!);
                object? roomCaches = state.TryGetProperty("levelCaches", out var caches) ? caches.Clone() : null;
                return Result(data, exported, roomItems.NextHandle, operation == "fixed-room-populate" ? (uint)placed!.Value.Origin.X : placed is null ? 0u : 1u, roomMessages, draws, evidenceReads,
                    levelCaches: roomCaches, oracleContract: new { name = operation == "special-room" ? "original-special-room-placement" : "fixed-room-population-component",
                        nativeEntry = operation == "special-room" ? "1050:1f42" : "1050:224c",
                        bounds = placed is { } room ? new int[] { room.Origin.X, room.Origin.Y, room.Origin.X + room.Width, room.Origin.Y + room.Height } : null });
            }
            if (operation == "cursor-command")
            {
                ushort action = input.GetProperty("action").GetUInt16();
                short[] screen = input.GetProperty("screenPoint").EnumerateArray().Select(value => value.GetInt16()).ToArray();
                short[] origin = input.GetProperty("clientOrigin").EnumerateArray().Select(value => value.GetInt16()).ToArray();
                if (screen.Length != 2 || origin.Length != 2 || ItemStore.Word(data, 0x4eae) != 0x1234)
                    throw new ArgumentException("Cursor command requires the declared HWND and signed16 host points.");
                int[] viewportOffsets = [0x412c,0x412e,0x3d84,0x4be8,0x495e,0x4d68];
                ushort[] viewportValues = viewportOffsets.Select(offset => ItemStore.Word(data, offset)).ToArray();
                var session = new OpeningGameSession(image, world, data[0x4d22] != 0, new DriverClock(), null, handles, next);
                for (int index = 0; index < viewportOffsets.Length; index++) ItemStore.Put(data, viewportOffsets[index], viewportValues[index]);
                BindPaintHost(session, request);
                session.RestoreStepCachePayloads(memoryCaches, diskCaches, nextCacheHandle, nextDiskCacheToken);
                session.RestoreFreeObjectRecord(freeRecord!);
                string? unsupportedCursor = null;
                try { session.DispatchCursorInput(action, new(unchecked((short)(screen[0] - origin[0])), unchecked((short)(screen[1] - origin[1])))); }
                catch (NotSupportedException error) { unsupportedCursor = error.Message; }
                var cursorLevels = (LevelWorld)typeof(OpeningGameSession).GetField("levels", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(session)!;
                MapPosition client = cursorLevels.CursorClient ?? new(unchecked((short)(screen[0] - origin[0])), unchecked((short)(screen[1] - origin[1])));
                var exported = session.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value);
                foreach (var pair in session.ObjectHandles) exported.Add(pair.Value, session.MapObject(pair.Key).ToArray());
                ushort free = ItemStore.Word(data, 0x4960); if (free != 0) exported.Add(free, session.FreeObjectRecord);
                return Result(data, exported, session.NextHandle, 0, session.Messages, draws, evidenceReads, unsupportedCursor,
                    levelCaches: session.StepCachePayloads, cursorScreenPoint: new short[] { unchecked((short)(client.X + origin[0])), unchecked((short)(client.Y + origin[1])) },
                    cursorBeeps: Enumerable.Repeat(0, cursorLevels.CursorBeeps).ToArray());
            }
            if (operation == "gameplay-options-command")
            {
                if (input.EnumerateObject().Any(property => property.Name != "checks"))
                    throw new ArgumentException("Gameplay Options accepts seven checks or null INIT-only.");
                JsonElement checks = input.GetProperty("checks");
                bool[]? decision = checks.ValueKind == JsonValueKind.Null ? null : checks.EnumerateArray().Select(check => check.GetBoolean()).ToArray();
                if (decision is { Length: not 7 }) throw new ArgumentException("Gameplay Options requires seven checks.");
                int[] offsets = [0x4c6e, 0xb2, 0x5b2, 0xb4, 0xb6, 0x4c5a, 0x9e];
                ushort[] initialRaw = offsets.Select(offset => ItemStore.Word(data, offset)).ToArray();
                var session = new OpeningGameSession(image, world, data[0x4d22] != 0, new DriverClock(), null, handles, next);
                session.RestoreStepCachePayloads(memoryCaches, diskCaches, nextCacheHandle, nextDiskCacheToken);
                session.RestoreFreeObjectRecord(freeRecord!);
                var opened = session.OpenGameplayOptions();
                string? optionsUnsupported = null;
                var finished = opened;
                if (decision is not null)
                    try { finished = session.ResolveGameplayOptions(decision); }
                    catch (NotSupportedException error) { optionsUnsupported = error.Message; finished = session.Snapshot(); }
                var exported = session.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value);
                foreach (var pair in session.ObjectHandles) exported.Add(pair.Value, session.MapObject(pair.Key).ToArray());
                ushort free = ItemStore.Word(session.Data, 0x4960);
                if (free != 0) exported.Add(free, session.FreeObjectRecord);
                return Result(session.Data.ToArray(), exported, session.NextHandle, 0,
                    finished.Message.Split("\r\n", StringSplitOptions.RemoveEmptyEntries), draws, evidenceReads,
                    unsupported: optionsUnsupported, levelCaches: session.StepCachePayloads,
                    gameplayOptionsDialog: new { initialRaw, checks = opened.GameplayOptions?.Checks,
                        committed = decision is not null && optionsUnsupported is null },
                    oracleContract: new { name = "original-options-dialog-callback", nativeEntry = "1030:2a40",
                        wholeNativeCommand = false, scope = "actual resource13e INIT/OK and original1000:1ab8 plus1000:0b72/0fd0 WM_SIZE DS writes under declared software-host client dimensions; commandD3 caller, Win16 outer-to-client metrics, repaint and description HWND callback excluded" });
            }
            if (operation == "spell-menu-command")
            {
                if (input.EnumerateObject().Any(property => property.Name is not ("assignments" or "close")))
                    throw new ArgumentException("Spell menu accepts assignments and an explicit close decision.");
                var session = new OpeningGameSession(image,world,data[0x4d22] != 0,new DriverClock(),null,handles,next);
                BindPaintHost(session,request);
                session.RestoreStepCachePayloads(memoryCaches,diskCaches,nextCacheHandle,nextDiskCacheToken);
                session.RestoreFreeObjectRecord(freeRecord!);
                var initial = session.OpenSpellMenu().SpellMenu!;
                SpellMenuView current = initial;
                int selectedSlot = 0, selectedChoice = -1;
                foreach (var assignment in input.GetProperty("assignments").EnumerateArray())
                {
                    selectedSlot = assignment.GetProperty("slot").GetInt32();
                    selectedChoice = assignment.GetProperty("choice").GetInt32();
                    if (selectedSlot is < -1 or >= 10 || selectedChoice < -1 || selectedChoice > initial.Choices.Length)
                        throw new ArgumentException("Invalid original listbox selection.");
                    if (selectedSlot == -1 || selectedChoice == -1) continue;
                    current = session.AssignSpellShortcut(selectedSlot,selectedChoice == 0 ? null : initial.Choices[selectedChoice-1].Index).SpellMenu!;
                }
                bool close = input.GetProperty("close").GetBoolean();
                var finished = close ? session.CloseSpellMenu() : session.Snapshot();
                var exported = session.ItemRecords.ToDictionary(pair => pair.Key,pair => pair.Value);
                foreach (var pair in session.ObjectHandles) exported.Add(pair.Value,session.MapObject(pair.Key).ToArray());
                ushort free = ItemStore.Word(session.Data,0x4960);
                if (free != 0) exported.Add(free,session.FreeObjectRecord);
                return Result(session.Data.ToArray(),exported,session.NextHandle,0,
                    finished.Message.Split("\r\n",StringSplitOptions.RemoveEmptyEntries),draws,evidenceReads,levelCaches:session.StepCachePayloads,
                    spellMenuDialog:new { initialSlots=initial.Slots,initialSlotTexts=initial.SlotTexts,
                        choices=new[]{initial.NoneText}.Concat(initial.Choices.Select(spell => spell.Name)).ToArray(),
                        slots=finished.SpellShortcuts ?? current.Slots,slotTexts=current.SlotTexts,count=ItemStore.Word(session.Data,0x81a),pending=!close,selectedSlot,selectedChoice });
            }
            if (operation == "character-details-command")
            {
                if (input.EnumerateObject().Any(property => property.Name is not ("text" or "attributes")))
                    throw new ArgumentException("Character dialog accepts text and optional Attributes view.");
                var text = input.GetProperty("text");
                if (text.ValueKind is not (JsonValueKind.String or JsonValueKind.Null)) throw new ArgumentException("Supply a name or null Cancel.");
                var session = new OpeningGameSession(image,world,data[0x4d22] != 0,new DriverClock(),null,handles,next);
                BindPaintHost(session,request);
                session.RestoreStepCachePayloads(memoryCaches,diskCaches,nextCacheHandle,nextDiskCacheToken);
                session.RestoreFreeObjectRecord(freeRecord!);
                var initial = session.OpenCharacterDetails().CharacterDetails!;
                string[]? attributes = null;
                string? characterUnsupported = null; OpeningSnapshot finished;
                try
                {
                    if (input.TryGetProperty("attributes",out var descriptions) && descriptions.GetBoolean())
                    {
                        attributes = session.OpenCharacterAttributes().CharacterDetails!.Descriptions!.Entries;
                        _ = session.CloseCharacterAttributes();
                    }
                    finished = session.ResolveCharacterDetails(text.ValueKind == JsonValueKind.Null ? null : text.GetString());
                }
                catch (NotSupportedException error) { characterUnsupported = error.Message; finished = session.Snapshot(); }
                var exported = session.ItemRecords.ToDictionary(pair => pair.Key,pair => pair.Value);
                foreach (var pair in session.ObjectHandles) exported.Add(pair.Value,session.MapObject(pair.Key).ToArray());
                ushort free = ItemStore.Word(session.Data,0x4960);
                if (free != 0) exported.Add(free,session.FreeObjectRecord);
                return Result(session.Data.ToArray(),exported,session.NextHandle,0,
                    finished.Message.Split("\r\n",StringSplitOptions.RemoveEmptyEntries),draws,evidenceReads,unsupported:characterUnsupported,levelCaches:session.StepCachePayloads,
                    characterDetailsDialog:new { view=initial, attributes,
                        avatarResource=initial.AvatarResourceIndex is int avatarIndex ? image.Resources[avatarIndex].Name : null,
                        difficultyResource=image.Resources[initial.DifficultyResourceIndex].Name, nameBuffer=Convert.ToHexStringLower(session.Data.Slice(0x40ae,80)),customIcon=session.Data[0x4d23] });
            }
            if (operation == "story-text-command")
            {
                if (input.EnumerateObject().Any(property => property.Name != "actions"))
                    throw new ArgumentException("Story text accepts a parameterized actions array.");
                var actions = input.GetProperty("actions");
                if (actions.ValueKind != JsonValueKind.Array) throw new ArgumentException("Story text actions must be an array.");
                var session = new OpeningGameSession(image, world, data[0x4d22] != 0, new DriverClock(), null, handles, next);
                session.RestoreStepCachePayloads(memoryCaches, diskCaches, nextCacheHandle, nextDiskCacheToken);
                session.RestoreFreeObjectRecord(freeRecord!);
                var windows = new List<Guid>();
                var windowWords = new Dictionary<Guid, (ushort Page, ushort Remaining)>();
                var trace = new List<object>();
                var requests = new List<object>();
                var loads = new List<ushort>();
                OpeningSnapshot current = session.Snapshot();
                object State(OpeningSnapshot snapshot)
                {
                    foreach (var text in snapshot.StoryWindows ?? []) windowWords[text.Id] = (text.Page, text.Remaining);
                    return new
                    {
                        mainEnabled = snapshot.StoryMainEnabled,
                        texts = windows.Select((id, index) =>
                        {
                            var text = snapshot.StoryWindows?.FirstOrDefault(text => text.Id == id);
                            var words = windowWords[id];
                            return new { index, page = words.Page, remaining = words.Remaining, alive = text is not null };
                        }).ToArray()
                    };
                }
                trace.Add(new { action = "init", state = State(current) });
                int actionIndex = 0;
                foreach (var action in actions.EnumerateArray())
                {
                    string command = action.GetProperty("command").GetString()!;
                    var before = current.StoryWindows ?? [];
                    if (command == "create" && action.EnumerateObject().Count() == 3)
                    {
                        ushort count = action.GetProperty("count").GetUInt16(), page = action.GetProperty("page").GetUInt16();
                        if (count > 3 || page > 15)
                            throw new ArgumentException("Story text Create requires a valid original count/page.");
                        session.PresentStoryWindow(count, page);
                        current = session.Snapshot();
                        requests.Add(new { mode = count, page, parent = ItemStore.Word(data, 0x4eae) });
                        if (current.StoryWindows!.Length == before.Length + 1)
                        {
                            windows.Add(current.StoryWindows[^1].Id);
                            loads.Add(page);
                        }
                        else if (current.StoryWindows.Length != before.Length)
                            throw new InvalidOperationException("Story presenter changed unrelated text windows.");
                    }
                    else if (command is ("next" or "done" or "escape" or "close-text") &&
                        (action.EnumerateObject().Count() == 1 || action.EnumerateObject().Count() == 2 && action.TryGetProperty("window", out _)))
                    {
                        int index;
                        if (action.TryGetProperty("window", out var selected)) index = selected.GetInt32();
                        else index = windows.FindLastIndex(id => before.Any(text => text.Id == id));
                        if (index < 0 || index >= windows.Count || !before.Any(text => text.Id == windows[index]))
                            throw new ArgumentException("Story text action requires a live text window.");
                        var id = windows[index];
                        ushort remaining = before.Single(text => text.Id == id).Remaining;
                        if (command == "next" && remaining == 1 || command == "done" && remaining != 1)
                            throw new ArgumentException("Story text action disagrees with current Next/Done label.");
                        current = command switch
                        {
                            "next" => session.NextStoryText(id),
                            "done" => session.CloseStoryText(id, true),
                            "escape" => session.CloseStoryText(id, true),
                            _ => session.CloseStoryText(id, false)
                        };
                    }
                    else if (command == "paint" && action.EnumerateObject().All(property => property.Name is "command" or "window"))
                    {
                        int index = action.TryGetProperty("window", out var selected) ? selected.GetInt32()
                            : windows.FindLastIndex(id => before.Any(window => window.Id == id));
                        if (index < 0 || index >= windows.Count || !before.Any(window => window.Id == windows[index]))
                            throw new ArgumentException("Story paint requires a live text window.");
                        ushort page = before.Single(window => window.Id == windows[index]).Page;
                        if (image.Resources.Any(resource => resource.Type == "custom-260" && resource.Name == page.ToString(System.Globalization.CultureInfo.InvariantCulture))) loads.Add(page);
                    }
                    else throw new ArgumentException("Unsupported Story text action.");
                    trace.Add(new { action = command, state = State(current) });
                    if (current.Ending?.Phase == "save" && actionIndex != actions.GetArrayLength() - 1)
                        throw new ArgumentException("Story text actions cannot continue beyond pending original Save As.");
                    actionIndex++;
                }
                var exported = session.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value);
                foreach (var pair in session.ObjectHandles) exported.Add(pair.Value, session.MapObject(pair.Key).ToArray());
                ushort free = ItemStore.Word(session.Data, 0x4960);
                if (free != 0) exported.Add(free, session.FreeObjectRecord);
                return Result(session.Data.ToArray(), exported, session.NextHandle, 0,
                    current.Message.Split("\r\n", StringSplitOptions.RemoveEmptyEntries), draws, evidenceReads,
                    levelCaches: session.StepCachePayloads, storyTextWindows: trace,
                    storyTextPresenterRequests: requests, storyTextResourceLoads: loads,
                    storyTextPendingSaveAs: current.Ending?.Phase == "save",
                    oracleContract: new { name = "original-campaign-story-text-windows", nativeEntry = "1088:1aee ->1088:1c4a/1faa", wholeNativeCommand = false,
                        scope = "original story presenter/text-window callbacks through pending10b0:0000 Save As entry under declared owner HWND; Win16 geometry, USER lifetime and Save As continuation excluded" });
            }
            if (operation == "review-story-command")
            {
                if (input.EnumerateObject().Any(property => property.Name is not ("actions" or "saveResult" or "wholeCaller")))
                    throw new ArgumentException("Review Story accepts a parameterized actions array.");
                bool completeSave = input.TryGetProperty("saveResult", out var saveResult);
                if (completeSave && (saveResult.ValueKind != JsonValueKind.Number || !saveResult.TryGetInt32(out int saveValue) || saveValue != 1))
                    throw new ArgumentException("Review Story accepts only a successful Save As result.");
                bool wholeReviewCaller = input.TryGetProperty("wholeCaller", out var wholeCaller);
                if (wholeReviewCaller && (wholeCaller.ValueKind != JsonValueKind.True || !completeSave))
                    throw new ArgumentException("Whole Review caller requires a declared successful Save As return.");
                var actions = input.GetProperty("actions");
                if (actions.ValueKind != JsonValueKind.Array)
                    throw new ArgumentException("Review Story actions must be an array.");
                var session = new OpeningGameSession(image, world, data[0x4d22] != 0, new DriverClock(), null, handles, next);
                session.RestoreStepCachePayloads(memoryCaches, diskCaches, nextCacheHandle, nextDiskCacheToken);
                session.RestoreFreeObjectRecord(freeRecord!);
                var windows = new List<Guid>();
                var windowWords = new Dictionary<Guid, (ushort Page, ushort Remaining)>();
                var trace = new List<object>();
                OpeningSnapshot current = session.OpenStoryReview();
                ReviewStoryView? lastReview = current.StoryReview;
                object State(OpeningSnapshot snapshot)
                {
                    var review = snapshot.StoryReview;
                    if (review is not null) lastReview = review;
                    foreach (var text in review?.Texts ?? []) windowWords[text.Id] = (text.Page, text.Remaining);
                    return new
                    {
                        entries = lastReview?.Entries.Select(entry => entry.Title).ToArray() ?? [],
                        selectedIndex = lastReview?.SelectedIndex ?? -1,
                        open = review is not null,
                        mainEnabled = review?.MainEnabled ?? true,
                        texts = windows.Select((id, index) =>
                        {
                            var text = review?.Texts.FirstOrDefault(text => text.Id == id);
                            var words = windowWords[id];
                            return new { index, page = words.Page,
                                remaining = words.Remaining, alive = text is not null };
                        }).ToArray()
                    };
                }
                trace.Add(new { action = "init", state = State(current) });
                int actionIndex = 0;
                foreach (var action in actions.EnumerateArray())
                {
                    string command = action.GetProperty("command").GetString()!;
                    var before = current.StoryReview;
                    if (command == "select" && action.EnumerateObject().Count() == 2)
                        current = session.SelectReviewStory(action.GetProperty("index").GetInt32());
                    else if (command is ("view" or "double-click") && action.EnumerateObject().Count() == 1)
                    {
                        current = session.ViewReviewStory();
                        if (current.StoryReview?.Texts.Length > before?.Texts.Length)
                            windows.Add(current.StoryReview.Texts[^1].Id);
                    }
                    else if (command is ("paint" or "next" or "done" or "escape" or "close-text") &&
                        (action.EnumerateObject().Count() == 1 || action.EnumerateObject().Count() == 2 && action.TryGetProperty("window", out _)))
                    {
                        int index;
                        if (action.TryGetProperty("window", out var selected)) index = selected.GetInt32();
                        else index = windows.FindLastIndex(id => before?.Texts.Any(text => text.Id == id) == true);
                        if (index < 0 || index >= windows.Count || before?.Texts.Any(text => text.Id == windows[index]) != true)
                            throw new ArgumentException("Review action requires a live text window.");
                        var id = windows[index];
                        ushort remaining = before.Texts.Single(text => text.Id == id).Remaining;
                        if (command == "next" && remaining == 1 || command == "done" && remaining != 1)
                            throw new ArgumentException("Review text action disagrees with current Next/Done label.");
                        current = command switch
                        {
                            "paint" => current,
                            "next" => session.NextReviewText(id),
                            "done" => session.CloseReviewText(id, true),
                            "escape" => session.CloseReviewText(id, true),
                            _ => session.CloseReviewText(id, false)
                        };
                    }
                    else if (command == "close-review" && action.EnumerateObject().Count() == 1)
                        current = session.CloseStoryReview();
                    else throw new ArgumentException("Unsupported Review Story action.");
                    if (completeSave && current.Ending?.Phase == "save")
                        current = session.ResolvePartOneEnding(1);
                    trace.Add(new { action = command, state = State(current) });
                    if (current.Ending?.Phase == "save" && actionIndex != actions.GetArrayLength() - 1)
                        throw new ArgumentException("Review Story actions cannot continue beyond pending original Save As.");
                    actionIndex++;
                }
                if (wholeReviewCaller && (current.StoryReview is not null || current.Ending?.Phase == "save"))
                    throw new ArgumentException("Whole Review caller requires a closed dialog.");
                var exported = session.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value);
                foreach (var pair in session.ObjectHandles) exported.Add(pair.Value, session.MapObject(pair.Key).ToArray());
                ushort free = ItemStore.Word(session.Data, 0x4960);
                if (free != 0) exported.Add(free, session.FreeObjectRecord);
                return Result(session.Data.ToArray(), exported, session.NextHandle, 0,
                    current.Message.Split("\r\n", StringSplitOptions.RemoveEmptyEntries), draws, evidenceReads,
                    levelCaches: session.StepCachePayloads, reviewStoryDialog: trace,
                    reviewStoryPendingSaveAs: current.Ending?.Phase == "save",
                    oracleContract: new { name = "original-review-story-dialog-callback", nativeEntry = "1030:2930", wholeNativeCommand = false,
                        scope = wholeReviewCaller ? "actual1000:019c Review caller and queued tail with a declared successful10b0:0000 return and modal host; file writing, geometry and USER sibling destruction order excluded" : completeSave ? "actual resource13d and story callbacks with a declared successful10b0:0000 return; file writing, Win16 dialog owner setup, geometry, USER sibling destruction order and outer caller continuation excluded" : "actual resource13d INIT/WM_COMMAND callback and original story presenter/text-window callbacks through pending10b0:0000 Save As entry; Win16 dialog owner setup, window geometry, USER-owned sibling destruction order and Save As continuation excluded" });
            }
            if (operation == "item-name-command")
            {
                if (input.EnumerateObject().Any(property => property.Name is not ("handle" or "text" or "selectionContext")))
                    throw new ArgumentException("Name Object accepts handle, explicit text/null Cancel and optional selectionContext.");
                ushort requestedHandle = input.GetProperty("handle").GetUInt16();
                ushort selectedHandle;
                ushort selectedOwner = 0;
                bool selectedStock = false;
                JsonElement text = input.GetProperty("text");
                if (text.ValueKind is not (JsonValueKind.String or JsonValueKind.Null))
                    throw new ArgumentException("Name Object text must be a string or null Cancel.");
                if (input.TryGetProperty("selectionContext", out var context))
                {
                    if (context.ValueKind != JsonValueKind.Object || context.EnumerateObject().Count() != 1)
                        throw new ArgumentException("Name Object selectionContext must name one native selection owner.");
                    if (context.TryGetProperty("fixedSlot", out var fixedSlot))
                    {
                        ushort slot = fixedSlot.GetUInt16();
                        if (slot >= 15) throw new ArgumentOutOfRangeException(nameof(fixedSlot));
                        ItemStore.Put(data, 0x4914, ushort.MaxValue); ItemStore.Put(data, 0x4156, slot);
                        selectedHandle = ItemStore.Word(records[ItemStore.Word(data, 0x4dea)], 43 + slot * 5);
                    }
                    else if (context.TryGetProperty("activeRow", out var activeRow))
                    {
                        ushort row = activeRow.GetUInt16();
                        if (row >= ItemStore.Word(data, 0x4cbc)) throw new ArgumentOutOfRangeException(nameof(activeRow));
                        ItemStore.Put(data, 0x4914, row);
                        int entry = 0x4b60 + row * 17;
                        ushort owner = ItemStore.Word(data, entry + 15);
                        selectedOwner = owner;
                        ushort slot = ItemStore.Word(data, entry + 13);
                        selectedStock = (data[entry + 11] & 1) != 0;
                        selectedHandle = slot == ushort.MaxValue ? (ushort)0 : ItemStore.Word(records[owner], 43 + slot * 5);
                    }
                    else throw new ArgumentException("Name Object selectionContext is fixedSlot or activeRow.");
                }
                else
                {
                    byte[] inventory = records[ItemStore.Word(data, 0x4dea)];
                    int[] matching = Enumerable.Range(0, 15).Where(slot => ItemStore.Word(inventory, 43 + slot * 5) == requestedHandle).ToArray();
                    if (matching.Length != 1) throw new ArgumentException("Name Object handle requires one fixed player slot or explicit selectionContext.");
                    ItemStore.Put(data, 0x4914, ushort.MaxValue); ItemStore.Put(data, 0x4156, (ushort)matching[0]);
                    selectedHandle = requestedHandle;
                }
                var session = new OpeningGameSession(image, world, data[0x4d22] != 0, new DriverClock(), null, handles, next);
                session.RestoreStepCachePayloads(memoryCaches, diskCaches, nextCacheHandle, nextDiskCacheToken);
                session.RestoreFreeObjectRecord(freeRecord!);
                if (selectedOwner != 0 && selectedOwner != ItemStore.Word(data, 0x4dea) && !selectedStock)
                    session.BindContainerComponent(selectedOwner, false);
                var opened = session.BeginNameObject(selectedHandle, selectedStock);
                var prompt = opened.NameObject;
                var finished = prompt is null ? opened : session.ResolveNameObject(text.GetString());
                var exported = session.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value);
                foreach (var pair in session.ObjectHandles) exported.Add(pair.Value, session.MapObject(pair.Key).ToArray());
                ushort free = ItemStore.Word(session.Data, 0x4960);
                if (free != 0) exported.Add(free, session.FreeObjectRecord);
                object? caches = session.StepCachePayloads;
                string[] messages = finished.Message.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
                return Result(session.Data.ToArray(), exported, session.NextHandle, 0, messages, draws, evidenceReads,
                    levelCaches: caches,
                    nameObjectDialog: new { opened = prompt is not null, defaultText = prompt?.DefaultText,
                        selectedHandle = prompt is null ? (ushort)0 : selectedHandle,
                        accepted = prompt is not null && text.ValueKind == JsonValueKind.String,
                        nativeEntry = "1028:143a", callback = "1030:1236", resource = 0x132, wholeCallerCompleted = true },
                    oracleContract: new { name = "original-name-object-command", nativeEntry = "1028:143a ->1030:1236",
                        wholeNativeCommand = true, scope = "original selected-item gating, resource132 INIT/OK/Cancel, name lifetime and caller refresh; declared modal Win16 edit host" });
            }
            int saleSourceRow = -1;
            int saleTargetRow = 0;
            ushort saleSourceSlot = 0;
            ushort saleSourceOwner = 0;
            if (operation == "merchant-sale")
            {
                if (data[0x4eb6] != 2) throw new ArgumentException("Native1020:0ed0 sale view context requires the active merchant phase.");
                ushort handle = input.GetProperty("handle").GetUInt16();
                ushort salePlayer = ItemStore.Word(data, 0x4dea);
                byte[] inventory = records[salePlayer];
                ushort bag = ItemStore.Word(inventory, 108);
                ushort belt = ItemStore.Word(inventory, 63);
                var owners = new List<ushort> { salePlayer };
                if (bag != 0) owners.Add(bag);
                if (belt != 0 && records[belt][0] == 15) owners.Add(belt);
                if (input.TryGetProperty("sourceContainer", out var saleSource) && !owners.Contains(saleSource.GetUInt16())) owners.Add(saleSource.GetUInt16());
                var selectedSource = owners.Where(records.ContainsKey).SelectMany(owner =>
                    Enumerable.Range(0, ItemStore.Word(records[owner], 36))
                        .Where(index => ItemStore.Word(records[owner], 43 + index * 5) == handle)
                        .Select(index => (Owner: owner, Index: index))).Single();
                saleSourceOwner = selectedSource.Owner; int selected = selectedSource.Index; saleSourceSlot = (ushort)selected;
                ushort stock = ItemStore.Word(data, 0x5ae) == 3 ? (ushort)0 : ItemStore.Word(data, 0x52e + ItemStore.Word(data, 0x5ae) * 14);
                var parents = new List<ushort>();
                if (bag != 0) parents.Add(bag);
                saleTargetRow = parents.Count; parents.Add(stock);
                if (saleSourceOwner != salePlayer && saleSourceOwner != bag) parents.Add(saleSourceOwner);
                saleSourceRow = saleSourceOwner == salePlayer ? -1 : parents.IndexOf(saleSourceOwner);
                for (int rowIndex = 0; rowIndex < parents.Count; rowIndex++)
                {
                    int row = 0x4b60 + rowIndex * 17;
                    data.AsSpan(row, 17).Clear(); ItemStore.Put(data, row, (ushort)(rowIndex + 2));
                    data[row + 10] = 2; data[row + 11] = rowIndex == saleTargetRow ? (byte)1 : (byte)0;
                    ItemStore.Put(data, row + 13, rowIndex == saleSourceRow ? (ushort)selected : (ushort)65535);
                    ItemStore.Put(data, row + 15, parents[rowIndex]);
                }
                ItemStore.Put(data, 0x4cbc, (ushort)parents.Count); ItemStore.Put(data, 0x4d88, 1); ItemStore.Put(data, 0x4914, saleSourceRow < 0 ? ushort.MaxValue : (ushort)saleSourceRow);
                ItemStore.Put(data, 0x1c6, (ushort)selected); ItemStore.Put(data, 0x1c8, (ushort)selected);
                ItemStore.Put(data, 0x4d8c, handle); ItemStore.Put(data, 0x4ebc, 1);
            }
            if (operation == "merchant-buy")
            {
                if (input.EnumerateObject().Any(property => property.Name is not ("handle" or "proceed" or "localDateTime" or "quantityText")) ||
                    input.TryGetProperty("proceed", out var decision) && decision.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                    throw new ArgumentException("Buy requires an item handle and optional explicit yes/no decision.");
                ushort shop = ItemStore.Word(data, 0x5ae);
                if (data[0x4eb6] != 2 || shop is not (0 or 1 or 4 or 5 or 6 or 7))
                    throw new ArgumentException("Buy requires an active retail merchant.");
                ushort handle = input.GetProperty("handle").GetUInt16();
                ushort stock = ItemStore.Word(data, 0x52e + shop * 14);
                byte[] inventory = records[ItemStore.Word(data, 0x4dea)];
                ushort bag = ItemStore.Word(inventory, 108);
                if (stock == 0 || bag == 0 || !records.ContainsKey(bag) || !records.TryGetValue(stock, out var contents))
                    throw new ArgumentException("Buy requires actual stock and bag records.");
                int selected = Enumerable.Range(0, ItemStore.Word(contents, 36))
                    .Single(index => ItemStore.Word(contents, 43 + index * 5) == handle);
                for (int rowIndex = 0; rowIndex < 2; rowIndex++)
                {
                    int row = 0x4b60 + rowIndex * 17;
                    data.AsSpan(row, 17).Clear(); ItemStore.Put(data, row, (ushort)(rowIndex + 2));
                    data[row + 10] = 2; data[row + 11] = (byte)(1 - rowIndex);
                    ItemStore.Put(data, row + 13, rowIndex == 0 ? (ushort)selected : ushort.MaxValue);
                    ItemStore.Put(data, row + 15, rowIndex == 0 ? stock : bag);
                }
                ItemStore.Put(data, 0x4cbc, 2); ItemStore.Put(data, 0x4d88, 1); ItemStore.Put(data, 0x4914, 0);
                ItemStore.Put(data, 0x1c6, (ushort)selected); ItemStore.Put(data, 0x1c8, (ushort)selected);
                ItemStore.Put(data, 0x4d8c, handle); ItemStore.Put(data, 0x4ebc, 1);
            }
            if (operation == "item-drop")
            {
                ushort incoming = input.GetProperty("handle").GetUInt16();
                byte[] inventory = records[ItemStore.Word(data, 0x4dea)];
                ushort bag = ItemStore.Word(inventory, 108);
                byte[] contents = records[bag];
                int selected = Enumerable.Range(0, ItemStore.Word(contents, 36)).Single(index => ItemStore.Word(contents, 43 + index * 5) == incoming);
                byte mapIndex = data[0xce4 + (data[0x4d1c] * 64 + data[0x4d1d]) * 3];
                ushort floor = mapIndex == 0 ? (ushort)0 : ItemStore.Word(objects[mapIndex], 2);
                for (int index = 0; index < 2; index++)
                {
                    int row = 0x4b60 + index * 17; data.AsSpan(row, 17).Clear();
                    ItemStore.Put(data, row, (ushort)(index + 2)); data[row + 10] = 2; data[row + 11] = (byte)index;
                    ItemStore.Put(data, row + 13, index == 0 ? (ushort)selected : ushort.MaxValue);
                    ItemStore.Put(data, row + 15, index == 0 ? bag : floor);
                }
                ItemStore.Put(data, 0x4cbc, 2); ItemStore.Put(data, 0x4d88, 1); ItemStore.Put(data, 0x4914, 0);
                ItemStore.Put(data, 0x1c6, (ushort)selected); ItemStore.Put(data, 0x1c8, (ushort)selected);
                ItemStore.Put(data, 0x4d8c, incoming); ItemStore.Put(data, 0x4ebc, 1);
            }
            if (operation is "inventory-transfer" or "merchant-identify")
            {
                ushort handle = input.GetProperty("handle").GetUInt16();
                string destination = operation == "merchant-identify" ? "hand" : input.GetProperty("destination").GetString()!;
                byte[] inventory = records[ItemStore.Word(data, 0x4dea)];
                ushort bag = ItemStore.Word(inventory,108), belt = ItemStore.Word(inventory,63);
                if (bag == 0) throw new NotSupportedException("Native1020:0ed0 object-list selection context without an actual bag is not recovered by the transfer driver."); // recovery-guard: e1-container-transfer
                ushort[] Children(ushort parent) => parent == 0 ? [] : Enumerable.Range(0,ItemStore.Word(records[parent],36)).Select(index=>ItemStore.Word(records[parent],43+index*5)).ToArray();
                bool hand = ItemStore.Word(inventory,78)==handle;
                int[] fixedSlots = Enumerable.Range(0,13).Where(slot => slot != 7 && ItemStore.Word(inventory,43+slot*5)==handle).ToArray();
                if (fixedSlots.Length > 1) throw new ArgumentException("Fixed equipment source requires unique ownership.");
                bool fixedSource = hand || fixedSlots.Length == 1;
                int selected = hand ? 7 : fixedSlots.Length == 1 ? fixedSlots[0] : Array.IndexOf(Children(bag),handle);
                bool fromBelt = !fixedSource && selected < 0 && Array.IndexOf(Children(belt),handle) >= 0;
                if(fromBelt) selected=Array.IndexOf(Children(belt),handle);
                ushort sourceContainer = input.TryGetProperty("sourceContainer", out var sourceProperty) ? sourceProperty.GetUInt16() : (ushort)0;
                bool fromOpened = !fixedSource && selected < 0 && sourceContainer != 0;
                if (fromOpened) selected = Array.IndexOf(Children(sourceContainer), handle);
                if (selected < 0) throw new ArgumentException("Transfer source does not contain the item.");
                var owners = new List<ushort> { bag };
                if (fromBelt || destination == "belt") owners.Add(belt);
                if (fromOpened && !owners.Contains(sourceContainer)) owners.Add(sourceContainer);
                ushort openedTarget = destination == "container" ? input.GetProperty("targetHandle").GetUInt16() : (ushort)0;
                if (openedTarget != 0 && !owners.Contains(openedTarget)) owners.Add(openedTarget);
                int sourceRow = fixedSource ? -1 : owners.IndexOf(fromOpened ? sourceContainer : fromBelt ? belt : bag);
                int rows = owners.Count;
                for(int rowIndex=0;rowIndex<rows;rowIndex++)
                {
                    int row=0x4b60+rowIndex*17;data.AsSpan(row,17).Clear();
                    ItemStore.Put(data,row,(ushort)(rowIndex+2));data[row+10]=2;
                    ItemStore.Put(data,row+13,rowIndex==sourceRow?(ushort)selected:(ushort)65535);
                    ItemStore.Put(data,row+15,owners[rowIndex]);
                }
                ItemStore.Put(data,0x4cbc,(ushort)rows);ItemStore.Put(data,0x4d88,1);ItemStore.Put(data,0x4914,fixedSource?(ushort)65535:(ushort)sourceRow);
                ItemStore.Put(data,0x4156,fixedSource?(ushort)selected:destination=="hand"?(ushort)7:destination=="equipment"?input.GetProperty("slot").GetUInt16():(ushort)13);
                ItemStore.Put(data,0x1c6,(ushort)selected);ItemStore.Put(data,0x1c8,(ushort)selected);ItemStore.Put(data,0x4d8c,handle);ItemStore.Put(data,0x4ebc,1);
                if (operation == "merchant-identify")
                {
                    if (ItemStore.Word(data, 0x5ae) != 2) throw new ArgumentException("Identification requires merchant2.");
                    int row = 0x4b60 + rows * 17; data.AsSpan(row,17).Clear();
                    ItemStore.Put(data,row,(ushort)(rows+2)); data[row+10]=2; data[row+11]=1;
                    ItemStore.Put(data,row+13,ushort.MaxValue); ItemStore.Put(data,row+15,ItemStore.Word(data,0x52e+2*14));
                    ItemStore.Put(data,0x4cbc,(ushort)(rows+1));
                    ItemStore.Put(data,0x98,4);
                }
            }
            if (operation is "sort-pack-command" or "floor-pickup" or "free-hand" or "container-open" or "container-take" or "item-drop" or "merchant-sale" or "merchant-identify" or "merchant-buy" or "inventory-transfer")
            {
                var session = new OpeningGameSession(image, world, data[0x4d22] != 0, new DriverClock(), null, handles, next);
                BindPaintHost(session,request);
                session.RestoreStepCachePayloads(memoryCaches, diskCaches, nextCacheHandle, nextDiskCacheToken);
                session.RestoreFreeObjectRecord(freeRecord!);
                OpeningSnapshot? snapshot = null; string? containerUnsupported = null;
                List<string> saleMessages = [];
                object? quantityDialog = null;
                object? purchaseDialog = null;
                object? identificationDialog = null;
                string? beforeQuantity = null;
                int drawsBeforeQuantity = 0;
                OpeningSnapshot ResolveQuantity(OpeningSnapshot current)
                {
                    bool supplied = input.TryGetProperty("quantityText", out var text);
                    if (current.QuantitySelection is not { } prompt)
                    {
                        if (supplied) throw new ArgumentException("Unused quantity decision.");
                        return current;
                    }
                    ushort source = ItemStore.Word(data, 0x3d6a);
                    bool purse = ItemStore.Word(data, 0x3d68) != 0;
                    if (supplied)
                    {
                        if (text.ValueKind is not (JsonValueKind.String or JsonValueKind.Null))
                            throw new ArgumentException("Quantity text must be a string or null Cancel.");
                        beforeQuantity = JsonSerializer.Serialize(ExportState(session));
                        drawsBeforeQuantity = draws.Count;
                        current = session.ResolveQuantitySelection(text.GetString());
                    }
                    var selected = session.LastQuantitySelection;
                    quantityDialog = new { sourceHandle = prompt.Handle, sourceContainer = source, purseSource = purse,
                        defaultText = prompt.DefaultText, selectedHandle = selected?.Handle ?? 0,
                        removeOriginal = selected?.RemoveOriginal ?? false, pending = current.QuantitySelection is not null };
                    return current;
                }
                string before = JsonSerializer.Serialize(ExportState(session));
                try
                {
                    if (operation == "merchant-buy")
                    {
                        ushort? sourceCount = null;
                        session.TransferTailObserver = tail =>
                        {
                            sourceCount = tail.SourceCount;
                            InventoryTransferSelectionRules.Apply(data, tail.ReachedUiTail, false, false, true, tail.SourceCount);
                        };
                        snapshot = ResolveQuantity(session.Buy(input.GetProperty("handle").GetUInt16()));
                        var prompt = snapshot.Purchase;
                        // Original0ed0 retains the selected handle in this supplied drag context until the price answer.
                        if (prompt is not null) ItemStore.Put(data, 0x4d8c, prompt.Handle);
                        bool answered = false;
                        if (prompt is not null)
                        {
                            saleMessages.Add(prompt.Text);
                            if (input.TryGetProperty("proceed", out var proceed))
                            {
                                answered = true;
                                snapshot = session.ResolvePurchase(proceed.GetBoolean());
                            }
                        }
                        purchaseDialog = new { pending = snapshot.Purchase is not null, answered, text = prompt?.Text,
                            price = prompt?.Price, reachedUiTail = session.LastTransferTail?.ReachedUiTail == true,
                            sourceCount, nativeEntry = "1020:13bf", wholeCallerCompleted = snapshot.Purchase is null && snapshot.QuantitySelection is null };
                        if (snapshot.Purchase is null && snapshot.QuantitySelection is null)
                        {
                            ItemStore.Put(data, 0x98, 0); ItemStore.Put(data, 0x1c6, ushort.MaxValue); ItemStore.Put(data, 0x1c8, ushort.MaxValue);
                            ItemStore.Put(data, 0x4d8c, 0); ItemStore.Put(data, 0x4ebc, 0);
                        }
                    }
                    else if (operation == "merchant-identify")
                    {
                        snapshot = ResolveQuantity(session.Identify(input.GetProperty("handle").GetUInt16()));
                        var prompt = snapshot.Identification;
                        bool answered = prompt is not null && input.TryGetProperty("proceed", out _);
                        if (prompt is not null) saleMessages.Add(prompt.Text);
                        if (answered) snapshot = session.ResolveIdentification(input.GetProperty("proceed").GetBoolean());
                        if (snapshot.Identification is null && snapshot.QuantitySelection is null) ItemStore.Put(data,0x98,0);
                        identificationDialog = new { pending = snapshot.Identification is not null, answered,
                            text = prompt?.Text, fee = prompt?.Fee, wholeCallerCompleted = snapshot.Identification is null && snapshot.QuantitySelection is null,
                            nativeEntry = "1020:12c9" };
                    }
                    else if (operation == "merchant-sale")
                    {
                        byte[] saleInventory = session.ItemRecords[ItemStore.Word(data, 0x4dea)];
                        ushort saleBag = ItemStore.Word(saleInventory, 108);
                        ushort saleBelt = ItemStore.Word(saleInventory, 63);
                        if (saleSourceOwner != ItemStore.Word(data, 0x4dea) && saleSourceOwner != saleBag && saleSourceOwner != saleBelt)
                            session.BindContainerComponent(saleSourceOwner, false);
                        snapshot = ResolveQuantity(session.Sell(input.GetProperty("handle").GetUInt16()));
                        bool acceptedSale = false;
                        if (snapshot.JunkSale is { } confirmation)
                        {
                            saleMessages.Add(confirmation.Text);
                            snapshot = session.ResolveJunkSale(input.GetProperty("proceed").GetBoolean());
                            if (snapshot.JunkSale is { IdentificationNotice: true } notice)
                            {
                                saleMessages.Add(notice.Text);
                                snapshot = session.AcknowledgeJunkSale();
                            }
                            acceptedSale = input.GetProperty("proceed").GetBoolean();
                        }
                        if (acceptedSale)
                        {
                            // Original0ed0:182f/185d selects the merchant row/slot0;
                            //18bd clamps the source selection once after removal/restoration.
                            ItemStore.Put(data, 0x4914, (ushort)saleTargetRow);
                            int targetSelection = 0x4b6d + saleTargetRow * 17;
                            if (ItemStore.Word(data, targetSelection) == 65535) ItemStore.Put(data, targetSelection, 0);
                            if (saleSourceRow >= 0)
                            {
                                int sourceRow = 0x4b60 + saleSourceRow * 17;
                                ushort owner = ItemStore.Word(data, sourceRow + 15), selected = ItemStore.Word(data, sourceRow + 13);
                                int count = owner == 0 ? 0 : ItemStore.Word(session.ItemRecords[owner], 36);
                                ItemStore.Put(data, sourceRow + 13, owner == 0 || count == 0 ? (ushort)65535 : selected >= count ? unchecked((ushort)(selected - 1)) : selected);
                            }
                        }
                        // Original0ed0 retains drag state until its number dialog returns.
                        if (snapshot.QuantitySelection is null)
                        {
                            ItemStore.Put(data, 0x98, 0); ItemStore.Put(data, 0x1c6, 65535);
                            ItemStore.Put(data, 0x1c8, acceptedSale && saleSourceRow < 0 ? saleSourceSlot : ushort.MaxValue);
                            ItemStore.Put(data, 0x4d8c, 0); ItemStore.Put(data, 0x4ebc, 0);
                        }
                    }
                    else if (operation == "inventory-transfer")
                    {
                        ushort incoming = input.GetProperty("handle").GetUInt16();
                        byte[] inventory = session.ItemRecords[ItemStore.Word(data,0x4dea)];
                        int fixedSlot = Enumerable.Range(0,13).Where(slot => ItemStore.Word(inventory,43+slot*5)==incoming).DefaultIfEmpty(-1).Single();
                        bool fixedSource = fixedSlot >= 0;
                        string destination = input.GetProperty("destination").GetString()!;
                        ushort targetFixedSlot = destination == "equipment" ? input.GetProperty("slot").GetUInt16() : (ushort)7;
                        if (input.TryGetProperty("sourceContainer", out var sourceContainer))
                            session.BindContainerComponent(sourceContainer.GetUInt16(), false);
                        if (destination == "container")
                        {
                            ushort target = input.GetProperty("targetHandle").GetUInt16();
                            session.BindContainerComponent(target, false);
                            ushort targetRow = Enumerable.Range(0, ItemStore.Word(data, 0x4cbc))
                                .Select(row => (ushort)row).Single(row => ItemStore.Word(data, 0x4b60 + row * 17 + 15) == target);
                            session.TransferTailObserver = tail =>
                            {
                                if (tail.ReachedUiTail)
                                    InventoryTransferSelectionRules.ApplyPhysicalRows(data, tail.FromHand ? null : ItemStore.Word(data, 0x4914),
                                        targetRow, tail.TargetIsIcon, tail.SourceCount, targetFixedSlot);
                            };
                        }
                        else if (input.TryGetProperty("sourceContainer", out _))
                            session.TransferTailObserver = tail =>
                            {
                                if (!tail.ReachedUiTail) return;
                                ushort sourceRow = ItemStore.Word(data, 0x4914);
                                ushort? targetRow = tail.Destination == "belt" && !tail.TargetIsIcon
                                    ? Enumerable.Range(0, ItemStore.Word(data, 0x4cbc)).Select(row => (ushort)row)
                                        .Single(row => ItemStore.Word(data, 0x4b60 + row * 17 + 15) == ItemStore.Word(inventory, 63))
                                    : null;
                                InventoryTransferSelectionRules.ApplyPhysicalRows(data, sourceRow, targetRow, tail.TargetIsIcon, tail.SourceCount, targetFixedSlot);
                            };
                        else session.TransferTailObserver = tail => InventoryTransferSelectionRules.Apply(data, tail.ReachedUiTail, tail.FromHand,
                            tail.TargetIsIcon, tail.Destination == "belt", tail.SourceCount, targetFixedSlot);
                        snapshot = session.TransferItem(incoming,destination,input.TryGetProperty("slot",out var transferSlot)?transferSlot.GetUInt16():null);
                        snapshot = ResolveQuantity(snapshot);
                        if (snapshot.QuantitySelection is null)
                        {
                            ItemStore.Put(data,0x98,0);ItemStore.Put(data,0x1c6,65535);
                            ItemStore.Put(data,0x1c8,fixedSource && session.LastTransferTail?.ReachedUiTail == true ? (ushort)fixedSlot : ushort.MaxValue);
                            ItemStore.Put(data,0x4d8c,0);ItemStore.Put(data,0x4ebc,0);
                        }
                    }
                    else if (operation == "sort-pack-command")
                    {
                        if (input.EnumerateObject().Any()) throw new ArgumentException("Sort Pack takes no gameplay arguments.");
                        snapshot=session.SortPack();
                    }
                    else if (operation == "floor-pickup")
                    {
                        if (input.EnumerateObject().Any()) throw new ArgumentException("Floor pickup takes no input.");
                        snapshot = session.Pickup();
                    }
                    else if (operation == "free-hand") snapshot = session.TakeFloorItemToFreeHand();
                    else if (operation == "item-drop")
                    {
                        void GroundOwner()
                        {
                            byte index = data[0xce4 + (data[0x4d1c] * 64 + data[0x4d1d]) * 3];
                            ItemStore.Put(data, 0x4b60 + 17 + 15, index == 0 ? (ushort)0 : ItemStore.Word(session.MapObject(index), 2));
                        }
                        session.TransferTailObserver = tail =>
                        {
                            GroundOwner();
                            InventoryTransferSelectionRules.Apply(data, tail.ReachedUiTail, false, false, true, tail.SourceCount);
                        };
                        snapshot = ResolveQuantity(session.Drop(input.GetProperty("handle").GetUInt16()));
                        GroundOwner();
                        if (snapshot.QuantitySelection is null)
                        {
                            ItemStore.Put(data, 0x98, 0); ItemStore.Put(data, 0x1c6, ushort.MaxValue); ItemStore.Put(data, 0x1c8, ushort.MaxValue);
                            ItemStore.Put(data, 0x4d8c, 0); ItemStore.Put(data, 0x4ebc, 0);
                        }
                    }
                    else
                    {
                        snapshot = session.BindContainerComponent(input.GetProperty("container").GetUInt16(), firstOpenTail: operation == "container-open");
                        if (operation == "container-take") snapshot = ResolveQuantity(session.TakeFromContainer(input.GetProperty("handle").GetUInt16()));
                    }
                }
                catch (NotSupportedException error)
                {
                    containerUnsupported = error.Message;
                    if (JsonSerializer.Serialize(ExportState(session)) != (beforeQuantity ?? before) ||
                        draws.Count != (beforeQuantity is null ? 0 : drawsBeforeQuantity))
                        throw new InvalidDataException("Container refusal changed gameplay state or RNG.");
                }
                var exported = session.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value);
                foreach (var pair in session.ObjectHandles) exported.Add(pair.Value, session.MapObject(pair.Key).ToArray());
                ushort free = ItemStore.Word(session.Data, 0x4960);
                if (free != 0) exported.Add(free, session.FreeObjectRecord);
                return Result(session.Data.ToArray(), exported, session.NextHandle, 0,
                    saleMessages.Concat(snapshot?.Purchase is not null ? [] : snapshot?.Message.Split("\r\n", StringSplitOptions.RemoveEmptyEntries) ?? []).ToArray(), draws, evidenceReads,
                    containerUnsupported, storyPage: snapshot?.Story?.Id, levelCaches: session.StepCachePayloads, inventoryTransferTail: session.LastTransferTail, quantityDialog: quantityDialog, purchaseDialog: purchaseDialog, identificationDialog: identificationDialog,
                    oracleContract: operation is "container-open" or "container-take" ? ContainerComponentContract(operation) : null);
            }
            if (request.TryGetProperty("operation", out var itemUseOperation) && itemUseOperation.GetString() is "item-use" or "item-use-selection" or "item-use-command")
            {
                bool originalSelection = operation is "item-use-selection" or "item-use-command";
                TimeProvider animationClock = input.TryGetProperty("animationClockCentiseconds", out var animationSamples)
                    ? new SampledAnimationClock(animationSamples.EnumerateArray().Select(sample => sample.GetInt32()).ToArray())
                    : new MissingAnimationClock();
                HighScoreStore? scoreStore = null;
                var commandClock = new DriverClock();
                if (request.TryGetProperty("browserTerminalClock", out var terminalClock))
                {
                    commandClock = new DriverClock(terminalClock.GetDateTimeOffset());
                    scoreStore = new HighScoreStore();
                }
                var session = new OpeningGameSession(image, world, data[0x4d22] != 0, commandClock, null, handles, next,
                    animationTimeProvider: animationClock);
                BindPaintHost(session,request);
                if (scoreStore is not null) session.BindHighScoreStore(scoreStore);
                session.RestoreStepCachePayloads(memoryCaches, diskCaches, nextCacheHandle, nextDiskCacheToken);
                session.RestoreFreeObjectRecord(freeRecord!);
                Queue<bool>? allocationOutcomes = request.TryGetProperty("scheduledQueueAllocationOutcomes", out var outcomes)
                    ? new Queue<bool>(outcomes.EnumerateArray().Select(value=>value.GetBoolean())) : null;
                if (allocationOutcomes is not null) session.ConfigureScheduledQueueAllocationOutcome((_,_)=>
                    allocationOutcomes.TryDequeue(out bool succeeds) ? succeeds : throw new ArgumentException("Missing scheduled queue allocation outcome."));
                UseMenuView[]? beforeUseMenu = operation == "item-use-command" ? session.Snapshot().UseMenu : null;
                string? itemUseUnsupported = null;
                OpeningSnapshot? itemUseSnapshot = null;
                string[] itemTargetPrompts = [];
                string[] initialItemMessages = [];
                int completedIdentifySelectors = 0, completedRemoveCurseSelectors = 0;
                var identifyDecisions = SelectorDecisions(input,"identifySelections","identifyIndex","cancelIdentify");
                var removeCurseDecisions = SelectorDecisions(input,"removeCurseSelections","removeCurseIndex","cancelRemoveCurse");
                var itemSpellChoices = new Queue<int>(input.TryGetProperty("spellChoices",out var itemChoices)
                    ? itemChoices.EnumerateArray().Select(value=>value.GetInt32()) : []);
                bool cancelItemTarget = input.TryGetProperty("cancel", out var itemCancel) && itemCancel.GetBoolean();
                bool resolveItemTarget = input.TryGetProperty("target", out _) || cancelItemTarget;
                try
                {
                    itemUseSnapshot = originalSelection
                        ? operation == "item-use-command" ? session.UseSelection(input.GetProperty("selectionIndex").GetUInt16())
                            : session.UseSelectionDispatch(input.GetProperty("selectionIndex").GetUInt16())
                        : session.UseBagComposition(input.GetProperty("handle").GetUInt16());
                    for (int frame = 0; frame < 512; frame++)
                    {
                        if (itemUseSnapshot.Casting is { Phase: "animation" } initialAnimation)
                            itemUseSnapshot = session.AdvanceCast(initialAnimation.Id, initialAnimation.Sequence);
                        else if (itemUseSnapshot.SpellChoice is not null && itemSpellChoices.TryDequeue(out int spellChoice))
                            itemUseSnapshot = session.ChooseSpell(spellChoice);
                        else if (itemUseSnapshot.Casting is { Phase: "item-selection" } selection &&
                            (selection.SpellIndex == 10 ? identifyDecisions : removeCurseDecisions).TryDequeue(out var index))
                        {
                            var targets = selection.SpellIndex == 10 ? itemUseSnapshot.IdentifyTargets : itemUseSnapshot.RemoveCurseTargets;
                            if (index.Index is int chosenIndex && (targets is null || chosenIndex >= targets.Length))
                                throw new ArgumentException("Selection index is not an original resource131 list entry.");
                            ushort? selected = index.Index is int chosen ? targets![chosen].Handle : null;
                            itemUseSnapshot = selection.SpellIndex == 10
                                ? session.SelectIdentifyItem(selection.Id, selected, index.Submit, index.Proceed)
                                : session.SelectRemoveCurseItem(selection.Id, selected, index.Submit, index.Proceed);
                            if (index.Submit && index.Index is null) ObserveSelectorQuestion(itemUseSnapshot);
                            if (itemUseSnapshot.Casting?.Id != selection.Id)
                            {
                                if (selection.SpellIndex == 10) completedIdentifySelectors++;
                                else completedRemoveCurseSelectors++;
                            }
                        }
                        else break;
                    }
                    if (identifyDecisions.Count != 0 || removeCurseDecisions.Count != 0 || itemSpellChoices.Count != 0)
                        throw new ArgumentException("Unused selector decisions.");
                    if (itemUseSnapshot.SpellChoice is null && itemUseSnapshot.Casting is { Phase: "target" } target &&
                        resolveItemTarget)
                    {
                        // Initial1522 may emit several prompts and scalar notices before
                        // its last pending target. Preserve every initial non-prompt event.
                        string prompt = target.Text ?? string.Empty;
                        string[] initialMessages = itemUseSnapshot.Message.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
                        itemTargetPrompts = initialMessages.Where(text => text == prompt).ToArray();
                        if (itemTargetPrompts.Length == 0) itemTargetPrompts = [prompt];
                        initialItemMessages = initialMessages.Where(text => text != prompt).ToArray();
                        string beforeTarget = JsonSerializer.Serialize(ExportState(session)); int beforeDraws = draws.Count;
                        try
                        {
                            itemUseSnapshot = cancelItemTarget
                                ? session.CancelTarget(target.Id)
                                : session.TargetSpell(target.Id, input.GetProperty("target")[0].GetInt32(), input.GetProperty("target")[1].GetInt32());
                        }
                        catch (NotSupportedException error)
                        {
                            if (JsonSerializer.Serialize(ExportState(session)) != beforeTarget || draws.Count != beforeDraws)
                                throw new InvalidDataException("Charged target refusal changed gameplay state or RNG.");
                            itemUseUnsupported = error.Message; itemUseSnapshot = session.Snapshot();
                        }
                        for (int frame = 0; itemUseSnapshot.Casting is { Phase: "animation" } casting && frame < 512; frame++)
                            itemUseSnapshot = session.AdvanceCast(casting.Id, casting.Sequence);
                    }
                    for (int frame = 0; itemUseSnapshot.Casting is { Phase: "animation" } animation && frame < 512; frame++)
                        itemUseSnapshot = session.AdvanceCast(animation.Id, animation.Sequence);
                }
                catch (NotSupportedException error) { itemUseUnsupported = error.Message; itemUseSnapshot = session.Snapshot(); }
                var itemUseRecords = session.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value);
                foreach (var pair in session.ObjectHandles) itemUseRecords.Add(pair.Value, session.MapObject(pair.Key).ToArray());
                ushort itemUseFreeHandle = ItemStore.Word(session.Data, 0x4960);
                if (itemUseFreeHandle != 0) itemUseRecords.Add(itemUseFreeHandle, session.FreeObjectRecord);
                string[] itemUseMessages = initialItemMessages.Concat(itemUseSnapshot?.Message.Split("\r\n", StringSplitOptions.RemoveEmptyEntries) ?? []).ToArray();
                var observedDraws = draws.Concat(session.PendingCommandDraws.Select(draw => (object)new
                    { before = draw.Before, bound = draw.Bound, after = draw.Result.State, value = draw.Result.Value })).ToList();
                return Result(session.Data.ToArray(), itemUseRecords, session.NextHandle, 0, itemUseMessages, observedDraws,
                    evidenceReads, itemUseUnsupported, storyPage: itemUseSnapshot?.Story?.Id, levelCaches: session.StepCachePayloads,
                    scoreUpdate: scoreStore?.Read().File is { } scores ? new { file=Convert.ToHexStringLower(scores),
                        table=Convert.ToHexStringLower(session.Data.Slice(HighScoreRules.TableOffset,HighScoreRules.TableSize)) } : null,
                    storyTextWindows: input.TryGetProperty("storyWindowHost", out var storyHost) && storyHost.GetBoolean()
                        ? new { mainEnabled = itemUseSnapshot!.StoryMainEnabled,
                            texts = itemUseSnapshot.StoryWindows!.Select((window,index) => new { index, page = window.Page, remaining = window.Remaining }).ToArray() } : null,
                    targetPrompts: resolveItemTarget && itemUseSnapshot?.Casting?.Phase != "item-selection" ? itemTargetPrompts : null, beforeUseMenu: beforeUseMenu,
                    identifyDialog: operation == "item-use-command" ? SelectorDialog(10, completedIdentifySelectors) : null,
                    removeCurseDialog: operation == "item-use-command" ? SelectorDialog(17, completedRemoveCurseSelectors) : null,
                    selectorQuestions: selectorQuestions, pendingSpellChoice: itemUseSnapshot?.SpellChoice is { } itemChoice
                        ? new { level=itemChoice.Level, choices=itemChoice.Choices.Select(choice=>choice.Index).ToArray() } : null);

                object SelectorDialog(int spellIndex, int completedSelectors)
                {
                    bool pending = itemUseSnapshot?.Casting is { Phase: "item-selection" } selection && selection.SpellIndex == spellIndex;
                    var targets = spellIndex == 10 ? itemUseSnapshot?.IdentifyTargets : itemUseSnapshot?.RemoveCurseTargets;
                    return new
                    {
                        pending, entries = pending ? targets!.Select(item => item.Name).ToArray() : [],
                        eligibleHandles = pending ? targets!.Select(item => item.Handle).ToArray() : [],
                        mode = pending ? ItemStore.Word(session.Data, 0x3d66) : 0,
                        selectionConfirmation = itemUseSnapshot?.SelectionConfirmation is { } question
                            ? new { title = question.Title, text = question.Text } : null,
                        completedSelectors, wholeCallerCompleted = itemUseSnapshot?.Casting?.Phase != "item-selection"
                    };
                }
            }
            if (request.TryGetProperty("operation", out var magicArrowOperation) && magicArrowOperation.GetString() is "spell-magic-arrow" or "spell-sleep-monster" or "spell-slow-monster" or "spell-haste-monster" or "spell-fireball" or "spell-ball-lightning" or "spell-cold-ball" or "spell-teleport-away" or "spell-clone-monster" or "spell-transmogrify")
            {
                int x = input.GetProperty("target")[0].GetInt32(), y = input.GetProperty("target")[1].GetInt32();
                if (input.EnumerateObject().Any(property => property.Name is not ("target" or "animationClockCentiseconds" or "localDateTime" or "proceed" or "realTimeAnimation")))
                    throw new ArgumentException("Magic Arrow step accepts a target and pinned clock inputs.");
                DateTimeOffset? spellClock = input.TryGetProperty("localDateTime", out var spellDateTime)
                    ? DateTimeOffset.Parse(spellDateTime.GetString()!) : null;
                TimeProvider animationClock = input.TryGetProperty("animationClockCentiseconds", out var spellSamples)
                    ? new SampledAnimationClock(spellSamples.EnumerateArray().Select(sample => sample.GetInt32()).ToArray())
                    : new MissingAnimationClock();
                var session = new OpeningGameSession(image, world, data[0x4d22] != 0, new DriverClock(spellClock), null,
                    handles, next, animationTimeProvider: animationClock);
                BindPaintHost(session,request);
                session.RestoreStepCachePayloads(memoryCaches, diskCaches, nextCacheHandle, nextDiskCacheToken);
                session.RestoreFreeObjectRecord(freeRecord!);
                OpeningSnapshot snapshot = session.CastSpell(operation == "spell-transmogrify" ? 31 : operation == "spell-clone-monster" ? 35 : operation == "spell-teleport-away" ? 34 : operation == "spell-cold-ball" ? 13 : operation == "spell-fireball" ? 28 : operation == "spell-ball-lightning" ? 29 : operation == "spell-haste-monster" ? 33 : operation == "spell-slow-monster" ? 24 : operation == "spell-sleep-monster" ? 23 : 3);
                string? confirmation = null;
                if (snapshot.Casting is { Phase: "confirmation" } pending)
                {
                    confirmation = pending.Text;
                    snapshot = session.ConfirmCast(pending.Id, !input.TryGetProperty("proceed", out var proceed) || proceed.GetBoolean());
                }
                string[] entryMessages = snapshot.Message.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
                string[] targetPrompts = [];
                string? targetUnsupported = null;
                if (snapshot.Casting is { Phase: "target" } target)
                {
                    targetPrompts = [target.Text ?? string.Empty];
                    entryMessages = entryMessages.Where(text => text != target.Text).ToArray();
                    string beforeTarget = JsonSerializer.Serialize(ExportState(session)); int beforeDraws = draws.Count;
                    try { snapshot = session.TargetSpell(target.Id, x, y); }
                    catch (NotSupportedException error)
                    {
                        targetUnsupported = error.Message; snapshot = session.Snapshot();
                        if (JsonSerializer.Serialize(ExportState(session)) != beforeTarget || draws.Count != beforeDraws)
                            throw new InvalidDataException("Target refusal changed staged gameplay state or RNG.");
                    }
                    for (int frame = 0; snapshot.Casting is { Phase: "animation" } casting && frame < 512; frame++)
                        snapshot = input.TryGetProperty("realTimeAnimation", out var realTime) && realTime.GetBoolean()
                            ? session.AdvanceCastAsync(casting.Id, casting.Sequence).GetAwaiter().GetResult()
                            : session.AdvanceCast(casting.Id, casting.Sequence);
                    if (snapshot.Casting is { Phase: not "target" } && targetUnsupported is null)
                        throw new InvalidOperationException("Magic Arrow projectile animation did not complete.");
                }
                var spellRecords = session.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value);
                foreach (var pair in session.ObjectHandles) spellRecords.Add(pair.Value, session.MapObject(pair.Key).ToArray());
                ushort spellFreeHandle = ItemStore.Word(session.Data, 0x4960);
                if (spellFreeHandle != 0) spellRecords.Add(spellFreeHandle, session.FreeObjectRecord);
                return Result(session.Data.ToArray(), spellRecords, session.NextHandle, 0,
                    (confirmation is null ? Array.Empty<string>() : new[] { confirmation })
                        .Concat(targetPrompts.Length == 0 ? [] : entryMessages)
                        .Concat(snapshot.Message.Split("\r\n", StringSplitOptions.RemoveEmptyEntries)).ToArray(), draws,
                    evidenceReads, unsupported: targetUnsupported, storyPage: snapshot.Story?.Id, levelCaches: session.StepCachePayloads, targetPrompts: targetPrompts);
            }
            if (operation is "spell-phase-door" or "spell-immediate")
            {
                int spellIndex = input.GetProperty("index").GetInt32();
                int[] immediateSpells = [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35];
                if ((operation == "spell-phase-door" && spellIndex != 4) ||
                    (operation == "spell-immediate" && !immediateSpells.Contains(spellIndex)) ||
                    input.EnumerateObject().Any(property => property.Name switch
                    {
                        "index" or "animationClockCentiseconds" or "localDateTime" or "proceed" or "realTimeAnimation" or "spellChoices" or "targetStage" or "target" or "wholeInput" or "finishQueuedInput" => false,
                        "identifyIndex" or "cancelIdentify" => spellIndex == 17,
                        "removeCurseIndex" or "cancelRemoveCurse" or "removeCurseSelections" => spellIndex != 17,
                        _ => true
                    }))
                    throw new ArgumentException("Immediate spell step requires a supported spell index.");
                if (input.TryGetProperty("wholeInput",out var wholeInput) && wholeInput.GetBoolean() && ItemStore.Word(data,0x81c)!=spellIndex)
                    throw new ArgumentException("Whole casting input requires the declared original shortcut0 binding.");
                if (input.TryGetProperty("finishQueuedInput", out var finishQueued) &&
                    (finishQueued.ValueKind is not (JsonValueKind.True or JsonValueKind.False) ||
                     finishQueued.GetBoolean() && input.TryGetProperty("wholeInput", out var wholeQueued) && wholeQueued.GetBoolean()))
                    throw new ArgumentException("finishQueuedInput requires a boolean component spell request, without wholeInput.");
                ItemStore.Put(data, 0x495e, viewportWidth); ItemStore.Put(data, 0x4d68, viewportHeight);
                DateTimeOffset? spellClock = input.TryGetProperty("localDateTime", out var spellDateTime)
                    ? DateTimeOffset.Parse(spellDateTime.GetString()!) : null;
                TimeProvider spellAnimationClock = input.TryGetProperty("animationClockCentiseconds", out var spellSamples)
                    ? new SampledAnimationClock(spellSamples.EnumerateArray().Select(sample => sample.GetInt32()).ToArray())
                    : new MissingAnimationClock();
                var session = new OpeningGameSession(image, world, data[0x4d22] != 0, new DriverClock(spellClock), null,
                    handles, next, animationTimeProvider: spellAnimationClock);
                BindPaintHost(session,request);
                session.RestoreStepCachePayloads(memoryCaches, diskCaches, nextCacheHandle, nextDiskCacheToken);
                session.RestoreFreeObjectRecord(freeRecord!);
                string? spellUnsupported = null;
                OpeningSnapshot snapshot;
                try { snapshot = session.CastSpell(spellIndex); }
                catch (NotSupportedException error) { spellUnsupported = error.Message; snapshot = session.Snapshot(); }
                string? confirmation = null;
                if (snapshot.Casting is { Phase: "confirmation" } pending)
                {
                    confirmation = pending.Text;
                    snapshot = session.ConfirmCast(pending.Id, !input.TryGetProperty("proceed", out var proceed) || proceed.GetBoolean());
                }
                var castChoices = input.TryGetProperty("spellChoices",out var requestedChoices)
                    ? new Queue<int>(requestedChoices.EnumerateArray().Select(value => value.GetInt32())) : new Queue<int>();
                void ChoosePendingSpell()
                {
                    while (snapshot.SpellChoice is not null && castChoices.TryDequeue(out int choice)) snapshot = session.ChooseSpell(choice);
                }
                ChoosePendingSpell();
                int completedIdentifySelectors = 0, completedRemoveCurseSelectors = 0;
                if (snapshot.Casting is { Phase: "item-selection", SpellIndex: 10 } selection)
                {
                    bool cancel = input.TryGetProperty("cancelIdentify", out var cancelIdentify) && cancelIdentify.GetBoolean();
                    if (cancel || input.TryGetProperty("identifyIndex", out _))
                    {
                        ushort? selected = cancel ? null : snapshot.IdentifyTargets![input.GetProperty("identifyIndex").GetInt32()].Handle;
                        snapshot = session.SelectIdentifyItem(selection.Id, selected);
                        if (snapshot.Casting?.Id != selection.Id) completedIdentifySelectors++;
                    }
                }
                else if (spellIndex == 17)
                {
                    var decisions = SelectorDecisions(input,"removeCurseSelections","removeCurseIndex","cancelRemoveCurse");
                    bool selectorEntered = snapshot.Casting is { Phase: "item-selection", SpellIndex:17 };
                    while (snapshot.Casting is { Phase: "item-selection", SpellIndex:17 } curseSelection && decisions.TryDequeue(out var decision))
                    {
                        if (decision.Index is int chosenIndex && (snapshot.RemoveCurseTargets is null || chosenIndex >= snapshot.RemoveCurseTargets.Length))
                            throw new ArgumentException("Selection index is not an original resource131 list entry.");
                        ushort? selected = decision.Index is int chosen ? snapshot.RemoveCurseTargets![chosen].Handle : null;
                        snapshot = session.SelectRemoveCurseItem(curseSelection.Id,selected,decision.Submit,decision.Proceed);
                        if (decision.Submit && decision.Index is null) ObserveSelectorQuestion(snapshot);
                        if (snapshot.Casting?.Id != curseSelection.Id) completedRemoveCurseSelectors++;
                    }
                    if (selectorEntered && decisions.Count != 0) throw new ArgumentException("Unused selector decisions.");
                }
                string[] initialTargetMessages = [];
                string stage = input.TryGetProperty("targetStage",out var requestedStage) ? requestedStage.GetString()! : "initial";
                if (stage is not ("initial" or "resolve" or "cancel")) throw new ArgumentException("Unknown casting target stage.");
                if (snapshot.Casting is { Phase:"target" } target && stage != "initial")
                {
                    initialTargetMessages = snapshot.Message.Split("\r\n",StringSplitOptions.RemoveEmptyEntries);
                    snapshot = stage == "cancel" ? session.CancelTarget(target.Id) :
                        session.TargetSpell(target.Id,input.GetProperty("target")[0].GetInt32(),input.GetProperty("target")[1].GetInt32());
                    // An ignored click leaves the original prompt in the session transcript.
                    if (snapshot.Casting?.Id == target.Id && snapshot.Casting.Phase == "target")
                        initialTargetMessages = [];
                }
                for (int frame = 0; snapshot.Casting is { Phase: "animation" } casting && frame < 512; frame++)
                    snapshot = input.TryGetProperty("realTimeAnimation", out var realTime) && realTime.GetBoolean()
                        ? session.AdvanceCastAsync(casting.Id, casting.Sequence).GetAwaiter().GetResult()
                        : session.AdvanceCast(casting.Id, casting.Sequence);
                ChoosePendingSpell();
                if (castChoices.Count != 0) throw new ArgumentException("Unused scripted casting spell choices.");
                if (snapshot.Casting is not null && snapshot.Casting.Phase is not ("item-selection" or "target"))
                    throw new InvalidOperationException("Immediate spell step did not complete its animation.");
                var spellRecords = session.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value);
                foreach (var pair in session.ObjectHandles) spellRecords.Add(pair.Value, session.MapObject(pair.Key).ToArray());
                ushort spellFreeHandle = ItemStore.Word(session.Data, 0x4960);
                if (spellFreeHandle != 0) spellRecords.Add(spellFreeHandle, session.FreeObjectRecord);
                string[] spellMessages = (confirmation is null ? [] : new[] { confirmation })
                    .Concat(initialTargetMessages).Concat(snapshot.Message.Split("\r\n", StringSplitOptions.RemoveEmptyEntries)).ToArray();
                return Result(session.Data.ToArray(), spellRecords, session.NextHandle, 0, spellMessages, draws,
                    evidenceReads, unsupported: spellUnsupported, levelCaches: session.StepCachePayloads,
                    pendingSpellChoice: snapshot.SpellChoice is { } spellChoice ? new { level = spellChoice.Level, choices = spellChoice.Choices.Select(choice => choice.Index).ToArray() } : null,
                    identifyDialog: spellIndex == 10 ? new
                    {
                        pending = snapshot.Casting is { Phase: "item-selection", SpellIndex: 10 },
                        entries = snapshot.Casting is { Phase: "item-selection", SpellIndex: 10 } ? snapshot.IdentifyTargets!.Select(item => item.Name).ToArray() : [],
                        eligibleHandles = snapshot.Casting is { Phase: "item-selection", SpellIndex: 10 } ? snapshot.IdentifyTargets!.Select(item => item.Handle).ToArray() : [],
                        mode = snapshot.Casting is { Phase: "item-selection", SpellIndex: 10 } ? ItemStore.Word(session.Data, 0x3d66) : 0,
                        completedSelectors = completedIdentifySelectors, wholeCallerCompleted = snapshot.Casting is null && snapshot.SpellChoice is null
                    } : null,
                    removeCurseDialog: spellIndex == 17 ? new
                    {
                        pending = snapshot.Casting is { Phase: "item-selection", SpellIndex: 17 },
                        entries = snapshot.Casting is { Phase: "item-selection", SpellIndex: 17 } ? snapshot.RemoveCurseTargets!.Select(item => item.Name).ToArray() : [],
                        eligibleHandles = snapshot.Casting is { Phase: "item-selection", SpellIndex: 17 } ? snapshot.RemoveCurseTargets!.Select(item => item.Handle).ToArray() : [],
                        mode = snapshot.Casting is { Phase: "item-selection", SpellIndex: 17 } ? ItemStore.Word(session.Data, 0x3d66) : 0,
                        selectionConfirmation = snapshot.SelectionConfirmation is { } question ? new { title = question.Title, text = question.Text } : null,
                        completedSelectors = completedRemoveCurseSelectors, wholeCallerCompleted = snapshot.Casting is null && snapshot.SpellChoice is null
                    } : null, selectorQuestions: selectorQuestions);
            }
            if (operation is "player-disarm" or "player-examine" or "player-examine-host")
            {
                DateTimeOffset? clock = input.TryGetProperty("localDateTime", out var date) ? DateTimeOffset.Parse(date.GetString()!) : null;
                var session = new OpeningGameSession(image, world, data[0x4d22] != 0, new DriverClock(clock), null, handles, next);
                BindPaintHost(session,request);
                ItemStore.Put(data, 0x495e, viewportWidth); ItemStore.Put(data, 0x4d68, viewportHeight);
                session.RestoreStepCachePayloads(memoryCaches, diskCaches, nextCacheHandle, nextDiskCacheToken);
                session.RestoreFreeObjectRecord(freeRecord!);
                string? disarmUnsupported = null;
                List<string> notices = [];
                DisarmTargetView? disarmTarget = null;
                int completedDisarmIdentify = 0, completedDisarmRemoveCurse = 0;
                try
                {
                    int[]? cursor = input.TryGetProperty("cursor", out var cursorInput) ? cursorInput.EnumerateArray().Select(v => v.GetInt32()).ToArray() : null;
                    string stage = input.TryGetProperty("stage", out var stageInput) ? stageInput.GetString()! : "resolve";
                    if (stage == "confirm")
                    {
                        if (operation != "player-disarm" || ItemStore.Word(data, 0x32a) != 0x35)
                            throw new ArgumentException("Disarm confirmation requires its saved pending command.");
                        session.RestoreDisarmTarget();
                    }
                    else if (operation != "player-disarm") session.BeginExamine();
                    else disarmTarget = session.BeginDisarm(cursor?[0], cursor?[1]).Disarm;
                    if (stage != "begin")
                    {
                        notices.AddRange(session.Messages);
                        if (stage == "cancel") { if (operation != "player-disarm") session.CancelExamine(); else session.CancelDisarm(); }
                        else if (stage is "resolve" or "confirm")
                        {
                            if (operation == "player-examine-host")
                            {
                                short[] screen=input.GetProperty("screenPoint").EnumerateArray().Select(v=>v.GetInt16()).ToArray();
                                short[] origin=input.GetProperty("clientOrigin").EnumerateArray().Select(v=>v.GetInt16()).ToArray();
                                if(screen.Length!=2 || origin.Length!=2 || ItemStore.Word(data,0x4eae)!=0x1234)
                                    throw new ArgumentException("Examine requires the declared host and signed16 points.");
                                session.ResolveExamineClient(unchecked((short)(screen[0]-origin[0])),unchecked((short)(screen[1]-origin[1])));
                            }
                            else
                            {
                                int[] target = input.GetProperty("target").EnumerateArray().Select(v => v.GetInt32()).ToArray();
                                if (operation == "player-examine") session.ResolveExamineMapComponent(target[0], target[1]);
                                else session.ResolveDisarm(target[0], target[1]);
                            }
                        }
                        else throw new ArgumentException("Unknown Disarm target stage.");
                    }
                    (_, completedDisarmIdentify, completedDisarmRemoveCurse) = CompleteTimedDialogs(session, session.Snapshot());
                }
                catch (NotSupportedException error) { disarmUnsupported = error.Message; }
                notices.AddRange(session.Messages);
                var exported = session.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value);
                foreach (var pair in session.ObjectHandles) exported.Add(pair.Value, session.MapObject(pair.Key).ToArray());
                ushort free = ItemStore.Word(session.Data, 0x4960);
                if (free != 0) exported.Add(free, session.FreeObjectRecord);
                var disarmSnapshot = session.Snapshot();
                var observedDraws = draws.Concat(session.PendingCommandDraws.Select(draw => (object)new
                    { before = draw.Before, bound = draw.Bound, after = draw.Result.State, value = draw.Result.Value })).ToList();
                return Result(session.Data.ToArray(), exported, session.NextHandle, 0, notices, observedDraws, evidenceReads,
                    disarmUnsupported, disarmSnapshot.Story?.Id, session.StepCachePayloads,
                    identifyDialog: operation == "player-disarm" ? TimedSelectorDialog(session, disarmSnapshot, 10, completedDisarmIdentify) : null,
                    removeCurseDialog: operation == "player-disarm" ? TimedSelectorDialog(session, disarmSnapshot, 17, completedDisarmRemoveCurse) : null,
                    selectorQuestions: selectorQuestions, nativePaintEvents: session.PaintEvents, nativePaintPendingRegions: session.PaintPendingRegions,
                    pendingSpellChoice: disarmSnapshot.SpellChoice is { } disarmChoice ? new { level = disarmChoice.Level, choices = disarmChoice.Choices.Select(c => c.Index).ToArray() } : null,
                    disarmTarget: disarmTarget is null ? null : new[] { disarmTarget.X, disarmTarget.Y });
            }
            if (request.TryGetProperty("operation", out var queueOperation) && queueOperation.GetString() is "scene" or "player-run" or "queued-movement" or "queued-door" or "player-search" or "player-wait" or "player-rest" or "mana-rest" or "merchant-close" or "bank-visit" or "church-visit" or "fountain-drink")
            {
                if (queueOperation.GetString() is "player-rest" or "mana-rest" && input.EnumerateObject().Any(property =>
                    property.Name is not ("animationClockCentiseconds" or "localDateTime" or "spellChoices" or "identifySelections" or
                        "identifyIndex" or "cancelIdentify" or "removeCurseSelections" or "removeCurseIndex" or "cancelRemoveCurse" or "pendingRestInput") &&
                    !(queueOperation.GetString() == "player-rest" && property.Name == "action")))
                    throw new ArgumentException("Rest accepts pinned clocks, modal decisions and its public action.");
                bool queueEntryAcknowledgement = queueOperation.GetString() == "queued-movement" && input.TryGetProperty("acknowledge", out _);
                if (queueEntryAcknowledgement && input.GetProperty("acknowledge").ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                    throw new ArgumentException("Queued-entry acknowledgement decision must be boolean.");
                bool closeMerchant = queueOperation.GetString() == "merchant-close";
                bool fountainCommand = queueOperation.GetString() == "fountain-drink";
                if (fountainCommand && input.EnumerateObject().Any(p => p.Name is not ("animationClockCentiseconds" or "localDateTime" or "spellChoices"))) throw new ArgumentException("Fountain drink accepts clock and spell-choice inputs.");
                bool doorCommand = queueOperation.GetString() == "queued-door";
                bool sceneCommand = queueOperation.GetString() == "scene";
                bool exportSceneSave = sceneCommand && input.TryGetProperty("exportSave", out var exportSave) && exportSave.ValueKind == JsonValueKind.True && input.EnumerateObject().Count() == 1;
                if (sceneCommand && !exportSceneSave && (input.EnumerateObject().Any() || !request.TryGetProperty("paintContext",out _)))
                    throw new ArgumentException("Scene requires empty input and explicit paint context.");
                if (sceneCommand && data[0x4eb6] != 1) throw new ArgumentException("Scene comparison component requires native normal phase1.");
                ushort action = queueOperation.GetString() == "mana-rest" ? (ushort)80 : closeMerchant || sceneCommand || fountainCommand ? (ushort)0 : input.GetProperty("action").GetUInt16();
                if (queueOperation.GetString() == "player-rest" && action is not (59 or 80)) throw new ArgumentOutOfRangeException(nameof(action));
                if (doorCommand && action is not (11 or 22 or 24)) throw new ArgumentOutOfRangeException(nameof(action));
                if (queueOperation.GetString() == "player-wait" && action != 40) throw new ArgumentOutOfRangeException(nameof(action));
                if (queueOperation.GetString() == "player-search" && action != 42) throw new ArgumentOutOfRangeException(nameof(action));
                var sessionClock = input.TryGetProperty("localDateTime", out var localDateTime)
                    ? DateTimeOffset.Parse(localDateTime.GetString()!) : (DateTimeOffset?)null;
                TimeProvider queueAnimationClock = input.TryGetProperty("animationClockCentiseconds", out var queueAnimationSamples)
                    ? new SampledAnimationClock(queueAnimationSamples.EnumerateArray().Select(sample => sample.GetInt32()).ToArray())
                    : new MissingAnimationClock();
                var session = new OpeningGameSession(image, world, data[0x4d22] != 0, new DriverClock(sessionClock), null, handles, next,
                    animationTimeProvider: queueAnimationClock);
                BindPaintHost(session,request);
                ItemStore.Put(data, 0x495e, viewportWidth); ItemStore.Put(data, 0x4d68, viewportHeight);
                session.RestoreStepCachePayloads(memoryCaches, diskCaches, nextCacheHandle, nextDiskCacheToken);
                session.RestoreFreeObjectRecord(freeRecord!);
                if (exportSceneSave)
                    return new { save = Convert.ToBase64String(session.EncodeApplicationSave()) };
                string? queueUnsupported = null;
                OpeningSnapshot? queueSnapshot = null;
                List<string> modalMessages = [];
                object? queuedEntryAcknowledgement = null;
                List<object> queuedEntryStoryPages = [];
                HashSet<Guid> observedEntryStoryWindows = [];
                void ObserveEntryStoryPages(OpeningSnapshot snapshot)
                {
                    foreach (var window in snapshot.StoryWindows ?? [])
                        if (observedEntryStoryWindows.Add(window.Id))
                            queuedEntryStoryPages.Add(new { mode = window.Remaining, page = window.Page, parent = ItemStore.Word(session.Data, 0x4eae) });
                }
                object? specialModal = null;
                (int Index, string Text)? highwayNotice = null;
                Dictionary<ushort, byte[]> ExportQueueRecords()
                {
                    var exported = session.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value);
                    foreach (var pair in session.ObjectHandles) exported.Add(pair.Value, session.MapObject(pair.Key).ToArray());
                    ushort free = ItemStore.Word(session.Data, 0x4960);
                    if (free != 0) exported.Add(free, session.FreeObjectRecord);
                    return exported;
                }
                ItemView[]? churchRemoveCurseTargets = null;
                Guid? ownedRestId = request.TryGetProperty("observeRestOwnership", out var observeRestOwnership) && observeRestOwnership.GetBoolean() ? Guid.NewGuid() : null;
                try
                {
                    if (fountainCommand) queueSnapshot=session.DrinkFromFountain();
                    else if (sceneCommand) { _=session.Scene(); queueSnapshot=session.Snapshot(); }
                    else if (doorCommand) queueSnapshot = session.InteractDoor(action,input.GetProperty("x").GetInt16(),input.GetProperty("y").GetInt16());
                    else if (queueOperation.GetString() == "queued-movement" && input.TryGetProperty("publicInput", out var publicInput) && publicInput.GetBoolean())
                        queueSnapshot = session.MovePlayerInput(action, input.TryGetProperty("regenerate", out var regenerate) && regenerate.GetBoolean());
                    else if (ownedRestId is Guid restId) queueSnapshot = session.MoveWithInterruptibleRest(action, restId);
                    else queueSnapshot = queueOperation.GetString() == "player-run" ? session.Run(action) : closeMerchant ? session.CloseMerchant() : queueOperation.GetString() is "player-search" or "player-wait" or "player-rest" or "mana-rest"
                        ? session.MovePlayerInput(action, restInput: restInput)
                        : queueOperation.GetString() == "queued-movement" && input.TryGetProperty("ownedContinuation", out var ownedContinuation) && ownedContinuation.GetBoolean()
                            ? session.RunOwnedQueuedMovement(action) : session.RunQueuedMovement(action);
                    if (ownedRestId is Guid waitingRest)
                    {
                        bool rejected = false;
                        try { session.MoveWithInterruptibleRest(action, Guid.NewGuid()); }
                        catch (NotSupportedException) { rejected = true; }
                        if (!rejected || queueSnapshot.Casting is not { Phase: "item-selection" } || session.InterruptRest(Guid.NewGuid()) || !session.InterruptRest(waitingRest))
                            throw new InvalidOperationException("Rest interruption identity was not retained across its selector.");
                    }
                    if (queueOperation.GetString() == "queued-movement" && queueSnapshot.Story is { Id: 0x36a } acknowledgement)
                    {
                        if (queueEntryAcknowledgement && !input.GetProperty("acknowledge").GetBoolean())
                            queuedEntryAcknowledgement = new { titleId = (ushort)0x157, textId = (ushort)0x36a,
                                owner = ItemStore.Word(session.Data, 0x4eae), nativeEntry = "1058:1d72" };
                        else
                        {
                            modalMessages.Add(acknowledgement.Text);
                            queueSnapshot = session.CloseStory();
                        }
                        ObserveEntryStoryPages(queueSnapshot);
                    }
                    if (queueSnapshot.Story is { Id: 0x36b } highway)
                    {
                        highwayNotice = (session.Messages.Count, highway.Text);
                        if (request.TryGetProperty("observeSpecialModal", out var observeModal) && observeModal.GetBoolean())
                            specialModal = Result(session.Data.ToArray(), ExportQueueRecords(), session.NextHandle, 0,
                                [.. session.Messages, highway.Text], draws.ToList(), evidenceReads, levelCaches: session.StepCachePayloads);
                        queueSnapshot = session.CloseStory();
                    }
                    if (queueOperation.GetString() == "bank-visit" && queueSnapshot.BankDeposit is { } bankPrompt)
                    {
                        modalMessages.Add(bankPrompt.Text);
                        queueSnapshot = session.ResolveBankDeposit(input.GetProperty("proceed").GetBoolean());
                        if (queueSnapshot.BankDeposit is { Deposited: true } receipt)
                        {
                            modalMessages.Add(receipt.Text);
                            queueSnapshot = session.CloseBankDeposit();
                        }
                    }
                    if (queueOperation.GetString() == "church-visit" && queueSnapshot.Church is not null)
                    {
                        bool[] confirmations = input.TryGetProperty("confirmations", out var answers)
                            ? answers.EnumerateArray().Select(answer => answer.GetBoolean()).ToArray() : [];
                        var selections = input.TryGetProperty("removeCurseSelections", out var selectionInput)
                            ? selectionInput.EnumerateArray().ToArray() : [];
                        var selectorDecisions = selections.Select(ParseSelectorDecision).ToArray();
                        int confirmationIndex = 0, selectionIndex = 0, serviceIndex = 0;
                        if (input.TryGetProperty("services", out var services))
                            foreach (var service in services.EnumerateArray())
                            {
                                serviceIndex++;
                                queueSnapshot = session.UseChurchService(service.GetUInt16());
                                if (queueSnapshot.Church?.Confirmation is { } question)
                                {
                                    modalMessages.Add(question.Text);
                                    if (confirmationIndex == confirmations.Length)
                                    {
                                        if (serviceIndex != services.GetArrayLength() || !input.TryGetProperty("close", out var pendingClose) || pendingClose.GetBoolean())
                                            throw new ArgumentException("Resolve the pending Temple question before another service or Exit.");
                                        break;
                                    }
                                    queueSnapshot = session.ResolveChurchServiceConfirmation(confirmations[confirmationIndex++]);
                                }
                                int frames = 0;
                                while (queueSnapshot.Casting is { Phase: "animation" } animation && frames++ < 512)
                                    queueSnapshot = session.AdvanceCast(animation.Id, animation.Sequence);
                                if (queueSnapshot.Casting is { Phase: "animation" }) throw new InvalidOperationException("Temple animation exceeded512 frames.");
                                while (queueSnapshot.Church is { SelectingRemoveCurseTarget:true } selector)
                                {
                                    churchRemoveCurseTargets = selector.RemoveCurseTargets ?? [];
                                    if (selectionIndex == selectorDecisions.Length)
                                    {
                                        if (serviceIndex != services.GetArrayLength() || !input.TryGetProperty("close", out var pendingSelectionClose) || pendingSelectionClose.GetBoolean())
                                            throw new ArgumentException("Resolve pending Remove Curse before another service or Exit.");
                                        break;
                                    }
                                    var selection = selectorDecisions[selectionIndex++];
                                    ushort? handle = null;
                                    if (selection.Index is int index)
                                    {
                                        if (index >= churchRemoveCurseTargets.Length)
                                            throw new ArgumentException("Remove Curse index is not a native list entry.");
                                        handle = churchRemoveCurseTargets[index].Handle;
                                    }
                                    queueSnapshot = session.ResolveChurchRemoveCurseTarget(handle,selection.Submit,selection.Proceed);
                                    if (selection.Submit && selection.Index is null) ObserveSelectorQuestion(queueSnapshot);
                                }
                                if (queueSnapshot.Message.Length != 0) modalMessages.Add(queueSnapshot.Message);
                            }
                        if (selectionIndex != selections.Length)
                            throw new ArgumentException("Unused Remove Curse selector decisions.");
                        if (confirmationIndex != confirmations.Length)
                            throw new ArgumentException("Unused Temple confirmation decisions.");
                        queueSnapshot = session.Snapshot();
                        if (!input.TryGetProperty("close", out var closeChurch) || closeChurch.GetBoolean())
                            queueSnapshot = session.CloseChurch();
                    }
                }
                catch (NotSupportedException error) { queueUnsupported = error.Message; }
                int completedTimedIdentify = 0, completedTimedRemoveCurse = 0;
                if (queueOperation.GetString() != "church-visit")
                    (queueSnapshot, completedTimedIdentify, completedTimedRemoveCurse) = CompleteTimedDialogs(session, queueSnapshot ?? session.Snapshot(), queueUnsupported);
                else if (queueUnsupported is null && input.TryGetProperty("spellChoices", out var queuedChoices))
                    foreach (var choice in queuedChoices.EnumerateArray()) queueSnapshot = session.ChooseSpell(choice.GetInt32());
                queueSnapshot ??= session.Snapshot();
                if (ownedRestId is Guid completedRest && session.InterruptRest(completedRest))
                    throw new InvalidOperationException("Finished rest retained its interruption identity.");
                List<string> ReadQueueMessages(OpeningSnapshot snapshot)
                {
                    var emitted = session.Messages.ToList();
                    string joined = string.Join("\r\n", emitted);
                    if (snapshot.Message.Length != 0 && snapshot.Message != joined)
                    {
                        string suffix = "\r\n" + joined;
                        if (joined.Length != 0 && snapshot.Message.EndsWith(suffix, StringComparison.Ordinal))
                            emitted.Insert(0, snapshot.Message[..^suffix.Length]);
                        else emitted.Add(snapshot.Message);
                    }
                    if (snapshot.Story is { Id: > 15 } messageBox && queuedEntryAcknowledgement is null) emitted.Insert(0, messageBox.Text);
                    return emitted;
                }
                var queueMessages = ReadQueueMessages(queueSnapshot);
                queueMessages.InsertRange(0, modalMessages);
                if (highwayNotice is { } notice) queueMessages.Insert(notice.Index, notice.Text);
                if (queueEntryAcknowledgement) ObserveEntryStoryPages(queueSnapshot);
                bool queuedStoryWindowHost = queueOperation.GetString() == "queued-movement" &&
                    input.TryGetProperty("storyWindowHost", out var queuedStoryBinding) && queuedStoryBinding.GetBoolean();
                var queuedStoryWindows = (queueSnapshot.StoryWindows ?? []).Select(window => window.Id).ToList();
                if (input.TryGetProperty("storyActions", out var queuedStoryActions))
                {
                    if (!queuedStoryWindowHost || queuedStoryActions.ValueKind != JsonValueKind.Array)
                        throw new ArgumentException("Queued story actions require the declared story-window host.");
                    try
                    {
                        foreach (var storyAction in queuedStoryActions.EnumerateArray())
                        {
                            if (queueSnapshot.Ending?.Phase == "save")
                                throw new ArgumentException("Queued story actions cannot continue beyond the native Save As boundary.");
                            string command = storyAction.GetProperty("command").GetString()!;
                            if (command == "move" && storyAction.EnumerateObject().Count() == 2)
                            {
                                queueSnapshot = session.MovePlayerInput(storyAction.GetProperty("action").GetUInt16());
                                queueMessages.AddRange(ReadQueueMessages(queueSnapshot));
                                foreach (var window in queueSnapshot.StoryWindows ?? [])
                                    if (!queuedStoryWindows.Contains(window.Id)) queuedStoryWindows.Add(window.Id);
                                continue;
                            }
                            var live = queueSnapshot.StoryWindows ?? [];
                            int index = storyAction.TryGetProperty("window", out var selectedWindow)
                                ? selectedWindow.GetInt32() : queuedStoryWindows.FindLastIndex(id => live.Any(window => window.Id == id));
                            if (index < 0 || index >= queuedStoryWindows.Count || !live.Any(window => window.Id == queuedStoryWindows[index]) ||
                                storyAction.EnumerateObject().Any(property => property.Name is not ("command" or "window")))
                                throw new ArgumentException("Queued story action requires a live text window.");
                            Guid id = queuedStoryWindows[index];
                            ushort remaining = live.Single(window => window.Id == id).Remaining;
                            if (command == "next" && remaining == 1 || command == "done" && remaining != 1)
                                throw new ArgumentException("Queued story action disagrees with the native Next/Done label.");
                            queueSnapshot = command switch
                            {
                                "paint" => queueSnapshot,
                                "next" => session.NextStoryText(id),
                                "done" or "escape" => session.CloseStoryText(id, true),
                                "close-text" => session.CloseStoryText(id, false),
                                _ => throw new ArgumentException("Unsupported queued story action.")
                            };
                        }
                    }
                    catch (NotSupportedException error) { queueUnsupported = error.Message; queueSnapshot = session.Snapshot(); }
                }
                var queueRecords = ExportQueueRecords();
                var observedQueueDraws = draws.Concat(session.PendingCommandDraws.Select(draw => (object)new
                { before=draw.Before, bound=draw.Bound, after=draw.Result.State, value=draw.Result.Value })).ToList();
                return Result(session.Data.ToArray(), queueRecords, session.NextHandle, 0, queueMessages, observedQueueDraws,
                    evidenceReads, queueUnsupported, queueSnapshot.Story?.Id, session.StepCachePayloads,
                    identifyDialog: queueOperation.GetString() is "player-wait" or "queued-movement" or "player-run" or "player-search" or "player-rest" or "mana-rest" ? TimedSelectorDialog(session, queueSnapshot, 10, completedTimedIdentify) : null,
                    removeCurseDialog: queueOperation.GetString() is "player-wait" or "queued-movement" or "player-run" or "player-search" or "player-rest" or "mana-rest" ? TimedSelectorDialog(session, queueSnapshot, 17, completedTimedRemoveCurse) : null, nativePaintEvents:session.PaintEvents,nativePaintPendingRegions:session.PaintPendingRegions, pendingSpellChoice: queueSnapshot.SpellChoice is { } runChoice ? new { level=runChoice.Level, choices=runChoice.Choices.Select(choice=>choice.Index).ToArray() } : null, churchRemoveCurseTargets: churchRemoveCurseTargets, selectorQuestions: selectorQuestions,
                    oracleContract: sceneCommand ? new { name="public-scene-semantic-paint",wholeNativeCommand=false,nativeEntry="1000:0d30 ->10a0:03aa(mode0)",scope="full invalidation and normal semantic paint; readonly pixel projection excluded" } : null,
                    specialModal: specialModal,
                    pendingEntryAcknowledgement: queuedEntryAcknowledgement,
                    entryStoryPages: queueEntryAcknowledgement ? queuedEntryStoryPages : null,
                    storyTextWindows: queuedStoryWindowHost
                        ? new { mainEnabled = queueSnapshot.StoryMainEnabled,
                            texts = queueSnapshot.StoryWindows!.Select(window => new { index = queuedStoryWindows.IndexOf(window.Id), page = window.Page, remaining = window.Remaining }).ToArray() } : null,
                    storyTextPendingSaveAs: queuedStoryWindowHost ? queueSnapshot.Ending?.Phase == "save" : null,
                    selectionConfirmation: queueSnapshot.SelectionConfirmation is { } selectorQuestion
                        ? new { title = selectorQuestion.Title, text = selectorQuestion.Text } : null);
            }
            var items = new ItemStore(world, image, next);
            if (operation == "normal-paint")
            {
                if (input.EnumerateObject().Any()) throw new ArgumentException("Normal paint takes no gameplay input.");
                if (!request.TryGetProperty("paintContext",out var context)) throw new ArgumentException("Raw normal paint requires declared host context.");
                var rawPaintHost=new SemanticPaintHost(()=>world,items,image);
                ConfigurePaintHost(rawPaintHost,context,requireWindow:false);
                stepPaintHost.Value=rawPaintHost;
                rawPaintHost.PaintRawNormal();
                object? savedPaintCaches = state.TryGetProperty("levelCaches", out var paintCaches) ? paintCaches.Clone() : null;
                var paintedRecords = items.Records.ToDictionary(pair=>pair.Key,pair=>pair.Value);
                foreach (var pair in handles) paintedRecords.Add(pair.Value,world.MapObjects[pair.Key]);
                if (freeHandle != 0) paintedRecords.Add(freeHandle,freeRecord!);
                return Result(data,paintedRecords,next,0,[],draws,evidenceReads,levelCaches:savedPaintCaches);
            }

            Func<DateTime>? readLocalClock = null;
            if (input.TryGetProperty("animationClockCentiseconds", out var clockSamples))
            {
                int[] samples = clockSamples.EnumerateArray().Select(sample => sample.GetInt32()).ToArray();
                if (samples.Length == 0 || samples.Any(sample => sample is < 0 or >= 8640000))
                    throw new ArgumentException("Animation clock samples must be DOS centiseconds within one day.");
                int sampleIndex = 0;
                readLocalClock = () =>
                {
                    if (sampleIndex == samples.Length) throw new InvalidOperationException("Animation clock sample stream exhausted.");
                    animationClockReads.Value++;
                    return DateTime.UnixEpoch.AddMilliseconds(samples[sampleIndex++] * 10L);
                };
            }
            if (operation is "level-enter" or "trap-trigger" && readLocalClock is null)
            {
                var entryClock = new DriverClock(input.TryGetProperty("localDateTime", out var entryDateTime)
                    ? DateTimeOffset.Parse(entryDateTime.GetString()!) : null);
                readLocalClock = () => entryClock.GetLocalNow().DateTime;
            }
            JsonElement mainContext=default;
            if (operation == "terminal-window")
            {
                mainContext=request.GetProperty("mainPaintContext");
                string[] fields=["clientRect","dirtyRects","beginPaintSuccess","paintDC","localDateTime"];
                if (request.TryGetProperty("paintContext",out _) || !mainContext.EnumerateObject().Select(p=>p.Name).Order().SequenceEqual(fields.Order()))
                    throw new ArgumentException("Terminal window requires only its explicit main paint context.");
                bool success=mainContext.GetProperty("beginPaintSuccess").GetBoolean();
                if (success && mainContext.GetProperty("paintDC").GetUInt16() == 0) throw new ArgumentException("Successful main paint requires a non-null DC.");
                DateTime pinned=DateTimeOffset.Parse(mainContext.GetProperty("localDateTime").GetString()!,System.Globalization.CultureInfo.InvariantCulture).DateTime;
                readLocalClock=()=>pinned;
            }
            List<object>? terminalWindowPaints=operation == "terminal-window" ? [] : null;
            List<object>? logicalTerminalFormatters=operation == "terminal-window" ? [] : null;
            SemanticPaintHost? directPaintHost = null;
            ushort[]? sortInvalidatedWindows=null;
            List<ushort>? terminalFrees = null;
            List<object>? terminalHostCalls = null;
            HighScoreUpdate? terminalScore = null;
            HighScoreWindow? terminalScoreWindow = null;
            List<object>? terminalScorePaints = null;
            List<ushort> destroyedWindows = [];
            Action? destroyInventoryHost = null;
            Action? entryAcknowledge = null;
            object? pendingEntryAcknowledgement = null;
            List<object> entryStoryPages = [];
            List<string> entryAcknowledgementMessages = [];
            if (operation is ("terminal-cleanup" or "terminal-phase" or "terminal-complete" or "terminal-window") && request.TryGetProperty("inventoryWindowContext",out var inventoryHost))
            {
                ushort parent = inventoryHost.GetProperty("parent").GetProperty("handle").GetUInt16();
                ushort[] children = inventoryHost.GetProperty("windows").EnumerateArray().Select(window=>window.GetProperty("handle").GetUInt16()).ToArray();
                ushort[] rows = Enumerable.Range(0,ItemStore.Word(data,0x4cbc)).Select(index=>ItemStore.Word(data,0x4b60+index*17)).ToArray();
                if (parent != ItemStore.Word(data,0x4d88) || children.Length != rows.Length || children.Distinct().Count() != children.Length || !children.Order().SequenceEqual(rows.Order()))
                    throw new ArgumentException("Inventory destruction requires the actual parent and complete owned child set.");
                destroyInventoryHost = () =>
                {
                    ItemStore.Put(data,0x4d88,0);
                    foreach (ushort child in children)
                    {
                        int index=Enumerable.Range(0,ItemStore.Word(data,0x4cbc)).Single(index=>ItemStore.Word(data,0x4b60+index*17)==child);
                        ShopEntryRules.RemoveWindowRow(data,index);
                        destroyedWindows.Add(child);
                    }
                    destroyedWindows.Add(parent);
                };
            }
            var levels = new LevelWorld(world, items, image, handles, readLocalClock, beginTargetSpell: index =>
            {
                if (index is not (2 or 3 or 6 or 7 or 13 or 15 or 16 or 23 or 24 or 28 or 29 or 31 or 33 or 34 or 35)) throw new NotSupportedException($"World-effect target spell {index} is not recovered."); // recovery-guard: e1-effect-105

            }, invalidateTile:point=>directPaintHost?.InvalidateTile(point),
                invalidateMap:()=>directPaintHost?.Invalidate(null),beforeRangedAnimation:()=>directPaintHost?.BeforeRangedAnimation(),destroyInventoryHost:destroyInventoryHost,
                presentStory: operation == "level-enter" && input.TryGetProperty("acknowledge", out _) ?
                    (count,page) => entryStoryPages.Add(new { mode = count, page, parent = ItemStore.Word(data,0x4eae) }) : null,
                presentAcknowledgement: operation == "level-enter" && input.TryGetProperty("acknowledge", out _) ?
                    (title,text,acknowledge) =>
                    {
                        pendingEntryAcknowledgement = new { titleId = title, textId = text, owner = ItemStore.Word(data,0x4eae), nativeEntry = "1058:1d72" };
                        entryAcknowledge = acknowledge;
                    } : null);
            if (request.TryGetProperty("paintContext",out var directContext))
            {
                directPaintHost=levels.PaintHost;
                ConfigurePaintHost(directPaintHost,directContext);
                stepPaintHost.Value=directPaintHost;
            }
            if (operation == "terminal-window")
            {
                directPaintHost=levels.PaintHost;
                directPaintHost.Configure(mainContext.GetProperty("clientRect").EnumerateArray().Select(v=>v.GetInt32()).ToArray(),
                    mainContext.GetProperty("dirtyRects").EnumerateArray().Select(r=>r.EnumerateArray().Select(v=>v.GetInt32()).ToArray()).ToArray());
                stepPaintHost.Value=directPaintHost;
            }
            ItemStore.Put(data, 0x495e, viewportWidth); ItemStore.Put(data, 0x4d68, viewportHeight);
            levels.RestoreStepCachePayloads(memoryCaches, diskCaches, nextCacheHandle, nextDiskCacheToken);
            levels.RestoreFreeObjectRecord(freeRecord!);
            ItemStore.Put(data, 0x4960, freeHandle);
            string? unsupported = null;
            ushort nativeResult = 0;
            try
            {
                if (operation is "terminal-cleanup" or "terminal-phase" or "terminal-complete" or "terminal-window")
                {
                    if (operation == "terminal-cleanup" && input.EnumerateObject().Any()) throw new ArgumentException("Terminal cleanup takes no gameplay inputs.");
                    byte terminalPhase=0;
                    if (operation == "terminal-phase")
                    {
                        if (input.EnumerateObject().Any(property=>property.Name != "phase")) throw new ArgumentException("Terminal phase takes only phase5/6/7.");
                        var phaseValue=input.GetProperty("phase");
                        if (phaseValue.ValueKind != JsonValueKind.Number || !phaseValue.TryGetByte(out terminalPhase) || terminalPhase is not (5 or 6 or 7))
                            throw new ArgumentException("Terminal phase must be5,6or7.");
                    }
                    terminalFrees=[]; items.FreeObserver=terminalFrees.Add;
                    if (operation != "terminal-cleanup") terminalHostCalls=[];
                    void HostCall(string api,ushort[] args) => terminalHostCalls!.Add(new { api,args,phase=data[0x4eb6] });
                    byte[]? scoreFile=null;
                    bool writeOpen=true,readOpen=true,createScores=false;
                    if (operation is "terminal-complete" or "terminal-window")
                    {
                        if (input.EnumerateObject().Any(property=>property.Name is not ("scoreFile" or "writeOpenSuccess" or "readOpenSuccess" or "highScoreCreateSuccess" or "highScoreActions")))
                            throw new ArgumentException("Terminal completion takes scoreFile and declared file/window outcomes.");
                        scoreFile=input.GetProperty("scoreFile").ValueKind == JsonValueKind.Null ? null : Convert.FromHexString(input.GetProperty("scoreFile").GetString()!);
                        writeOpen=!input.TryGetProperty("writeOpenSuccess",out var writing) || writing.GetBoolean();
                        readOpen=!input.TryGetProperty("readOpenSuccess",out var reading) || reading.GetBoolean();
                        createScores=input.GetProperty("highScoreCreateSuccess").GetBoolean();
                        HighScoreWindowBinding binding=default;
                        if (createScores)
                        {
                            if (!request.TryGetProperty("highScoreWindowContext",out var context)) throw new ArgumentException("Successful score-window creation requires its owned window context.");
                            if (context.EnumerateObject().Any(property=>property.Name is not ("handle" or "doneHandle" or "resetHandle" or "originalButtonProcedure" or "procedureInstance")))
                                throw new ArgumentException("Score-window context takes only its declared HWND and procedure identities.");
                            binding=new(context.GetProperty("handle").GetUInt16(),context.GetProperty("doneHandle").GetUInt16(),context.GetProperty("resetHandle").GetUInt16(),
                                context.GetProperty("originalButtonProcedure").GetUInt32(),context.GetProperty("procedureInstance").GetUInt32());
                            ushort[] windows=[binding.Handle,binding.DoneHandle,binding.ResetHandle];
                            if (windows.Any(handle=>handle == 0) || windows.Distinct().Count() != windows.Length ||
                                binding.OriginalButtonProcedure == 0 || binding.ProcedureInstance == 0 || ItemStore.Word(data,0x4cc0) == 0)
                                throw new ArgumentException("Successful score-window host requires distinct non-null windows, procedures and main owner.");
                        }
                        terminalScoreWindow=new(data,image,binding);
                    }
                    try { levels.RunAtomically(() =>
                    {
                        if (operation is "terminal-complete" or "terminal-window")
                        {
                            if (operation == "terminal-window")
                            {
                                directPaintHost!.TerminalPainter=(success,virtualResources)=>
                                {
                                    bool finalize=data[0x4eb6] == 4;
                                    ushort window=ItemStore.Word(data,0x4eae);
                                    var painted=levels.PaintTerminalWindow(success,virtualResources);
                                    terminalWindowPaints!.Add(new { nativeEntry=painted.NativeEntry,beginWindow=window,beginSucceeded=success,endWindow=success ? (ushort?)window : null,lines=painted.Lines });
                                    if (painted.Formatter is { } formatter) logicalTerminalFormatters!.Add(new {
                                        format=painted.NativeEntry == "1008:1b94" ? 0x17b : 0x172,text=formatter.Text,
                                        destinationIdentity=formatter.DestinationIdentity,position=formatter.Position,remaining=formatter.Remaining,flags=formatter.Flags });
                                    if (finalize) terminalScore=levels.CompleteTerminalGame(scoreFile,writeOpen,readOpen,HostCall,()=>terminalScoreWindow!.Create(createScores));
                                    else terminalScore=new(false,scoreFile,false);
                                };
                                directPaintHost.PaintTerminalRaw(mainContext.GetProperty("beginPaintSuccess").GetBoolean());
                            }
                            else terminalScore=levels.CompleteTerminalGame(scoreFile,writeOpen,readOpen,HostCall,()=>terminalScoreWindow!.Create(createScores));
                            if (input.TryGetProperty("highScoreActions",out var actions))
                            {
                                terminalScorePaints=[];
                                foreach (var action in actions.EnumerateArray())
                                {
                                    switch (action.GetString())
                                    {
                                        case "paint":
                                            if (!request.TryGetProperty("highScorePaintContext",out var paintContext)) throw new ArgumentException("Score paint requires its own declared paint context.");
                                            if (paintContext.EnumerateObject().Any(property=>property.Name is not ("clientRect" or "dirtyRects" or "paintDC" or "beginPaintSuccess")))
                                                throw new ArgumentException("Score paint context takes explicit rectangles, DC and BeginPaint outcome.");
                                            SemanticPaintHost.ValidateRectangles(paintContext.GetProperty("clientRect").EnumerateArray().Select(value=>value.GetInt32()).ToArray(),
                                                paintContext.GetProperty("dirtyRects").EnumerateArray().Select(rectangle=>rectangle.EnumerateArray().Select(value=>value.GetInt32()).ToArray()).ToArray());
                                            ushort paintDC=paintContext.GetProperty("paintDC").GetUInt16();
                                            bool beginSucceeded=paintContext.GetProperty("beginPaintSuccess").GetBoolean();
                                            if (beginSucceeded && paintDC == 0) throw new ArgumentException("Successful score paint requires a non-null DC.");
                                            string[] lines=terminalScoreWindow!.Paint(terminalScore!.Value.File,readOpen,beginSucceeded);
                                            terminalScorePaints.Add(new { beginWindow=terminalScoreWindow!.Handle,beginSucceeded,
                                                endWindow=beginSucceeded ? (ushort?)ItemStore.Word(data,0x4eae) : null,lines });
                                            break;
                                        case "reset":
                                            var reset=terminalScoreWindow!.Reset(terminalScore!.Value.File,writeOpen);
                                            terminalScore=new(terminalScore.Value.Inserted,reset.File,reset.WriteFailed);
                                            if (reset.WriteFailed) levels.AppendScoreWriteFailure();
                                            break;
                                        case "done": terminalScoreWindow!.Done(); break;
                                        case "close": terminalScoreWindow!.Close(); break;
                                        case "dispatch-posted": terminalScoreWindow!.DispatchPosted(); break;
                                        default: throw new ArgumentException("Unknown high-score window action.");
                                    }
                                }
                            }
                        }
                        else if (operation == "terminal-phase") levels.EnterTerminalPhase(terminalPhase,HostCall);
                        else levels.ReleaseGameResources();
                        return 0;
                    }); }
                    catch { terminalFrees.Clear(); destroyedWindows.Clear(); terminalHostCalls?.Clear(); terminalScorePaints?.Clear(); terminalWindowPaints?.Clear(); logicalTerminalFormatters?.Clear(); terminalScore=null; terminalScoreWindow=null; throw; }
                    finally { items.FreeObserver=null; }
                }
                else if (operation == "merchant-close-core")
                {
                    var destination = levels.MerchantContentsDestination();
                    ShopEntryRules.Close(data, destination.Storage, destination.Offset);
                }
                else if (operation == "sort-pack")
                {
                    if (input.EnumerateObject().Any()) throw new ArgumentException("Sort Pack takes no gameplay arguments.");
                    levels.RunAtomically(()=>{ sortInvalidatedWindows=items.SortPack(); return 0; });
                }
                else if (operation == "level-enter")
                {
                    ushort destination = input.GetProperty("level").GetUInt16(), entry = input.GetProperty("entry").GetUInt16();
                    if (input.TryGetProperty("acknowledge", out var acknowledgementDecision) &&
                        acknowledgementDecision.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                        throw new ArgumentException("Level-entry acknowledgement decision must be boolean.");
                    uint? syntheticStackClock = null;
                    if (request.TryGetProperty("levelEntryStackWords", out var stackWords))
                    {
                        ushort[] words = stackWords.EnumerateArray().Select(word => word.GetUInt16()).ToArray();
                        if (words.Length != 2 || destination > 21 || ItemStore.Word(data, 0x486) == 0 ||
                            ItemStore.Word(data, 0x3d86 + destination * 36) != 2)
                            throw new ArgumentException("Synthetic level-entry stack words apply only to procedural regeneration.");
                        syntheticStackClock = (uint)words[0] | ((uint)words[1] << 16);
                    }
                    levels.RunAtomically(() => { levels.RequireCanEnter(destination, entry, syntheticStackClock); levels.EnterStair(destination, entry, 0, syntheticStackClock); return 0; });
                    if (input.TryGetProperty("acknowledge", out acknowledgementDecision) && acknowledgementDecision.GetBoolean() && entryAcknowledge is not null)
                    {
                        entryAcknowledgementMessages.Add(OriginalTextRecovery.Read(image, 0x36a));
                        levels.RunAtomically(() => { entryAcknowledge(); return 0; });
                        pendingEntryAcknowledgement = null;
                    }
                    if (input.TryGetProperty("spellChoices", out var entryChoices))
                        foreach (int choice in entryChoices.EnumerateArray().Select(value => value.GetInt32()))
                        {
                            if (!levels.HasSpellChoice) throw new ArgumentException("No pending entry spell choice for the scripted selection.");
                            levels.RunAtomically(() => levels.ChooseLevelUpSpell(choice));
                        }
                }
                else if (operation == "trap-trigger")
                {
                    if (input.EnumerateObject().Any(property => property.Name is not ("spellChoices" or "localDateTime" or "animationClockCentiseconds")))
                        throw new ArgumentException("Direct trap dispatch takes only clock and spell-choice inputs.");
                    byte index = data[0xce2 + (data[0x4d1c] * 64 + data[0x4d1d]) * 3 + 2];
                    levels.RunAtomically(() =>
                    {
                        foreach (string message in levels.TriggerTrap(index)) levels.AppendMessage(message);
                        return 0;
                    });
                    if (input.TryGetProperty("spellChoices", out var trapChoices))
                        foreach (int choice in trapChoices.EnumerateArray().Select(value => value.GetInt32()))
                        {
                            if (!levels.HasSpellChoice) throw new ArgumentException("No pending trapdoor spell choice for the scripted selection.");
                            levels.RunAtomically(() => levels.ChooseLevelUpSpell(choice));
                        }
                }
                else if (operation == "player-door")
                {
                    ushort action = input.GetProperty("action").GetUInt16();
                    if (action is not (11 or 22 or 24)) throw new ArgumentOutOfRangeException(nameof(action));
                    var target = new MapPosition(input.GetProperty("x").GetInt16(), input.GetProperty("y").GetInt16());
                    if (action == 24) levels.RunAtomically(() => { levels.ToggleDoor(target); return 0; });
                    else levels.QueueDoorAction(action, target);
                }
                else if (operation == "health-rest")
                {
                    if (input.EnumerateObject().Any(property => property.Name is not ("animationClockCentiseconds" or "localDateTime" or "pendingRestInput")))
                        throw new ArgumentException("Health rest takes only optional pinned clock fields.");
                    levels.RestUntilHealed(hasPendingInput: restInput);
                }
                else if (operation == "creature-effect-cleanup")
                    EntityEffectCleanup.RemoveForActor(data, items, input.GetProperty("actor").GetUInt16());
                else if (operation == "player-expiry")
                {
                    if (input.EnumerateObject().Any(property => property.Name is not ("elapsed" or "animationClockCentiseconds" or "spellChoices")))
                        throw new ArgumentException("Player expiry takes elapsed time and optional spell choices.");
                    levels.RunAtomically(() => { levels.AdvancePlayerExpiry(input.GetProperty("elapsed").GetUInt16()); return 0; });
                    if (input.TryGetProperty("spellChoices", out var expiryChoices))
                        foreach (int choice in expiryChoices.EnumerateArray().Select(value => value.GetInt32()))
                        {
                            if (!levels.HasSpellChoice) throw new ArgumentException("No pending expiry spell choice for the scripted selection.");
                            levels.RunAtomically(() => levels.ChooseLevelUpSpell(choice));
                        }
                }
                else if (operation == "rune-begin")
                {
                    if (input.EnumerateObject().Any()) throw new ArgumentException("Direct Rune producer takes no inputs.");
                    levels.RunAtomically(() =>
                    {
                        uint random = ItemStore.Read32(data, 0x4eb2);
                        ushort notice = PlayerExpiryQueue.BeginRuneOfReturn(data, items, ref random);
                        ItemStore.Put32(data, 0x4eb2, random);
                        levels.AppendMessage(notice);
                        return 0;
                    });
                }
                else if (operation == "queue-effect-insert")
                {
                    string queue = input.TryGetProperty("queue", out var queueName) ? queueName.GetString()! : "player";
                    if (queue == "world")
                        WorldEffectQueue.Insert(data, items, image, new TimedEffect(input.GetProperty("duration").GetUInt16(),
                            input.GetProperty("type").GetUInt16(), input.GetProperty("parameter").GetUInt16(),
                            input.GetProperty("arg0").GetUInt16(), input.GetProperty("arg1").GetUInt16()));
                    else if (queue != "player") throw new ArgumentException("Unknown scheduled effect queue.");
                    else PlayerExpiryQueue.InsertEquipmentEffect(data, items, new EquipmentEffect(input.GetProperty("type").GetUInt16(),
                        input.GetProperty("parameter").GetUInt16(), input.GetProperty("arg0").GetUInt16(), input.GetProperty("arg1").GetUInt16(),
                        input.GetProperty("duration").GetUInt16(), 0, 0, true));
                    nativeResult = 1;
                }
                else
                {
                    var result = levels.AdvanceTurns(input.GetProperty("elapsed").GetUInt16(), input.GetProperty("stop").GetBoolean());
                    nativeResult = result.NativeResult ? (ushort)1 : (ushort)0;
                    if (input.TryGetProperty("spellChoices", out var choices))
                    {
                        foreach (int choice in choices.EnumerateArray().Select(value => value.GetInt32()))
                        {
                            if (!levels.HasSpellChoice) throw new ArgumentException("No pending spell choice for the scripted selection.");
                            levels.ChooseLevelUpSpell(choice);
                        }
                        if (!levels.HasSpellChoice && levels.ResumedSchedulerResult is bool resumed)
                            nativeResult = resumed ? (ushort)1 : (ushort)0;
                    }

                }
            }
            catch (NotSupportedException error)
            {
                // Return the actual state on refusal so differential checks can detect partial mutation.
                unsupported = error.Message;
            }
            var outputRecords = items.Records.ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var pair in levels.ObjectHandles) outputRecords.Add(pair.Value, levels.World.MapObjects[pair.Key]);
            if (levels.FreeObjectHandle != 0) outputRecords.Add(levels.FreeObjectHandle, levels.FreeObjectRecord);
            return Result(data, outputRecords, items.NextHandle, nativeResult,
                entryAcknowledgementMessages.Concat(levels.Messages).ToArray(), draws, evidenceReads, unsupported,
                levelCaches: levels.StepCachePayloads, pendingSpellChoice: levels.HasSpellChoice
                    ? new { level = levels.PendingSpellLevel, choices = levels.PendingSpellChoices } : null,
                pendingEntryAcknowledgement: pendingEntryAcknowledgement,
                entryStoryPages: operation == "level-enter" && input.TryGetProperty("acknowledge", out _) ? entryStoryPages : null,
                terminalCleanup: terminalFrees is null ? null : new { freeOrder=terminalFrees, retainedHandles=outputRecords.Keys.Order().ToArray(),destroyedWindows },
                terminalPhase: terminalHostCalls is null ? null : new { hostCalls=terminalHostCalls },
                scoreUpdate: terminalScore is null ? null : new { file=terminalScore.Value.File is null ? null : Convert.ToHexStringLower(terminalScore.Value.File),
                    table=Convert.ToHexStringLower(data.AsSpan(HighScoreRules.TableOffset,HighScoreRules.TableSize)) },
                scoreWindow: terminalScoreWindow?.Snapshot(),scoreWindowPaints:terminalScorePaints,terminalWindowPaints:terminalWindowPaints,
                logicalTerminalFormatters:logicalTerminalFormatters,mainPaintHost:operation == "terminal-window" ? directPaintHost?.ExportContext : null,sortInvalidatedWindows:sortInvalidatedWindows);
        }
        finally
        {
            OriginalRandomRules.Trace = previousTrace;
            RecoveryEvidenceAccess.Trace = previousEvidenceTrace;
        }
    }

    internal static object ExportState(OpeningGameSession session) => session.ReadDevelopmentState(()=>ExportStateLocked(session));
    static object ExportStateLocked(OpeningGameSession session)
    {
        var records = session.ItemRecords.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var pair in session.ObjectHandles) records.Add(pair.Value, session.MapObject(pair.Key).ToArray());
        ushort freeObjectHandle = ItemStore.Word(session.Data, 0x4960);
        if (freeObjectHandle != 0) records.Add(freeObjectHandle, session.FreeObjectRecord);
        var state = new Dictionary<string, object?>
        {
            ["data"] = Convert.ToHexStringLower(session.Data),
            ["records"] = records.ToDictionary(pair => pair.Key.ToString(), pair => Convert.ToHexStringLower(pair.Value)),
            ["nextHandle"] = session.NextHandle
        };
        if (session.StepCachePayloads is { } caches) state["levelCaches"] = caches;
        var result = new Dictionary<string, object?>
        {
            ["state"] = state,
            ["actions"] = Enumerable.Range(1, 8).Select(action => (ushort)action).Where(session.Supports).ToArray(),
            ["paintHost"] = session.PaintHostContext
        };
        if (session.LastTransferTail is { } transferTail) result["inventoryTransferTail"] = transferTail;
        if (session.ReadAnimationClockTrace() is { } animationTrace) result["animationClockTrace"] = animationTrace;
        return result;
    }

    static void ConfigurePaintHost(SemanticPaintHost host,JsonElement context,bool requireWindow=true)
    {
        if (!context.EnumerateObject().Select(property=>property.Name).Order().SequenceEqual(new[]{"clientRect","dirtyRects"}))
            throw new ArgumentException("Paint context requires exactly clientRect and dirtyRects.");
        host.Configure(context.GetProperty("clientRect").EnumerateArray().Select(value=>value.GetInt32()).ToArray(),
            context.GetProperty("dirtyRects").EnumerateArray().Select(rectangle=>rectangle.EnumerateArray().Select(value=>value.GetInt32()).ToArray()).ToArray(),requireWindow:requireWindow);
    }
    static void BindPaintHost(OpeningGameSession session,JsonElement request)
    {
        if (!request.TryGetProperty("paintContext",out var context)) return;
        ConfigurePaintHost(session.DevelopmentPaintHost,context);
        stepPaintHost.Value=session.DevelopmentPaintHost;
    }

    sealed class DriverClock(DateTimeOffset? now = null) : TimeProvider
    {
        static readonly DateTimeOffset DefaultNow = new(1993, 8, 7, 14, 22, 9, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => (now ?? DefaultNow).ToUniversalTime();
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    sealed class SampledAnimationClock(int[] samples) : TimeProvider
    {
        int index;
        public override DateTimeOffset GetUtcNow()
        {
            if (samples.Length == 0 || samples.Any(sample => sample is < 0 or >= 8_640_000))
                throw new ArgumentException("Animation clock samples must be DOS centiseconds within one day.");
            if (index == samples.Length) throw new InvalidOperationException("Animation clock sample stream exhausted.");
            animationClockReads.Value++;
            return DateTime.UnixEpoch.AddMilliseconds(samples[index++] * 10L);
        }
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    sealed class MissingAnimationClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() =>
            throw new NotSupportedException("Item-use animation requires explicit DOS clock samples."); // recovery-guard: e1-item-record-admission
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    static (Dictionary<byte, byte[]> Memory, Dictionary<ushort, byte[]> Disk, ushort NextCacheHandle, ushort NextDiskCacheToken) ReadStepCaches(JsonElement state)
    {
        var memory = new Dictionary<byte, byte[]>(); var disk = new Dictionary<ushort, byte[]>();
        if (!state.TryGetProperty("levelCaches", out var caches)) return (memory, disk, 0x4000, 1);
        foreach (var pair in caches.GetProperty("memory").EnumerateObject())
            memory.Add(byte.Parse(pair.Name), Convert.FromHexString(pair.Value.GetString()!));
        foreach (var pair in caches.GetProperty("disk").EnumerateObject())
            disk.Add(ushort.Parse(pair.Name), Convert.FromHexString(pair.Value.GetString()!));
        ushort nextMemory = caches.TryGetProperty("nextCacheHandle", out var nextMemoryValue) ? nextMemoryValue.GetUInt16() : (ushort)0x4000;
        ushort nextDisk = caches.TryGetProperty("nextDiskCacheToken", out var nextDiskValue) ? nextDiskValue.GetUInt16() : (ushort)1;
        return (memory, disk, nextMemory, nextDisk);
    }

    readonly record struct SelectorDecision(int? Index, bool Submit = false, bool? Proceed = null);
    static SelectorDecision ParseSelectorDecision(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Null) return new(null);
        if (value.ValueKind == JsonValueKind.Number && value.TryGetUInt16(out ushort index)) return new(index);
        if (value.ValueKind == JsonValueKind.Object)
        {
            string[] keys = value.EnumerateObject().Select(property => property.Name).ToArray();
            if (keys.Length == 1 && keys[0] == "proceed" && value.GetProperty("proceed").ValueKind is JsonValueKind.True or JsonValueKind.False)
                return new(null,false,value.GetProperty("proceed").GetBoolean());
            if (keys.All(key => key is "command" or "index") && value.TryGetProperty("command",out var command) &&
                command.ValueKind == JsonValueKind.String && command.GetString() is "ok" or "double-click")
            {
                if (!value.TryGetProperty("index",out var selected) || selected.ValueKind == JsonValueKind.Null) return new(null,true);
                if (selected.ValueKind == JsonValueKind.Number && selected.TryGetUInt16(out ushort chosen)) return new(chosen,true);
            }
        }
        throw new ArgumentException("Selector decision requires an index, null Cancel, command/index, or explicit proceed.");
    }
    static Queue<SelectorDecision> SelectorDecisions(JsonElement input,string array,string index,string cancel)
    {
        if (input.TryGetProperty(array,out var selections)) return new(selections.EnumerateArray().Select(ParseSelectorDecision));
        if (input.TryGetProperty(cancel,out var canceled) && canceled.GetBoolean()) return new([new(null)]);
        if (input.TryGetProperty(index,out var selected)) return new([ParseSelectorDecision(selected)]);
        return new();
    }

    static object ContainerComponentContract(string operation) => new
    {
        name = operation == "container-open" ? "headless-container-first-open-tail" : "container-transfer-helper-composition",
        nativeEntry = operation == "container-open" ? "1028:0298 prologue ->03bf" : "1068:06d4 ->1068:0162 [restore0162 on failure] ->1058:10b8 ->1058:0bb0",
        wholeNativeCommand = false,
        scope = operation == "container-open" ? "Original first-open page6/flag tail only; native entry is patched to skip window creation." : "Already-open ordinary source; original remove/append/restore/scaled100/scheduler helpers only.",
        excluded = "Native window creation, logical rows/selection, layout and whole1020:0ed0 caller; public window save/load has separate whole-window tests."
    };

    static object Result(byte[] data, IReadOnlyDictionary<ushort, byte[]> records, ushort next,
        uint result, IReadOnlyList<string> messages, List<object> draws, List<string> evidenceReads,
        string? unsupported = null, ushort? storyPage = null, object? levelCaches = null,
        IReadOnlyList<string>? targetPrompts = null, IReadOnlyList<UseMenuView>? beforeUseMenu = null, object? inventoryTransferTail = null, IReadOnlyList<ItemView>? churchRemoveCurseTargets = null, object? quantityDialog = null, object? nameObjectDialog = null, object? gameplayOptionsDialog = null, object? reviewStoryDialog = null, bool? reviewStoryPendingSaveAs = null, object? storyTextWindows = null, object? storyTextPresenterRequests = null, object? storyTextResourceLoads = null, bool? storyTextPendingSaveAs = null, object? pendingSpellChoice = null, object? pendingEntryAcknowledgement = null, object? entryStoryPages = null, object? identifyDialog = null, object? removeCurseDialog = null, object? purchaseDialog = null, object? identificationDialog = null, IReadOnlyList<object>? selectorQuestions = null, object? selectionConfirmation = null, object? oracleContract = null, object? disarmTarget = null, string? itemName = null, object? nativePaintEvents = null, object? nativePaintPendingRegions = null, object? scoreUpdate = null, object? terminalCleanup = null, object? terminalPhase = null, object? scoreWindow = null, object? scoreWindowPaints = null, object? terminalWindowPaints = null, object? logicalTerminalFormatters = null, object? mainPaintHost = null, object? sortInvalidatedWindows = null, object? specialModal = null, object? characterDetailsDialog = null, object? spellMenuDialog = null, short[]? cursorScreenPoint = null, int[]? cursorBeeps = null)
    {
        var state = new Dictionary<string, object?>
        {
            ["data"] = Convert.ToHexStringLower(data),
            ["records"] = records.ToDictionary(pair => pair.Key.ToString(), pair => Convert.ToHexStringLower(pair.Value)),
            ["nextHandle"] = next
        };
        if (levelCaches is not null) state["levelCaches"] = levelCaches;
        nativePaintEvents ??= stepPaintHost.Value?.Events;
        nativePaintPendingRegions ??= stepPaintHost.Value?.PendingRegions;
        object? paintHost=stepPaintHost.Value?.ExportContext;
        return new { state, result, messages, paintHost, randomDraws = draws, evidenceReads, unsupported, storyPage, targetPrompts, beforeUseMenu, inventoryTransferTail, churchRemoveCurseTargets, quantityDialog, nameObjectDialog, gameplayOptionsDialog, reviewStoryDialog, reviewStoryPendingSaveAs, storyTextWindows, storyTextPresenterRequests, storyTextResourceLoads, storyTextPendingSaveAs, pendingSpellChoice, pendingEntryAcknowledgement, entryStoryPages, identifyDialog, removeCurseDialog, purchaseDialog, identificationDialog, selectorQuestions, selectionConfirmation, oracleContract, disarmTarget, itemName, nativePaintEvents, nativePaintPendingRegions, scoreUpdate, terminalCleanup, terminalPhase, scoreWindow, scoreWindowPaints, terminalWindowPaints, logicalTerminalFormatters, mainPaintHost, sortInvalidatedWindows, specialModal, characterDetailsDialog, spellMenuDialog, cursorScreenPoint, cursorBeeps,
            animationClockReads = animationClockReads.Value };
    }
}
