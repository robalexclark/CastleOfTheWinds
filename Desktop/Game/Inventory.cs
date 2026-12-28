using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;
using Godot;
using System;
using System.Linq;

public partial class Main
{
    static string LoadText(ContainerCapacity load) =>
        $"Weight  {load.Totals.Weight:N0} / {load.WeightCapacity:N0} g      Bulk  {load.Totals.Word10:N0} / {load.Word10Capacity:N0} cm³";

    void Inventory() => InventoryScreen(null);

    void InventoryScreen(string message)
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
        const string help = "Drag items between highlighted slots, pack and floor. Click an item for actions or worn gear to remove it.";
        var hint = Caption(list, string.IsNullOrWhiteSpace(message) ? help : message.Replace("\n", " "), 15, "a8ded9");
        hint.MaxLinesVisible = 1;

        void Gauges(int x, int y, int width, ContainerCapacity capacity)
        {
            void Gauge(string name, int left, uint used, uint max, string color)
            {
                if (max == 0) return;
                double ratio = (double)used / max;
                var bar = Meter(name, ratio >= .9 ? Flame : color);
                bar.Value = ratio;
                bar.AccessibilityDescription = $"{name}   {ratio:P0}";
                Place(board, bar, left, y, width, 5);
            }
            Gauge("Weight", x, capacity.Totals.Weight, capacity.WeightCapacity, Jade);
            Gauge("Bulk", x + width + 8, capacity.Totals.Word10, capacity.Word10Capacity, Ice);
        }
        Gauges(194, -14, 232, inventory.Carried);

        var targets = new System.Collections.Generic.List<(Control control, Func<ushort, Action> move)>();
        void Bind(Control control, ushort handle, Func<ushort, Action> move)
        {
            targets.Add((control, move));
            Variant Drag(Vector2 point)
            {
                if (handle == 0) return default;
                var preview = new TextureRect { Texture = ((Button)control).Icon, Scale = new(1.4f, 1.4f) };
                preview.TreeExiting += () =>
                {
                    foreach (var target in targets)
                        if (IsInstanceValid(target.control)) target.control.SelfModulate = Colors.White;
                    if (IsInstanceValid(hint)) hint.Text = help;
                };
                control.SetDragPreview(preview);
                foreach (var target in targets)
                    target.control.SelfModulate = target.move(handle) == null ? Ink("728296") : new Color(1.45f, 2f, 1.8f);
                bool onFloor = state.Ground.Any(i => i.Handle == handle);
                hint.Text = Replacement(handle) ? "Drop on the equipped pack at the bottom left to change packs and transfer your items."
                    : onFloor && state.Ground.Length == 1 && Kind(handle).IsPack && HandEmpty ? "Take this pack in your free hand, then drop it on the equipped pack at the bottom left."
                    : onFloor && state.Ground.Length > 1
                    ? "Drop on your pack to pick up the whole pile. Esc cancels."
                    : !onFloor && Kind(handle).Kind == 6 && Worn(2) is { } weapon && weapon.Handle != handle && CanWield(handle)
                    ? $"Drop on {weapon.Name} to replace it. Changing weapons takes two actions. Esc cancels."
                    : control.AccessibilityName + "   ·   Release on a highlighted destination. Esc cancels.";
                return (int)handle;
            }
            bool Accept(Vector2 point, Variant data) => data.VariantType == Variant.Type.Int && move(data.AsUInt16()) != null;
            void Drop(Vector2 point, Variant data)
            {
                var action = move(data.AsUInt16());
                if (action == null) return;
                Guard(() =>
                {
                    action();
                    if (!overlay.Visible && state.DeathReason == null && view.Actors.Length == 0 && state.Casting == null)
                        InventoryScreen(log.Text);
                });
            }
            control.SetDragForwarding(Callable.From<Vector2, Variant>(Drag),
                Callable.From<Vector2, Variant, bool>(Accept), Callable.From<Vector2, Variant>(Drop));
        }

        Action ToPack(ushort handle)
        {
            if (state.Equipment.FirstOrDefault(g => g.Handle == handle) is { CanRemove: true } gear)
                return () => Remove(gear.Slot);
            if (OnBelt(handle))
                return () => Apply(game.TransferItem(handle, "bag"));
            return state.Ground.Any(i => i.Handle == handle) ? Pickup : null;
        }
        Action ToFloor(ushort handle) => game != null && state.Bag.Any(i => i.Handle == handle)
            ? () => Apply(game.Drop(handle)) : null;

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
            button.AccessibilityDescription = description;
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
            button.MouseEntered += () => { if (!GetViewport().GuiIsDragging()) hint.Text = description; };
            button.MouseExited += () => { if (!GetViewport().GuiIsDragging()) hint.Text = help; };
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
            var gear = Worn(slot);
            string text = gear?.Name ?? label;
            string desc = gear == null ? $"{label}   ·   Empty" : $"{label}   ·   {gear.Name}";
            Action action = null;
            if (gear != null)
            {
                if (slot == 7 && Kind(gear.Handle).IsPack ||
                    game != null && (gear.CanOpen || state.UseMenu?.Any(u => u.Handle == gear.Handle) == true))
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
            Bind(button, gear is { CanRemove: true } ? gear.Handle : (ushort)0, handle =>
            {
                var item = state.Bag.FirstOrDefault(i => i.Handle == handle);
                if (slot == 7)
                {
                    if (gear != null) return null;
                    if (item != null) return game != null ? () => Apply(game.TransferItem(handle, "hand")) : () => Refresh(second.Equip(handle, 7).Message);
                    if (game != null && (OnBelt(handle) || state.Equipment.Any(g => g.Handle == handle && g.CanRemove)))
                        return () => Apply(game.TransferItem(handle, "hand"));
                    return HandEmpty && state.Ground is [var single] && single.Handle == handle ? TakeInHand : null;
                }
                if (Kind(handle).Kind != kind) return null;
                if (item == null && HeldItem?.Handle != handle && !OnBelt(handle)) return null;
                if (slot == 2) return CanWield(handle) ? () => Equip(handle, slot) : null;
                if (gear != null || item != null && item.EquipmentSlots?.Contains(slot) != true) return null;
                return () => Equip(handle, slot);
            });
            if (gear != null) EditOnRightClick(button, () => ManageGear(gear));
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
        bool Replacement(ushort handle) => Kind(handle).IsPack &&
            (HeldItem?.Handle == handle || state.Bag.Any(i => i.Handle == handle));
        var packLabel = Tile(board, inventory.PackName ?? "No pack", GearIcon(new ItemKind(16, 0)),
            "Drop a replacement pack here or click to change packs.", () =>
            {
                var choices = Sheet("Change pack", Inventory);
                if (HeldItem is { } held && Replacement(held.Handle)) PackOption(choices, held.Handle, held.Name);
                foreach (var item in state.Bag.Where(i => Replacement(i.Handle))) PackOption(choices, item.Handle, item.Name);
                Caption(choices, "Choose a pack from your inventory or free hand. At a shop, select a pack and choose Buy and equip.");
                Link(choices, "Back", Inventory);
            });
        packLabel.Name = "PackSlot";
        Bind(packLabel, 0, handle => Replacement(handle) ? () => ChangePack(handle) : ToPack(handle));
        packLabel.Position = new(0, 510); packLabel.Size = new(117, 90);
        var purse = Tile(board, $"{state.Wallet:N0} cp", GearIcon(new ItemKind(18, 0)), "Purse   ·   Copper on hand", null);
        purse.Position = new(492, 510); purse.Size = new(117, 90);
        PaperDoll(board, inventory.Name);

        GridContainer Storage(string title, string detail, int y, int height, string empty, Func<ushort, Action> drop = null)
        {
            Title(title, 635, y, 493, detail);
            int tools = title == "PACK" ? 50 : 0;
            var scroll = new ScrollContainer { Position = new(635, y + 30 + tools), Size = new(493, height - tools),
                FollowFocus = true, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
            scroll.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = Ink("0a1621") });
            board.AddChild(scroll);
            scroll.Name = title;
            if (drop != null) Bind(scroll, 0, drop);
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
        var floor = Storage("FLOOR", state.Ground.Length > 1 ? "Select any item to pick up the pile" : "At your feet", 0, 94, state.Ground.Length == 0 ? "Nothing on the ground" : null, ToFloor);
        foreach (var item in state.Ground)
            Bind(Tile(floor, item.Name, GearIcon(item.Handle), state.Ground.Length > 1 ? $"Pick up pile   ·   {item.Name}" : $"Pick up   ·   {item.Name}", Pickup), item.Handle, ToFloor);
        if (HandEmpty && state.Ground is [var single])
            Tile(floor, "Take in free hand", GearIcon(new ItemKind(11, 0)), $"Hold   ·   {single.Name}", TakeInHand);
        var bag = Storage("PACK", inventory.Pack is { } p ? LoadText(p) : "", 141, 283, state.Bag.Length == 0 ? "Your pack is empty." : null, ToPack);
        if (inventory.Pack is { } capacity) Gauges(635, 165, 242, capacity);
        if (bag != null)
        {
            var filters = new HBoxContainer();
            Place(board, filters, 635, 176, 493, 38);
            var category = new OptionButton { Name = "PackCategory", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            category.AddItem("All items");
            foreach (var type in state.Bag.Select(i => Category(Kind(i.Handle))).Distinct().Order()) category.AddItem(type);
            filters.AddChild(category);
            var sort = new OptionButton { Name = "PackOrder", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            foreach (var label in new[] { "Pack order", "Name", "Heaviest first", "Bulkiest first" }) sort.AddItem(label);
            filters.AddChild(sort);
            var card = new PanelContainer { Name = "Comparison", Visible = false, Position = new(123, 338), CustomMinimumSize = new(363, 0) };
            var trim = Trim("081621fb", "ac895b");
            trim.SetContentMarginAll(8);
            card.AddThemeStyleboxOverride("panel", trim);
            board.AddChild(card);
            var comparison = new VBoxContainer();
            card.AddChild(comparison);
            var entries = state.Bag.Select(item =>
            {
                void Open() => Inspect(item);
                var button = Tile(bag, item.Name, GearIcon(item.Handle), $"Inspect   ·   {item.Name}", Open);
                Bind(button, item.Handle, ToPack);
                EditOnRightClick(button, Open);
                void Preview()
                {
                    if (GetViewport().GuiIsDragging()) return;
                    ClearChildren(comparison);
                    Compare(comparison, item);
                    card.Show();
                }
                button.FocusEntered += Preview;
                button.MouseEntered += Preview;
                button.FocusExited += card.Hide;
                button.MouseExited += card.Hide;
                return (item, button);
            }).ToArray();
            void Reorder()
            {
                var ordered = sort.Selected switch
                {
                    1 => entries.OrderBy(t => t.item.Name),
                    2 => entries.OrderByDescending(t => Details(t.item.Handle).Weight),
                    3 => entries.OrderByDescending(t => Details(t.item.Handle).Bulk),
                    _ => entries.AsEnumerable()
                };
                int index = 0;
                foreach (var (item, button) in ordered)
                {
                    button.Visible = category.Selected == 0 || Category(Kind(item.Handle)) == category.Text;
                    bag.MoveChild(button, index++);
                }
            }
            sort.ItemSelected += _ => Reorder();
            category.ItemSelected += _ => Reorder();
        }
        var belt = Storage("BELT", inventory.Belt is { } b ? LoadText(b) : "", 476, 94, view.Belt.Length == 0 ? "No belt equipped" : null);
        if (inventory.Belt is { } beltLoad) Gauges(635, 499, 242, beltLoad);
        if (view.Belt.Length == 4) belt.Columns = 4;
        for (ushort i = 0; i < view.Belt.Length; i++)
        {
            ushort slot = i;
            var item = view.Belt[i];
            var name = $"Belt {i + 1}   ·   " + (item?.Name ?? "Empty");
            var button = Tile(belt, name, item == null ? GearIcon(new ItemKind(15, 0)) : GearIcon(item.Handle),
                game == null ? "Belt transfers are unavailable in Act II." : name, game == null ? null : () => BeltSlot(slot), item == null);
            if (game != null) EditOnRightClick(button, () => BeltSlot(slot));
            button.Name = $"BeltSlot{i}";
            if (game != null) Bind(button, item?.Handle ?? 0, handle =>
                item == null && (state.Bag.Any(i => i.Handle == handle) || HeldItem?.Handle == handle ||
                    OnBelt(handle))
                    ? () => Apply(game.TransferItem(handle, "belt", slot)) : null);
        }
    }

    void PackOption(Container list, ushort handle, string name = null)
    {
        string label = name == null ? "Equip pack" : "Equip   ·   " + name;
        Link(list, label, () => ChangePack(handle), GearIcon(handle));
    }

    void ManageGear(GearView gear)
    {
        var list = Sheet(gear.Name, Inventory);
        UseOption(list, gear.Handle);
        if (gear.Slot == 7 && Kind(gear.Handle).IsPack) PackOption(list, gear.Handle);
        if (game != null && gear.CanOpen) Link(list, "Open", () => Apply(game.OpenContainer(gear.Handle)));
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
        Medallion(frame, true);
        PortraitView(frame, new(363, 420), false);
        var title = new Label { Text = $"{(string.IsNullOrWhiteSpace(name) ? "Hero" : name)}   ·   Level {state.Level}",
            Position = new(8, 427), Size = new(347, 32), HorizontalAlignment = HorizontalAlignment.Center,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, Modulate = Ink("ffda99") };
        title.AddThemeFontSizeOverride("font_size", 19);
        frame.AddChild(title);
    }

    static void Medallion(Control frame, bool hero)
    {
        frame.Draw += () =>
        {
            Vector2 center = hero ? new(181, 221) : frame.Size / 2;
            frame.DrawRect(new Rect2(Vector2.Zero, frame.Size), Ink("102535"));
            for (int radius = 164; radius > 0; radius -= 4)
                frame.DrawCircle(center, radius, Ink("153345").Lerp(Ink("34677a"), 1 - radius / 164f));
            foreach (int r in new[] { 143, 155, 164 })
                frame.DrawArc(center, r, 0, Mathf.Tau, 96, Ink("bca57466"), 1, true);
            for (int i = 0; i < 48; i++)
            {
                var ray = Vector2.Up.Rotated(i * Mathf.Tau / 48);
                frame.DrawLine(center + ray * (i % 6 == 0 ? 144 : 156), center + ray * 164, Ink("d4b57b99"), 1, true);
            }
            if (!hero) return;
            frame.DrawSetTransform(new(181, 395), 0, new(1, .19f));
            frame.DrawCircle(Vector2.Zero, 90, Ink("07151f"));
        };
    }

    MeshInstance3D PortraitView(Control frame, Vector2I size, bool bust, ArrayMesh specimen = null)
    {
        var portrait = new SubViewportContainer { Size = size, MouseFilter = Control.MouseFilterEnum.Ignore };
        frame.AddChild(portrait);
        var scene = new SubViewport
        {
            Size = size, OwnWorld3D = true, TransparentBg = true,
            Msaa3D = GetViewport().Msaa3D, RenderTargetUpdateMode = SubViewport.UpdateMode.Once
        };
        portrait.AddChild(scene);
        var lens = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = bust ? 1.24f : 2.13f,
            Position = new(0, bust ? 1.64f : 1.18f, 4), Rotation = new(-.054f, 0, 0) };
        scene.AddChild(lens);
        scene.AddChild(new DirectionalLight3D { RotationDegrees = new(-36, -36, 0), LightColor = Ink("ffdebd"), LightEnergy = 1.25f });
        scene.AddChild(new DirectionalLight3D { RotationDegrees = new(-15, 65, 0), LightColor = Ink("98d8ff"), LightEnergy = .54f });
        scene.AddChild(new DirectionalLight3D { RotationDegrees = new(-22, 139, 0), LightColor = Ink("9ae6ff"), LightEnergy = 2.2f });
        var body = new Node3D { Rotation = new(0, -.14f, 0) };
        scene.AddChild(body);
        var model = new MeshInstance3D { Mesh = specimen ?? HeroMesh() };
        if (specimen != null)
        {
            var bounds = specimen.GetAabb();
            model.Position = -bounds.GetCenter();
            lens.Size = 1.12f * Math.Max(bounds.Size.Y + .06f * bounds.Size.Z, bounds.Size.X + .14f * bounds.Size.Z);
            lens.Position = new(0, .22f, 4);
            frame.GuiInput += e =>
            {
                if (e is not InputEventMouseMotion drag || !drag.ButtonMask.HasFlag(MouseButtonMask.Left)) return;
                body.RotateY(drag.Relative.X * .012f);
                var extent = new Transform3D(body.Basis, Vector3.Zero) * bounds;
                lens.Size = Math.Max(lens.Size, 1.1f * extent.Size.X);
                scene.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
            };
        }
        body.AddChild(model);
        return model;
    }
}
