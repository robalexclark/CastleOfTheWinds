using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class PlayerMeleeActions
{
    public static string[] Run(RecoveredOpeningGame world, ItemStore items, NeImage image, byte index, Action<byte> removeKilled,
        Action<ushort, Action> awardExperience, List<string> messages, Action<ushort> dropAtPlayer, Action? afterMode3 = null)
    {
        byte[] data = world.Player.Data, entity = items.Record(ItemStore.Word(world.MapObjects[index], 0));
        ushort weapon = items.PlayerSlot(2);
        ushort level = ItemStore.Word(data, 0x96);
        bool supportedDungeon = level is >= 3 and <= 9 && ItemStore.Word(data, 0x3d86 + level * 36) == (level <= 6 ? 2 : level - 3) ||
            level is >= 10 and <= 20 && ItemStore.Word(data, 0x3d86 + level * 36) == 2;
        if (!supportedDungeon && entity[1] is not (6 or 7 or 51))
            throw new NotSupportedException("This bump attack requires additional weapon, creature or story behavior.");
        ushort secondary = weapon != 0 && items.Record(weapon)[1] == 17 ? items.PlayerSlot(7) : (ushort)0;
        byte[] code = image.Data(image.Segments[18]), weaponCode = image.Data(image.Segments[15]);
        ushort Word(int offset) => ItemStore.Word(data, offset);
        ushort SpeciesWord(int offset) => ItemStore.Word(code, offset + entity[1] * 18);
        uint Random() => ItemStore.Read32(data, 0x4eb2);
        void SetRandom(uint value) => ItemStore.Put32(data, 0x4eb2, value);
        void Narrative(bool hit, bool killed, short damage)
        {
            byte weaponClass = weapon == 0 ? (byte)2 : weaponCode[0x460 + items.Record(weapon)[1] * 13];
            var chosen = PlayerAttackNarrativeRules.Choose(hit, killed, damage, weaponClass, SpeciesWord(0xcd), CombatDataRecovery.ReadPlayerNarratives(image, hit), Random());
            SetRandom(chosen.RandomState); messages.Add(PlayerAttackTextRecovery.Read(image, chosen.Message, entity[1]));
        }
        bool alreadyAngry = (entity[10] & 128) != 0;
        var hit = CombatRules.CheckPlayerHit(data, unchecked((short)SpeciesWord(0xbf)), SpeciesWord(0xcb), unchecked((sbyte)entity[26]), Random());
        DamageRoll rolled = default; CreatureDamage modified = default; bool immune = false; short remaining = 0;
        if (hit.Hit)
        {
            rolled = CombatRules.RollPlayerDamage(data, SpeciesWord(0xcb), hit.RandomState);
            immune = CreatureDamageRules.IsImmune(0, SpeciesWord(0xc7), SpeciesWord(0xc9));
            modified = CreatureDamageRules.Modify(0, rolled.Amount, SpeciesWord(0xc7), SpeciesWord(0xcb));
            remaining = unchecked((short)(ItemStore.Word(entity, 2) - modified.Amount));
            if (!immune && remaining <= 0)
            {
                EntityEffectCleanup.RequireSupported(data, items, ItemStore.Word(world.MapObjects[index], 0));
                ushort floor = ItemStore.Word(world.MapObjects[index], 2), loot = ItemStore.Word(entity, 8);
                if (floor != 0 && loot != 0) items.RequireOrdinaryMerge(floor, loot);
            }
        }
        entity[10] &= 0xf7;
        if (secondary != 0)
        {
            items.Remove(items.PlayerHandle, secondary); dropAtPlayer(secondary);
            messages.Add(OriginalTextRecovery.Read(image, 0x2dd));
        }
        SetRandom(hit.RandomState);
        if (!hit.Hit)
        {
            if (!alreadyAngry) EntityHostilityActions.Alert(world, items, image, entity, afterMode3); entity[10] |= 0x84; Narrative(false, false, 0); entity[26] = unchecked((byte)(entity[26] - 10));
            return messages.ToArray();
        }
        entity[10] |= 0x85; entity[11] &= 0xfd; if (!alreadyAngry) EntityHostilityActions.Alert(world, items, image, entity, afterMode3); entity[26] = unchecked((byte)(entity[26] - 10));
        SetRandom(rolled.RandomState);
        if (immune)
        {
            Narrative(true, false, 0); messages.Add(PlayerAttackTextRecovery.Read(image, 0x47, entity[1])); return messages.ToArray();
        }
        ItemStore.Put(entity, 2, unchecked((ushort)remaining)); Narrative(true, remaining <= 0, unchecked((short)modified.Amount));
        if (remaining <= 0)
        {
            awardExperience(ExperienceRules.KillAward(SpeciesWord(0xc3), Word(0x4c60), Word(0xac)), () =>
            {
                // The native Hrungnir kill trace records no default death notice.
                if (entity[1] != 74 || entity[0] != 0x10) messages.Add(PlayerAttackTextRecovery.Read(image, entity[0] == 9 ? (ushort)0x72 : (ushort)0x1d, entity[1]));
                removeKilled(index);
            });
            return messages.ToArray();
        }
        if (modified.Halved) messages.Add(PlayerAttackTextRecovery.Read(image, 0x1c, entity[1]));
        return messages.ToArray();
    }
}
