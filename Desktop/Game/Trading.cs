using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;
using Godot;
using System;
using System.Linq;

public partial class Main
{
    ItemDetails Details(ushort handle) => game?.GetItemDetails(handle) ?? second.GetItemDetails(handle);

    static string Category(ItemKind kind) => kind.Kind switch
    {
        6 => "Weapons", 7 or 8 or 9 or 10 or 11 or 12 or 14 => "Armour",
        13 or 5 => "Jewellery", 1 or 17 => "Supplies", 2 or 3 or 4 => "Magic",
        15 or 16 => "Containers", _ => "Other"
    };

    GearView CompareWith(ushort handle)
    {
        byte kind = Kind(handle).Kind;
        return state.Equipment.FirstOrDefault(g => g.Handle != 0 && g.Handle != handle &&
            g.Slot != 7 && Kind(g.Handle).Kind == kind);
    }

    static void Column(Container row, string text, int width, string color, int size = 14)
    {
        var cell = Caption(row, text, size, color);
        cell.CustomMinimumSize = new(width, 0);
        cell.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
    }

    void Compare(Container parent, ItemView item, bool inspecting = false)
    {
        var current = CompareWith(item.Handle);
        var selected = Details(item.Handle);
        var wearing = current == null ? default : Details(current.Handle);
        bool comparing = current != null;
        var names = Line(parent);
        Column(names, "SELECTED", 75, "b5c6d1", 12);
        Column(names, item.Name, 118, "ffdc9c");
        if (comparing) Column(names, current.Name + " (worn)", 118, "aedbdc");
        void RowValue(string title, string value, string old, int change = 0)
        {
            var row = Line(parent);
            Column(row, title, 75, "adbfca");
            string color = !comparing || change == 0 ? "f0e5ca" : change > 0 ? "8ee3bc" : "ffab91";
            Column(row, value, 118, color);
            if (comparing) Column(row, old, 118, "c7dbea");
        }
        RowValue("Weight", $"{selected.Weight:N0} g", $"{wearing.Weight:N0} g", wearing.Weight.CompareTo(selected.Weight));
        RowValue("Bulk", $"{selected.Bulk:N0} cm³", $"{wearing.Bulk:N0} cm³", wearing.Bulk.CompareTo(selected.Bulk));
        var kind = Kind(item.Handle);
        if (kind.Kind == 6)
        {
            static string Damage(ItemDetails info) => info.MinimumDamage == null ? "Unknown" : $"{info.MinimumDamage}–{info.MaximumDamage}";
            RowValue("Damage", Damage(selected), Damage(wearing),
                selected.MaximumDamage is int a && wearing.MaximumDamage is int b ? a.CompareTo(b) : 0);
            static string Grip(ItemKind k) => k.Variant == 17 ? "Two hands" : "One hand";
            RowValue("Grip", Grip(kind), comparing ? Grip(Kind(current.Handle)) : "");
            if (kind.Variant == 17) Caption(parent, "Requires an empty shield slot.", 14, "f4b496");
        }
        if (selected.Armor != null || wearing.Armor != null)
        {
            static string Armor(ItemDetails d) => !d.Identified ? "Unknown" : $"{d.Armor ?? 0:+#;-#;0}";
            RowValue("Armour", Armor(selected), Armor(wearing), selected.Identified && wearing.Identified ?
                (selected.Armor ?? 0).CompareTo(wearing.Armor ?? 0) : 0);
        }
        if (selected.Capacity is { } load)
            Caption(parent, $"Capacity   {load.WeightCapacity:N0} g   ·   {load.Word10Capacity:N0} cm³", 14, "91d4c1");
        if (!inspecting && CanIdentify(item.Handle))
            Caption(parent, state.Merchant == null ? "Unidentified   ·   Select this item for identification options."
                : item.CanIdentify ? "Select this item on the Identify tab for an appraisal." : $"Ask {Sage} to identify this item.", 14, "f4b496");
    }

    TextureRect Trader(string title, int size)
    {
        int i = title switch
        {
            var t when t.Contains("Blacksmith") => 0,
            var t when t.Contains("General Store") => 1,
            var t when t.Contains("Sage") => 2,
            var t when t.Contains("Junk") || t.Contains("5 and 10") => 3,
            var t when t.Contains("Armor") || t.Contains("Sword") || t.Contains("Weapon") => 4,
            var t when t.Contains("Magic") => 5,
            var t when t.Contains("Alchemy") || t.Contains("Potion") => 6,
            "Temple" => 8,
            _ => 7
        };
        var atlas = GD.Load<Texture2D>("res://Traders.png");
        int w = atlas.GetWidth()/3;
        var texture = new AtlasTexture { Atlas = atlas, Region = new Rect2(i%3*w+4, i/3*w+4, w-8, w-8) };
        return new TextureRect { Texture = texture, CustomMinimumSize = new(size, size),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered };
    }

    void Shop(int tab = 0)
    {
        void Leave() { if (game != null) Apply(game.CloseMerchant()); else ClearOverlay(); }
        var m = state.Merchant;
        var inventory = game?.ReadInventory() ?? second.ReadInventory();
        var list = Sheet(m.Name, Leave);
        list.Name = "Trading";
        list.CustomMinimumSize = new(995, 0);
        var main = Line(list);
        main.AddThemeConstantOverride("separation", 20);
        var side = new VBoxContainer { CustomMinimumSize = new(324, 0) };
        main.AddChild(side);
        side.AddChild(Trader(m.Name, 255));
        long funds = (long)state.Wallet + state.Bank;
        Caption(side, $"Purse   {state.Wallet:N0}     Bank   {state.Bank:N0}", 16, "ffda99");
        var details = new VBoxContainer { CustomMinimumSize = new(324, 225) };
        side.AddChild(details);
        var trade = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        main.AddChild(trade);
        var tabs = Line(trade);
        string[] labels = ["Buy", "Sell", "Identify"];
        for (int i = 0; i < labels.Length; i++)
        {
            int target = i;
            var button = Link(tabs, labels[i], () => Shop(target));
            if (i == tab) MarkSelected(button);
        }
        var search = new LineEdit { PlaceholderText = "Search items", ClearButtonEnabled = true };
        trade.AddChild(search);
        var stock = Scroll(trade, 412);
        var offers = tab switch
        {
            0 => m.Stock,
            1 => state.Bag.Where(i => i.CanSell).ToArray(),
            _ => second?.Snapshot().Merchant?.Appraisals ?? state.Bag.Where(i => i.CanIdentify)
                .Select(i => i with { Price = i.IdentificationFee }).ToArray()
        };
        void Preview(ItemView item)
        {
            ClearChildren(details);
            long balance = funds + (tab == 1 ? (long)item.Price : -(long)item.Price);
            Caption(details, balance < 0 ? $"Short by {-balance:N0} copper" : $"After trade   {balance:N0} copper", 16, balance < 0 ? "ffa582" : "8fe3c4");
            Compare(details, item);
            if (tab == 2 || inventory.Pack is not { } pack) return;
            var load = Details(item.Handle);
            int sign = tab == 0 ? 1 : -1;
            long weight = (long)pack.WeightCapacity - pack.Totals.Weight - sign*(long)load.Weight;
            long bulk = (long)pack.Word10Capacity - pack.Totals.Word10 - sign*(long)load.Bulk;
            Caption(details, weight < 0 || bulk < 0 ? Kind(item.Handle).IsPack ? "Too large to store. Choose Buy and equip." :
                "Insufficient room in your pack." : $"Pack space left   {weight:N0} g   ·   {bulk:N0} cm³", 14,
                weight < 0 || bulk < 0 ? "ffab91" : "aeccda");
        }

        void Trade(ItemView item)
        {
            if (game != null)
            {
                Apply(tab switch { 0 => game.Buy(item.Handle), 1 => game.Sell(item.Handle), _ => game.Identify(item.Handle) });
                return;
            }
            if (tab == 0 && Kind(item.Handle).IsPack) { PackPurchase(item.Handle, item.Price); return; }
            Ask(item.Name, $"{labels[tab]} for {item.Price:N0} copper?", yes =>
            {
                if (!yes) { Shop(tab); return; }
                if (tab == 0) Refresh(string.Join(" ", second.Buy(item.Handle).Messages));
                else if (tab == 1) Refresh(string.Join(" ", second.Sell(item.Handle).Messages));
                else Refresh(string.Join(" ", second.IdentifyAtSage(item.Handle).Messages));
            });
        }
        foreach (var item in offers)
        {
            var button = Link(stock, $"{item.Name}     ·     {item.Price:N0} cp", () => Trade(item), GearIcon(item.Handle));
            button.FocusMode = Control.FocusModeEnum.All;
            button.MouseEntered += () => Preview(item);
            button.FocusEntered += () => Preview(item);
            if (tab != 1 && item.Price > funds)
            {
                button.Disabled = true;
                button.AccessibilityDescription = $"You need {item.Price - funds:N0} more copper.";
            }
        }
        var empty = Caption(stock, tab == 2 ? "No appraisals available." : "No items to trade.", 16, "adbfca");
        void Filter(string text)
        {
            int count = 0;
            for (int i = 0; i < offers.Length; i++)
            {
                bool show = offers[i].Name.Contains(text.Trim(), StringComparison.OrdinalIgnoreCase);
                stock.GetChild<Button>(i).Visible = show;
                if (show && count++ == 0) Preview(offers[i]);
            }
            empty.Visible = count == 0;
            if (count == 0) ClearChildren(details);
        }
        search.TextChanged += Filter;
        Filter("");
        if (!string.IsNullOrWhiteSpace(Message)) Caption(list, Message, 15, "aedbdc").MaxLinesVisible = 2;
        Link(list, "Leave", Leave);
    }
}
