using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using V = Godot.Vector3;

public partial class Main
{
    readonly Dictionary<ushort, Node3D> opponents = new();
    readonly ShaderMaterial outline = new() { Shader = new Shader { Code = """
        shader_type spatial;
        render_mode unshaded, cull_front;
        void vertex() { VERTEX += NORMAL * 0.018; }
        void fragment() { ALBEDO = vec3(1.0,0.47,0.14); }
        """ } };
    Vector2I? attackTile;
    string levelGain;
    string strikeTint;

    static string SpellColor(int spell) => spell switch
    {
        0 or 12 or 14 or 27 or 30 => "65ffaa", 5 => "ffc457", 7 or 13 => "75cfff",
        4 or 25 => "cc80ff", 15 or 28 => "ff772c", 16 or 29 => "d6bcff", _ => "76ffff"
    };

    void Impact(V point)
    {
        var flash = new OmniLight3D { Position = point + V.Up * .85f, LightColor = Ink(strikeTint), LightEnergy = 3.4f, OmniRange = 2.4f };
        room.AddChild(flash);
        var fade = flash.CreateTween();
        fade.TweenProperty(flash, "light_energy", 0f, .28).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        fade.TweenCallback(Callable.From(flash.QueueFree));
    }

    void HighlightOpponent()
    {
        foreach (var actor in view.Actors)
        {
            var body = opponents[actor.Handle];
            bool over = hover == new Vector2I(actor.X, actor.Y);
            body.GetChild<MeshInstance3D>(2).MaterialOverlay = over ? outline : null;
            body.GetChild<Label3D>(3).Visible = !over && view.Actors.Length <= 6;
        }
    }

    void CombatEvents(TacticalView previous, string result)
    {
        var target = attackTile;
        attackTile = null;
        if (previous == null || previous.State.Area != state.Area) return;
        int hp = state.Health - previous.State.Health;
        if (hp != 0)
            FloatText(hero.Position, $"{hp:+#;-#} HP", hp > 0 ? Jade : "ff8070");
        int gained = state.Level - previous.State.Level;
        if (gained > 0)
        {
            levelGain = $"Health  {previous.State.MaximumHealth} → {state.MaximumHealth}      Mana  {previous.State.MaximumMana} → {state.MaximumMana}";
            FloatText(hero.Position + V.Up * .65f, $"Level {state.Level}", Gold);
        }
        foreach (var old in previous.Actors)
        {
            bool aimed = target == new Vector2I(old.X, old.Y);
            var actor = view.Actors.FirstOrDefault(a => a.Handle == old.Handle && a.Species == old.Species);
            var spot = new V(old.X, 0, old.Y);
            if (actor.Handle != 0 && actor.Health < old.Health)
            {
                var body = opponents[actor.Handle];
                FloatText(body.Position, $"−{old.Health - actor.Health}", "ffb58c");
                if (!Reduced)
                {
                    if (aimed) Impact(body.Position);
                    var mesh = body.GetChild<Node3D>(2);
                    var hit = mesh.CreateTween();
                    hit.TweenProperty(mesh, "rotation:x", -.24f, .07);
                    hit.TweenProperty(mesh, "rotation:x", 0f, .14);
                }
            }
            else if (aimed && actor.Handle == 0 && result.Contains(old.Name, StringComparison.OrdinalIgnoreCase)
                && (result.Contains("is dead", StringComparison.OrdinalIgnoreCase) || result.Contains("killed", StringComparison.OrdinalIgnoreCase)))
            {
                FloatText(spot, "Slain", Gold);
                if (Reduced) continue;
                Impact(spot);
                var fallen = Figure(old.X, old.Y, false, Form(second != null, old.Species));
                fallen.GetChild<Node3D>(0).Hide();
                fallen.Rotation = new(0, Mathf.Atan2(state.X - old.X, state.Y - old.Y), 0);
                var fall = fallen.CreateTween();
                fall.TweenProperty(fallen, "rotation:x", -1.48f, .36).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
                fall.TweenProperty(fallen, "position:y", -.7f, .34);
                fall.TweenCallback(Callable.From(fallen.QueueFree));
            }
            else if (aimed && (result.Contains("you miss", StringComparison.OrdinalIgnoreCase) ||
                               result.Contains("missed the", StringComparison.OrdinalIgnoreCase)))
                FloatText(spot, "Miss", "efe3cd");
        }
        if (hp == 0 && (result.Contains("misses you", StringComparison.OrdinalIgnoreCase) ||
                        result.Contains("missed you", StringComparison.OrdinalIgnoreCase)))
            FloatText(hero.Position, "Miss", "efe3cd");
    }

    void FloatText(V point, string text, string color)
    {
        var label = new Label3D
        {
            Text = text, Position = point + V.Up * 1.62f, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true, FontSize = 20, FixedSize = true, PixelSize = .0019f, OutlineSize = 6,
            Modulate = Ink(color), OutlineModulate = Ink("080d16")
        };
        room.AddChild(label);
        var tween = label.CreateTween();
        if (Reduced) tween.TweenInterval(.8);
        else tween.TweenProperty(label, "position:y", label.Position.Y + .7f, .65).SetTrans(Tween.TransitionType.Sine);
        tween.TweenProperty(label, "modulate:a", 0f, .24);
        tween.TweenCallback(Callable.From(label.QueueFree));
    }

    // Use only revealed terrain and visible bodies. Hidden blockers remain the engine's decision.
    Vector2I KnownImpact(Vector2I target, int spell)
    {
        if (spell is 2 or 6 || !Known(target)) return target;
        var point = SpellTargetRules.Clip(new(state.X, state.Y), new((short)target.X, (short)target.Y), p =>
            !Known(new(p.X, p.Y)) || view.Cells[p.Y * view.Width + p.X].Wall ||
            view.Actors.Any(a => a.X == p.X && a.Y == p.Y));
        return new(point.X, point.Y);
    }

    string DrawAim(Vector2I target, int spell)
    {
        Vector2 Project(Vector2I p) => camera.UnprojectPosition(new V(p.X, .08f, p.Y));
        var hit = KnownImpact(target, spell);
        bool area = spell is 13 or 28 or 29;
        if (!Known(hit) && !ActorAt(hit)) return "Beyond explored ground";
        var tint = hit == target ? stairColor : hazard;
        guideLayer.DrawDashedLine(Project(PositionOnMap), Project(hit), tint, 2, 9);
        if (area)
        {
            for (int x = -1; x <= 1; x++)
            for (int y = -1; y <= 1; y++)
            {
                var p = hit + new Vector2I(x, y);
                if (!Known(p)) continue;
                Vector2 At(float dx, float dz) => camera.UnprojectPosition(new V(p.X + dx, .04f, p.Y + dz));
                guideLayer.DrawColoredPolygon([At(-.48f,-.48f), At(.48f,-.48f), At(.48f,.48f), At(-.48f,.48f)], Ink("ff744649"));
            }
        }
        int range = MovementRules.GetDistance(new(state.X, state.Y), new((short)hit.X, (short)hit.Y));
        if (area && range < 2) return "You are in the blast";
        if (target != hit) return $"Intercepted   ·   {range} tiles";
        return $"{DescribeCell(hit)}   ·   {range} tiles";
    }
}
