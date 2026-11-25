using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class MagicArrowActions
{
    // Native0808(kind0); projectile presentation and the cast's time charge belong to the caller.
    public static (ProjectileAnimation Animation, Action Apply) Prepare(RecoveredOpeningGame world, ItemStore items, NeImage image, MapPosition target,
        Action<byte> removeKilled, Action<ushort, Action> awardExperience, List<string> messages, Action<ushort>? firstHostility = null)
        => Prepare(world, items, image, target, removeKilled, awardExperience, messages, 0, 19, 6, 0x1fe, ProjectileAnimationRules.MagicArrow, firstHostility: firstHostility);

    public static (ProjectileAnimation Animation, Action Apply) PrepareColdBolt(RecoveredOpeningGame world, ItemStore items, NeImage image, MapPosition target,
        Action<byte> removeKilled, Action<ushort, Action> awardExperience, List<string> messages, Action<ushort>? firstHostility = null)
        => Prepare(world, items, image, target, removeKilled, awardExperience, messages, 1, 2, 8, 0x20a, ProjectileAnimationRules.ColdBolt, firstHostility: firstHostility);

    public static (ProjectileAnimation Animation, Action Apply) PrepareColdBall(RecoveredOpeningGame world, ItemStore items, NeImage image, MapPosition target,
        Action<byte> removeKilled, Func<byte, bool> removeAreaKilled, Action<ushort, Action> awardExperience, List<string> messages, Action<ushort>? firstHostility = null)
        => PrepareAreaBall(world, items, image, target, removeKilled, removeAreaKilled, awardExperience, messages, 4, firstHostility);

    public static (ProjectileAnimation Animation, Action Apply) PrepareAreaBall(RecoveredOpeningGame world, ItemStore items, NeImage image, MapPosition target,
        Action<byte> removeKilled, Func<byte, bool> removeAreaKilled, Action<ushort, Action> awardExperience, List<string> messages, byte kind, Action<ushort>? firstHostility = null)
    {
        (ushort Attack, ushort Strength, ushort Splash, ushort Name, Func<MapPosition, MapPosition, MapPosition, ProjectileAnimation> Animation) descriptor = kind switch
        {
            4 => (2, 16, 8, 0x20d, ProjectileAnimationRules.ColdBolt),
            5 => (4, 18, 9, 0x20e, ProjectileAnimationRules.LightningBolt),
            6 => (1, 20, 10, 0x20f, ProjectileAnimationRules.FireBolt),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
        byte[] data = world.Player.Data;
        var origin = new MapPosition(data[0x4d1d], data[0x4d1c]);
        var point = SpellTargetRules.Clip(origin, target, p =>
        {
            int cell = 0xce2 + (p.Y * 64 + p.X) * 3; byte index = data[cell + 2];
            return (image.Data(image.Segments[20])[0x10e + data[cell] * 4] & 64) != 0 || index != 0 && ItemStore.Word(world.MapObjects[index], 0) != 0;
        });
        var offsets = new (int X, int Y)[] { (0,-1), (1,-1), (1,0), (1,1), (0,1), (-1,1), (-1,0), (-1,-1) };
        foreach (var (dx, dy) in offsets)
        {
            int cell = unchecked((ushort)(0xce2 + ((point.Y + dy) * 64 + point.X + dx) * 3));
            byte index = data[cell + 2];
            if (index != 0) _ = SplashActor(index);
        }
        var primary = Prepare(world, items, image, target, removeKilled, awardExperience, messages, kind, descriptor.Attack, descriptor.Strength, descriptor.Name,
            descriptor.Animation, afterApply: () => ApplyNeighbor(0), firstHostility: firstHostility, missStrength: descriptor.Splash);
        return primary;

        void ApplyNeighbor(int ordinal)
        {
            if (ordinal == offsets.Length) { ApplyPlayerSplash(point); return; }
            var (dx, dy) = offsets[ordinal]; var neighbor = new MapPosition((short)(point.X + dx), (short)(point.Y + dy));
            int cell = unchecked((ushort)(0xce2 + (neighbor.Y * 64 + neighbor.X) * 3)); byte index = data[cell + 2];
            if (index == 0 || SplashActor(index) == 0) { ApplyNeighbor(ordinal + 1); return; }
            void RemoveKilled(byte objectIndex) { if (removeAreaKilled(objectIndex)) data[cell + 2] = 0; }
            var plan = Prepare(world, items, image, neighbor, RemoveKilled, awardExperience, messages, kind, descriptor.Attack, descriptor.Splash, descriptor.Name,
                descriptor.Animation, primary: false, afterApply: () => ApplyNeighbor(ordinal + 1), firstHostility: firstHostility);
            plan.Apply();
        }

        ushort SplashActor(byte index)
        {
            if (ItemStore.Word(data, 0x4960 + index * 2) != 0 && world.MapObjects.TryGetValue(index, out var record))
                return ItemStore.Word(record, 0);
            if (ItemStore.Word(data, 0x4960 + index * 2) == 0)
            {
                ushort pointer = ItemStore.Word(data, 0);
                if (pointer != ushort.MaxValue && ItemStore.Word(data, pointer) == 0) return 0;
            }
            throw new NotSupportedException("Native10a8:0808 splash DS:4960 object-table alias requires unrepresented record storage recovery."); // recovery-guard: e1-spell-dispatch
        }

        void ApplyPlayerSplash(MapPosition center)
        {
            var player = new MapPosition(data[0x4d1d], data[0x4d1c]);
            if (MovementRules.GetDistance(center, player) >= 2) return;
            messages.Add(OriginalTextRecovery.Read(image, 0x2b).Replace("%i", OriginalTextRecovery.Read(image, descriptor.Name), StringComparison.Ordinal));
            short[] mapping = CombatDataRecovery.ReadResistanceMapping(image); short resistance = mapping[descriptor.Attack]; int damage = descriptor.Splash;
            if (resistance >= 0)
            {
                short level = unchecked((short)ItemStore.Word(data, 0x4918 + resistance * 2));
                if (level > 0) { messages.Add(OriginalTextRecovery.Read(image, 0x159)); damage >>= level & 31; }
                else if (level < 0) { messages.Add(OriginalTextRecovery.Read(image, 0x316)); damage = unchecked((ushort)(damage << (-level & 31))); }
            }
            short health = unchecked((short)(ItemStore.Word(data, 0x4cfc) - damage)); ItemStore.Put(data, 0x4cfc, unchecked((ushort)health));
            if (health <= 0)
            {
                data[0x4eb6] = 4;
                System.Text.Encoding.Latin1.GetBytes(DeathTextRecovery.ReadReason(image, 0x210) + "\0").CopyTo(data, 0x4d8e);
            }
        }
    }

    public static (ProjectileAnimation Animation, Action Apply) PrepareFireBolt(RecoveredOpeningGame world, ItemStore items, NeImage image, MapPosition target,
        Action<byte> removeKilled, Action<ushort, Action> awardExperience, List<string> messages, Action<ushort>? firstHostility = null)
        => Prepare(world, items, image, target, removeKilled, awardExperience, messages, 3, 1, 12, 0x20c, ProjectileAnimationRules.FireBolt, firstHostility: firstHostility);

    public static (ProjectileAnimation Animation, Action Apply) PrepareLightningBolt(RecoveredOpeningGame world, ItemStore items, NeImage image, MapPosition target,
        Action<byte> removeKilled, Action<ushort, Action> awardExperience, List<string> messages, Action<ushort>? firstHostility = null)
        => Prepare(world, items, image, target, removeKilled, awardExperience, messages, 2, 4, 10, 0x20b, ProjectileAnimationRules.LightningBolt, firstHostility: firstHostility);

    static (ProjectileAnimation Animation, Action Apply) Prepare(RecoveredOpeningGame world, ItemStore items, NeImage image, MapPosition target,
        Action<byte> removeKilled, Action<ushort, Action> awardExperience, List<string> messages, byte projectileKind, ushort attack, ushort strength, ushort spellName,
        Func<MapPosition, MapPosition, MapPosition, ProjectileAnimation> projectile, bool primary = true, Action? afterApply = null, Action<ushort>? firstHostility = null, ushort missStrength = 0)
    {
        if (primary && ((uint)target.X >= world.Width || (uint)target.Y >= world.Height))
            throw new ArgumentOutOfRangeException(nameof(target));
        byte[] data = world.Player.Data, graphics = image.Data(image.Segments[20]), species = image.Data(image.Segments[18]);
        var origin = new MapPosition(data[0x4d1d], data[0x4d1c]);
        var point = !primary ? target : SpellTargetRules.Clip(origin, target, p =>
        {
            int cell = 0xce2 + (p.Y * 64 + p.X) * 3; byte index = data[cell + 2];
            return (graphics[0x10e + data[cell] * 4] & 64) != 0 || index != 0 && ItemStore.Word(world.MapObjects[index], 0) != 0;
        });
        int offset = unchecked((ushort)(0xce2 + (point.Y * 64 + point.X) * 3)); byte objectIndex = data[offset + 2];
        ushort actor = objectIndex == 0 ? (ushort)0 : ItemStore.Word(world.MapObjects[objectIndex], 0);
        string spell = OriginalTextRecovery.Read(image, spellName);
        var animation = primary ? projectile(origin, point, new((short)ItemStore.Word(data, 0x3d84), (short)ItemStore.Word(data, 0x4be8))) : new ProjectileAnimation(0, []);
        if (actor == 0)
        {
            bool opensDoor = data[offset] == 16 && projectileKind != 0;
            string text = OriginalTextRecovery.Read(image, opensDoor ? (ushort)0x6f : data[offset] == 16 ? (ushort)0x70 : data[offset] == 0 ? (ushort)0x25 : (ushort)0x26).Replace("%i", spell, StringComparison.Ordinal);
            return (animation, () =>
            {
                ItemStore.Put(data, 0x4eac, ItemStore.Word(data, 0x3d72));
                if (opensDoor) data[offset] = (byte)((data[offset + 1] & 4) != 0 ? 0x45 : 0x2a);
                messages.Add(text);
                afterApply?.Invoke();
            });
        }
        byte[] entity = items.Record(actor);
        if (!EntityDataRecovery.ReadTemplates(image).ContainsKey(entity[1]))
            throw new NotSupportedException("This spell target has no recovered creature template.");
        bool alreadyAngry = (entity[10] & 128) != 0;
        uint random = ItemStore.Read32(data, 0x4eb2);
        // Native0808 rolls only for the primary shot; occupied splash neighbors always hit.
        bool hit = !primary || MagicArrowRules.Hits((ushort)MovementRules.GetDistance(point, origin), ref random);
        bool appliesDamage = hit || missStrength != 0;
        ushort SpeciesWord(int field) => ItemStore.Word(species, field + entity[1] * 18);
        bool immune = CreatureDamageRules.IsImmune(attack, SpeciesWord(0xc7), SpeciesWord(0xc9));
        var damage = CreatureDamageRules.Modify(attack, hit ? strength : missStrength, SpeciesWord(0xc7), SpeciesWord(0xcb));
        short health = unchecked((short)(ItemStore.Word(entity, 2) - damage.Amount));
        if (appliesDamage && !immune && health <= 0)
        {
            EntityEffectCleanup.RequireSupported(data, items, actor);
            ushort floor = ItemStore.Word(world.MapObjects[objectIndex], 2), loot = ItemStore.Word(entity, 8);
            if (floor != 0 && loot != 0) items.RequireOrdinaryMerge(floor, loot);
        }
        return (animation, Apply);
        void Apply()
        {
            ItemStore.Put(data, 0x4eac, ItemStore.Word(data, 0x3d72));
            messages.Add(PlayerAttackTextRecovery.Read(image, hit ? (ushort)0x24 : missStrength != 0 ? (ushort)0xd6 : (ushort)0xd7, entity[1], true).Replace("%i", spell, StringComparison.Ordinal));
            ItemStore.Put32(data, 0x4eb2, random);
            if (!appliesDamage) { afterApply?.Invoke(); return; }
            MagicArrowRules.ReactToHit(entity, origin);
            if (!alreadyAngry || !hit && missStrength != 0)
            {
                if (firstHostility is null) EntityHostilityActions.Alert(world, items, image, entity);
                else firstHostility(actor);
            }
            if (immune) { messages.Add(PlayerAttackTextRecovery.Read(image, 0x47, entity[1])); afterApply?.Invoke(); return; }
            ItemStore.Put(entity, 2, unchecked((ushort)health));
            if (health <= 0)
            {
                awardExperience(ExperienceRules.KillAward(SpeciesWord(0xc3), ItemStore.Word(data, 0x4c60), ItemStore.Word(data, 0xac)), () =>
                {
                if (entity[1] != 74 || entity[0] != 0x10)
                    messages.Add(PlayerAttackTextRecovery.Read(image, entity[1] == 74 ? (ushort)0x73 : entity[0] == 9 ? (ushort)0x72 : (ushort)0x1d, entity[1]));
                removeKilled(objectIndex);
                afterApply?.Invoke();
                });
            }
            else { if (damage.Halved) messages.Add(PlayerAttackTextRecovery.Read(image, 0x1c, entity[1])); afterApply?.Invoke(); }
        }
    }
}
