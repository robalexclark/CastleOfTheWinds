using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;
using Godot;
using System;
using System.Linq;

public partial class Main
{
    static string LoadText(ContainerCapacity load) =>
        $"Weight  {load.Totals.Weight:N0} / {load.WeightCapacity:N0} g      Bulk  {load.Totals.Word10:N0} / {load.Word10Capacity:N0} cm³";

    void Inventory()
    {
        var inventory = game?.ReadInventory() ?? second.ReadInventory();
        var list = Sheet(null, ClearOverlay);
        list.Name = "Inventory";
        var header = Line(list);
        Caption(header, "Inventory", 26, "ffda99").CustomMinimumSize = new(185, 0);
        var load = Caption(header, LoadText(inventory.Carried), 15, "a8ded9");
        load.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        load.VerticalAlignment = VerticalAlignment.Center;
        var coins = Caption(header, $"Purse   {state.Wallet:N0}     Bank   {state.Bank:N0}", 15, "ffda99");
        coins.CustomMinimumSize = new(255, 0);
        coins.VerticalAlignment = VerticalAlignment.Center;
        var close = Link(header, "Return", ClearOverlay);
        close.FocusMode = Control.FocusModeEnum.All;
        close.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
        close.CustomMinimumSize = new(105, 36);
        list.AddChild(new HSeparator());
        var board = new Control { CustomMinimumSize = new(1128, 600) };
        list.AddChild(board);
        const string help = "Select a pack item for actions. Select worn gear to remove it. Hover to see the full item name.";
        var hint = Caption(list, help, 15, "a8ded9");
        hint.MaxLinesVisible = 1;

        Button Tile(Control parent, string text, Texture2D icon, string description, Action action, bool empty = false)
        {
            var button = Row("", icon);
            button.AccessibilityName = text;
            button.Disabled = action == null;
            button.FocusMode = Control.FocusModeEnum.All;
            button.Alignment = HorizontalAlignment.Center;
            button.IconAlignment = HorizontalAlignment.Center;
            button.VerticalIconAlignment = VerticalAlignment.Top;
            button.CustomMinimumSize = new(0, 90);
            button.TooltipText = description;
            var caption = new Label
            {
                Text = text, MouseFilter = Control.MouseFilterEnum.Ignore,
                AutowrapMode = TextServer.AutowrapMode.WordSmart, MaxLinesVisible = 2,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
                Modulate = Ink(empty ? "94adbf" : "edf1f3")
            };
            caption.AddThemeFontSizeOverride("font_size", 14);
            button.AddChild(caption);
            caption.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            caption.OffsetTop = 40; caption.OffsetBottom = -6;
            caption.OffsetLeft = 5; caption.OffsetRight = -5;
            var style = new StyleBoxFlat
            {
                BgColor = Ink(empty ? "0b1621" : "183344"), BorderColor = Ink(empty ? "243747" : "416371"),
                ContentMarginTop = 7, ContentMarginBottom = 5, ContentMarginLeft = 4, ContentMarginRight = 4
            };
            style.SetBorderWidthAll(1);
            button.AddThemeStyleboxOverride("normal", style);
            button.AddThemeStyleboxOverride("disabled", style);
            var hover = (StyleBoxFlat)style.Duplicate();
            hover.BgColor = Ink("244657");
            hover.BorderColor = Ink(Gold);
            button.AddThemeStyleboxOverride("hover", hover);
            button.AddThemeColorOverride("icon_disabled_color", empty ? Ink("a0baccaa") : Colors.White);
            button.FocusEntered += () => hint.Text = description;
            button.MouseEntered += () => hint.Text = description;
            button.MouseExited += () => hint.Text = help;
            if (action != null) button.Pressed += () => Guard(action);
            parent.AddChild(button);
            return button;
        }

        void Title(string text, int x, int y, int width, string detail = "")
        {
            var title = new Label { Text = text, Position = new(x, y), Modulate = Ink("ecc483") };
            title.AddThemeFontSizeOverride("font_size", 15);
            board.AddChild(title);
            var info = new Label { Text = detail, Position = new(x, y), Size = new(width, 22),
                HorizontalAlignment = HorizontalAlignment.Right, Modulate = Ink("a8bfcd") };
            info.AddThemeFontSizeOverride("font_size", 13);
            board.AddChild(info);
        }

        Title("EQUIPPED", 0, 0, 609, $"{state.Equipment.Count(g => g.Handle != 0)} / 13 slots");
        void Slot(ushort slot, string label, byte kind, int column, int row)
        {
            var gear = state.Equipment.FirstOrDefault(g => g.Slot == slot && g.Handle != 0);
            string text = gear?.Name ?? label;
            string desc = gear == null ? $"{label}   ·   Empty" : $"{label}   ·   {gear.Name}";
            Action action = null;
            if (gear != null)
            {
                if (game != null && (gear.CanOpen || state.UseMenu?.Any(u => u.Handle == gear.Handle) == true))
                {
                    action = () => ManageGear(gear);
                    desc += "   ·   Select for actions";
                }
                else if (gear.CanRemove)
                {
                    action = () => Remove(slot);
                    desc += "   ·   Return to pack";
                }
                else desc += "   ·   Cannot remove";
            }
            var button = Tile(board, text, gear == null ? GearIcon(new ItemKind(kind, 0)) : GearIcon(gear.Handle), desc, action, gear == null);
            button.Name = $"Equipment{slot}";
            button.Position = new(column * 123, 30 + row * 96);
            button.Size = new(117, 90);
        }
        Slot(0, "Armor", 7, 0, 0);
        Slot(10, "Amulet", 5, 1, 0);
        Slot(11, "Cloak", 12, 2, 0);
        Slot(12, "Helmet", 9, 3, 0);
        Slot(5, "Shield", 8, 4, 0);
        Slot(1, "Bracers", 10, 0, 1);
        Slot(6, "Gauntlets", 11, 4, 1);
        Slot(2, "Weapon", 6, 0, 2);
        Slot(7, "Free hand", 11, 4, 2);
        Slot(3, "Right ring", 13, 0, 3);
        Slot(8, "Left ring", 13, 4, 3);
        Slot(4, "Belt", 15, 0, 4);
        Slot(9, "Boots", 14, 4, 4);
        var packLabel = Tile(board, inventory.PackName ?? "No pack", GearIcon(new ItemKind(16, 0)), "Pack contents are shown on the right.", null);
        packLabel.Position = new(0, 510); packLabel.Size = new(117, 90);
        var purse = Tile(board, $"{state.Wallet:N0} cp", GearIcon(new ItemKind(18, 0)), "Purse   ·   Copper on hand", null);
        purse.Position = new(492, 510); purse.Size = new(117, 90);
        PaperDoll(board, inventory.Name);

        GridContainer Storage(string title, string detail, int y, int height, string empty)
        {
            Title(title, 635, y, 493, detail);
            var scroll = new ScrollContainer { Position = new(635, y + 30), Size = new(493, height),
                FollowFocus = true, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
            scroll.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = Ink("0a1621") });
            board.AddChild(scroll);
            if (empty != null)
            {
                var label = Caption(scroll, empty, 16, "839dad");
                label.SizeFlagsHorizontal = label.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
                label.HorizontalAlignment = HorizontalAlignment.Center;
                label.VerticalAlignment = VerticalAlignment.Center;
                return null;
            }
            var grid = new GridContainer { Columns = 3, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            scroll.AddChild(grid);
            return grid;
        }
        var floor = Storage("FLOOR", state.Ground.Length > 1 ? "Select any item to pick up the pile" : "At your feet", 0, 94, state.Ground.Length == 0 ? "Nothing on the ground" : null);
        foreach (var item in state.Ground)
            Tile(floor, item.Name, GearIcon(item.Handle), state.Ground.Length > 1 ? $"Pick up pile   ·   {item.Name}" : $"Pick up   ·   {item.Name}", Pickup);
        if (HandEmpty && state.Ground is [var single])
            Tile(floor, "Take in free hand", GearIcon(new ItemKind(11, 0)), $"Hold   ·   {single.Name}", TakeInHand);
        var bag = Storage("PACK", inventory.Pack is { } p ? LoadText(p) : "", 141, 283, state.Bag.Length == 0 ? "Your pack is empty." : null);
        foreach (var item in state.Bag)
            Tile(bag, item.Name, GearIcon(item.Handle), $"Inspect   ·   {item.Name}", () => Inspect(item));
        var belt = Storage("BELT", inventory.Belt is { } b ? LoadText(b) : "", 476, 94, view.Belt.Length == 0 ? "No belt equipped" : null);
        if (view.Belt.Length == 4) belt.Columns = 4;
        for (ushort i = 0; i < view.Belt.Length; i++)
        {
            ushort slot = i;
            var item = view.Belt[i];
            var name = $"Belt {i + 1}   ·   " + (item?.Name ?? "Empty");
            Tile(belt, name, item == null ? GearIcon(new ItemKind(15, 0)) : GearIcon(item.Handle),
                game == null ? "Belt transfers are unavailable in Act II." : name, game == null ? null : () => BeltSlot(slot), item == null);
        }
    }

    void ManageGear(GearView gear)
    {
        var list = Sheet(gear.Name, Inventory);
        UseOption(list, gear.Handle);
        if (gear.CanOpen) Link(list, "Open", () => Apply(game.OpenContainer(gear.Handle)));
        Link(list, "Return to pack", () => Remove(gear.Slot), GearIcon(gear.Handle)).Disabled = !gear.CanRemove;
        Link(list, "Back", Inventory);
    }

    void UseOption(Container list, ushort handle)
    {
        if (state.UseMenu?.FirstOrDefault(u => u.Handle == handle) is { } item)
            Link(list, $"{UseLabel(handle)}   ·   {item.Name}", () => UseCarried(item), GearIcon(handle)).Disabled = !item.Enabled;
    }

    void PaperDoll(Control board, string name)
    {
        var frame = new Control { Position = new(123, 126), Size = new(363, 474) };
        board.AddChild(frame);
        frame.Draw += () =>
        {
            Vector2 center = new(181, 221);
            frame.DrawRect(new Rect2(Vector2.Zero, frame.Size), Ink("102535"));
            frame.DrawCircle(center, 164, Ink("153345"));
            foreach (int r in new[] { 143, 155, 164 })
                frame.DrawArc(center, r, 0, Mathf.Tau, 96, Ink("bca57466"), 1, true);
            for (int i = 0; i < 48; i++)
            {
                var ray = Vector2.Up.Rotated(i * Mathf.Tau / 48);
                frame.DrawLine(center + ray * (i % 6 == 0 ? 144 : 156), center + ray * 164, Ink("d4b57b99"), 1, true);
            }
            frame.DrawSetTransform(new(181, 382), 0, new(1, .19f));
            frame.DrawCircle(Vector2.Zero, 90, Ink("07151f"));
        };
        var portrait = new SubViewportContainer { Size = new(363, 420), MouseFilter = Control.MouseFilterEnum.Ignore };
        frame.AddChild(portrait);
        var scene = new SubViewport
        {
            Size = new(363, 420), OwnWorld3D = true, TransparentBg = true,
            Msaa3D = GetViewport().Msaa3D, RenderTargetUpdateMode = SubViewport.UpdateMode.Once
        };
        portrait.AddChild(scene);
        scene.AddChild(new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = 2.04f,
            Position = new(0, 1.32f, 4), Rotation = new(-.107f, 0, 0) });
        scene.AddChild(new DirectionalLight3D { RotationDegrees = new(-36, -36, 0), LightColor = Ink("ffdebd"), LightEnergy = 1.25f });
        scene.AddChild(new DirectionalLight3D { RotationDegrees = new(-15, 65, 0), LightColor = Ink("98d8ff"), LightEnergy = .75f });
        var body = new Node3D { Rotation = new(0, -.14f, 0) };
        scene.AddChild(body);
        var equipped = new ItemKind?[13];
        foreach (var gear in state.Equipment.Where(g => g.Handle != 0)) equipped[gear.Slot] = Kind(gear.Handle);
        Sculpt(body, true, state.Female, equipped);
        var title = new Label { Text = $"{(string.IsNullOrWhiteSpace(name) ? "Hero" : name)}   ·   Level {state.Level}",
            Position = new(8, 427), Size = new(347, 32), HorizontalAlignment = HorizontalAlignment.Center,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, Modulate = Ink("ffda99") };
        title.AddThemeFontSizeOverride("font_size", 19);
        frame.AddChild(title);
    }
}
