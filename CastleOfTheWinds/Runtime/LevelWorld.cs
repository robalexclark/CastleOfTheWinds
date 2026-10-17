using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal sealed class LevelWorld
{
    readonly ItemStore items;
    readonly NeImage image;
    readonly Dictionary<ushort, byte[]> cache = new();
    Dictionary<byte, ushort> handles;
    ushort nextCacheHandle = 0x4000;
    ExperienceProgress? experience;
    Action? finishKill;
    Action? finishEncounter;
    List<string> combatMessages = new();
    internal IReadOnlyList<string> Messages => combatMessages;
    internal void ClearMessages() => combatMessages.Clear();
    internal bool HasSpellChoice => experience is not null;
    internal ushort PendingSpellLevel => experience?.Level ?? 0;
    internal IReadOnlyList<int> PendingSpellChoices => experience?.Choices ?? Array.Empty<int>();
    void RequireNoSpellChoice() { if (HasSpellChoice) throw new NotSupportedException("Choose a spell before continuing."); }
    byte[] Data => World.Player.Data;
    ushort Word(int offset) => ItemStore.Word(Data, offset);
    public RecoveredOpeningGame World { get; private set; }
    internal IReadOnlyDictionary<byte, ushort> ObjectHandles => handles;
    public LevelWorld(RecoveredOpeningGame world, ItemStore items, NeImage image, IReadOnlyDictionary<byte, ushort>? objectHandles = null)
    {
        World = world; this.items = items; this.image = image;
        handles = objectHandles?.ToDictionary(pair => pair.Key, pair => pair.Value) ?? world.MapObjects.Keys.ToDictionary(index => index, index => (ushort)(0x6000 + world.Player.Items.Count * 2 + (index - 1) * 2));
        WriteObjectTable();
    }
    void WriteObjectTable()
    {
        Data.AsSpan(0x4960, 512).Clear();
        foreach (var pair in handles) ItemStore.Put(Data, 0x4960 + pair.Key * 2, pair.Value);
    }
    internal ushort FreeObjectHandle => Word(0x4960);
    public bool RemoveIfEmpty(byte index)
    {
        var obj = World.MapObjects[index]; ushort contents = ItemStore.Word(obj, 2);
        var state = new MapObjectRecord(ItemStore.Word(obj, 0), contents, obj[4], obj[5], ItemStore.Word(obj, 6),
            contents == 0 ? (ushort)0 : ItemStore.Word(items.Record(contents), 36));
        if (!state.IsDiscardable) return false;
        if (contents != 0) items.FreeInventory(contents);
        ushort handle = handles[index]; handles.Remove(index); ItemStore.Put(Data, 0x4960 + index * 2, 0);
        if (Word(0x4960) == 0) ItemStore.Put(Data, 0x4960, handle);
        World = World with { MapObjects = World.MapObjects.Where(pair => pair.Key != index).ToDictionary(pair => pair.Key, pair => pair.Value) };
        return true;
    }
    // shortcut: fixed-species ordinary melee; wire remaining attacks and presentation before occupied gameplay.
    internal string[] BumpEntity(byte index)
    {
        RequireNoSpellChoice(); combatMessages = [];
        return PlayerMeleeActions.Run(World, items, image, index, RemoveKilledEntity, AwardExperience, combatMessages);
    }
    internal string[] BumpAndAdvance(byte index)
    {
        RequireNoSpellChoice();
        if (Word(0x330) != 0) { ItemStore.Put(Data, 0x330, 0); return []; }
        // The map cell, rather than its object index, must be reread after creatures move.
        int cell = Enumerable.Range(0, World.Height * 64).Select(i => 0xce2 + i * 3).Single(offset => Data[offset + 2] == index);
        ushort elapsed = ActionCostRules.ScaleRatio(50, Word(0x4d16), Word(0x4d14));
        WorldScheduler.RequireSupported(this, items);
        BumpEntity(index);
        void Finish()
        {
            AdvanceTurns(elapsed);
            byte current = Data[cell + 2];
            if (current != 0 && ItemStore.Word(World.MapObjects[current], 0) == 0 && RemoveIfEmpty(current)) Data[cell + 2] = 0;
        }
        if (HasSpellChoice) finishEncounter = Finish; else Finish();
        return combatMessages.ToArray();
    }

    internal string[] PickupFloor()
    {
        RequireNoSpellChoice();
        var messages = FloorPickupActions.Run(this, items, image); combatMessages = messages.ToList(); return messages;
    }

    void AwardExperience(ushort award, Action continuation)
    {
        var progress = new ExperienceProgress(Data, award, request =>
        {
            if (request.Kind is ExperienceCall.LevelMessage or ExperienceCall.LearnMessage) combatMessages.Add(ProgressionTextRecovery.Read(image, request));
        });
        if (progress.IsComplete) continuation();
        else { experience = progress; finishKill = continuation; }
    }
    internal string[] ChooseLevelUpSpell(int choice)
    {
        if (experience is null) throw new InvalidOperationException("No spell choice is pending.");
        experience.Choose(choice);
        if (experience.IsComplete)
        {
            experience = null; var continuation = finishKill!; finishKill = null; continuation();
            var encounter = finishEncounter; finishEncounter = null; encounter?.Invoke();
        }
        return combatMessages.ToArray();
    }

    void RemoveKilledEntity(byte index)
    {
        byte[] obj = World.MapObjects[index]; ushort actor = ItemStore.Word(obj, 0); byte[] entity = items.Record(actor);
        ushort loot = ItemStore.Word(entity, 8);
        if (loot != 0)
        {
            ushort floor = ItemStore.Word(obj, 2);
            if (floor == 0) ItemStore.Put(obj, 2, loot); else items.MergeOrdinaryInventories(floor, loot);
            ItemStore.Put(entity, 8, 0);
        }
        byte[] list = items.Record(Word(0x4eba)); int count = ItemStore.Word(list, 0);
        for (int i = 0; i < count; i++)
        {
            if (ItemStore.Word(list, 4 + i * 2) != actor) continue;
            list.AsSpan(6 + i * 2, (count - i - 1) * 2).CopyTo(list.AsSpan(4 + i * 2));
            ItemStore.Put(list, 0, (ushort)(count - 1)); break;
        }
        items.Free(actor); ItemStore.Put(obj, 0, 0);
    }

    internal SchedulerAdvance AdvanceTurns(ushort elapsed, bool stopOnActivity = false) => WorldScheduler.Advance(this, items, elapsed, stopOnActivity);

    internal bool RunEntityTurn(ushort actor)
    {
        RequireNoSpellChoice();
        byte[] entity = items.Record(actor), code = image.Data(image.Segments[20]);
        byte[] definitions = Enumerable.Range(0, 256).Select(i => code[0x10e + i * 4]).ToArray();
        ushort Random(ushort bound)
        {
            var next = OriginalRandomRules.Next(ItemStore.Read32(Data, 0x4eb2), bound); ItemStore.Put32(Data, 0x4eb2, next.State); return next.Value;
        }
        return EntityTurnRules.Run(Data, entity, EntityDataRecovery.ReadAwarenessRange(image, entity[1]), definitions, Random,
            routine => { if (routine == EntityActionRoutine.AdjacentAction) EntityMeleeActions.Run(Data, entity, image, combatMessages); else MoveEntity(actor, routine, definitions, Random); }, _ => { });
    }

    void MoveEntity(ushort actor, EntityActionRoutine routine, byte[] definitions, Func<ushort, ushort> random)
    {
        byte[] entity = items.Record(actor); MapPosition origin = new(entity[23], entity[22]);
        ushort cost = ActionCostRules.ScaleEntity(50, entity[7], entity[6]);
        void Delay() => ItemStore.Put32(entity, 14, unchecked(ItemStore.Read32(entity, 14) + cost));
        if (routine == EntityActionRoutine.Hold) { ItemStore.Put32(entity, 14, ItemStore.Read32(Data, 0x3cfa)); return; }
        byte[] traitsCode = image.Data(image.Segments[18]); ushort traits = ItemStore.Word(traitsCode, 0xc9 + entity[1] * 18);
        byte Terrain(MapPosition p) => Data[0xce2 + (p.Y * 64 + p.X) * 3];
        bool CanEnter(MapPosition p, ushort mode)
        {
            if (p.X < 0 || p.X >= World.Width || p.Y < 0 || p.Y >= World.Height) return false;
            byte index = Data[0xce4 + (p.Y * 64 + p.X) * 3];
            return EntityMovementRules.CanEnter(p, World.Width, World.Height, new(Data[0x4d1d], Data[0x4d1c]), Terrain(p), definitions[Terrain(p)],
                index == 0 ? null : ItemStore.Word(World.MapObjects[index], 0), traits, Terrain(origin), mode);
        }
        MapPosition? destination = null;
        if (routine == EntityActionRoutine.RandomStep)
        {
            for (int attempt = 0; attempt < 3; attempt++)
            {
                var p = MovementRules.GetDestination((ushort)(random(8) + 1), origin)!.Value;
                if (CanEnter(p, 3)) { destination = p; break; }
            }
        }
        else if (routine == EntityActionRoutine.Routine17c6)
        {
            destination = EntityMovementRules.FollowDirection(origin, entity[21], p => CanEnter(p, 2));
            if (destination is null) entity[21] = 255;
        }
        else if (routine is EntityActionRoutine.PursuePlayer or EntityActionRoutine.PursueStoredPosition)
        {
            var target = routine == EntityActionRoutine.PursuePlayer ? new MapPosition(Data[0x4d1d], Data[0x4d1c]) : new MapPosition(entity[25], entity[24]);
            var pursuit = EntityMovementRules.ChooseStep(origin, target, entity[24], p => CanEnter(p, routine == EntityActionRoutine.PursuePlayer ? (ushort)0 : (ushort)1));
            entity[24] = pursuit.RememberedY; destination = pursuit.Destination;
        }
        else throw new NotSupportedException($"Creature action {routine} still requires combat or additional movement recovery.");
        if (destination is not MapPosition targetPosition) { Delay(); return; }
        if (Terrain(targetPosition) == 16)
        {
            int cell = 0xce2 + (targetPosition.Y * 64 + targetPosition.X) * 3;
            bool visible = VisibilityRules.HasLineOfSight(new(Data[0x4d1d], Data[0x4d1c]), targetPosition, p => (definitions[Terrain(p)] & 64) == 0);
            var door = EntityMovementRules.ChangeClosedDoor(Data[cell + 1], Data[cell + 2], traits, ItemStore.Read32(entity, 14), entity[7], entity[6], visible);
            Data[cell] = door.Terrain; Data[cell + 1] = door.Flags; ItemStore.Put32(entity, 14, door.Clock);
            if (door.Message is ushort message) combatMessages.Add(OriginalTextRecovery.Read(image, message));
            return;
        }
        var indices = Enumerable.Range(0, World.Height * 64).Select(i => Data[0xce4 + i * 3]).ToArray();
        var objects = new MapObjectRecord?[256];
        foreach (var pair in World.MapObjects)
        {
            byte[] obj = pair.Value; ushort contents = ItemStore.Word(obj, 2);
            objects[pair.Key] = new(ItemStore.Word(obj, 0), contents, obj[4], obj[5], ItemStore.Word(obj, 6), contents == 0 ? (ushort)0 : ItemStore.Word(items.Record(contents), 36));
        }
        var relocation = EntityRelocationRules.Commit(origin, targetPosition, World.Width, World.Height, actor, entity[21], ItemStore.Read32(entity, 14), entity[7], entity[6], indices, objects,
            traitsCode.AsSpan(0x627, 49));
        var nextObjects = new Dictionary<byte, byte[]>();
        for (int index = 1; index < 256; index++)
        {
            if (objects[index] is not MapObjectRecord obj)
            {
                if (handles.Remove((byte)index, out ushort freed))
                {
                    ushort contents = ItemStore.Word(World.MapObjects[(byte)index], 2); if (contents != 0) items.FreeInventory(contents);
                    if (Word(0x4960) == 0) ItemStore.Put(Data, 0x4960, freed);
                }
                continue;
            }
            if (!handles.ContainsKey((byte)index))
            {
                ushort handle = Word(0x4960); if (handle != 0) ItemStore.Put(Data, 0x4960, 0); else handle = items.ReserveHandle();
                handles.Add((byte)index, handle);
            }
            var raw = new byte[8]; ItemStore.Put(raw, 0, obj.EntityReference); ItemStore.Put(raw, 2, obj.ContentsReference); raw[4] = obj.Flags4; raw[5] = obj.Flags5; ItemStore.Put(raw, 6, obj.Word6);
            nextObjects.Add((byte)index, raw);
        }
        for (int i = 0; i < indices.Length; i++) Data[0xce4 + i * 3] = indices[i];
        ushort freeObject = Word(0x4960); WriteObjectTable(); ItemStore.Put(Data, 0x4960, freeObject);
        World = World with { MapObjects = nextObjects };
        if (relocation.Success)
        {
            entity[22] = (byte)targetPosition.Y; entity[23] = (byte)targetPosition.X; entity[21] = relocation.Direction; ItemStore.Put32(entity, 14, relocation.Clock);
            if (routine == EntityActionRoutine.PursueStoredPosition && entity[22] == entity[24] && entity[23] == entity[25]) entity[24] = 255;
        }
    }

    public bool CanEnter(ushort level, ushort entry) => !HasSpellChoice && level <= 2 && Word(0x96) <= 2 && entry <= 5 && Word(0x4c6e) == 0 && Word(0x4154) == 0 && Word(0x4ce6) == 0 && Word(0x4e1e) == 0 &&
        Word(0x504) == 0 && Word(0x506) == 0 && Word(0x4de0) == 0 && (Data[0x4eb7] & 24) == 0 &&
        World.MapObjects.Values.All(obj =>
        {
            ushort actor = ItemStore.Word(obj, 0); return actor == 0 || items.Record(actor)[1] is 6 or 7 or 51;
        }) && !items.Records.Values.Any(raw => raw.Length >= 22 && raw[0] == 20);

    public void Enter(ushort level, ushort entry)
    {
        if (!CanEnter(level, entry)) throw new NotSupportedException("This transition requires additional story, entity or effect state.");
        LevelTransitionRules.Enter(Data, level, entry, request =>
        {
            switch (request.Kind)
            {
                case LevelTransitionCall.LeaveStory:
                    if (Word(0x96) == 0) ShopStockOwnershipRules.Transfer(Data, World.MapObjects, true);
                    break;
                case LevelTransitionCall.SaveMemory:
                    ushort oldLevel = Word(0x96);
                    cache[oldLevel] = LevelStorage.Encode(Data, World.MapObjects, index => handles[index], items.Record);
                    ItemStore.Put(Data, 0x3d8c + oldLevel * 36, nextCacheHandle); nextCacheHandle += 2; return 1;
                case LevelTransitionCall.FreeWorld:
                    foreach (var obj in World.MapObjects.Values)
                    {
                        ushort actor = ItemStore.Word(obj, 0); if (actor != 0) items.FreeEntity(actor);
                        ushort contents = ItemStore.Word(obj, 2); if (contents != 0) items.FreeInventory(contents);
                    }
                    if (Word(0x4eba) != 0) { items.Free(Word(0x4eba)); ItemStore.Put(Data, 0x4eba, 0); }
                    ItemStore.Put(Data, 0x4960, 0); break;
                case LevelTransitionCall.ClearMap:
                    World = World with { MapObjects = new Dictionary<byte, byte[]>() }; handles.Clear(); break;
                case LevelTransitionCall.LoadGraphics:
                    var graphics = image.Data(image.Segments[20]); int descriptor = ItemStore.Word(graphics, 0xb1 + level * 2);
                    for (int i = 0; i < 16; i++) Data[0x409e + i] = graphics[descriptor + i * 3];
                    break;
                case LevelTransitionCall.LoadMemory:
                    if (!cache.Remove(level, out var stored)) return 0;
                    var restored = LevelStorage.Decode(stored, items.Allocate, items.RegisterEntity, out int used);
                    if (used != stored.Length) throw new InvalidDataException("Trailing level cache records.");
                    restored.Map.CopyTo(Data, 0xce2); restored.LocalState.CopyTo(Data, 0x4de0);
                    handles = restored.ObjectHandles.ToDictionary(pair => pair.Key, pair => pair.Value);
                    foreach (ushort handle in handles.Values) items.Free(handle); // Object records now belong to World, not ItemStore.
                    World = World with { Width = (short)Word(0x482), Height = (short)Word(0x480), MapObjects = restored.Objects };
                    WriteObjectTable(); ItemStore.Put(Data, 0x3d8c + level * 36, 0); return restored.SavedClock;
                case LevelTransitionCall.Construct:
                    if (level == 2)
                    {
                        uint random = ItemStore.Read32(Data, 0x4eb2);
                        var encounter = SecondAreaBuilder.Create(image, World, items, ref random);
                        World = encounter.World; handles = encounter.Handles.ToDictionary(pair => pair.Key, pair => pair.Value); break;
                    }
                    if (level != 1) throw new InvalidDataException("The initial town must restore from its cache.");
                    var area = FirstAreaRecovery.Read(image); area.Map.CopyTo(Data, 0xce2);
                    World = World with { Width = area.Width, Height = area.Height, MapObjects = area.Objects.ToDictionary(obj => obj.Index, obj => obj.State.ToArray()) };
                    handles = area.Objects.ToDictionary(obj => obj.Index, _ => items.ReserveHandle()); WriteObjectTable(); break;
                case LevelTransitionCall.Position:
                    Data.AsSpan(0x4d1c, 2).CopyTo(Data.AsSpan(0x4d1e)); Data[0x4d1d] = (byte)request.A; Data[0x4d1c] = (byte)request.B;
                    foreach (var (offset, value) in new (int, ushort)[] { (0x495e, (ushort)World.Width), (0x4d68, (ushort)World.Height), (0x3d84, 0), (0x4be8, 0), (0x4dde, (ushort)World.Width), (0x3cf6, (ushort)World.Height) }) ItemStore.Put(Data, offset, value);
                    VisibilityRules.MarkNearby(Data.AsSpan(0xce2, World.Height * 64 * 3), World.Width, World.Height, new((short)request.A, (short)request.B), Word(0x4d20));
                    break;
                case LevelTransitionCall.EnterStory:
                    ItemStore.Put(Data, 0x484, 1); Data[0x4eb7] |= 128;
                    if (level == 0) ShopStockOwnershipRules.Transfer(Data, World.MapObjects, false);
                    foreach (var obj in World.MapObjects.Values)
                    {
                        ushort actor = ItemStore.Word(obj, 0);
                        if (actor != 0) LevelResumeRules.ResumeEntity(items.Record(actor), request.Value, ItemStore.Read32(Data, 0x3cfa));
                    }
                    Data[0x4eb7] &= 127; ItemStore.Put(Data, 0x484, 0); break;
                case LevelTransitionCall.SaveDisk: throw new InvalidOperationException("Unexpected disk-cache fallback.");
            }
            return 0;
        });
    }
}
