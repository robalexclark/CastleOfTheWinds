using CastleOfTheWinds.Runtime;
using Godot;
using System;
using System.Linq;

public partial class Main
{
    static string School(int id) => id switch
    {
        0 or 12 or 14 or 27 or 30 => "Healing",
        1 or 2 or 6 or 8 or 9 or 10 => "Detection",
        4 or 11 or 25 or 26 or 34 => "Movement",
        5 or >= 18 and <= 22 => "Defence",
        3 or 7 or 13 or 15 or 16 or 23 or 24 or 28 or 29 => "Attack",
        _ => "Utility"
    };

    static string Lesson(int id) => id switch
    {
        0 or 14 or 27 or 30 => "Restore your health.",
        1 => "Reveal nearby objects.",
        2 => "Choose an area to illuminate.",
        3 => "Fire a magical projectile at a target.",
        4 => "Blink a short distance to a random destination.",
        5 => "Temporarily improve your protection in combat.",
        6 => "Choose an area to reveal on the map.",
        7 or 15 or 16 => "Send an elemental bolt towards a target.",
        8 => "Sense nearby monsters.",
        9 => "Reveal hidden traps.",
        10 => "Choose an item to uncover its properties.",
        11 => "Float above ground hazards for a time.",
        12 => "Purge poison from your body.",
        13 or 28 or 29 => "Strike a target and its eight neighbours. The blast can hurt you.",
        17 => "Choose an item to lift its curse.",
        >= 18 and <= 22 => "Temporarily strengthen this resistance.",
        23 => "Try to put a creature to sleep.",
        24 => "Try to slow a creature.",
        25 => "Teleport across the level.",
        26 => "Invoke a rune to travel back.",
        31 => "Transform a creature into another kind.",
        32 => "Create traps nearby.",
        33 => "Speed up a targeted creature.",
        34 => "Send a creature away by teleportation.",
        35 => "Make a copy of a creature.",
        _ => ""
    };

    static string Cost(SpellView spell) => spell.ManaCost < 0 ? "Unavailable" : $"{spell.ManaCost} MP";

    string SpellHint(SpellView s)
    {
        string reason = s.ManaCost < 0 || !s.CanCast ? "Unavailable in the current game state."
            : s.ManaCost > state.Mana ? $"You need {s.ManaCost - state.Mana} more mana." : "";
        return $"{School(s.Index)}   ·   {Cost(s)}\n{Lesson(s.Index)}\n{reason}".Trim();
    }

    int Shortcut(int slot)
    {
        int index = slot < state.SpellShortcuts.Length ? state.SpellShortcuts[slot] : -1;
        return second == null ? index : (int)prefs.GetValue("slots", slot.ToString(), index);
    }

    void AssignSpell(int slot, int? index)
    {
        if (second != null)
        {
            prefs.SetValue("slots", slot.ToString(), index ?? -1);
            prefs.Save(PrefsFile);
            return;
        }
        game.OpenSpellMenu();
        try { game.AssignSpellShortcut(slot, index); }
        finally { state = game.CloseSpellMenu(); }
    }

    void Spellbook(Vector2 origin, Vector2I? cell)
    {
        var list = Sheet("Spellbook", ClearOverlay);
        list.Name = "Spellbook";
        list.CustomMinimumSize = new(880, 0);
        Caption(list, $"{state.Mana} / {state.MaximumMana} mana     ·     {state.Spells.Length} learned     ·     Select a spell to cast", 16, "91d4c1");
        var filters = Line(list);
        var query = new LineEdit { PlaceholderText = "Find a spell", ClearButtonEnabled = true, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        filters.AddChild(query);
        var school = new OptionButton { CustomMinimumSize = new(215, 40) };
        school.AddItem("All schools");
        foreach (var name in state.Spells.Select(s => School(s.Index)).Distinct().Order()) school.AddItem(name);
        filters.AddChild(school);
        var ready = new CheckButton { Text = "Ready only" };
        filters.AddChild(ready);
        var pages = Scroll(list, 434);
        var message = Caption(list, "Use Slot to add a spell to your right-click menu.", 15, "98d6d3");
        var foot = Line(list);
        Link(foot, "Quick slots", () => { ClearOverlay(); OpenActions(origin, cell); });
        Link(foot, "Return", ClearOverlay);

        void Assign(SpellView spell)
        {
            var slots = Sheet($"Assign   ·   {spell.Name}", () => Spellbook(origin, cell));
            var grid = new GridContainer { Columns = 2 };
            slots.AddChild(grid);
            for (int i = 0; i < 10; i++)
            {
                int position = i;
                var old = state.Spells.FirstOrDefault(s => s.Index == Shortcut(position));
                Link(grid, $"{i + 1}   {old?.Name ?? "Empty"}", () =>
                {
                    AssignSpell(position, spell.Index);
                    ClearOverlay();
                    OpenActions(origin, cell);
                }, old == null ? null : SpellIcon(old.Index)).CustomMinimumSize = new(277, 52);
            }
            Link(slots, "Back", () => Spellbook(origin, cell));
        }

        void Filter()
        {
            ClearChildren(pages);
            foreach (var spell in state.Spells)
            {
                if (!spell.Name.Contains(query.Text.Trim(), StringComparison.OrdinalIgnoreCase) ||
                    school.Selected > 0 && School(spell.Index) != school.Text || ready.ButtonPressed && !ReadyToCast(spell)) continue;
                var line = Line(pages);
                line.AddThemeConstantOverride("separation", 12);
                var cast = Link(line, $"{spell.Name}    ·    {Cost(spell)}", () => { ClearOverlay(); Cast(spell.Index, cell); }, SpellIcon(spell.Index));
                cast.CustomMinimumSize = new(286, 58);
                cast.Disabled = !ReadyToCast(spell);
                cast.AccessibilityDescription = SpellHint(spell);
                var desc = Caption(line, Lesson(spell.Index), 15, "cedeeb");
                desc.CustomMinimumSize = new(340, 56);
                desc.VerticalAlignment = VerticalAlignment.Center;
                desc.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                desc.MouseFilter = Control.MouseFilterEnum.Pass;
                desc.AccessibilityDescription = cast.AccessibilityDescription;
                int slot = Array.FindIndex(Enumerable.Range(0, 10).Select(Shortcut).ToArray(), id => id == spell.Index);
                var set = Link(line, slot < 0 ? "Slot  +" : $"Slot  {slot + 1}", () => Assign(spell));
                set.CustomMinimumSize = new(92, 46);
                set.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
                set.Disabled = spell.ManaCost < 0 || game != null && spell.Index >= 32;
                if (set.Disabled) set.AccessibilityDescription = "The current act cannot assign this spell.";
                void Explain() => message.Text = !spell.CanCast || spell.ManaCost < 0
                    ? $"{spell.Name} is unavailable in the current game state."
                    : !ReadyToCast(spell) ? $"You need {spell.ManaCost - state.Mana} more mana."
                    : $"{School(spell.Index)}   ·   {spell.Name}   ·   {Cost(spell)}";
                cast.MouseEntered += Explain;
                cast.FocusEntered += Explain;
                desc.MouseEntered += Explain;
            }
            if (pages.GetChildCount() == 0) Caption(pages, "No learned spells match these filters.");
        }
        query.TextChanged += _ => Filter();
        ready.Toggled += _ => Filter();
        school.ItemSelected += _ => Filter();
        Filter();
    }
}
