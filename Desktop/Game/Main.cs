using Godot;
using Northkeep;
using System;
using System.IO;
using System.Linq;
using CastleOfTheWinds.Runtime;
using V = Godot.Vector3;

public partial class Main : Node3D
{
    readonly Camera3D camera = new() { Projection = Camera3D.ProjectionType.Orthogonal, Size = 12.7f, Far = 46 };
    readonly DirectionalLight3D sun = new()
    {
        RotationDegrees = new(-42, -54, 0), ShadowEnabled = true, ShadowBlur = 1.4f,
        ShadowBias = .024f, ShadowNormalBias = .65f, DirectionalShadowMaxDistance = 44,
        DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal
    };
    readonly Label status = new(), log = new(), guide = new();
    readonly Label experience = new(), nextLevel = new();
    readonly ProgressBar experienceBar = new()
    {
        ShowPercentage = false, Step = 0, MaxValue = 1, CustomMinimumSize = new(70, 8),
        SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter
    };
    VBoxContainer pack;
    readonly Control dismiss = new() { Visible = false };
    readonly PanelContainer menu = new();
    readonly VBoxContainer commands = new();
    OpeningGameSession game;
    OpeningSnapshot state;
    TacticalView view;
    Node3D room, hero;
    readonly System.Collections.Generic.HashSet<Vector2I> floors = new();
    readonly System.Collections.Generic.Queue<Vector2I> route = new();
    double stepDelay;
    float yaw = .30f, targetYaw = .30f, turnSpeed;
    Vector2? rightPress;
    float initialYaw;
    bool rotating;
    string root;
    bool busy;
    static Color Ink(string hex) => new(hex);
    public override void _Ready()
    {
        root = System.Environment.GetEnvironmentVariable("COTW_ROOT") ?? Path.GetFullPath(OS.HasFeature("editor") ? ProjectSettings.GlobalizePath("res://../../") : Path.Combine(Path.GetDirectoryName(OS.GetExecutablePath()), "../../.."));
        AddChild(camera);
        GetWindow().FocusExited += () => { rightPress = null; route.Clear(); };
        AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color,
                BackgroundColor = Ink("0b111c"),
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = Ink("93b5d9"),
                AmbientLightEnergy = .37f
            }
        });
        AddChild(sun);
        AddChild(hud);
        void Panel(Control content, float x, float y, float width)
        {
            var box = new PanelContainer { Position = new(x, y), CustomMinimumSize = new(width, 0) };
            box.AddThemeStyleboxOverride("panel", new StyleBoxFlat
            {
                BgColor = Ink("091422ee"),
                BorderColor = Ink("c39456"),
                BorderWidthLeft = 3,
                ContentMarginLeft = 16,
                ContentMarginRight = 16,
                ContentMarginTop = 11,
                ContentMarginBottom = 11
            });
            hud.AddChild(box); box.AddChild(content);
        }
        var vitals = new VBoxContainer();
        var progress = new HBoxContainer();
        progress.AddThemeConstantOverride("separation", 10);
        experience.Modulate = Ink("86dfce");
        nextLevel.Modulate = Ink("c4d5df");
        experienceBar.AddThemeStyleboxOverride("background", new StyleBoxFlat { BgColor = Ink("283e50") });
        experienceBar.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = Ink("65ceba") });
        progress.AddChild(experience); progress.AddChild(experienceBar); progress.AddChild(nextLevel);
        vitals.AddChild(status); vitals.AddChild(progress);
        Panel(vitals, 24, 24, 365); Panel(log, 24, 607, 620); Panel(guide, 24, 730, 1232);
        var sidebar = new VBoxContainer();
        pack = Scroll(sidebar, 646);
        Panel(sidebar, 907, 24, 349);
        status.Modulate = Ink("ffdaa0"); status.AddThemeFontSizeOverride("font_size", 20);
        log.AutowrapMode = TextServer.AutowrapMode.WordSmart; log.MaxLinesVisible = 4;
        guide.Text = "Click   Walk here / strike   •   Right click   Actions   •   Right drag or Q / E   Rotate   •   Wheel   Zoom   •   F   Search   •   Esc   Stop / menu";
        hud.AddChild(dismiss);
        dismiss.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        dismiss.AddChild(menu);
        menu.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = Ink("101e2cfc"),
            BorderColor = Ink("be9558"),
            BorderWidthTop = 2,
            ContentMarginLeft = 12,
            ContentMarginRight = 12,
            ContentMarginTop = 10,
            ContentMarginBottom = 12,
            ShadowSize = 10,
            ShadowColor = Ink("00000077")
        });
        menu.AddChild(commands);
        // Wrapped buttons can change the panel size after it opens near a screen edge.
        menu.Resized += () => menu.Position = FitMenu(menu.Position);

        dismiss.GuiInput += ev =>
        {
            if (ev is InputEventMouseButton { Pressed: true } button && button.ButtonIndex is MouseButton.Left or MouseButton.Right)
                Guard(CloseMenu);
        };
        InitMenu();
    }

    void Refresh(string text, TacticalView initial = null)
    {
        view = initial ?? (game?.ResolveTurn() ?? second.ResolveTurn());
        ClearOverlay();
        dismiss.Hide();
        state = view.State;
        if (room != null) room.QueueFree();
        room = new(); AddChild(room);
        Build(view);
        Orbit();
        UpdateStatus();
        log.Text = (state.DeathReason != null ? state.DeathReason + "   •   Esc for menu" : string.IsNullOrWhiteSpace(text) ? state.Message : text).Replace("\r", "");
        foreach (var child in pack.GetChildren()) { pack.RemoveChild(child); child.QueueFree(); }
        void Title(string title) => pack.AddChild(new Label { Text = title, Modulate = Ink("eebd79") });
        Button ActionButton(string label, Action action, Texture2D icon = null)
        {
            var b = Row(label, icon);
            b.AddThemeFontSizeOverride("font_size", 14);
            b.Pressed += () => Guard(action); pack.AddChild(b);
            return b;
        }
        Title($"LEVEL {state.Level}      ·      {state.Wallet} coins");
        ActionButton("Character and attributes", Character);
        pack.AddChild(new Label { Text = "STR   INT   CON   DEX\n" + string.Join("      ", state.Attributes) });
        ActionButton($"S    Spellbook    ·    {state.Spells.Length} learned", Book, BookIcon());
        ActionButton($"I    Inventory    ·    {state.Bag.Length} items", Inventory);
        ActionButton(SearchLabel, Search, SpellIcon(10)).TooltipText = SearchHint;
        foreach (var item in state.UseMenu ?? [])
            if (item.Enabled) ActionButton($"{UseLabel(item.Handle)}   ·   {item.Name}", () => UseCarried(item), GearIcon(item.Handle));
        if (HeldItem is { } held)
            ActionButton(ReturnLabel(held), () => Remove(7), GearIcon(held.Handle)).Disabled = !held.CanRemove;
        Title("EQUIPMENT    /    REMOVE");
        foreach (var item in state.Equipment.Where(x => x.CanRemove && x.Slot != 7)) ActionButton(item.Name, () => Remove(item.Slot), GearIcon(item.Handle));
        Title("PACK");
        foreach (var item in state.Bag)
            ActionButton(item.Name, () => SelectPackItem(item), GearIcon(item.Handle));
        if (state.Ground is [var single])
        {
            ActionButton("G    Pick up   ·   " + single.Name, Pickup, GearIcon(single.Handle));
            if (HandEmpty) ActionButton("Take in free hand", TakeInHand, GearIcon(single.Handle));
        }
        else ActionButton("G    Pick up     ·     " + state.Ground.Length, Pickup);
        ActionButton("F5   Save checkpoint", Save);
        ActionButton("F9   Load checkpoint", Reload);
        ActionButton("Travel and actions", Travel);
        ActionButton("Esc   Main menu", TitleScreen);
        Pending();
    }

    void UpdateStatus()
    {
        status.Text = $"◆  {Chapter}   /   {Location}\nHealth  {state.Health} / {state.MaximumHealth}    Mana  {state.Mana} / {state.MaximumMana}";
        var xp = view.Experience;
        experience.Text = $"XP  {xp.Total:N0}";
        experienceBar.Value = xp.Fraction;
        nextLevel.Text = xp.Next is uint target
            ? $"{Math.Max(0, (long)target - xp.Total):N0} to Lv {view.State.Level + 1}" : "Max level";
    }

    void Reload() => LoadFile(Checkpoint, training: demo);
    void Save()
    {
        WriteSave(Checkpoint, game?.Save() ?? second.Save());
        error.Text = "";
        log.Text = "Checkpoint saved.";
    }
    void Guard(Action action)
    {
        if (busy) return;
        try { action(); }
        catch (NotSupportedException e)
        {
            route.Clear();
            error.Text = "The shared engine cannot resolve this action yet. Try another action or load a checkpoint.";
            GD.PushWarning(e.Message);
        }
        catch (Exception e) { route.Clear(); error.Text = e.Message; GD.PushWarning(e.Message); }
    }
    void Apply(OpeningSnapshot result) => Refresh(result.Message);
    void CloseMenu()
    {
        dismiss.Hide();
        if (state.Casting?.Phase == "item-selection") SelectItem(null);
    }
    static Button Row(string text, Texture2D icon) => new()
    {
        Text = text,
        Icon = icon,
        FocusMode = Control.FocusModeEnum.None,
        Alignment = icon == null ? HorizontalAlignment.Center : HorizontalAlignment.Left,
        SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        AutowrapMode = TextServer.AutowrapMode.WordSmart,
        CustomMinimumSize = new(0, 39)
    };
    enum Page { Quick, Book, Gear }
    bool ReadyToCast(SpellView spell) => spell.CanCast && spell.ManaCost <= state.Mana;
    void Book() => OpenActions(new Vector2(472, 147), null, Page.Book);
    Vector2 FitMenu(Vector2 at) => at.Clamp(new Vector2(8, 8), dismiss.Size - menu.Size - new Vector2(8, 8));
    void OpenActions(Vector2 at, Vector2I? cell, Page page = Page.Quick, int slot = -1)
    {
        if (state.DeathReason != null || state.Story != null || state.SpellChoice != null) return;
        foreach (var old in commands.GetChildren()) { commands.RemoveChild(old); old.QueueFree(); }
        var origin = at;
        void Heading(string text, Texture2D icon = null)
        {
            var line = new HBoxContainer();
            if (icon != null) line.AddChild(new TextureRect { Texture = icon });
            line.AddChild(new Label { Text = text, Modulate = Ink("ebc783") });
            commands.AddChild(line);
        }
        Button Option(Container column, string caption, Action action, Texture2D icon = null, bool enabled = true)
        {
            var b = Row(caption, icon);
            b.Disabled = !enabled;
            b.AddThemeFontSizeOverride("font_size", 14);
            b.Pressed += () => { dismiss.Hide(); Guard(action); };
            column.AddChild(b);
            return b;
        }
        void EditOnRightClick(Button button, Action edit)
        {
            button.GuiInput += ev =>
            {
                if (ev is not InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true }) return;
                button.AcceptEvent();
                Guard(edit);
            };
        }
        VBoxContainer ScrollingList(int count)
        {
            var scroll = new ScrollContainer
            {
                HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
                CustomMinimumSize = new(292, Math.Min(310, count * 44))
            };
            var list = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            scroll.AddChild(list);
            commands.AddChild(scroll);
            return list;
        }
        if (state.Casting is { Phase: "item-selection" } pending)
        {
            Heading("Choose an item");
            var targets = pending.SpellIndex == 10 ? state.IdentifyTargets : state.RemoveCurseTargets;
            var items = ScrollingList(targets?.Length ?? 0);
            foreach (var item in targets ?? Array.Empty<ItemView>()) Option(items, item.Name, () => SelectItem(item.Handle), GearIcon(item.Handle));
            Option(commands, "Cancel", () => SelectItem(null));
        }
        else if (state.Casting is { Phase: "target" } aim)
        {
            Heading(state.Spells.FirstOrDefault(s => s.Index == aim.SpellIndex)?.Name ?? "Choose target", SpellIcon(aim.SpellIndex));
            if (cell is { } here) Option(commands, "Cast here", () => Shoot(here));
            Option(commands, "Cancel targeting", () => CancelAim());
        }
        else
        {
            void Return() => OpenActions(origin, cell);
            if (slot >= 0)
            {
                Heading($"Choose a spell for slot {slot + 1}");
                // Ask the simulation for assignable spells and close the modal before returning to gameplay.
                var choices = game == null ? state.Spells : game.OpenSpellMenu().SpellMenu.Choices;
                if (game != null) state = game.CloseSpellMenu();
                void Assign(int? index)
                {
                    if (second != null)
                    {
                        prefs.SetValue("slots", slot.ToString(), index ?? -1);
                        prefs.Save(PrefsFile);
                        Return();
                        return;
                    }
                    game.OpenSpellMenu();
                    try { game.AssignSpellShortcut(slot, index); }
                    finally { state = game.CloseSpellMenu(); }
                    Return();
                }
                var choicesList = ScrollingList(choices.Length);
                foreach (var choice in choices)
                    Option(choicesList, choice.Name, () => Assign(choice.Index), SpellIcon(choice.Index));
                Option(commands, "Clear slot", () => Assign(null));
                Option(commands, "Back", Return);
            }
            else if (page == Page.Gear)
            {
                Heading("Equipment");
                var items = ScrollingList(state.Equipment.Count(i => i.CanRemove) + state.Bag.Count(CanEquip));
                foreach (var item in state.Equipment.Where(i => i.CanRemove))
                    Option(items, item.Slot == 7 ? ReturnLabel(item) : "Remove   ·   " + item.Name, () => Remove(item.Slot), GearIcon(item.Handle));
                foreach (var item in state.Bag.Where(CanEquip))
                    Option(items, "Equip   ·   " + item.Name, () => SelectPackItem(item), GearIcon(item.Handle));
                Option(commands, "Back to quick slots", Return);
            }
            else if (page == Page.Book)
            {
                Heading($"Spellbook    /    {state.Mana} MP available");
                var list = ScrollingList(state.Spells.Length);
                foreach (var s in state.Spells)
                    Option(list, $"{s.Name}   ·   {s.ManaCost} MP", () => Cast(s.Index, cell), SpellIcon(s.Index), ReadyToCast(s));
                Option(commands, "Quick slots", Return);
            }
            else
            {
                if (cell is { } tile)
                {
                    var delta = tile - new Vector2I(state.X, state.Y);
                    string actor = view.Actors.Where(a => a.X == tile.X && a.Y == tile.Y).Select(a => a.Name).FirstOrDefault();
                    var site = view.Cells[tile.Y * view.Width + tile.X];
                    string terrain = site.Trap?.Name ?? site.Site ?? site.Id switch
                    {
                        16 => "Closed door", 17 => "Open door", _ => Outdoors ? "Ground" : "Dungeon floor"
                    };
                    bool building = Outdoors && site.Site is not (null or "Passage");
                    Heading(delta == Vector2I.Zero && !building && site.Trap == null ? "Your character" : actor ?? terrain,
                        site.Trap is { } trap ? TrapIcon(trap) : null);
                    var actions = new HBoxContainer();
                    commands.AddChild(actions);
                    if (building)
                        Option(actions, "Enter", () => WalkTo(tile));
                    else if (delta != Vector2I.Zero)
                    {
                        string label = CanRoute(tile) ? "Walk here" : actor != null && delta == delta.Sign() ? "Melee attack" : "Step toward tile";
                        Option(actions, label, () => WalkTo(tile));
                    }
                    Option(actions, "Wait one turn", () => Step(40));
                    if (state.Ground.Length > 0) Option(actions, "Pick up", Pickup, GearIcon(state.Ground[0].Handle));
                    if (HandEmpty && state.Ground is [var single])
                        Option(commands, "Take in free hand   ·   " + single.Name, TakeInHand, GearIcon(single.Handle));
                }
                var more = new HBoxContainer(); commands.AddChild(more);
                Option(more, "Search", Search, SpellIcon(10)).TooltipText = SearchHint;
                if (cell is { } c)
                {
                    var target = view.Cells[c.Y * view.Width + c.X];
                    if (target.Id is 16 or 17)
                        Option(more, target.Id == 16 ? "Open door" : "Close door", () => Site(c, false));
                    if (target.Trap != null) Option(more, "Disarm", () => Site(c, true));
                }
                Option(more, "Actions", Travel);
                Option(more, "Pack", Inventory);
                var stairs = Line(commands);
                Option(stairs, "Ascend   (,)", () => Step(9));
                Option(stairs, "Descend   (.)", () => Step(10));
                if (HeldItem is { } held)
                    Option(commands, ReturnLabel(held), () => Remove(7), GearIcon(held.Handle), held.CanRemove);
                if (view.Belt.Length > 0)
                {
                    var belt = new GridContainer { Columns = 2 };
                    Scroll(commands, view.Belt.Length > 2 ? 106 : 52).AddChild(belt);
                    for (ushort i = 0; i < view.Belt.Length; i++)
                    {
                        ushort index = i;
                        var item = view.Belt[i];
                        var use = state.UseMenu?.FirstOrDefault(u => u.Handle == item?.Handle);
                        string label = item == null ? "Empty" : use == null ? item.Name : $"{UseLabel(item.Handle)} {item.Name}";
                        void Manage() => BeltSlot(index);
                        var button = Option(belt, $"Belt {i + 1}   ·   {label}", use == null ? Manage : () => UseCarried(use),
                            item == null ? null : GearIcon(item.Handle), game != null && (use?.Enabled ?? true));
                        button.CustomMinimumSize = new(190, 49);
                        if (game != null) EditOnRightClick(button, Manage);
                        else button.TooltipText = "Belt transfers are unavailable in Act II.";
                    }
                }
                Heading($"Spell shortcuts    /    {state.Mana} MP");
                var grid = new GridContainer { Columns = 2 };
                commands.AddChild(grid);
                for (int i = 0; i < 10; i++)
                {
                    int position = i;
                    int id = state.SpellShortcuts.ElementAtOrDefault(position);
                    if (second != null) id = (int)prefs.GetValue("slots", position.ToString(), position < state.SpellShortcuts.Length ? id : -1);
                    var spell = state.Spells.FirstOrDefault(s => s.Index == id);
                    void Edit() => OpenActions(origin, cell, slot: position);
                    var button = spell == null
                        ? Option(grid, $"+   Assign slot {position + 1}", Edit)
                        : Option(grid, $"{spell.Name}\n{spell.ManaCost} MP", () => Cast(spell.Index, cell), SpellIcon(spell.Index), ReadyToCast(spell));
                    button.CustomMinimumSize = new(201, 49);
                    EditOnRightClick(button, Edit);
                }
                var footer = new HBoxContainer();
                commands.AddChild(footer);
                Option(footer, "Spellbook", () => OpenActions(origin, cell, Page.Book), BookIcon());
                Option(footer, "Equipment", () => OpenActions(origin, cell, Page.Gear), Glyph(Gold, Shield));
                commands.AddChild(new Label { Text = "Right-click a slot to change or clear it.", Modulate = Ink("afc4d7") });
            }
        }
        menu.CustomMinimumSize = new(440, 0);
        dismiss.Show();
        menu.ResetSize();
        if (cell != null)
        {
            at.X += at.X + menu.Size.X + 98 < dismiss.Size.X ? 90 : -menu.Size.X - 90;
            at.Y -= menu.Size.Y * .5f;
        }
        menu.Position = FitMenu(at);
    }
    void Cast(int index, Vector2I? target = null)
    {
        if (state.Casting != null) return;
        var spell = state.Spells.FirstOrDefault(s => s.Index == index);
        if (spell == null || !ReadyToCast(spell)) { log.Text = "Spell unavailable."; return; }
        Cue(true);
        if (second != null) { CastSecond(index, target); return; }
        state = game.CastSpell(index);
        UpdateStatus();
        if (state.Casting?.Phase == "target")
        {
            if (target is { } cell) Shoot(cell);
            else log.Text = spell.Name + "   •   Choose a target. Esc cancels.";
        }
        else if (state.Casting?.Phase == "item-selection") Book();
        else FinishSpell(state, null);
    }
    static readonly Vector2I[] directions = { new(0, -1), new(1, -1), new(1, 0), new(1, 1), new(0, 1), new(-1, 1), new(-1, 0), new(-1, -1) };
    Vector2I PositionOnMap => new(state.X, state.Y);
    bool CanRoute(Vector2I cell) => view.Actors.Length == 0 && floors.Contains(cell) &&
        (cell - PositionOnMap).LengthSquared() > 2;

    void WalkTo(Vector2I cell)
    {
        if (!CanRoute(cell))
        {
            int step = Array.IndexOf(directions, (cell - PositionOnMap).Sign());
            if (step >= 0) Walk(step);
            else if (state.Merchant != null) Shop();
            return;
        }
        using var grid = new AStarGrid2D { Region = new(0, 0, view.Width, view.Height) };
        grid.Update();
        grid.FillSolidRegion(grid.Region);
        foreach (var p in floors)
        {
            var tile = view.Cells[p.Y * view.Width + p.X];
            if (tile.Explored && tile.Trap == null && tile.Id != 16 && (tile.Site == null || p == cell))
                grid.SetPointSolid(p, false);
        }
        grid.SetPointSolid(PositionOnMap, false);
        foreach (var p in grid.GetIdPath(PositionOnMap, cell).Skip(1)) route.Enqueue(p);
        if (route.Count == 0) log.Text = "No clear route across explored ground.";
        else FollowRoute();
    }

    void FollowRoute()
    {
        var next = route.Dequeue();
        var before = state;
        Walk(Array.IndexOf(directions, next - PositionOnMap));
        stepDelay = .18;
        if (PositionOnMap != next || before.Area != state.Area || state.Health < before.Health ||
            view.Actors.Length > 0 || overlay.Visible || state.DeathReason != null || !string.IsNullOrWhiteSpace(log.Text) ||
            route.Any(p => view.Cells[p.Y * view.Width + p.X].Trap != null))
            route.Clear();
    }

    void Walk(int i)
    {
        if (state.Casting != null) return;
        var from = hero.Position;
        var delta = directions[i];
        bool attack = view.Actors.Any(a => a.X == state.X + delta.X && a.Y == state.Y + delta.Y);
        int area = state.Area;
        Step(i + 1);
        if (area != state.Area) return;
        Cue(attack);
        hero.Rotation = new(0, Mathf.Atan2(delta.X, delta.Y), 0);
        if (Reduced || overlay.Visible) return;
        var end = hero.Position;
        hero.Position = from;
        var tween = hero.CreateTween();
        if (attack) tween.TweenProperty(hero, "position", from + new V(delta.X, 0, delta.Y) * .45f, .09);
        if (!attack && from != end)
        {
            var walker = hero;
            tween.TweenMethod(Callable.From<float>(t =>
            {
                walker.Position = from.Lerp(end, t) + V.Up * (.067f * Mathf.Sin(t * Mathf.Pi));
                Orbit();
            }), 0f, 1f, .165);
            return;
        }
        tween.TweenProperty(hero, "position", end, .085);
        if (attack)
        {
            var swing = hero.GetChild<Node3D>(2).CreateTween();
            swing.TweenProperty(hero.GetChild<Node3D>(2), "rotation:y", -.92f, .085);
            swing.TweenProperty(hero.GetChild<Node3D>(2), "rotation:y", 0, .14);
        }
    }
    void SelectItem(ushort? handle)
    {
        var pending = state.Casting;
        Apply(pending.SpellIndex == 10 ? game.SelectIdentifyItem(pending.Id, handle) : game.SelectRemoveCurseItem(pending.Id, handle));
    }
    void Shoot(Vector2I cell)
    {
        if (second == null) FinishSpell(game.TargetSpell(state.Casting.Id, cell.X, cell.Y), cell);
        else if (second.Snapshot().Targeting == "clairvoyance") Refresh(second.CompleteClairvoyanceTarget(cell.X, cell.Y).Message);
        else Refresh(second.CompleteSpellTarget(cell.X, cell.Y).Message);
    }
    async void FinishSpell(OpeningSnapshot result, Vector2I? target)
    {
        busy = true;
        Node3D effect = null;
        try
        {
            if (result.Casting is { Phase: "animation" } cast)
            {
                string color = cast.SpellIndex switch { 0 => "65ffaa", 5 => "ffc457", 7 => "75cfff", 4 => "cc80ff", _ => "76ffff" };
                bool shot = cast.Projectile != null && target != null;
                effect = Shape(room, shot ? new SphereMesh() : new TorusMesh { InnerRadius = .40f, OuterRadius = .43f },
                    hero.Position + V.Up * (shot ? .8f : .08f), shot ? V.One * .26f : V.One, color, true);
                effect.AddChild(new OmniLight3D { LightColor = Ink(color), LightEnergy = 2, OmniRange = 3 });
                var end = shot ? new V(target.Value.X, .6f, target.Value.Y) : hero.Position + V.Up * 1.4f;
                var flight = effect.CreateTween();
                flight.TweenProperty(effect, "position", end, shot ? .33 : .55);
                if (shot) await ToSignal(flight, Tween.SignalName.Finished);
                while (result.Casting is { Phase: "animation" } frame)
                {
                    if (!shot) await ToSignal(GetTree().CreateTimer(.04), SceneTreeTimer.SignalName.Timeout);
                    result = game.AdvanceCast(frame.Id, frame.Sequence);
                }
            }
            if (result.Casting?.Phase == "target") { state = result; log.Text = "Choose a target within range."; }
            else Apply(result);
        }
        catch (Exception e) { log.Text = e.Message; state = game.Snapshot(); GD.PushWarning(e.Message); }
        finally { effect?.QueueFree(); busy = false; }
    }
    Vector2I PickCell(Vector2 position)
    {
        var p = camera.ProjectRayOrigin(position); var d = camera.ProjectRayNormal(position);
        var hit = p - d * (p.Y / d.Y);
        if (Outdoors && state.Casting == null && PickBuilding(position, p, hit) is { } door) return door;
        var cell = new Vector2I(Mathf.RoundToInt(hit.X), Mathf.RoundToInt(hit.Z));
        // The paving in a cutout connects two real floor cells, never a new movement square.
        if (cutWalls.TryGetValue(cell, out var cuts))
        {
            float best = IsPier(cuts) ? PierRadius : 0;
            var wall = cell;
            foreach (var cut in cuts)
            {
                float x = (hit.X - wall.X) * cut.X, z = (hit.Z - wall.Y) * cut.Y;
                if (x + z <= best) continue;
                best = x + z;
                var across = wall + new Vector2I(cut.X, 0);
                var along = wall + new Vector2I(0, cut.Y);
                cell = along == PositionOnMap || (across != PositionOnMap && x >= z) ? across : along;
            }
        }
        // Prefer the closest visible body over the floor behind its head.
        float distance = GetViewport().GetVisibleRect().Size.Y * .47f / camera.Size;
        void Pick(int x, int y, float height)
        {
            var bottom = camera.UnprojectPosition(new V(x, .32f, y));
            var top = camera.UnprojectPosition(new V(x, height, y));
            float gap = Geometry2D.GetClosestPointToSegment(position, bottom, top).DistanceTo(position);
            if (gap < distance) { cell = new(x, y); distance = gap; }
        }
        Pick(state.X, state.Y, 1.3f);
        foreach (var actor in view.Actors) Pick(actor.X, actor.Y, 1);
        return cell;
    }

    public override void _Process(double delta)
    {
        if (route.Count > 0 && (stepDelay -= delta) <= 0) Guard(FollowRoute);
        if (hero == null || (yaw == targetYaw && turnSpeed == 0)) return;
        // Critically damped motion, evaluated once per frame regardless of mouse event frequency.
        float dt = (float)delta;
        float rate = rightPress.HasValue ? 44 : 30;
        float error = yaw - targetYaw;
        float change = (turnSpeed + rate * error) * dt;
        float decay = Mathf.Exp(-rate * dt);
        yaw = targetYaw + (error + change) * decay;
        turnSpeed = (turnSpeed - rate * change) * decay;
        if (Mathf.Abs(yaw - targetYaw) < .0001f && Mathf.Abs(turnSpeed) < .004f)
        {
            turnSpeed = 0;
            if (!rightPress.HasValue) targetYaw = Mathf.Wrap(targetYaw, -Mathf.Pi, Mathf.Pi);
            yaw = targetYaw;
        }
        Orbit();
    }

    // Start only over the map, but finish even if the pointer crosses the HUD.
    public override void _Input(InputEvent ev)
    {
        if (ev is InputEventKey { Pressed: true, Keycode: Key.Escape } && GetViewport().GuiIsDragging())
        {
            GetViewport().GuiCancelDrag();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (route.Count > 0 && ev is InputEventKey { Pressed: true } or InputEventMouseButton { Pressed: true })
        {
            route.Clear();
            if (ev is InputEventKey { Keycode: Key.Escape }) GetViewport().SetInputAsHandled();
        }
        if (rightPress is not { } start || ev is not InputEventMouse mouse) return;
        bool released = mouse is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: false };
        if (released)
        {
            rightPress = null;
            GetViewport().SetInputAsHandled();
        }
        else if (mouse is not InputEventMouseMotion) return;
        else if (!mouse.ButtonMask.HasFlag(MouseButtonMask.Right)) { rightPress = null; return; }

        // The release can carry the last part of a fast drag between frames.
        var delta = mouse.Position - start;
        if (rotating || delta.Length() >= 6)
        {
            rotating = true;
            targetYaw = initialYaw - delta.X * Mathf.Tau / 900f;
        }
        else if (released)
        {
            Guard(() =>
            {
                var cell = PickCell(start);
                OpenActions(start, floors.Contains(cell) ? cell : null);
            });
        }
    }

    public override void _UnhandledInput(InputEvent ev)
    {
        Guard(() =>
        {
            if (overlay.Visible)
            {
                if (ev is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape }) back?.Invoke();
                return;
            }
            if (state == null || rightPress != null) return;
            if (dismiss.Visible)
            {
                if (ev is InputEventKey { Pressed: true, Echo: false, Keycode: Key.F } && state.Casting == null)
                    Search();
                else if (ev is InputEventKey { Pressed: true, Keycode: Key.Escape or Key.S })
                {
                    CloseMenu();
                }
                return;
            }
            if (ev is InputEventMouseButton { Pressed: true } mouse)
            {
                if (mouse.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
                {
                    camera.Size = Math.Clamp(camera.Size + (mouse.ButtonIndex == MouseButton.WheelUp ? -1 : 1), 6, 21); Orbit(); return;
                }
                if (mouse.ButtonIndex is not (MouseButton.Left or MouseButton.Right)) return;
                if (mouse.ButtonIndex == MouseButton.Right)
                {
                    rightPress = mouse.Position;
                    initialYaw = targetYaw;
                    rotating = false;
                    return;
                }
                var cell = PickCell(mouse.Position);
                if (state.Casting?.Phase == "item-selection") Book();
                else if (state.Casting != null) Shoot(cell);
                else WalkTo(cell);
            }
            if (ev is not InputEventKey { Pressed: true, Echo: false } k) return;
            switch (k.Keycode)
            {
                case Key.Q: case Key.E: targetYaw += (k.Keycode == Key.Q ? -1 : 1) * Mathf.Pi / 4; break;
                case Key.R: if (demo) StartDemo(); else Travel(); break;
                case Key.I: Inventory(); break;
                case Key.Space: Step(40); break;
                case Key.Comma: Step(9); break;
                case Key.Period: Step(10); break;
                case Key.F: Search(); break;
                case Key.F9: Reload(); break;
                case Key.F5: Save(); break;
                case Key.G: Pickup(); break;
                case Key.S: Book(); break;
                case Key.Escape:
                    if (state.Casting?.Phase == "item-selection") SelectItem(null);
                    else if (state.Casting != null) CancelAim();
                    else TitleScreen();
                    break;
                default:
                    int i = Array.IndexOf(new[] { Key.Up, Key.Pageup, Key.Right, Key.Pagedown, Key.Down, Key.End, Key.Left, Key.Home }, k.Keycode);
                    if (i >= 0) Walk(Mathf.PosMod(i - Mathf.RoundToInt(yaw / (Mathf.Pi / 4)), 8));
                    break;
            }
        });
    }
}
