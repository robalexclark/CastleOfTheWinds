using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class EntityMeleeActions
{
    // Native1090:224c bounds its switch to indices5..35; every in-range default arm returns with no effect.
    static bool IsRecoveredSpecial(byte kind) => kind >> 1 < 37;
    static bool IsNativeNoEffectSpecial(byte kind) => kind >> 1 is 10 or 11 or 12 or (>= 15 and <= 19);

    internal static void RequireSupported(byte[] data, byte[] entity, NeImage image)
    {
        short[] mapping = CombatDataRecovery.ReadResistanceMapping(image);
        short[] resistances = Enumerable.Range(0, 11).Select(i => unchecked((short)ItemStore.Word(data, 0x4918 + i * 2))).ToArray();
        int entries = entity[18];
        if (entries == 0 || entity.Length < 34 + entries * 4) throw new InvalidDataException("Creature has no complete attack descriptors.");
        for (int i = 0; i < entries; i++)
        {
            if (!EntityAttackTextRecovery.IsNarrated(entity[35 + i * 4])) throw new NotSupportedException("This creature attack needs additional message recovery."); // recovery-guard: e1-melee
            var classification = AttackClassificationRules.Classify(entity[34 + i * 4], entity[35 + i * 4], mapping, resistances);
            if (classification.Route == AttackDamageRoute.Special && !IsRecoveredSpecial(entity[35 + i * 4]))
                throw new NotSupportedException("This creature requires special attack or immunity integration."); // recovery-guard: e1-melee
        }
    }
    // shortcut: status refresh and screen/audio presentation remain shims; Ghidra and native fixtures cover all36 attack indices.
    // Native1090:2044 executes one four-byte attack descriptor against the player on behalf of the record: byte1>>1
    // is the effect index, byte2 the hit byte, byte3 the damage byte (high nibble) and hit count (low nibble). The
    // adjacent action1090:1fd8 rotates the record's own descriptor table and calls it once per action; the Manticore
    // and Glob prefixes call it directly with a stack-built descriptor. Screen and sound boundaries are not modeled;
    // `charge` is the native first argument, adding the scaled delay and the0x4d28 ten-point spend after the hits.
    // Native1090:1e62 uses template0x1b for its single-miss text;1090:2044 uses the descriptor-specific template.
    public static void Execute(byte[] data, ItemStore items, byte[] entity, NeImage image, List<string> messages,
        ReadOnlySpan<byte> descriptor, bool charge, bool genericMissText = false, Action? headingChanged = null)
    {
        if (descriptor.Length != 4) throw new ArgumentException("Expected a complete four-byte attack descriptor.", nameof(descriptor));
        byte flags = descriptor[0], kind = descriptor[1], hitByte = descriptor[2], damageByte = descriptor[3];
        byte[] code = image.Data(image.Segments[18]); short[] mapping = CombatDataRecovery.ReadResistanceMapping(image);
        short[] resistances = Enumerable.Range(0, 11).Select(i => unchecked((short)ItemStore.Word(data, 0x4918 + i * 2))).ToArray();
        if (!EntityAttackTextRecovery.IsNarrated(kind)) throw new NotSupportedException("This creature attack needs additional message recovery."); // recovery-guard: e1-melee
        var classification = AttackClassificationRules.Classify(flags, kind, mapping, resistances);
        if (classification.Route == AttackDamageRoute.Special && !IsRecoveredSpecial(kind)) throw new NotSupportedException("This creature requires special attack or immunity integration."); // recovery-guard: e1-melee
        int repeats = damageByte & 15;
        ItemStore.Put(data, 0x330, 0);
        // Native1090:2764: a zero style sends1048:0f08 once per round instead of one summary per action.
        bool perRound = !AttackClassificationRules.UsesOrdinaryDamage(unchecked((ushort)(kind >> 1)));
        int hits = 0; ushort warning = 0;
        void Narrative(int hitCount, int rounds)
        {
            string text = EntityAttackTextRecovery.Read(image, entity[1], kind, hitCount, rounds);
            if (text.Length != 0) messages.Add(text);
            string? extra = EntityAttackTextRecovery.ReadExtra(image, kind);
            if (extra != null) messages.Add(extra);
        }
        void ChangeMana(short delta, ushort effectFlags)
        {
            ItemStore.Put(data, 0x4d00, unchecked((ushort)(ItemStore.Word(data, 0x4d00) + delta)));
            if ((effectFlags & 1) != 0) ItemStore.Put(data, 0x4d02, unchecked((ushort)(ItemStore.Word(data, 0x4d02) + delta)));
            messages.Add(OriginalTextRecovery.Read(image, delta < 1 ? (ushort)0x28f : (ushort)0x3c7) + " " + OriginalTextRecovery.Read(image, 0x1ad));
        }
        void ChangeHealth(short delta, ushort effectFlags)
        {
            ItemStore.Put(data, 0x4cfc, unchecked((ushort)(ItemStore.Word(data, 0x4cfc) + delta)));
            if ((effectFlags & 1) != 0) ItemStore.Put(data, 0x4cfe, unchecked((ushort)(ItemStore.Word(data, 0x4cfe) + delta)));
            if ((effectFlags & 4) != 0) ItemStore.Put(data, 0x4d2a, unchecked((ushort)(ItemStore.Word(data, 0x4d2a) + delta)));
        }
        for (int repeat = 0; repeat < repeats; repeat++)
        {
            var hit = CombatRules.CheckHit(hitByte, unchecked((short)ItemStore.Word(code, 0xbd + entity[1] * 18)), unchecked((sbyte)data[0x4d28]),
                unchecked((short)ItemStore.Word(data, 0x4d0e)), ItemStore.Word(data, 0x4c60), ItemStore.Word(data, 0xa4), ItemStore.Read32(data, 0x4eb2));
            ItemStore.Put32(data, 0x4eb2, hit.RandomState);
            if (hit.Hit)
            {
                hits++;
                if (perRound) Narrative(1, 1);
                if (classification.Route == AttackDamageRoute.TimedSlow)
                {
                    // Native1090:224c case0/1/2: one slow-list record per hit, parameter index-4, duration from
                    // the die size; a vulnerable target still takes no direct damage here.
                    TimedDamageQueue.Insert(data, items, TimedDamageQueue.SlowPointer, new TimedEffect(
                        unchecked((ushort)(damageByte >> 4)), TimedDamageQueue.Damage32,
                        unchecked((ushort)((kind >> 1) - 4)), 0, 0));
                    warning = 0;
                }
                else if (classification.Route == AttackDamageRoute.Special && kind >> 1 == 27)
                {
                    TimedDamageQueue.Insert(data, items, TimedDamageQueue.FastPointer, new TimedEffect(
                        ItemStore.Word(entity, 2), TimedDamageQueue.Damage32, 1, 0, 0));
                }
                else if (classification.Route == AttackDamageRoute.Ordinary ||
                         classification.Route == AttackDamageRoute.Special && kind >> 1 is 23 or 24 or 26)
                {
                    warning = classification.Resistance is < 0 ? (ushort)0x316 : classification.Resistance is > 0 ? (ushort)0x159 : (ushort)0;
                    ushort amount;
                    if (classification.Route == AttackDamageRoute.Ordinary)
                    {
                        var damage = CombatRules.RollOrdinaryDamage((byte)(flags >> 1), (byte)(damageByte >> 4), classification.Resistance.HasValue,
                            classification.Resistance ?? 0, ItemStore.Read32(data, 0x4eb2));
                        ItemStore.Put32(data, 0x4eb2, damage.RandomState); amount = damage.Amount;
                    }
                    else
                    {
                        amount = ItemStore.Word(entity, 2);
                        if (classification.Resistance is short resistance && resistance != 0)
                            amount = resistance > 0 ? unchecked((ushort)((short)amount >> (resistance & 31)))
                                : unchecked((ushort)(amount << (-resistance & 31)));
                    }
                    var health = CombatRules.ApplyHealthDamage(unchecked((short)ItemStore.Word(data, 0x4cfc)), unchecked((short)amount));
                    ItemStore.Put(data, 0x4cfc, unchecked((ushort)health.Remaining));
                    if (health.DeathRequested)
                    {
                        string reason = DeathTextRecovery.ReadCreatureReason(image, entity[1]);
                        byte[] reasonBytes = System.Text.Encoding.Latin1.GetBytes(reason + "\0");
                        if (reasonBytes.Length > 80) throw new InvalidDataException("Creature death reason exceeds the native buffer.");
                        data[0x4eb6] = 4; reasonBytes.CopyTo(data, 0x4d8e);
                    }
                }
                else if (classification.Route == AttackDamageRoute.Special && kind >> 1 == 8)
                {
                    uint product = unchecked(ItemStore.Read32(data, 0x4d0a) * (uint)(damageByte >> 4));
                    int drain = unchecked((int)product) / 100;
                    if (classification.Resistance is short resistance && resistance != 0)
                    {
                        warning = resistance > 0 ? (ushort)0x159 : (ushort)0x316;
                        int shifts = resistance > 0 ? unchecked((byte)resistance) : unchecked((byte)-resistance);
                        for (int shift = 0; shift < shifts; shift++) drain = resistance > 0 ? drain >> 1 : unchecked(drain << 1);
                    }
                    foreach (ushort level in ExperienceRules.DrainLifeExperience(data, drain))
                        messages.Add(ProgressionTextRecovery.ReadLifeDrainLevelLoss(image, level));
                }
                else if (classification.Route == AttackDamageRoute.Special && kind >> 1 == 9)
                {
                    int dice = flags >> 1, amount = dice;
                    for (int die = 0; die < dice; die++)
                    {
                        var roll = OriginalRandomRules.Next(ItemStore.Read32(data, 0x4eb2), 3);
                        ItemStore.Put32(data, 0x4eb2, roll.State); amount += roll.Value;
                    }
                    short scaled = unchecked((short)amount);
                    if (classification.Resistance is short resistance && resistance != 0)
                    {
                        warning = resistance > 0 ? (ushort)0x159 : (ushort)0x316;
                        int shifts = resistance > 0 ? resistance & 31 : -resistance & 31;
                        scaled = resistance > 0 ? unchecked((short)(scaled >> shifts)) : unchecked((short)(scaled << shifts));
                    }
                    short delta = unchecked((short)-scaled);
                    ushort effectFlags = unchecked((ushort)(hitByte & 15));
                    ushort effect = unchecked((ushort)(4 + (damageByte >> 4)));
                    switch (effect)
                    {
                        case 4: case 5: case 6: case 7:
                            messages.AddRange(PlayerAttributeEffects.Apply(data, image, effect - 4, delta, effectFlags, items));
                            break;
                        case 10:
                            ChangeHealth(delta, effectFlags);
                            break;
                        case 11:
                            ItemStore.Put(data, 0x4d04, unchecked((ushort)(ItemStore.Word(data, 0x4d04) + delta)));
                            break;
                        case 12:
                            ChangeMana(delta, effectFlags);
                            break;
                    }
                }
                else if (classification.Route == AttackDamageRoute.Special && kind >> 1 == 14)
                {
                    int dice = flags >> 1, amount = dice;
                    for (int die = 0; die < dice; die++)
                    {
                        var roll = OriginalRandomRules.Next(ItemStore.Read32(data, 0x4eb2), (ushort)(damageByte >> 4));
                        ItemStore.Put32(data, 0x4eb2, roll.State); amount += roll.Value;
                    }
                    short scaled = unchecked((short)amount);
                    if (classification.Resistance is short resistance && resistance != 0)
                    {
                        warning = resistance > 0 ? (ushort)0x159 : (ushort)0x316;
                        int shifts = resistance > 0 ? resistance & 31 : -resistance & 31;
                        scaled = resistance > 0 ? unchecked((short)(scaled >> shifts)) : unchecked((short)(scaled << shifts));
                    }
                    ChangeMana(unchecked((short)-scaled), 0);
                }
                else if (classification.Route == AttackDamageRoute.Special && kind >> 1 == 35)
                {
                    int dice = flags >> 1, amount = dice;
                    for (int die = 0; die < dice; die++)
                    {
                        var roll = OriginalRandomRules.Next(ItemStore.Read32(data, 0x4eb2), (ushort)(damageByte >> 4));
                        ItemStore.Put32(data, 0x4eb2, roll.State); amount += roll.Value;
                    }
                    short scaled = unchecked((short)amount);
                    if (classification.Resistance is short resistance && resistance != 0)
                    {
                        warning = resistance > 0 ? (ushort)0x159 : (ushort)0x316;
                        int shifts = resistance > 0 ? resistance & 31 : -resistance & 31;
                        scaled = resistance > 0 ? unchecked((short)(scaled >> shifts)) : unchecked((short)(scaled << shifts));
                    }
                    ChangeHealth(unchecked((short)-scaled), unchecked((ushort)(hitByte & 15)));
                }
                else if (classification.Route == AttackDamageRoute.Special && kind >> 1 == 33)
                {
                    ItemStore.Put(data, 0x32c, 0x39); ItemStore.Put(data, 0x32e, 600);
                }
                else if (classification.Route == AttackDamageRoute.Special && IsNativeNoEffectSpecial(kind))
                {
                    // Native1090:224c jumps to its epilogue for these indices without changing effect state.
                }
                else warning = classification.Message ?? 0;
            }
            else if (perRound) messages.Add(EntityAttackTextRecovery.Read(image, entity[1], kind, 0, 1));
            if (data[0x4eb6] == 4) break;
        }
        if (!perRound)
        {
            if (repeats > 1 || hits != 0) Narrative(hits, repeats);
            else if (repeats == 1) messages.Add(genericMissText
                ? PlayerAttackTextRecovery.Read(image, 0x1b, entity[1])
                : EntityAttackTextRecovery.Read(image, entity[1], kind, 0, 1));
        }
        if (warning != 0) messages.Add(OriginalTextRecovery.Read(image, warning));
        if (charge)
        {
            ItemStore.Put32(entity, 14, unchecked(ItemStore.Read32(entity, 14) + ActionCostRules.ScaleEntity(50, entity[7], entity[6])));
        }
        //2044 spends before its heading tail;1e62 spends after its invalidation.
        if (charge && !genericMissText) data[0x4d28] = unchecked((byte)(data[0x4d28] - 10));
        byte previousHeading = entity[21];
        int dx = Math.Clamp(data[0x4d1d] - entity[23] + 3, 0, 6), dy = Math.Clamp(data[0x4d1c] - entity[22] + 3, 0, 6);
        entity[21] = code[0x627 + dy * 7 + dx];
        if (entity[21] != previousHeading) headingChanged?.Invoke(); //1090:21a3 or1fc2, with their distinct spend order.
        if (charge && genericMissText) data[0x4d28] = unchecked((byte)(data[0x4d28] - 10));
    }
    public static void Run(byte[] data, ItemStore items, byte[] entity, NeImage image, List<string> messages, Action? headingChanged = null)
    {
        RequireSupported(data, entity, image);
        int entries = entity[18];
        int actions = entity[20];
        var descriptor = new byte[4];
        for (int action = 0; action < actions; action++)
        {
            entity[19]++; if (entity[19] == entries) entity[19] = 0;
            int offset = 34 + entity[19] * 4;
            entity.AsSpan(offset, 4).CopyTo(descriptor);
            Execute(data, items, entity, image, messages, descriptor, action == actions - 1, headingChanged: headingChanged);
        }
    }

    public static void RunSpecial(byte[] data, ItemStore items, byte[] entity, NeImage image, List<string> messages, Action? beforeRangedAnimation = null, Action? headingChanged = null)
    {
        RequireSupported(data, entity, image);
        for (int i = 0; i < entity[18]; i++)
        {
            int offset = 34 + i * 4;
            if ((entity[offset + 1] & 1) != 0)
            {
                ItemStore.Put(data, 0x330, 0); //1090:1e62 clears repeat before entering animation.
                if ((entity[offset + 3] & 15) != 0) beforeRangedAnimation?.Invoke(); //1090:1ed3, once before first hit.
                Execute(data, items, entity, image, messages, entity.AsSpan(offset, 4), true, genericMissText: true, headingChanged: headingChanged);
                return;
            }
        }
        throw new NotSupportedException("This creature has no recovered special attack descriptor."); // recovery-guard: e1-melee
    }
}
