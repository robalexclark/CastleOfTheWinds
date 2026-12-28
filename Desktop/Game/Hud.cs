using CastleOfTheWinds.Runtime;
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class Main
{
    readonly Label level = new(), health = new(), mana = new(), experience = new(), nextLevel = new();
    readonly ProgressBar healthBar = Meter("HealthBar", "dc6252"), manaBar = Meter("ManaBar", "60a9e9"),
        experienceBar = Meter("ExperienceBar", "65ceba");
    readonly HBoxContainer toolbar = new(), effects = new(), nearby = new();
    readonly Label log = new();
    readonly Queue<string> history = new();
    readonly RichTextLabel transcript = new() { ScrollFollowing = true, SelectionEnabled = true };
    MeshInstance3D likeness;
    readonly Button portrait = new() { AccessibilityDescription = "Character and attributes   [C]", FocusMode = Control.FocusModeEnum.None };

    static ProgressBar Meter(string name, string tone)
    {
        var bar = new ProgressBar { Name = name, ShowPercentage = false, Step = 0, MaxValue = 1 };
        bar.AddThemeStyleboxOverride("background", new StyleBoxFlat { BgColor = Ink("263749") });
        bar.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = Ink(tone) });
        return bar;
    }

    static StyleBoxFlat Trim(string color = "091521f2", string edge = "997a4c")
    {
        var trim = new StyleBoxFlat { BgColor = Ink(color), BorderColor = Ink(edge), ShadowSize = 4, ShadowColor = Ink("02080e66") };
        trim.SetBorderWidthAll(1);
        trim.SetCornerRadiusAll(5);
        return trim;
    }

    Panel Plaque(float x, float y, float width, float height)
    {
        var panel = new Panel { Position = new(x, y), Size = new(width, height) };
        panel.AddThemeStyleboxOverride("panel", Trim());
        hud.AddChild(panel);
        return panel;
    }

    static void Place(Control parent, Control child, int x, int y, int width, int height)
    {
        child.Position = new(x, y);
        child.Size = new(width, height);
        parent.AddChild(child);
    }

    // Keep hints on the canvas. Dismissing embedded tooltip windows on click can
    // disconnect the root's focus and tree signals twice in Godot 4.6.1 exports.
    readonly Label hintBox = new()
    {
        Name = "HoverHint", MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false,
        AutowrapMode = TextServer.AutowrapMode.WordSmart, MaxLinesVisible = 8,
        TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis
    };
    Control hintOwner;
    double hintDelay;

    void UpdateHint(double delta)
    {
        var hovered = Input.GetMouseButtonMask() == 0 ? GetViewport().GuiGetHoveredControl() : null;
        if (hovered != hintOwner)
        {
            hintOwner = hovered;
            hintDelay = .45;
            hintBox.Hide();
        }
        if (hovered == null || hintDelay <= 0 || (hintDelay -= delta) > 0) return;
        string text = hovered.AccessibilityDescription;
        if (string.IsNullOrWhiteSpace(text)) return;
        hintBox.Text = text;
        var font = hintBox.GetThemeFont("font");
        float width = font.GetMultilineStringSize(text, fontSize: 15).X;
        hintBox.Size = new(Math.Min(width + 28, 390), 0);
        hintBox.Show();
        // Wrapping recalculates the minimum height only after setting the width.
        hintBox.Size = new(hintBox.Size.X, 0);
        var at = hud.GetViewport().GetMousePosition() + new Vector2(16, 22);
        var edge = overlay.Size - hintBox.Size - new Vector2(8, 8);
        if (at.Y > edge.Y) at.Y -= hintBox.Size.Y + 39;
        hintBox.Position = at.Clamp(new Vector2(8, 8), edge);
    }

    void BuildHud()
    {
        BuildMap();
        var card = Plaque(18, 18, 380, 125);
        portrait.AddThemeStyleboxOverride("normal", Trim("163448", "856c46"));
        portrait.AddThemeStyleboxOverride("hover", Trim("23465a", Gold));
        portrait.Pressed += () => Guard(Character);
        Place(card, portrait, 10, 10, 89, 105);
        void Stat(Label label, int x, int y, int width, string color, int font = 14)
        {
            label.AddThemeFontSizeOverride("font_size", font);
            label.Modulate = Ink(color);
            Place(card, label, x, y, width, 20);
        }
        Stat(level, 112, 7, 252, "f0c68b", 16);
        Stat(health, 112, 31, 130, "ffb3a1");
        Stat(mana, 112, 58, 130, "9ed5ff");
        Stat(experience, 112, 85, 120, "92e6d6");
        Stat(nextLevel, 230, 85, 135, "dbdfdf", 13);
        nextLevel.HorizontalAlignment = HorizontalAlignment.Right;
        Place(card, healthBar, 112, 51, 253, 6);
        Place(card, manaBar, 112, 78, 253, 6);
        Place(card, experienceBar, 112, 106, 253, 6);
        PlaceHud(effects, 19, 149, 360, 34);
        PlaceHud(nearby, 18, 600, 860, 52);
        var dock = Plaque(18, 720, 1244, 62);
        toolbar.AddThemeConstantOverride("separation", 6);
        Place(dock, toolbar, 9, 8, 1226, 46);
        var latest = Plaque(18, 659, 603, 54);
        var toggle = new Button { Text = "Log  [L]", FocusMode = Control.FocusModeEnum.None, AccessibilityDescription = "Expand or collapse the event log" };
        toggle.Pressed += ToggleLog;
        Place(latest, toggle, 7, 7, 80, 40);
        log.MouseFilter = Control.MouseFilterEnum.Pass;
        log.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        log.VerticalAlignment = VerticalAlignment.Center;
        log.AddThemeFontSizeOverride("font_size", 14);
        log.MaxLinesVisible = 2;
        Place(latest, log, 98, 3, 496, 48);
        var archive = Plaque(18, 338, 603, 258);
        Place(archive, new Label { Text = "EVENT LOG", Modulate = Ink("edc184") }, 13, 7, 180, 25);
        Place(archive, transcript, 13, 40, 577, 206);
        archive.Hide();
    }

    void PlaceHud(Control control, int x, int y, int w, int h)
    {
        control.Position = new(x, y);
        control.Size = new(w, h);
        control.MouseFilter = Control.MouseFilterEnum.Ignore;
        hud.AddChild(control);
    }

    string Message
    {
        get => log.Text;
        set
        {
            log.Text = value;
            log.AccessibilityDescription = value;
            log.Visible = !string.IsNullOrWhiteSpace(value);
            log.GetParent<Panel>().Size = new(log.Visible ? 603 : 94, 54);
            if (!log.Visible) return;
            if (history.Count == 100) history.Dequeue();
            history.Enqueue(value);
            if (transcript.IsVisibleInTree()) SetLog(true);
        }
    }

    void ToggleLog() => SetLog(!transcript.IsVisibleInTree());
    void SetLog(bool open)
    {
        transcript.GetParent<Panel>().Visible = open;
        if (open) transcript.Text = history.Count == 0 ? "No events yet." : string.Join("\n\n", history);
    }

    void UpdateStatus()
    {
        RefreshMap();
        level.Text = $"LEVEL {state.Level}      ·      {state.Wallet} coins";
        health.Text = $"Health   {state.Health} / {state.MaximumHealth}";
        mana.Text = $"Mana   {state.Mana} / {state.MaximumMana}";
        healthBar.Value = state.Health / Math.Max(1d, state.MaximumHealth);
        manaBar.Value = state.Mana / Math.Max(1d, state.MaximumMana);
        var xp = view.Experience;
        experience.Text = $"XP  {xp.Total:N0}";
        experienceBar.Value = xp.Fraction;
        nextLevel.Text = xp.Next is uint target
            ? $"{Math.Max(0, (long)target - xp.Total):N0} to Lv {view.State.Level + 1}" : "Max level";
        if (likeness == null) likeness = PortraitView(portrait, new(89, 105), true);
        else if (likeness.Mesh != champion)
        {
            likeness.Mesh = champion;
            ((SubViewport)likeness.GetViewport()).RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
        }
    }

    void RefreshActions()
    {
        foreach (var row in new[] { toolbar, effects, nearby })
            foreach (var child in row.GetChildren()) { row.RemoveChild(child); child.QueueFree(); }
        void Badge(bool active, string name, Texture2D icon)
        {
            if (!active) return;
            var badge = new Button { Icon = icon, AccessibilityDescription = name, AccessibilityName = name, FocusMode = Control.FocusModeEnum.None };
            badge.AddThemeStyleboxOverride("normal", Trim());
            effects.AddChild(badge);
        }
        var flags = view.Effects;
        Badge(flags.Poisoned, "Poisoned", Glyph("a4dc68", "M9 22V18A11 10 0 1 1 23 18V27H9Z M9 12h4v4H9Z M19 12h4v4h-4Z M14 23v4M18 23v4"));
        Badge(flags.Shielded, "Shield", SpellIcon(5));
        Badge(flags.Levitating, "Levitation", SpellIcon(11));
        Badge(flags.Invisible, "Invisibility", Glyph(Violet, Eye));
        Badge(flags.TrueSight, "True sight", Glyph(Gold, Eye));
        Badge(flags.DetectMonsters, "Detect monsters", Glyph(Flame, Eye));

        Button Tool(string text, Action action, Texture2D icon, string hint, int width = 0)
        {
            var b = Link(toolbar, text, action, icon);
            b.AccessibilityDescription = hint;
            b.AddThemeFontSizeOverride("font_size", 15);
            b.AddThemeStyleboxOverride("normal", Trim("142738", "394f5c"));
            b.AddThemeStyleboxOverride("hover", Trim("264255", Gold));
            b.AddThemeStyleboxOverride("pressed", Trim("17212c", "e6b35e"));
            if (width > 0)
            {
                b.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
                b.CustomMinimumSize = new(width, 46);
            }
            b.Alignment = HorizontalAlignment.Center;
            return b;
        }
        var weapon = Worn(2);
        Tool("Gear", () => OpenActions(new(40, 240), null, Page.Gear),
            weapon == null ? Glyph(Gold, Blade) : GearIcon(weapon.Handle), weapon?.Name ?? "Unarmed", 102);
        for (ushort i = 0; i < view.Belt.Length; i++)
        {
            ushort slot = i;
            var item = view.Belt[i];
            var use = state.UseMenu?.FirstOrDefault(u => u.Handle == item?.Handle);
            var belt = Tool($"{i+1}", () => { if (use is { Enabled: true }) UseCarried(use); else BeltSlot(slot); },
                item == null ? GearIcon(new ItemKind(15, 0)) : GearIcon(item.Handle),
                $"Belt {i+1}   ·   {item?.Name ?? "Empty"}   ·   Right-click to manage", 62);
            belt.Name = $"QuickBelt{i}";
            EditOnRightClick(belt, () => BeltSlot(slot));
        }
        Tool("I    Inventory", Inventory, GearIcon(new ItemKind(16, 0)), $"{state.Bag.Length} in pack");
        Tool("S    Spellbook", Book, BookIcon(), $"{state.Spells.Length} learned   ·   Right-click the map for quick slots");
        Tool("F    Search nearby", Search, SpellIcon(10), SearchHint);
        Tool("Travel and actions", Travel, Glyph(Ice, "M16 2L27 28L16 21L5 28Z M16 8V21"), "Rest, wait or review controls");
        Tool("J   Journal", () => Journal(), Glyph(Gold, "M6 4H26V28H6Z M10 4V28 M14 10H22 M14 15H21"), "Story, places, bestiary and traps", 132);
        Tool("Esc   Menu", TitleScreen, Glyph(Gold, "M5 7H27V9H5ZM5 15H27V17H5ZM5 23H27V25H5Z"), "Save, load and settings", 134);
        if (HeldItem is { } held)
        {
            var use = state.UseMenu?.FirstOrDefault(u => u.Handle == held.Handle);
            void Manage() => ManageGear(held);
            var hand = Link(nearby, $"{(use is { Enabled: true } ? UseLabel(held.Handle) : "Free hand")}   ·   {held.Name}",
                use is { Enabled: true } ? () => UseCarried(use) : Manage, GearIcon(held.Handle));
            hand.AccessibilityDescription = $"Free hand   ·   {held.Name}   ·   Right-click to manage";
            EditOnRightClick(hand, Manage);
        }
        if (state.Ground is [var single])
        {
            Link(nearby, "G    Pick up   ·   " + single.Name, Pickup, GearIcon(single.Handle));
            if (HandEmpty) Link(nearby, "Take in free hand", TakeInHand, GearIcon(single.Handle));
        }
        else if (state.Ground.Length > 0) Link(nearby, $"G    Pick up   ·   {state.Ground.Length}", Pickup, GearIcon(state.Ground[0].Handle));
    }
}
