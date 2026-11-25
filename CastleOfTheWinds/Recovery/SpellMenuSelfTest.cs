using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class SpellMenuSelfTest
{
    sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(1993,8,7,14,22,9,TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
    public static void Run(NeImage[] games)
    {
        var session = new OpeningGameSession(games[0],[45,45,45,45],timeProvider:new Clock());
        foreach (int index in new[]{0,1,10,31,32}) session.Data[0x63e+index*12] = 0;
        for (int slot=0;slot<10;slot++) ItemStore.Put(session.Data,0x81c+slot*2,ushort.MaxValue);
        ItemStore.Put(session.Data,0x81a,0);
        byte[] before = session.Data.ToArray();
        var opened = session.OpenSpellMenu();
        Require(session.Data.SequenceEqual(before) && opened.SpellMenu is { Slots.Length:10 },"Opening the spell menu changed gameplay.");
        Require(opened.SpellMenu!.Choices.Any(spell => spell.Index==31) && !opened.SpellMenu.Choices.Any(spell => spell.Index==32),"Shortcut list must scan32 original spells.");
        foreach (Action blocked in new Action[]{()=>session.MovePlayerInput(40),()=>session.EncodeApplicationSave(),()=>session.OpenCharacterDetails()})
        {
            try { blocked(); throw new InvalidDataException("Spell menu admitted another main-window command."); } catch(NotSupportedException) { }
        }
        foreach (var invalid in new[]{(Slot:-1,Spell:0),(Slot:10,Spell:0),(Slot:1,Spell:32)})
        {
            try { session.AssignSpellShortcut(invalid.Slot,invalid.Spell); throw new InvalidDataException("Invalid shortcut was admitted."); } catch(ArgumentException) { }
            Require(session.Data.SequenceEqual(before),"Invalid shortcut mutated gameplay.");
        }
        _ = session.AssignSpellShortcut(9,31);
        _ = session.AssignSpellShortcut(0,10);
        _ = session.AssignSpellShortcut(1,10);
        Require(ItemStore.Word(session.Data,0x81a)==0,"Assign must not rebuild the menu before Done.");
        var closed=session.CloseSpellMenu();
        Require(closed.SpellMenu is null && closed.SpellShortcuts is {Length:10} && closed.SpellShortcuts[9]==31 && ItemStore.Word(session.Data,0x81a)==10 && closed.Clock==opened.Clock,"Done lost gaps/duplicates or added time.");
        var restored = OpeningGameSession.RestoreApplicationSave(games[0],session.EncodeApplicationSave(),timeProvider:new Clock());
        Require(restored.Snapshot().SpellShortcuts!.SequenceEqual(closed.SpellShortcuts!),"Native save lost shortcut order.");
        _=session.OpenSpellMenu(); _=session.AssignSpellShortcut(9,null); _=session.CloseSpellMenu();
        Require(ItemStore.Word(session.Data,0x81a)==2,"Trailing empty slots were not trimmed.");
        _=session.OpenSpellMenu(); _=session.AssignSpellShortcut(0,null); _=session.AssignSpellShortcut(1,null); _=session.CloseSpellMenu();
        Require(ItemStore.Word(session.Data,0x81a)==0,"Empty spell menu retained entries.");
        ItemStore.Put(session.Data,0x32c,40); ItemStore.Put(session.Data,0x330,1);
        _=session.OpenSpellMenu();_=session.AssignSpellShortcut(9,31);
        byte[] pending=session.Data.ToArray();
        try { session.CloseSpellMenu(); throw new InvalidDataException("Unrecovered queued repeat was admitted."); } catch(NotSupportedException) { }
        Require(session.Data.SequenceEqual(pending) && session.Snapshot().SpellMenu is not null,"Failed Done lost pending assignments or changed gameplay.");
        Console.WriteLine("PASS original spell-menu slot writes, choices, modal refusal, duplicate/hole ordering and save persistence.");
    }
    static void Require(bool value,string message) { if(!value) throw new InvalidDataException(message); }
}
