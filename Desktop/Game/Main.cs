using Godot;
using System;
using System.IO;
using System.Linq;
using CastleOfTheWinds.Runtime;
using V = Godot.Vector3;

public partial class Main : Node3D
{
    readonly Camera3D camera = new() { Projection = Camera3D.ProjectionType.Orthogonal, Size = 12 };
    readonly Label status = new(), log = new(), guide = new();
    readonly VBoxContainer pack = new();
    OpeningGameSession game;
    OpeningSnapshot state;
    Node3D room, hero;
    float yaw = .30f;
    string root, save;
    bool busy;
    static Color Ink(string hex) => new(hex);
    public override void _Ready()
    {
        root = System.Environment.GetEnvironmentVariable("COTW_ROOT") ?? Path.GetFullPath(OS.HasFeature("editor") ? ProjectSettings.GlobalizePath("res://../../") : Path.Combine(Path.GetDirectoryName(OS.GetExecutablePath()), "../../.."));
        save = ProjectSettings.GlobalizePath("user://encounter.sav");
        AddChild(camera);
        AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color,
                BackgroundColor = Ink("0b111c"),
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = Ink("91a6c9"),
                AmbientLightEnergy = .32f
            }
        });
        AddChild(new DirectionalLight3D { RotationDegrees = new(-52, -36, 0), LightColor = Ink("bedfff"), LightEnergy = .65f, ShadowEnabled = true });
        var hud = new CanvasLayer(); AddChild(hud);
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
        Panel(status, 24, 24, 365); Panel(log, 24, 607, 620); Panel(guide, 24, 730, 1232); Panel(pack, 907, 24, 349);
        status.Modulate = Ink("ffdaa0"); status.AddThemeFontSizeOverride("font_size", 20);
        log.AutowrapMode = TextServer.AutowrapMode.WordSmart; log.MaxLinesVisible = 4;
        guide.Text = "Arrows / Home End PgUp PgDn   Step     •     Click   Move / strike     •     Q E   Orbit     •     Wheel   Zoom     •     M   Magic Arrow     •     Esc   Cancel     •     R   Restart";
        Guard(() => Reset(false));
    }

    void Reset(bool load)
    {
        var next = load ? OpeningGameSession.LoadDesktop(root, save) : OpeningGameSession.Encounter(root);
        game = next;
        Refresh(load ? "Checkpoint restored." : "Kobolds surround you. Strike an adjacent foe or aim Magic Arrow.");
    }

    void Refresh(string text)
    {
        var scene = game.Scene().Scene;
        state = game.Snapshot();
        if (room != null) room.QueueFree();
        room = new(); AddChild(room);
        Build(scene);
        Orbit();
        status.Text = $"◆   DUNGEON     /     DEPTH  {state.Area}\nHealth  {state.Health} / {state.MaximumHealth}      Mana  {state.Mana} / {state.MaximumMana}";
        log.Text = (state.DeathReason != null ? state.DeathReason + "   •   R to restart" : string.IsNullOrWhiteSpace(text) ? state.Message : text).Replace("\r", "");
        foreach (var child in pack.GetChildren()) { pack.RemoveChild(child); child.QueueFree(); }
        void Title(string title) => pack.AddChild(new Label { Text = title, Modulate = Ink("eebd79") });
        void ActionButton(string label, Action action)
        {
            var b = new Button { Text = label, FocusMode = Control.FocusModeEnum.None };
            b.AddThemeFontSizeOverride("font_size", 14);
            b.Pressed += () => Guard(action); pack.AddChild(b);
        }
        Title($"CHARACTER    /    LV {state.Level}");
        pack.AddChild(new Label { Text = "STR   INT   CON   DEX\n" + string.Join("      ", state.Attributes) });
        Title("SPELLBOOK");
        foreach (var spell in state.Spells) ActionButton($"{spell.Name}    /    {spell.ManaCost} MP", () => Cast(spell.Index));
        Title("EQUIPMENT    /    REMOVE");
        foreach (var item in state.Equipment.Where(x => x.CanRemove)) ActionButton(item.Name, () => Apply(game.Unequip(item.Slot)));
        Title("PACK    /    EQUIP");
        foreach (var item in state.Bag.Where(x => x.CanEquip)) ActionButton(item.Name, () => Apply(game.Equip(item.Handle)));
        ActionButton("G    Pick up     ·     " + state.Ground.Length, () => Apply(game.Pickup()));
        ActionButton("F5   Save checkpoint", Save);
        ActionButton("F9   Load checkpoint", () => Reset(true));
        if (state.Story != null) ActionButton("Continue", () => Apply(game.CloseStory()));
        if (state.SpellChoice != null) foreach (var choice in state.SpellChoice.Choices)
            ActionButton("Learn " + choice.Name, () => Apply(game.ChooseSpell(choice.Index)));
    }

    void Save()
    {
        File.WriteAllBytes(save + ".tmp", game.SaveDesktop());
        File.Move(save + ".tmp", save, true);
        log.Text = "Checkpoint saved.";
    }
    void Guard(Action action)
    {
        if (busy) return;
        try { action(); }
        catch (Exception e) { log.Text = e.Message; GD.PushWarning(e.Message); }
    }
    void Apply(OpeningSnapshot result) => Refresh(result.Message);
    void Cast(int index)
    {
        state = game.CastSpell(index);
        if (state.Casting?.Phase == "confirmation") { Apply(game.ConfirmCast(state.Casting.Id, false)); return; }
        if (state.Casting == null) Apply(state);
        else log.Text = "Choose a target on the floor. Esc cancels.";
    }
    static readonly Vector2I[] directions = { new(0, -1), new(1, -1), new(1, 0), new(1, 1), new(0, 1), new(-1, 1), new(-1, 0), new(-1, -1) };
    void Walk(int i)
    {
        if (state.Casting != null) return;
        var from = hero.Position;
        var delta = directions[i];
        bool attack = game.Actors().Any(a => a.x == state.X + delta.X && a.y == state.Y + delta.Y);
        Apply(game.Step(i + 1));
        var end = hero.Position;
        hero.Position = from;
        var tween = hero.CreateTween();
        if (attack) tween.TweenProperty(hero, "position", from + new V(delta.X, 0, delta.Y) * .45f, .09);
        tween.TweenProperty(hero, "position", end, .16);
    }
    async void Shoot(Vector2I cell)
    {
        busy = true;
        Node3D bolt = null;
        try
        {
            var result = game.TargetSpell(state.Casting.Id, cell.X, cell.Y);
            if (result.Casting?.Phase == "animation")
            {
                bolt = Shape(room, new SphereMesh(), hero.Position + V.Up * .8f, new(.26f, .26f, .26f), "76ffff", true);
                bolt.AddChild(new OmniLight3D { LightColor = Ink("52dfff"), LightEnergy = 4, OmniRange = 3 });
                var flight = bolt.CreateTween();
                flight.TweenProperty(bolt, "position", new V(cell.X, .6f, cell.Y), .33);
                await ToSignal(flight, Tween.SignalName.Finished);
                while (result.Casting is { Phase: "animation" } frame) result = game.AdvanceCast(frame.Id, frame.Sequence);
            }
            Apply(result);
        }
        catch (Exception e) { log.Text = e.Message; state = game.Snapshot(); }
        finally { bolt?.QueueFree(); busy = false; }
    }
    public override void _UnhandledInput(InputEvent ev)
    {
        Guard(() =>
        {
            if (state == null) return;
            if (ev is InputEventMouseButton { Pressed: true } mouse)
            {
                if (mouse.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
                {
                    camera.Size = Math.Clamp(camera.Size + (mouse.ButtonIndex == MouseButton.WheelUp ? -1 : 1), 6, 21); return;
                }
                if (mouse.ButtonIndex != MouseButton.Left) return;
                var p = camera.ProjectRayOrigin(mouse.Position); var d = camera.ProjectRayNormal(mouse.Position);
                var hit = p - d * (p.Y / d.Y);
                var cell = new Vector2I(Mathf.RoundToInt(hit.X), Mathf.RoundToInt(hit.Z));
                foreach (var a in game.Actors())
                {
                    var projected = camera.UnprojectPosition(new V(a.x, .6f, a.y));
                    if (projected.DistanceTo(mouse.Position) < GetViewport().GetVisibleRect().Size.Y * .48f / camera.Size) { cell = new(a.x, a.y); break; }
                }
                if (state.Casting != null) Shoot(cell);
                else
                {
                    var diff = cell - new Vector2I(state.X, state.Y);
                    int i = Array.IndexOf(directions, diff.Sign());
                    if (i >= 0) Walk(i);
                }
            }
            if (ev is not InputEventKey { Pressed: true, Echo: false } k) return;
            switch (k.Keycode)
            {
                case Key.Q: case Key.E: yaw += (k.Keycode == Key.Q ? -1 : 1) * Mathf.Pi / 4; Orbit(); break;
                case Key.R: Reset(false); break;
                case Key.F9: Reset(true); break;
                case Key.F5: Save(); break;
                case Key.G: Apply(game.Pickup()); break;
                case Key.M: Cast(3); break;
                case Key.Escape: if (state.Casting != null) Apply(game.CancelTarget(state.Casting.Id)); break;
                default:
                    int i = Array.IndexOf(new[] { Key.Up, Key.Pageup, Key.Right, Key.Pagedown, Key.Down, Key.End, Key.Left, Key.Home }, k.Keycode);
                    if (i >= 0) Walk(Mathf.PosMod(i - Mathf.RoundToInt(yaw / (Mathf.Pi / 4)), 8));
                    break;
            }
        });
    }
}
