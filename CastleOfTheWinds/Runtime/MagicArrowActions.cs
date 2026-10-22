using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class MagicArrowActions
{
    // Native0808(kind0); projectile presentation and the cast's time charge belong to the caller.
    public static (ProjectileAnimation Animation, Action Apply) Prepare(RecoveredOpeningGame world, ItemStore items, NeImage image, MapPosition target,
        Action<byte> removeKilled, Action<ushort, Action> awardExperience, List<string> messages)
    {
        if ((uint)target.X >= world.Width || (uint)target.Y >= world.Height) throw new ArgumentOutOfRangeException(nameof(target));
        byte[] data = world.Player.Data, graphics = image.Data(image.Segments[20]), species = image.Data(image.Segments[18]);
        var origin = new MapPosition(data[0x4d1d], data[0x4d1c]);
        var point = SpellTargetRules.Clip(origin, target, p =>
        {
            int cell = 0xce2 + (p.Y * 64 + p.X) * 3; byte index = data[cell + 2];
            return (graphics[0x10e + data[cell] * 4] & 64) != 0 || index != 0 && ItemStore.Word(world.MapObjects[index], 0) != 0;
        });
        int offset = 0xce2 + (point.Y * 64 + point.X) * 3; byte objectIndex = data[offset + 2];
        ushort actor = objectIndex == 0 ? (ushort)0 : ItemStore.Word(world.MapObjects[objectIndex], 0);
        string arrow = OriginalTextRecovery.Read(image, 0x1fe);
        var animation = ProjectileAnimationRules.MagicArrow(origin, point, new((short)ItemStore.Word(data, 0x3d84), (short)ItemStore.Word(data, 0x4be8)));
        if (actor == 0)
        {
            string text = OriginalTextRecovery.Read(image, data[offset] == 16 ? (ushort)0x70 : data[offset] == 0 ? (ushort)0x25 : (ushort)0x26).Replace("%i", arrow, StringComparison.Ordinal);
            return (animation, () => { ItemStore.Put(data, 0x4eac, ItemStore.Word(data, 0x3d72)); messages.Add(text); });
        }
        byte[] entity = items.Record(actor);
        ushort level = ItemStore.Word(data, 0x96);
        if (entity[1] is not (6 or 7 or 51) &&
            (level is < 3 or > 5 || !EntitySpeciesSelectionRules.IsSelectableAtDepth(level, entity[1], image.Data(image.Segments[19]))))
            throw new NotSupportedException("This spell target is not selected by the recovered dungeon population tables.");
        bool alreadyAngry = (entity[10] & 128) != 0;
        uint random = ItemStore.Read32(data, 0x4eb2);
        bool hit = MagicArrowRules.Hits((ushort)MovementRules.GetDistance(point, origin), ref random);
        ushort SpeciesWord(int field) => ItemStore.Word(species, field + entity[1] * 18);
        bool immune = CreatureDamageRules.IsImmune(19, SpeciesWord(0xc7), SpeciesWord(0xc9));
        var damage = CreatureDamageRules.Modify(19, 6, SpeciesWord(0xc7), SpeciesWord(0xcb));
        short health = unchecked((short)(ItemStore.Word(entity, 2) - damage.Amount));
        if (hit && !immune && health <= 0)
        {
            EntityEffectCleanup.RequireSupported(data, items, actor);
            ushort floor = ItemStore.Word(world.MapObjects[objectIndex], 2), loot = ItemStore.Word(entity, 8);
            if (floor != 0 && loot != 0) items.RequireOrdinaryMerge(floor, loot);
        }
        return (animation, Apply);
        void Apply()
        {
            ItemStore.Put(data, 0x4eac, ItemStore.Word(data, 0x3d72));
            messages.Add(PlayerAttackTextRecovery.Read(image, hit ? (ushort)0x24 : (ushort)0xd7, entity[1], true).Replace("%i", arrow, StringComparison.Ordinal));
            ItemStore.Put32(data, 0x4eb2, random);
            if (!hit) return;
            MagicArrowRules.ReactToHit(entity, origin);
            if (!alreadyAngry) EntityHostilityActions.Alert(world, items, image, entity);
            if (immune) { messages.Add(PlayerAttackTextRecovery.Read(image, 0x47, entity[1])); return; }
            ItemStore.Put(entity, 2, unchecked((ushort)health));
            if (health <= 0)
            {
                awardExperience(ExperienceRules.KillAward(SpeciesWord(0xc3), ItemStore.Word(data, 0x4c60), ItemStore.Word(data, 0xac)), () =>
                {
                    messages.Add(PlayerAttackTextRecovery.Read(image, entity[0] == 9 ? (ushort)0x72 : (ushort)0x1d, entity[1])); removeKilled(objectIndex);
                });
            }
            else if (damage.Halved) messages.Add(PlayerAttackTextRecovery.Read(image, 0x1c, entity[1]));
        }
    }
}
