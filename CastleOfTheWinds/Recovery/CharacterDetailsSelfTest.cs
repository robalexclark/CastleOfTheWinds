using System.Text;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class CharacterDetailsSelfTest
{
    sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(1993,8,7,14,22,9,TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
    public static void Run(NeImage[] games)
    {
        NeImage image = games[0];
        var resource = image.Resources.Single(resource => resource.Type == "dialog" && resource.Name == "309");
        var dialog = image.Dialog(resource);
        var lifecycle = new OpeningGameSession(image,[45,45,45,45],timeProvider:new Clock());
        ItemStore.Put(lifecycle.Data,0x4918,2);
        _ = lifecycle.OpenCharacterDetails();
        byte[] original = lifecycle.Data.ToArray();
        var nested = lifecycle.OpenCharacterAttributes();
        Require(nested.CharacterDetails!.Descriptions is { Entries.Length:>0 } && lifecycle.Data.SequenceEqual(original), "Attributes view lost its parent or changed gameplay.");
        try { lifecycle.ResolveCharacterDetails("Premature"); throw new InvalidDataException("Parent bypassed its nested Attributes dialog."); } catch (NotSupportedException) { }
        Require(lifecycle.Snapshot().CharacterDetails!.Descriptions is not null && lifecycle.Data.SequenceEqual(original), "Rejected parent input lost the nested dialog.");
        _ = lifecycle.CloseCharacterAttributes();
        try { lifecycle.ResolveCharacterDetails("\u20ac"); throw new InvalidDataException("Unrepresentable native name was accepted."); } catch (ArgumentException) { }
        Require(lifecycle.Snapshot().CharacterDetails is not null && lifecycle.Data.SequenceEqual(original), "Invalid name changed the pending character dialog.");
        _ = lifecycle.ResolveCharacterDetails(null);
        ItemStore.Put(lifecycle.Data,0x32c,40); ItemStore.Put(lifecycle.Data,0x330,1);
        byte[] repeated = lifecycle.Data.ToArray();
        try { lifecycle.MovePlayerInput(40); throw new InvalidDataException("Unrecovered queued Wait repeat was admitted."); } catch (NotSupportedException error) when (error.Message.Contains("1058:0ff6",StringComparison.Ordinal)) { }
        Require(lifecycle.Data.SequenceEqual(repeated),"Queued Wait repeat refusal changed gameplay.");
        Require(dialog.Title == "Edit Character" && dialog.Controls.Count == 46 && dialog.Controls.Count(control => control.Id == 0x64) == 2,
            "Original Win16 dialog title, control count or duplicate labels changed.");
        foreach (int length in new[] { 0,4,13,resource.Length-100 })
        {
            try { image.Dialog(resource with { Length = length }); throw new InvalidDataException("Truncated dialog was accepted."); }
            catch (InvalidDataException error) when (error.Message.Contains("Truncated Win16",StringComparison.Ordinal)) { }
        }
        foreach (string? text in new string?[] { null,"","Hero","Café","A\0B",new string('X',100) })
        {
            var session = new OpeningGameSession(image,[45,45,45,45],timeProvider:new Clock());
            session.Data.Slice(0x40ae,80).Fill(0x51); Encoding.Latin1.GetBytes("Old\0").CopyTo(session.Data.Slice(0x40ae));
            byte[] before = session.Data.ToArray();
            var opened = session.OpenCharacterDetails();
            Require(opened.CharacterDetails is { Name:"Old", Attributes.Length:4, Fields.Length:11 } && session.Data.SequenceEqual(before),
                "Opening Character Details mutated gameplay or lost the original fields.");
            try { session.MovePlayerInput(40); throw new InvalidDataException("Movement bypassed the character modal."); } catch (NotSupportedException) { }
            try { session.EncodeApplicationSave(); throw new InvalidDataException("Save bypassed the character modal."); } catch (NotSupportedException) { }
            try { session.ResolveCharacterDetails("\u0100"); throw new InvalidDataException("Unrepresentable character name was accepted."); } catch (ArgumentException) { }
            Require(session.Data.SequenceEqual(before) && session.Snapshot().CharacterDetails is not null,"Rejected input changed the character dialog.");
            var finished = session.ResolveCharacterDetails(text);
            string expected = text is null ? "Old" : text.Split('\0')[0][..Math.Min(79,text.Split('\0')[0].Length)];
            Require(finished.CharacterDetails is null && session.Data.Slice(0x40ae,80).IndexOf((byte)0) == expected.Length &&
                Encoding.Latin1.GetString(session.Data.Slice(0x40ae,expected.Length)) == expected && finished.Clock == opened.Clock,
                "Character name OK/Cancel, limit or zero-time behavior changed.");
            if (text is null) Require(session.Data.SequenceEqual(before),"Cancel changed gameplay.");
            else Require(session.Data.Slice(0x40ae+expected.Length+1,79-expected.Length).SequenceEqual(before.AsSpan(0x40ae+expected.Length+1,79-expected.Length)),"Name edit cleared bytes beyond the native NUL.");
            var restored = OpeningGameSession.RestoreApplicationSave(image,session.EncodeApplicationSave(),timeProvider:new Clock());
            Require(restored.OpenCharacterDetails().CharacterDetails!.Name == expected,"Character name did not round-trip through an original-format save.");
        }
    }
    static void Require(bool condition,string message) { if (!condition) throw new InvalidDataException(message); }
}
