using Godot;
using CastleOfTheWinds.Runtime;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using File = System.IO.File;

public partial class Main
{
    sealed record PageNote(string Title, string Text);
    sealed record Sighting(string Place, bool Later, byte Species);
    sealed record Hazard(string Place, bool Later, TrapView Trap);
    sealed class JournalData
    {
        public string Save { get; set; }
        public List<PageNote> Story { get; init; } = [];
        public HashSet<string> Places { get; init; } = [];
        public Dictionary<string, Sighting> Monsters { get; init; } = [];
        public Dictionary<string, Hazard> Traps { get; init; } = [];
    }
    JournalData journal = new();
    string AreaName => $"{Chapter}   /   {Location}";

    void Remember(string title, string text)
    {
        var note = new PageNote(title, text);
        if (!journal.Story.Contains(note)) journal.Story.Add(note);
    }

    void Discover()
    {
        if (state.Story is { } page) Remember(page.Title ?? AreaName, page.Text);
        if (state.Ending is { Phase: "save" } ending) Remember("The next chapter", ending.Text);
        string area = AreaName;
        journal.Places.Add(area);
        foreach (var a in view.Actors)
            if (!journal.Monsters.ContainsKey(a.Name)) journal.Monsters.Add(a.Name, new(area, second != null, a.Species));
        for (int i = 0; i < view.Cells.Length; i++)
        {
            var cell = view.Cells[i];
            if (!cell.Explored) continue;
            if (cell.Trap is { } trap && !journal.Traps.ContainsKey(trap.Name))
                journal.Traps.Add(trap.Name, new($"{area}   ·   {i%view.Width}, {i/view.Width}", second != null, trap));
            string site = cell.Site == "Passage" ? "Gate" : cell.Site;
            site ??= cell.Id switch { 18 => "Stairs up", 19 => "Stairs down", _ => null };
            if (site != null) journal.Places.Add($"{area}    ·    {site}    ({i%view.Width}, {i/view.Width})");
        }
    }

    void SaveJourney(string path, byte[] bytes)
    {
        WriteSave(path, bytes);
        try
        {
            journal.Save = Convert.ToHexString(SHA256.HashData(bytes));
            WriteSave(path + ".journal.json", JsonSerializer.SerializeToUtf8Bytes(journal));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            error.Text = "Checkpoint saved. Could not save journal notes.";
            GD.PushWarning(e.Message);
        }
    }

    void RestoreNotes(string path, byte[] bytes)
    {
        if (path != Checkpoint && path != ProjectSettings.GlobalizePath("user://victory.sav")) return;
        var file = new FileInfo(path + ".journal.json");
        try
        {
            if (!file.Exists || file.Length > 1024 * 1024) return;
            var notes = JsonSerializer.Deserialize<JournalData>(File.ReadAllBytes(file.FullName));
            if (notes?.Save != Convert.ToHexString(SHA256.HashData(bytes)) ||
                notes.Story?.All(s => s is { Title: not null, Text: not null }) != true ||
                notes.Places?.All(p => p != null) != true || notes.Monsters?.Values.All(m => m != null) != true ||
                notes.Traps?.Values.All(t => t != null) != true) return;
            journal = notes;
            Discover();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            GD.PushWarning($"Could not read journal. {e.Message}");
        }
    }

    string NextStep()
    {
        if (Outdoors) return second != null ? "Explore the keep. Use M to review known routes."
            : state.Area == 0 ? "Follow the northern road out of the village." : "Explore the pass and look for a way down.";
        int down = Array.FindIndex(view.Cells, c => c.Explored && c.Id == 19);
        return down < 0 ? "Explore this floor. Use F near walls to search for hidden doors and traps."
            : $"Stairs down spotted at {down%view.Width}, {down/view.Width}. Stand there and right-click to descend.";
    }

    void Journal(int tab = 0)
    {
        if (state.Casting != null) { Message = "Finish or cancel casting before opening the journal."; return; }
        var list = Sheet("Journal", ClearOverlay);
        list.Name = "Journal";
        list.CustomMinimumSize = new(898, 0);
        Caption(list, $"{AreaName}    ·    {NextStep()}", 16, "9bdacf");
        var tabs = Line(list);
        string[] names = ["Story", "Places", $"Bestiary   {journal.Monsters.Count}", $"Traps   {journal.Traps.Count}"];
        for (int i = 0; i < names.Length; i++)
        {
            int index = i;
            var button = Link(tabs, names[i], () => Journal(index));
            if (i == tab) MarkSelected(button);
        }
        var body = Line(list);
        var rows = Scroll(body, 425);
        rows.GetParent<Control>().SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        if (tab == 0)
        {
            foreach (var note in journal.Story.AsEnumerable().Reverse())
            {
                Caption(rows, note.Title, 21, "ffda99");
                Caption(rows, note.Text + "\n", ReadingSize);
            }
            if (journal.Story.Count == 0) Caption(rows, "New story entries will appear here as you play.");
        }
        if (tab == 1)
            foreach (var place in journal.Places) Caption(rows, place, ReadingSize, place.Contains('·') ? "bfd8e3" : "ffda99");
        if (tab == 2)
        {
            var display = new VBoxContainer { CustomMinimumSize = new(415, 0) };
            body.AddChild(display);
            void ShowCreature(string name, Sighting entry)
            {
                ClearChildren(display);
                Caption(display, name, 22, "ffda99").HorizontalAlignment = HorizontalAlignment.Center;
                var frame = new Control { CustomMinimumSize = new(325, 325), SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
                display.AddChild(frame);
                Medallion(frame, false);
                PortraitView(frame, new(325, 325), false, MonsterMesh(Form(entry.Later, entry.Species)));
                frame.MouseDefaultCursorShape = Control.CursorShape.Drag;
                frame.AccessibilityDescription = "Drag to turn the model";
                Caption(display, $"First seen   ·   {entry.Place}", 16, "99dfd5").HorizontalAlignment = HorizontalAlignment.Center;
            }
            Button active = null;
            foreach (var (name, entry) in journal.Monsters.OrderBy(m => m.Key))
            {
                Button button = null;
                void Select()
                {
                    active?.RemoveThemeStyleboxOverride("normal");
                    active?.RemoveThemeColorOverride("font_color");
                    MarkSelected(active = button);
                    ShowCreature(name, entry);
                }
                button = Link(rows, name, Select);
                if (active == null) Select();
            }
            if (journal.Monsters.Count == 0) Caption(rows, "No creatures encountered yet.");
        }
        if (tab == 3)
        {
            foreach (var (name, entry) in journal.Traps)
            {
                var line = Line(rows);
                line.AddChild(new TextureRect { Texture = TrapIcon(entry.Trap, entry.Later) });
                Caption(line, $"{name}    ·    First seen in {entry.Place}", ReadingSize).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            }
            if (journal.Traps.Count == 0) Caption(rows, "No traps discovered yet. Press F to search nearby.");
        }
        var foot = Line(list);
        Link(foot, "M    Map", ShowMap);
        Link(foot, "Return", ClearOverlay);
    }
}
