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
    readonly Func<DateTime> readLocalClock;
    public LevelWorld(RecoveredOpeningGame world, ItemStore items, NeImage image, IReadOnlyDictionary<byte, ushort>? objectHandles = null,
        Func<DateTime>? readLocalClock = null)
    {
        World = world; this.items = items; this.image = image; this.readLocalClock = readLocalClock ?? (() => DateTime.Now);
        handles = objectHandles?.ToDictionary(pair => pair.Key, pair => pair.Value) ?? world.MapObjects.Keys.ToDictionary(index => index, index => (ushort)(0x6000 + world.Player.Items.Count * 2 + (index - 1) * 2));
        WriteObjectTable();
    }
    // Native1050:0694 dispatches metadata type2 to the generator at0a3a; levels3..5 carry the complete constructor proof.
    internal bool IsProcedural(ushort level) => level is >= 3 and <= 5 && Word(0x3d86 + level * 36) == 2;
    void WriteObjectTable()
    {
        Data.AsSpan(0x4960, 512).Clear();
        foreach (var pair in handles) ItemStore.Put(Data, 0x4960 + pair.Key * 2, pair.Value);
    }
    internal ushort FreeObjectHandle => Word(0x4960);
    // Native1050:09c4 through companion detachment, before0494 owns the destination transition.
    internal ushort DetachStairCompanion(bool up)
    {
        byte[] species = image.Data(image.Segments[18]);
        bool HasLocalEffect(ushort actor)
        {
            if (Word(0x4de0) != 0 && Word(0x4de4) == actor) return true;
            ushort handle = Word(0x4154);
            if (handle == 0) return false;
            byte[] pending = items.Record(handle); int count = ItemStore.Word(pending, 0);
            if (pending.Length < 4 + count * 10) throw new InvalidDataException("Truncated local effect queue.");
            for (int i = 0; i < count; i++)
                if (ItemStore.Word(pending, 8 + i * 10) == actor) return true;
            return false;
        }
        var origin = new MapPosition(Data[0x4d1d], Data[0x4d1c]);
        for (ushort direction = 1; direction <= 8; direction++)
        {
            var point = MovementRules.GetDestination(direction, origin)!.Value;
            int cell = unchecked((ushort)(0xce4 + (point.Y * 64 + point.X) * 3));
            byte index = Data[cell];
            if (index == 0) continue;
            byte[] obj = World.MapObjects[index]; ushort actor = ItemStore.Word(obj, 0);
            if (actor == 0) continue;
            byte[] entity = items.Record(actor);
            if ((entity[11] & 2) != 0 || HasLocalEffect(actor) ||
                (ItemStore.Word(species, 0xc9 + entity[1] * 18) & (up ? 8 : 16)) == 0) continue;
            ItemStore.Put(obj, 0, 0);
            if (RemoveIfEmpty(index)) Data[cell] = 0;
            items.UnregisterEntity(actor);
            return actor;
        }
        return 0;
    }
    internal void SpawnDungeonCreature()
    {
        var objects = World.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value);
        uint random = ItemStore.Read32(Data, 0x4eb2);
        DungeonCreaturePopulationBuilder.Populate(image, Data, items, objects, handles, ref random, 1);
        World = World with { MapObjects = objects };
    }
    internal void PlaceStairCompanion(ushort actor, MapPosition point)
    {
        var objects = World.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value);
        EntityPlacementBuilder.PlaceUnpositioned(Data, items, objects, handles, actor, point, image.Data(image.Segments[18]).AsSpan(0x627, 49));
        items.Record(actor)[11] |= 4;
        items.RegisterEntity(actor);
        World = World with { MapObjects = objects };
    }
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
    internal bool SupportsTrap(byte index, MapPosition destination)
    {
        if (!IsProcedural(Word(0x96)) || index == 0 || !World.MapObjects.TryGetValue(index, out var trap) ||
            Data[TrapCell(destination) + 2] != index || (Data[TrapCell(destination)] != 34)) return false;
        byte kind = (byte)(trap[4] & 0x7f);
        if (kind is < 1 or > 7) return false;
        if (kind == 4 && ItemStore.Read32(items.Record(World.Player.InventoryHandle), 0x14) == 0) return false;
        if (kind != 3 || Word(0x492e) != 0 && image.Data(image.Segments[17])[0x18f8 + kind] == 0) return true;
        uint random = ItemStore.Read32(Data, 0x4eb2);
        return TryTrapDestination(destination, ref random, out _);
    }
    internal string[] TriggerTrap(byte index)
    {
        var origin = new MapPosition(Data[0x4d1d], Data[0x4d1c]);
        if (!SupportsTrap(index, origin)) throw new NotSupportedException("This trap type or its required runtime input is not recovered for generated levels 3–5.");
        byte[] trap = World.MapObjects[index]; byte kind = (byte)(trap[4] & 0x7f); int cell = TrapCell(origin);
        byte[] code = image.Data(image.Segments[17]);
        // Native1088:0b70's optional area gate returns before resetting either field.
        if (Word(0x492e) > 0 && code[0x18f8 + kind] == 0) return [];
        uint random = ItemStore.Read32(Data, 0x4eb2); bool hidden = (Data[cell + 1] & 0x10) != 0;
        ItemStore.Put(Data, 0x330, 0); Data[cell + 1] &= 0xef;
        int damage = 0; ushort messageId = 0, extraId = 0; bool resistanceWarning = false;
        switch (kind)
        {
            case 1:
                if (hidden) { messageId = 0x227; damage = Roll(6) + 1; trap[4] |= 0x80; }
                else if (unchecked((uint)(120 - Data[0x4cef])) < (uint)Roll(400)) messageId = 0x2c8;
                else { messageId = 0x2c9; damage = Roll(6) + 1; }
                if (damage != 0) ReduceByResistance();
                break;
            case 2:
                trap[4] |= 0x80; extraId = 0x22a;
                if (Roll(160) < Data[0x4cef]) messageId = 0x232;
                else { messageId = 0x231; damage = Roll(6) + 1; ReduceByResistance(); }
                break;
            case 3:
                trap[4] |= 0x80;
                if (!TryTrapDestination(origin, ref random, out var destination))
                    throw new NotSupportedException("This teleport trap has no native floor destination.");
                CommitTrapTeleport(origin, destination);
                messageId = 0x255;
                break;
            case 4:
                trap[4] |= 0x80; messageId = 0x22c;
                byte[] player = items.Record(World.Player.InventoryHandle);
                uint capacity = ItemStore.Read32(player, 0x14);
                if (capacity == 0) throw new InvalidDataException("Native trap 4 divides by the player's carry capacity.");
                damage = unchecked((int)((ulong)Roll(4) + (ulong)ItemStore.Read32(player, 0xc) * 8 / capacity));
                break;
            case 5:
                extraId = 0x22b;
                if (Roll(100) < Data[0x4cef]) messageId = 0x232;
                else { messageId = 0x231; damage = Roll(10) + 1; ReduceByResistance(); }
                trap[4] &= 0x80;
                Data[cell] = Data[cell] switch { 34 => (byte)35, 61 => (byte)62, _ => (byte)0xa2 };
                Data[cell + 1] &= 0xfe;
                break;
            case 6:
                trap[4] |= 0x80; extraId = 0x22f;
                if (Roll(140) < Data[0x4cef]) messageId = 0x232;
                else { messageId = 0x231; damage = Roll(4) + 1; }
                break;
            case 7:
                trap[4] |= 0x80; extraId = 0x229;
                if (Roll(160) < Data[0x4cef]) messageId = 0x232;
                else { messageId = 0x231; damage = Roll(10) + 1; ReduceByResistance(); }
                break;
        }
        var messages = new List<string>(2)
        {
            extraId == 0 ? OriginalTextRecovery.Read(image, messageId) : FormatTrapMessage(messageId, extraId)
        };
        if (resistanceWarning) messages.Add(OriginalTextRecovery.Read(image, 0x159));
        if (damage != 0)
        {
            int remaining = unchecked((short)Word(0x4cfc)) - damage;
            ItemStore.Put(Data, 0x4cfc, unchecked((ushort)remaining));
            if (remaining < 1)
            {
                byte[] reason = System.Text.Encoding.Latin1.GetBytes(DeathTextRecovery.ReadReason(image, Word(0x444 + kind * 2)) + "\0");
                if (reason.Length > 80) throw new InvalidDataException("Trap death reason exceeds the native buffer.");
                Data[0x4eb6] = 4; reason.CopyTo(Data, 0x4d8e);
            }
        }
        ItemStore.Put32(Data, 0x4eb2, random);
        if (kind == 5 && RemoveIfEmpty(index)) Data[cell + 2] = 0;
        return messages.ToArray();

        int Roll(ushort bound)
        {
            var step = OriginalRandomRules.Next(random, bound); random = step.State; return step.Value;
        }
        void ReduceByResistance()
        {
            ushort resistance = Word(0x4926);
            if (resistance == 0) return;
            resistanceWarning = true; damage >>= (byte)resistance & 0x1f;
        }
    }
    bool TryTrapDestination(MapPosition origin, ref uint random, out MapPosition destination)
    {
        MapPosition? last = null;
        for (int attempt = 0; attempt < 9; attempt++)
        {
            var point = FloorPlacementRules.Find(Data.AsSpan(0xce2, World.Height * 192), World.Width, World.Height, origin, 13,
                index =>
                {
                    var obj = World.MapObjects[index]; ushort contents = ItemStore.Word(obj, 2);
                    return new(ItemStore.Word(obj, 0), contents, obj[4], obj[5], ItemStore.Word(obj, 6),
                        contents == 0 ? (ushort)0 : ItemStore.Word(items.Record(contents), 36));
                }, ref random);
            if (point is null)
            {
                point = FloorPlacementRules.Find(Data.AsSpan(0xce2, World.Height * 192), World.Width, World.Height, origin, 0,
                    _ => default, ref random);
                destination = point.GetValueOrDefault(); return point.HasValue;
            }
            last = point;
            if (MovementRules.GetDistance(point.Value, origin) > 10) { destination = point.Value; return true; }
        }
        destination = last.GetValueOrDefault(); return last.HasValue;
    }
    void CommitTrapTeleport(MapPosition origin, MapPosition destination)
    {
        byte[] graphics = image.Data(image.Segments[20]);
        byte[] map = Data.AsSpan(0xce2, World.Height * 192).ToArray();
        byte[] flags = Enumerable.Range(0, World.Height * 64).Select(row => map[row * 3 + 1]).ToArray();
        var view = new MapView((short)Word(0x3d84), (short)Word(0x4be8), (short)Word(0x495e), (short)Word(0x4d68),
            (short)Word(0x336), (short)Word(0x334), (short)Word(0x33a), (short)Word(0x338));
        var position = PositionRules.Commit(origin, destination, World.Width, World.Height, view, flags, Word(0xb4), 1);
        VisibilityRules.MarkNearby(map, World.Width, World.Height, destination, Word(0x4d20));
        int cell = (destination.Y * 64 + destination.X) * 3;
        if ((map[cell + 1] & 8) != 0)
        {
            byte[] markers = Enumerable.Range(0, 256).Select(index => graphics[0x10d + index * 4]).ToArray();
            byte[] definitions = Enumerable.Range(0, 256).Select(index => graphics[0x10e + index * 4]).ToArray();
            RoomRevealRules.Reveal(map, World.Width, World.Height, destination, markers, definitions);
        }
        map.CopyTo(Data, 0xce2);
        Data[0x4d1e] = (byte)position.Previous.Y; Data[0x4d1f] = (byte)position.Previous.X;
        Data[0x4d1c] = (byte)position.Current.Y; Data[0x4d1d] = (byte)position.Current.X;
        ItemStore.Put(Data, 0x3d84, (ushort)position.View.Left); ItemStore.Put(Data, 0x4be8, (ushort)position.View.Top);
        ItemStore.Put(Data, 0x4dde, (ushort)(position.View.Left + position.View.Width)); ItemStore.Put(Data, 0x3cf6, (ushort)(position.View.Top + position.View.Height));
        if (Word(0xb6) != 0) Data[0x4d1a] &= 0xfe;
    }
    static int TrapCell(MapPosition position) => 0xce2 + (position.Y * 64 + position.X) * 3;
    string FormatTrapMessage(ushort outcome, ushort objectId)
    {
        string template = OriginalTextRecovery.Read(image, 0x2e);
        if (template != "You are %i by %i!") throw new InvalidDataException("Unsupported native trap-message template.");
        int first = template.IndexOf("%i", StringComparison.Ordinal);
        if (first < 0) throw new InvalidDataException("Trap-message template lost its first item.");
        template = template[..first] + OriginalTextRecovery.Read(image, outcome) + template[(first + 2)..];
        int second = template.IndexOf("%i", StringComparison.Ordinal);
        if (second < 0) throw new InvalidDataException("Trap-message template lost its second item.");
        return template[..second] + OriginalTextRecovery.Read(image, objectId) + template[(second + 2)..];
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

    internal void ApplyMagicArrow(MapPosition target)
    {
        RequireNoSpellChoice(); combatMessages = [];
        MagicArrowActions.Prepare(World, items, image, target, RemoveKilledEntity, AwardExperience, combatMessages).Apply();
    }

    internal string[] PickupFloor()
    {
        RequireNoSpellChoice();
        var messages = FloorPickupActions.Run(this, items, image); combatMessages = messages.ToList(); return messages;
    }

    // shortcut: healing, Shield, detection, Light, Magic Arrow and Phase Door only; recover the remaining dispatch/target routes before general casting.
    // The presentation callback must consume the original gated animation batches and publish its RNG state.
    internal bool CastHealingSpell(bool continueOverdraw, Action animate)
        => BeginHealingSpell(continueOverdraw, finish => { animate(); finish(); });

    internal bool BeginHealingSpell(bool continueOverdraw, Action<Action> animate) => BeginImmediateSpell(0, continueOverdraw, animate);
    internal bool BeginShieldSpell(bool continueOverdraw, Action<Action> animate) => BeginImmediateSpell(5, continueOverdraw, animate);
    internal bool BeginDetectSpell(bool continueOverdraw, Action<Action> animate) => BeginImmediateSpell(1, continueOverdraw, animate);
    internal bool BeginLightSpell(bool continueOverdraw) => BeginImmediateSpell(2, continueOverdraw, null);
    internal bool BeginMagicArrowSpell(bool continueOverdraw) => BeginImmediateSpell(3, continueOverdraw, null);
    internal bool BeginPhaseDoorSpell(bool continueOverdraw, Action<Action> disappear, Action<Action> appear)
        => BeginImmediateSpell(4, continueOverdraw, disappear, appear);
    bool BeginImmediateSpell(int index, bool continueOverdraw, Action<Action>? animate, Action<Action>? appear = null)
    {
        RequireNoSpellChoice();
        if (Data[0x4eb6] != 1) throw new NotSupportedException("This character cannot cast now.");
        if (Data[0x63e + index * 12] >= 0xfe) throw new ArgumentException("This spell is not learned.");
        if (Word(0x640 + index * 12) != (index == 1 ? 300 : 50)) throw new NotSupportedException("This casting duration needs additional integration.");
        uint random = ItemStore.Read32(Data, 0x4eb2);
        var debit = SpellCastingRules.DebitMana(unchecked((short)Word(0x4d00)), unchecked((sbyte)Data[0x63e + index * 12]), continueOverdraw, ref random);
        if (!debit.Accepted) return false;
        WorldScheduler.RequireSupported(this, items);
        string applied;
        if (index == 4) applied = "";
        else if (index is 1 or 2 or 3) applied = OriginalTextRecovery.Read(image, index == 1 ? (ushort)0x379 : (ushort)0x206);
        else
        {
            string template = OriginalTextRecovery.Read(image, 0x69);
            if (template != "You feel %i!") throw new InvalidDataException("Unsupported original spell message template.");
            applied = template.Replace("%i", OriginalTextRecovery.Read(image, index == 0 ? (ushort)0x383 : (ushort)0x36f), StringComparison.Ordinal);
        }
        string limit = index == 5 ? OriginalTextRecovery.Read(image, 0x13c) : "";
        var phasePlan = index == 4 ? PlanPhaseDoor(random) : ((uint Random, PositionUpdate Position, byte[] Map)?)null;
        combatMessages = [];
        ItemStore.Put32(Data, 0x4eb2, random); ItemStore.Put(Data, 0x4d00, unchecked((ushort)debit.Mana));
        if (debit.ConstitutionDrain != 0)
            combatMessages.AddRange(PlayerAttributeEffects.Apply(Data, image, 2, unchecked((short)-debit.ConstitutionDrain)));
        if (index is 2 or 3)
        {
            // The original targeted dispatcher restores phase1 even after fatal overdraw.
            Data[0x4eb6] = 1; combatMessages.Add(applied);
            ItemStore.Put(Data, 0x4eac, Word(0x3d74)); ItemStore.Put(Data, 0x32a, 0x29);
            ItemStore.Put(Data, 0x830, (ushort)index); ItemStore.Put(Data, 0x98, 6); ItemStore.Put(Data, 0x32e, 50);
            return true;
        }
        if (index == 4)
        {
            void Relocate()
            {
                var plan = phasePlan!.Value; var position = plan.Position;
                plan.Map.CopyTo(Data, 0xce2); ItemStore.Put32(Data, 0x4eb2, plan.Random);
                Data[0x4d1e] = (byte)position.Previous.Y; Data[0x4d1f] = (byte)position.Previous.X;
                Data[0x4d1c] = (byte)position.Current.Y; Data[0x4d1d] = (byte)position.Current.X;
                ItemStore.Put(Data, 0x3d84, (ushort)position.View.Left); ItemStore.Put(Data, 0x4be8, (ushort)position.View.Top);
                ItemStore.Put(Data, 0x4dde, (ushort)(position.View.Left + position.View.Width));
                ItemStore.Put(Data, 0x3cf6, (ushort)(position.View.Top + position.View.Height));
                if (Word(0xb6) != 0) Data[0x4d1a] &= 254;
                void Done() => AdvanceTurns(ActionCostRules.ScaleRatio(50, Word(0x4d16), Word(0x4d14)));
                if (Word(0xb6) != 0 && Data[0x4eb6] == 1) appear!(Done); else Done();
            }
            if (Word(0xb6) != 0 && Data[0x4eb6] == 1) animate!(Relocate); else Relocate();
            return true;
        }
        if (index == 1 && !AdvanceTurns(ActionCostRules.ScaleRatio(300, Word(0x4d16), Word(0x4d14)), true).NativeResult)
        {
            combatMessages.Add(OriginalTextRecovery.Read(image, 0x27f)); return true;
        }
        bool apply = index != 5 || ShieldExpiryQueue.Count(Data, items) < 5;
        void Finish()
        {
            if (!apply) combatMessages.Add(limit);
            else
            {
                if (index == 1)
                {
                    ushort[] floorContents = new ushort[256];
                    foreach (var pair in World.MapObjects) floorContents[pair.Key] = ItemStore.Word(pair.Value, 2);
                    ObjectDetectionRules.Reveal(Data.AsSpan(0xce2, World.Height * 64 * 3), World.Width, World.Height, floorContents);
                }
                else if (index == 0) ItemStore.Put(Data, 0x4cfc, SpellCastingRules.HealMinorWounds(Word(0x4cfc), Word(0x4cfe)));
                else ItemStore.Put(Data, 0x4d0e, unchecked((ushort)(Word(0x4d0e) + 6)));
                combatMessages.Add(applied);
                if (index == 5) ShieldExpiryQueue.Insert(Data, items, unchecked((ushort)(Word(0x4d04) + 10)));
            }
            // Native casting finishes its effect and time charge even after fatal overdraw.
            if (index != 1) AdvanceTurns(ActionCostRules.ScaleRatio(50, Word(0x4d16), Word(0x4d14)));
        }
        if (apply && Word(0xb6) != 0 && Data[0x4eb6] == 1) animate!(Finish); else Finish();
        return true;
    }

    (uint Random, PositionUpdate Position, byte[] Map) PlanPhaseDoor(uint random)
    {
        byte[] code = image.Data(image.Segments[20]);
        var origin = new MapPosition(Data[0x4d1d], Data[0x4d1c]);
        var target = PhaseDoorRules.ChooseDestination(World.Width, World.Height, origin,
            point =>
            {
                int offset = 0xce2 + (point.Y * 64 + point.X) * 3; byte tile = Data[offset];
                return TerrainRules.CanEnter(1, tile, code[0x10e + tile * 4], Data[0x4037 + tile], Data[offset + 2]);
            },
            point =>
            {
                int offset = 0xce2 + (point.Y * 64 + point.X) * 3; byte index = Data[offset + 2];
                return index != 0 && (ItemStore.Word(World.MapObjects[index], 0) != 0 || code[0x10f + Data[offset] * 4] == 11);
            }, ref random);
        byte[] map = Data.AsSpan(0xce2, World.Height * 192).ToArray();
        byte[] flags = Enumerable.Range(0, World.Height * 64).Select(index => map[index * 3 + 1]).ToArray();
        var view = new MapView((short)Word(0x3d84), (short)Word(0x4be8), (short)Word(0x495e), (short)Word(0x4d68),
            (short)Word(0x336), (short)Word(0x334), (short)Word(0x33a), (short)Word(0x338));
        var position = PositionRules.Commit(origin, target, World.Width, World.Height, view, flags, Word(0xb4), 1);
        VisibilityRules.MarkNearby(map, World.Width, World.Height, target, Word(0x4d20));
        if ((map[(target.Y * 64 + target.X) * 3 + 1] & 8) != 0)
        {
            byte[] markers = Enumerable.Range(0, 256).Select(index => code[0x10d + index * 4]).ToArray();
            byte[] definitions = Enumerable.Range(0, 256).Select(index => code[0x10e + index * 4]).ToArray();
            RoomRevealRules.Reveal(map, World.Width, World.Height, target, markers, definitions);
        }
        return (random, position, map);
    }

    bool HasTarget(int index) => Word(0x830) == index && Word(0x98) == 6 && Word(0x32a) == 0x29;
    internal bool HasLightTarget => HasTarget(2);
    internal bool HasMagicArrowTarget => HasTarget(3);
    internal void CompleteMagicArrowTarget(MapPosition target, Action<ProjectileAnimation, Action> animate)
    {
        RequireNoSpellChoice();
        if (!HasMagicArrowTarget) throw new ArgumentException("No Magic Arrow target is pending.");
        WorldScheduler.RequireSupported(this, items);
        var messages = new List<string>();
        var plan = MagicArrowActions.Prepare(World, items, image, target, RemoveKilledEntity, AwardExperience, messages);
        ushort elapsed = Word(0x32e); combatMessages = messages;
        ItemStore.Put(Data, 0x98, 0); ItemStore.Put(Data, 0x4eac, Word(0x3d72));
        void FinishTime()
        {
            if (elapsed != 0) AdvanceTurns(ActionCostRules.ScaleRatio(elapsed, Word(0x4d16), Word(0x4d14)));
            ItemStore.Put(Data, 0x830, 0xffff); ItemStore.Put(Data, 0x32a, 0);
        }
        void FinishEffect()
        {
            plan.Apply();
            if (HasSpellChoice) finishEncounter = FinishTime; else FinishTime();
        }
        if (Word(0xb6) != 0 && plan.Animation.Pixels.Length != 0) animate(plan.Animation, FinishEffect); else FinishEffect();
    }
    internal void CompleteLightTarget(MapPosition target)
    {
        RequireNoSpellChoice();
        if (!HasLightTarget) throw new ArgumentException("No Light target is pending.");
        if ((uint)target.X >= World.Width || (uint)target.Y >= World.Height) throw new ArgumentOutOfRangeException(nameof(target));
        WorldScheduler.RequireSupported(this, items);
        byte[] code = image.Data(image.Segments[20]);
        byte[] markers = Enumerable.Range(0, 256).Select(i => code[0x10d + i * 4]).ToArray();
        byte[] definitions = Enumerable.Range(0, 256).Select(i => code[0x10e + i * 4]).ToArray();
        // Validate the whole map effect before clearing pending input or charging its time.
        byte[] map = Data.AsSpan(0xce2, World.Height * 192).ToArray();
        LightSpellRules.Apply(map, World.Width, World.Height, new(Data[0x4d1d], Data[0x4d1c]), target, markers, definitions);
        ushort elapsed = Word(0x32e); combatMessages = [];
        ItemStore.Put(Data, 0x98, 0); ItemStore.Put(Data, 0x4eac, Word(0x3d72)); map.CopyTo(Data, 0xce2);
        if (elapsed != 0) AdvanceTurns(ActionCostRules.ScaleRatio(elapsed, Word(0x4d16), Word(0x4d14)));
        ItemStore.Put(Data, 0x830, 0xffff); ItemStore.Put(Data, 0x32a, 0);
    }
    internal void CancelLightTarget() => CancelTarget(2);
    internal void CancelMagicArrowTarget() => CancelTarget(3);
    void CancelTarget(int index)
    {
        RequireNoSpellChoice();
        if (!HasTarget(index)) throw new ArgumentException("No matching spell target is pending.");
        combatMessages = [OriginalTextRecovery.Read(image, 0x207)];
        ItemStore.Put(Data, 0x4eac, Word(0x3d72)); ItemStore.Put(Data, 0x32a, 0);
        ItemStore.Put(Data, 0x830, 0xffff); ItemStore.Put(Data, 0x98, 0);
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
        items.UnregisterEntity(actor);
        items.Free(actor); ItemStore.Put(obj, 0, 0);
    }

    internal void AdvanceShieldExpiry(ushort elapsed) => combatMessages.AddRange(ShieldExpiryQueue.Advance(Data, items, image, elapsed));
    // Native1058:0bb0 ticks DS:0506 per five seconds and DS:0504 per minute; every recovered record is a type32
    // health effect whose1080:070a body checks the attack5 immunity and then applies its parameter as damage.
    internal short AdvanceTimedDamage(ushort pointer, ushort steps, short health)
    {
        if (TimedDamageQueue.IsEmpty(Data, pointer)) return health;
        short[] mapping = CombatDataRecovery.ReadResistanceMapping(image);
        short[] resistances = Enumerable.Range(0, 11).Select(i => unchecked((short)ItemStore.Word(Data, 0x4918 + i * 2))).ToArray();
        short resistance = AttackClassificationRules.MappedResistance(5, mapping, resistances) ?? 0;
        TimedDamageQueue.Advance(Data, items, pointer, steps, effect =>
        {
            var result = CombatRules.ApplyTimedDamage32(health, effect.Parameter, resistance);
            health = result.Remaining; ItemStore.Put(Data, 0x4cfc, unchecked((ushort)health));
            if (!result.DeathRequested) return;
            // Native1090:268a requests phase4 and formats the reason with the type32 subject "poison" (text27d).
            string reason = DeathTextRecovery.ReadReason(image, 0x27d);
            byte[] reasonBytes = System.Text.Encoding.Latin1.GetBytes(reason + "\0");
            if (reasonBytes.Length > 80) throw new InvalidDataException("Timed effect death reason exceeds the native buffer.");
            Data[0x4eb6] = 4; reasonBytes.CopyTo(Data, 0x4d8e);
        });
        return health;
    }
    internal SchedulerAdvance AdvanceTurns(ushort elapsed, bool stopOnActivity = false)
    {
        DispatchQueuedTime();
        var result = WorldScheduler.Advance(this, items, elapsed, stopOnActivity);
        DispatchQueuedTime();
        return result;
    }

    // Native1000:019c dispatches the delayed0x39 action after its preceding event; native1038:04a4 advances the
    // queued duration under DS:4944 so Globs cannot enqueue the same paralysis while that time elapses.
    void DispatchQueuedTime()
    {
        while (Word(0x32c) != 0)
        {
            if (Word(0x32c) != 0x39) throw new NotSupportedException("This queued creature action is still being recovered.");
            ushort elapsed = Word(0x32e);
            ItemStore.Put(Data, 0x32c, 0); ItemStore.Put(Data, 0x32e, 0); ItemStore.Put(Data, 0x4944, 1);
            try { WorldScheduler.Advance(this, items, elapsed, false); }
            finally { ItemStore.Put(Data, 0x4944, 0); }
        }
    }

    // Native1090:07a4 routes species0,17,36,54,55,74 to custom handlers; every other species uses default0874.
    // Species74's1090:0cd6 modes2/3 remain unrecovered; its mode1 and odd-kind1090:1e62 attack are matched separately.
    internal bool UsesSupportedEntityHandler(byte species) => EntityDataRecovery.UsesDefaultHandler(image, species) || species is 0 or 17 or 36 or 54 or 55;
    internal void RequireEntityMeleeSupported(byte[] entity) => EntityMeleeActions.RequireSupported(Data, entity, image);
    internal bool RunEntityTurn(ushort actor)
    {
        RequireNoSpellChoice();
        byte[] entity = items.Record(actor), code = image.Data(image.Segments[20]);
        byte[] definitions = Enumerable.Range(0, 256).Select(i => code[0x10e + i * 4]).ToArray();
        ushort Random(ushort bound)
        {
            var next = OriginalRandomRules.Next(ItemStore.Read32(Data, 0x4eb2), bound); ItemStore.Put32(Data, 0x4eb2, next.State); return next.Value;
        }
        ThiefTurnActions? thiefActions = entity[1] == 0
            ? new(() => StealFromThiefTarget(entity, Random), item => KeepThiefItem(entity, item),
                () => EscapeThief(actor, entity, definitions, Random), () => EmptyThiefInventory(entity),
                id => combatMessages.Add(OriginalTextRecovery.Read(image, id)))
            : null;
        return EntityHandlerRules.Run(Data, entity, EntityDataRecovery.ReadAwarenessRange(image, entity[1]), definitions, Random,
            routine =>
            {
                if (routine == EntityActionRoutine.AdjacentAction) EntityMeleeActions.Run(Data, items, entity, image, combatMessages);
                else if (routine == EntityActionRoutine.Routine1e62) EntityMeleeActions.RunSpecial(Data, items, entity, image, combatMessages);
                else MoveEntity(actor, routine, definitions, Random);
            }, _ => { },
            (descriptor, charge) => EntityMeleeActions.Execute(Data, items, entity, image, combatMessages, descriptor, charge), AbsorbGlobFloorItems, thiefActions);
    }

    ushort StealFromThiefTarget(byte[] entity, Func<ushort, ushort> random)
    {
        if (random(2) == 0)
        {
            ushort item = items.PlayerSlot(4);
            if (item == 0) { combatMessages.Add(OriginalTextRecovery.Read(image, 0x2d4)); return 0; }
            byte[] record = items.Record(item);
            if (record[0] == 15)
            {
                ushort[] contents = items.Contents(item).Where(child => child != 0).ToArray();
                if (contents.Length == 0) { combatMessages.Add(OriginalTextRecovery.Read(image, 0x2d4)); return 0; }
                item = contents[random((ushort)contents.Length)];
                items.Remove(items.PlayerSlot(4), item);
            }
            else items.Remove(items.PlayerHandle, item);
            combatMessages.Add(OriginalTextRecovery.Read(image, 0x2d3));
            return item;
        }

        ushort wallet = items.PlayerSlot(14);
        if (wallet == 0) { combatMessages.Add(OriginalTextRecovery.Read(image, 0x2d4)); return 0; }
        ushort threshold = unchecked((ushort)(((ushort)(sbyte)Data[0x4cef] >> 2) + ItemStore.Word(Data, 0x4d04) + 0x1e));
        if (threshold < random(100))
        {
            byte[] walletRecord = items.Record(wallet);
            if (walletRecord[0] != 16 || walletRecord[1] != 13)
                throw new NotSupportedException("The player currency destination is not the native subtype13 purse.");
            ushort[] coins = items.Contents(wallet);
            if (coins.Length != 4) throw new InvalidDataException("The Thief requires the native four-denomination purse.");
            for (int index = 0; index < coins.Length; index++)
            {
                byte[] coin = items.Record(coins[index]);
                if (coin[0] != 18 || coin[1] != index + 1)
                    throw new InvalidDataException("The Thief player purse has a non-native denomination slot.");
            }
            ushort inventory = ItemStore.Word(entity, 8);
            if (inventory == 0) throw new NotSupportedException("The Thief currency destination purse is not initialized.");
            ushort purse = items.Contents(inventory).FirstOrDefault();
            if (purse == 0 || items.Record(purse)[0] != 16 || items.Record(purse)[1] != 13 || items.Contents(purse).Length != 4)
                throw new NotSupportedException("The Thief currency destination purse is not initialized.");
            bool stole = false;
            for (int index = 0; index < coins.Length; index++)
            {
                byte[] coin = items.Record(coins[index]); uint quantity = ItemStore.Read32(coin, 18);
                if (quantity == 0) continue;
                stole = true;
                uint share = Math.Min(200, Math.Max(1, quantity / 10));
                ushort temporary = items.CreateThiefCoin((byte)(index + 1), share);
                items.DebitThiefCoin(wallet, coins[index], share);
                if (!items.StackThiefCoin(purse, temporary)) items.StackThiefCoin(wallet, temporary);
                items.Free(temporary);
            }
            if (stole)
            {
                combatMessages.Add(OriginalTextRecovery.Read(image, 0x2d2));
                return 1;
            }
        }
        combatMessages.Add(OriginalTextRecovery.Read(image, 0x2d4));
        return 0;
    }

    void KeepThiefItem(byte[] entity, ushort item)
    {
        ushort inventory = ItemStore.Word(entity, 8);
        if (inventory == 0) { inventory = items.CreateContainer(); ItemStore.Put(entity, 8, inventory); }
        _ = items.Append(inventory, item, false);
    }

    void EmptyThiefInventory(byte[] entity)
    {
        ushort inventory = ItemStore.Word(entity, 8);
        if (inventory == 0) throw new InvalidDataException("The Thief cooldown inventory is missing.");
        ushort[] children = items.Contents(inventory);
        if (children.Length == 0 || children[0] == 0 || items.Record(children[0])[0] != 16 || items.Record(children[0])[1] != 13)
            throw new NotSupportedException("The Thief cooldown inventory has no native purse in its first slot.");
        foreach (ushort child in children.Skip(1))
        {
            if (child == 0) continue;
            items.Remove(inventory, child);
            items.FreeInventory(child);
        }
    }

    void EscapeThief(ushort actor, byte[] entity, byte[] definitions, Func<ushort, ushort> random)
    {
        MapPosition origin = new(entity[23], entity[22]), player = new(Data[0x4d1d], Data[0x4d1c]);
        MapPosition? Sample(byte mode)
        {
            ushort y = random((ushort)World.Height), x = random((ushort)World.Width);
            for (int scanned = 0; scanned < World.Width * World.Height; scanned++)
            {
                var point = new MapPosition((short)x, (short)y);
                int cell = 0xce2 + (y * 64 + x) * 3; byte terrain = Data[cell], index = Data[cell + 2];
                if (TerrainRules.CanEnter(1, terrain, definitions[terrain], Data[0x4037 + terrain], index))
                {
                    bool allowed = true;
                    if ((mode & 1) != 0 && index != 0)
                    {
                        if (!World.MapObjects.TryGetValue(index, out byte[]? obj)) throw new InvalidDataException("Thief escape object index is unresolved.");
                        if (ItemStore.Word(obj, 0) != 0) allowed = false;
                    }
                    if ((mode & 8) != 0 && image.Data(image.Segments[20])[0x10f + terrain * 4] == 11) allowed = false;
                    if ((mode & 4) != 0 && point == player) allowed = false;
                    if (allowed) return point;
                }
                if (++x == World.Width) { x = 0; if (++y == World.Height) y = 0; }
            }
            return null;
        }

        MapPosition? destination = null;
        for (int attempt = 0; attempt < 9; attempt++)
        {
            destination = Sample(13);
            if (destination is null) { destination = Sample(0); break; }
            if (MovementRules.GetDistance(origin, destination.Value) > 10) break;
        }
        if (destination is not MapPosition target) throw new NotSupportedException("The Thief escape destination has no initialized native candidate.");
        if (target == origin || target == player)
            throw new NotSupportedException("The Thief escape fallback selected its origin or the player cell, which the relocation model cannot represent.");
        byte targetIndex = Data[0xce4 + (target.Y * 64 + target.X) * 3];
        if (targetIndex != 0)
        {
            if (!World.MapObjects.TryGetValue(targetIndex, out byte[]? targetObject))
                throw new InvalidDataException("Thief escape destination object index is unresolved.");
            if (ItemStore.Word(targetObject, 0) != 0)
                throw new NotSupportedException("The Thief escape fallback selected a cell occupied by another entity.");
        }
        RelocateEntity(actor, origin, target, definitions);
    }

    void AbsorbGlobFloorItems(byte[] entity)
    {
        int cell = 0xce2 + (entity[22] * 64 + entity[23]) * 3;
        byte index = Data[cell + 2];
        if (index == 0) return;
        if (!handles.TryGetValue(index, out ushort handle) || ItemStore.Word(Data, 0x4960 + index * 2) != handle || !World.MapObjects.TryGetValue(index, out byte[]? obj))
            throw new InvalidDataException("Glob floor-item object handle is unresolved.");
        ushort floor = ItemStore.Word(obj, 2);
        if (floor == 0) return;
        ushort loot = ItemStore.Word(entity, 8);
        if (loot == 0) ItemStore.Put(entity, 8, floor); else items.MergeOrdinaryInventories(loot, floor);
        ItemStore.Put(obj, 2, 0);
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
        RelocateEntity(actor, origin, targetPosition, definitions, routine);
    }

    void RelocateEntity(ushort actor, MapPosition origin, MapPosition targetPosition, byte[] definitions, EntityActionRoutine? routine = null)
    {
        byte[] entity = items.Record(actor), traitsCode = image.Data(image.Segments[18]);
        ushort traits = ItemStore.Word(traitsCode, 0xc9 + entity[1] * 18);
        byte Terrain(MapPosition p) => Data[0xce2 + (p.Y * 64 + p.X) * 3];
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

    public bool CanEnter(ushort level, ushort entry)
    {
        bool fromDungeon = IsProcedural(Word(0x96));
        bool supported = !HasSpellChoice && (level <= 2 || IsProcedural(level)) && (Word(0x96) <= 2 || fromDungeon) && entry <= 5 &&
        Word(0x4c6e) == 0 && Word(0x4154) == 0 && Word(0x504) == 0 && Word(0x506) == 0 && Word(0x4de0) == 0 && (Data[0x4eb7] & 24) == 0 &&
        (fromDungeon || World.MapObjects.Values.All(obj =>
        {
            ushort actor = ItemStore.Word(obj, 0); return actor == 0 || items.Record(actor)[1] is 6 or 7 or 51;
        })) && !items.Records.Values.Any(raw => raw.Length >= 22 && raw[0] == 20);
        if (!supported) return false;
        try { ShieldExpiryQueue.RequireSupported(Data, items); return true; }
        catch (Exception error) when (error is NotSupportedException or InvalidDataException) { return false; }
    }

    public void Enter(ushort level, ushort entry, ushort companion = 0)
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
                    if (IsProcedural(level))
                    {
                        var dungeon = DungeonLevelBuilder.Create(image, World, items, readLocalClock);
                        World = dungeon.World; handles = dungeon.Handles.ToDictionary(pair => pair.Key, pair => pair.Value); break;
                    }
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
                    if (IsProcedural(level))
                    {
                        var resumed = World.MapObjects.ToDictionary(pair => pair.Key, pair => pair.Value);
                        DungeonLevelResumeBuilder.Resume(image, Data, items, resumed, handles, request.Value);
                        World = World with { MapObjects = resumed };
                    }
                    else foreach (var obj in World.MapObjects.Values)
                    {
                        ushort actor = ItemStore.Word(obj, 0);
                        if (actor != 0) LevelResumeRules.ResumeEntity(items.Record(actor), request.Value, ItemStore.Read32(Data, 0x3cfa));
                    }
                    Data[0x4eb7] &= 127; ItemStore.Put(Data, 0x484, 0); break;
                case LevelTransitionCall.PlaceCompanion:
                    PlaceStairCompanion(checked((ushort)request.Value), new((short)request.A, (short)request.B)); break;
                case LevelTransitionCall.SaveDisk: throw new InvalidOperationException("Unexpected disk-cache fallback.");
            }
            return 0;
        }, companion);
    }
}
