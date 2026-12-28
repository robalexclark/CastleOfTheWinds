using CastleOfTheWinds.Runtime;
using Godot;
using System;
using System.Linq;
using V = Godot.Vector3;

public partial class Main
{
    readonly Control miniMap = new() { Name = "MiniMap", ClipContents = true,
        MouseDefaultCursorShape = Control.CursorShape.PointingHand, AccessibilityDescription = "Open explored map   [M]" };
    readonly Control guideLayer = new() { Name = "RoutePreview", MouseFilter = Control.MouseFilterEnum.Ignore };
    readonly Label location = new();
    Control fullMap;
    Vector2 mapCenter, mapSpan;
    Vector2? pointer, lastPointer;
    Vector2I? hover;
    bool highlightLoot, showingLoot;
    Vector2I[] preview = [];
    static readonly Color siteColor = Ink("ffcb75"), stairColor = Ink("bbabff"), hazard = Ink("ff765c"),
        treasure = Ink("f3ebc0"), playerColor = Ink("65ffda");

    void BuildMap()
    {
        hud.AddChild(guideLayer);
        guideLayer.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        guideLayer.Draw += DrawGuide;
        var panel = Plaque(1040, 18, 222, 215);
        location.HorizontalAlignment = HorizontalAlignment.Center;
        location.Modulate = Ink("f5cd92");
        location.AddThemeFontSizeOverride("font_size", 14);
        Place(panel, location, 4, 5, 214, 23);
        Place(panel, miniMap, 8, 32, 206, 175);
        miniMap.Draw += () => DrawMap(miniMap, true);
        miniMap.GuiInput += e =>
        {
            if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }) Guard(ShowMap);
        };
    }

    void ShowMap()
    {
        if (state.Casting != null) { Message = "Finish or cancel casting before opening the map."; return; }
        var sheet = Sheet(null, ClearOverlay);
        var row = Line(sheet);
        var heading = Caption(row, $"{Chapter}   /   {Location}     ·     {state.X}, {state.Y}", 21);
        heading.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        CloseButton(row);
        var map = new Control { Name = "ExploredMap", CustomMinimumSize = new(870, 552) };
        fullMap = map;
        sheet.AddChild(map);
        map.Draw += () => DrawMap(map, false);
        var key = Line(sheet);
        foreach (var (symbol, color) in new[] { ("◆  You", playerColor), ("■  Site", siteColor), ("▲  Up    ▼  Down", stairColor),
            ("×  Trap", hazard), ("●  Enemy", hazard), ("◆  Loot", treasure) })
            key.AddChild(new Label { Text = symbol, Modulate = color, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                HorizontalAlignment = HorizontalAlignment.Center });
        const string hint = "North is up. Hover over an explored square to inspect it.";
        var detail = Caption(sheet, hint, 16, "abcfde");
        map.GuiInput += e =>
        {
            if (e is not InputEventMouseMotion motion) return;
            var (scale, origin) = MapScale(map, false);
            var cell = (Vector2I)((motion.Position - origin) / scale).Round();
            detail.Text = Known(cell) ? $"{cell.X}, {cell.Y}     ·     {DescribeCell(cell)}" : hint;
        };
        map.MouseExited += () => detail.Text = hint;
    }

    void RefreshMap()
    {
        location.Text = $"◆  {Chapter}   /   {Location}";
        var low = PositionOnMap;
        var high = low;
        for (int i = 0; i < view.Cells.Length; i++)
        {
            if (!view.Cells[i].Explored) continue;
            var cell = new Vector2I(i % view.Width, i / view.Width);
            low = low.Min(cell);
            high = high.Max(cell);
        }
        mapSpan = high - low + Vector2I.One;
        mapCenter = (Vector2)(high + low) * .5f;
        if (hover != null) Input.SetDefaultCursorShape(Input.CursorShape.Arrow);
        hover = null;
        lastPointer = null;
        preview = [];
        miniMap.QueueRedraw();
        guideLayer.QueueRedraw();
    }

    (float Scale, Vector2 Origin) MapScale(Control map, bool mini)
    {
        var fit = (map.Size - Vector2.One * 18) / mapSpan;
        float scale = Mathf.Clamp(Mathf.Floor(Mathf.Min(fit.X, fit.Y)), mini ? 7 : 1, mini ? 13 : 36);
        var center = mini ? (Vector2)PositionOnMap : mapCenter;
        return (scale, map.Size / 2 - center * scale);
    }

    void DrawMap(Control map, bool mini)
    {
        if (view == null || mapSpan.X == 0) return;
        var (scale, origin) = MapScale(map, mini);
        Vector2 At(int x, int y) => origin + new Vector2(x, y) * scale;
        var bounds = new Rect2(Vector2.Zero, map.Size);
        map.DrawRect(bounds, Ink("060f19"));
        var tileSize = Vector2.One * scale;
        Color wall = Ink("31404c"), path = Ink("92897a"), grass = Ink("34584c"), stone = Ink("637987"), water = Ink("244765");
        for (int y = 0; y < view.Height; y++)
        for (int x = 0; x < view.Width; x++)
        {
            var tile = view.Cells[y * view.Width + x];
            var p = At(x, y);
            if (!tile.Explored || !bounds.Grow(scale).HasPoint(p)) continue;
            Color color = Outdoors ? tile.Id is 13 or 14 or 15 ? water : tile.Id is 3 or 100 or 101 or 86 or 129 ? path :
                tile.Enterable ? grass : wall : tile.Wall ? wall : stone;
            map.DrawRect(new(p - tileSize / 2, tileSize), color);
            float r = scale * .47f;
            if (tile.Trap != null)
            {
                map.DrawLine(p - new Vector2(r,r), p + new Vector2(r,r), hazard, 2);
                map.DrawLine(p - new Vector2(r,-r), p + new Vector2(r,-r), hazard, 2);
            }
            else if (tile.Site != null) map.DrawRect(new(p - tileSize * .45f, tileSize * .9f), siteColor);
            else if (tile.Id is 18 or 19)
            {
                var arrow = Vector2.Up * (tile.Id == 18 ? r : -r);
                map.DrawColoredPolygon([p + arrow, p - arrow + Vector2.Left * r, p - arrow + Vector2.Right * r], stairColor);
            }
            else if (tile.Id is 16 or 17 && !Outdoors)
                map.DrawLine(p - Vector2.Right * r, p + Vector2.Right * r, Ink("f5bf88"), tile.Id == 16 ? 3 : 1);
            else if (tile.Loot != null) Diamond(map, p, r * .76f, treasure);
        }
        foreach (var actor in view.Actors)
            if (Known(new(actor.X, actor.Y))) map.DrawCircle(At(actor.X, actor.Y), scale * .45f, hazard);
        var here = At(state.X, state.Y);
        // The hero looks along local +Z. Both maps use world X/Z with north at the top.
        var front = hero.Basis.Z;
        var facing = new Vector2(front.X, front.Z).Normalized();
        var tail = here - facing * 5;
        var wing = facing.Orthogonal() * 5;
        Vector2[] playerArrow = [here + facing * 8, tail + wing, here - facing * 2, tail - wing];
        map.DrawColoredPolygon(playerArrow, playerColor);
        map.DrawPolyline([.. playerArrow, playerArrow[0]], Ink("061524"), 1.6f, true);
        map.DrawString(ThemeDB.FallbackFont, new(8, 19), "N", fontSize: 14, modulate: Ink("fbd9a7"));
        if (!mini) return;
        var compass = new Vector2(map.Size.X - 24, 24);
        map.DrawCircle(compass, 21, Ink("08111aea"));
        map.DrawArc(compass, 20, 0, Mathf.Tau, 48, siteColor, 1, true);
        var north = Vector2.Up.Rotated(yaw);
        var side = north.Orthogonal() * 5;
        map.DrawColoredPolygon([compass + north * 17, compass + side, compass - side], siteColor);
        map.DrawColoredPolygon([compass - north * 15, compass + side, compass - side], stone);
        map.DrawString(ThemeDB.FallbackFont, new(6, map.Size.Y - 7), "M   Map", fontSize: 13, modulate: Ink("ffeaca"));
    }

    static void Diamond(Control canvas, Vector2 p, float r, Color color) =>
        canvas.DrawColoredPolygon([p + Vector2.Up*r, p + Vector2.Left*r, p + Vector2.Down*r, p + Vector2.Right*r], color);

    bool Known(Vector2I cell) => cell.X >= 0 && cell.Y >= 0 && cell.X < view.Width && cell.Y < view.Height &&
        view.Cells[cell.Y * view.Width + cell.X].Explored;

    static string LootName(GroundStack loot) => loot.Count == 1 ? loot.Name : $"{loot.Name}  +{loot.Count - 1}";

    string DescribeCell(Vector2I cell)
    {
        var tile = view.Cells[cell.Y * view.Width + cell.X];
        var actor = view.Actors.FirstOrDefault(a => a.X == cell.X && a.Y == cell.Y);
        if (actor.Name != null) return actor.Name;
        if (tile.Trap is { } trap) return trap.Name;
        if (tile.Site != null) return tile.Site == "Passage" ? "Gate" : tile.Site;
        if (tile.Loot is { } pile) return LootName(pile);
        return tile.Id switch { 16 => "Closed door", 17 => "Open door", 18 => "Stairs up", 19 => "Stairs down",
            _ => cell == PositionOnMap ? "Your character" : tile.Wall ? "Wall" : Outdoors ? "Ground" : "Dungeon floor" };
    }

    Vector2I[] PathTo(Vector2I cell)
    {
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
        return grid.GetIdPath(PositionOnMap, cell).ToArray();
    }

    void UpdateHover()
    {
        if (view == null) return;
        bool inspecting = !busy && !overlay.Visible && !dismiss.Visible && rightPress == null;
        bool loot = inspecting && highlightLoot;
        var position = inspecting && route.Count == 0 && GetViewport().GuiGetHoveredControl() == null ? pointer : null;
        if (lastPointer == position && showingLoot == loot && (position != null || hover == null)) return;
        lastPointer = position;
        Vector2I? cell = null;
        if (position is { } pos)
        {
            var picked = PickCell(pos);
            if (CanPick(picked)) cell = picked;
        }
        if (hover == cell && showingLoot == loot) return;
        var cursor = Input.CursorShape.Arrow;
        if (cell is { } c)
        {
            var tile = view.Cells[c.Y * view.Width + c.X];
            if (state.Casting != null || ActorAt(c)) cursor = Input.CursorShape.Cross;
            else if (tile.Site != null || tile.Loot != null || tile.Trap != null || tile.Id is 16 or 17 or 18 or 19)
                cursor = Input.CursorShape.PointingHand;
        }
        Input.SetDefaultCursorShape(cursor);
        hover = cell;
        showingLoot = loot;
        HighlightOpponent();
        preview = cell is { } target && state.Casting == null && CanRoute(target) ? PathTo(target) : [];
        guideLayer.QueueRedraw();
    }

    void DrawGuide()
    {
        if (view == null || overlay.Visible || dismiss.Visible) return;
        var boxes = new System.Collections.Generic.List<Rect2>();
        Vector2 Screen(Vector2I p) => camera.UnprojectPosition(new V(p.X, .045f, p.Y));
        void LabelAt(Vector2 point, string text)
        {
            var size = ThemeDB.FallbackFont.GetStringSize(text, fontSize: 14);
            var box = new Rect2(point - new Vector2(size.X/2+7, 13), new Vector2(size.X+14, 26));
            if (!guideLayer.GetRect().Intersects(box)) return;
            box.Position = box.Position.Clamp(new(4, 5), guideLayer.Size - box.Size - new Vector2(4, 6));
            foreach (var hudPanel in new[] { portrait.GetParent<Control>(), miniMap.GetParent<Control>() })
            {
                var rect = hudPanel.GetGlobalRect();
                if (rect.Intersects(box)) box.Position = new(box.Position.X, rect.End.Y + 3);
            }
            while (boxes.Any(b => b.Intersects(box))) box.Position += Vector2.Down * 27;
            boxes.Add(box);
            guideLayer.DrawRect(box, Ink("08131bef"));
            guideLayer.DrawString(ThemeDB.FallbackFont, box.Position + new Vector2(7,18), text, fontSize: 14, modulate: treasure);
        }
        if (showingLoot)
            for (int i = 0; i < view.Cells.Length; i++)
                if (view.Cells[i] is { Explored: true, Loot: { } item })
                    LabelAt(Screen(new(i % view.Width, i / view.Width)) + Vector2.Up * 39, LootName(item));
        foreach (var step in route.Count > 0 ? route.AsEnumerable() : preview.Skip(1))
        {
            guideLayer.DrawCircle(Screen(step), 4, Ink("0e2630"));
            guideLayer.DrawCircle(Screen(step), 2.6f, playerColor);
        }
        foreach (var actor in view.Actors)
        {
            if (actor.MaximumHealth == 0 || (actor.Health == actor.MaximumHealth && hover != new Vector2I(actor.X, actor.Y))) continue;
            var at = camera.UnprojectPosition(new V(actor.X, 1.94f, actor.Y)) - new Vector2(24, 0);
            guideLayer.DrawRect(new(at - Vector2.One, new(50, 6)), Ink("120f14"));
            guideLayer.DrawRect(new(at, new(48 * actor.Health / (float)actor.MaximumHealth, 4)), hazard);
        }
        if (hover is not { } p) return;
        var tile = view.Cells[p.Y * view.Width + p.X];
        bool enemy = ActorAt(p);
        var color = enemy || tile.Trap != null ? hazard : state.Casting != null ? stairColor : siteColor;
        var center = new V(p.X, .04f, p.Y);
        Vector2 Corner(float x, float z) => camera.UnprojectPosition(center + new V(x, 0, z));
        Vector2[] corners = [Corner(-.48f,-.48f), Corner(.48f,-.48f), Corner(.48f,.48f), Corner(-.48f,.48f), Corner(-.48f,-.48f)];
        guideLayer.DrawPolyline(corners, Ink("08121bdd"), 4, true);
        guideLayer.DrawPolyline(corners, color, 2, true);
        if (state.Casting is { Phase: "target" } aim)
            LabelAt(Screen(p) + Vector2.Down * 43, DrawAim(p, aim.SpellIndex));
        else if (preview.Length > 1 && tile.Site == null && tile.Loot == null)
            LabelAt(Screen(p) + Vector2.Down * 43, $"{preview.Length - 1} steps");
        else if (!showingLoot && (enemy || tile.Site != null || tile.Trap != null || tile.Loot != null || tile.Id is 16 or 17 or 18 or 19))
            LabelAt(Screen(p) + Vector2.Down * 43, DescribeCell(p));
    }
}
