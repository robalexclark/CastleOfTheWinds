using Godot;
using CastleOfTheWinds.Runtime;
using System;
using System.Linq;

public partial class Main
{
    bool Reduced => (bool)prefs.GetValue("play", "motion", false);
    void Step(int action)
    {
        if (state.Casting != null) return;
        if (second == null) Apply(game.Step(action));
        else Refresh(second.Move((ushort)action).Message);
    }

    const string SearchLabel = "F    Search nearby";
    const string SearchHint = "Search your square and its neighbours for secret doors and traps. This takes time. Enemies can interrupt you.";

    void Search()
    {
        if (state.Casting != null)
        {
            log.Text = "Finish or cancel casting before searching.";
            return;
        }
        Step(42);
        if (string.IsNullOrWhiteSpace(log.Text)) log.Text = "You search nearby and find nothing this time.";
    }

    void Site(Vector2I cell, bool trap)
    {
        if (second != null) Refresh(second.SiteAction((ushort)(trap ? 53 : 24), cell.X, cell.Y).Message);
        else if (!trap) Apply(game.InteractDoor(24, cell.X, cell.Y));
        else
        {
            game.BeginDisarm(cell.X, cell.Y);
            try { Apply(game.ResolveDisarm(cell.X, cell.Y)); }
            catch { if (game.Snapshot().Disarm != null) game.CancelDisarm(); throw; }
        }
    }

    void Travel()
    {
        var list = Sheet(Location, ClearOverlay);
        Caption(list, $"Position   {state.X}, {state.Y}     ·     {Chapter}     ·     Turn clock   {state.Clock}", 16, "91d4c1");
        Caption(list, "Click explored ground to walk there. Esc stops you. Use the arrows for a single step. Diagonals use Home, End, Page Up and Page Down. Right-click a tile for doors, traps and spells.");
        Link(list, SearchLabel, Search, SpellIcon(10)).TooltipText = SearchHint;
        Link(list, "Wait one turn", () => Step(40));
        var rest = Line(list);
        Link(rest, "Rest for health", () => Step(59));
        Link(rest, "Rest for mana", () => Step(80));
        if (game != null) Link(list, "Drink from fountain", () => Apply(game.DrinkFromFountain()));
        Link(list, "Return", ClearOverlay);
    }

    void Character()
    {
        var list = Sheet("Character", ClearOverlay);
        if (game != null)
        {
            var details = game.OpenCharacterDetails().CharacterDetails;
            game.ResolveCharacterDetails(null);
            Caption(list, details.Name, 22);
            foreach (var a in details.Attributes) Caption(list, $"{a.Label}   {a.Current}     /     Base   {a.Base}", 16, "86dacb");
            var fields = Scroll(list, 256);
            foreach (var f in details.Fields) Caption(fields, $"{f.Label}   {f.Value}");
        }
        else
        {
            var s = second.Snapshot();
            Caption(list, s.Stats.Name, 22);
            Caption(list, $"Level   {s.CharacterLevel}     ·     Experience   {s.Experience}\nArmor   {s.Stats.Armor}     ·     Speed   {s.Stats.Speed}\nWeight   {s.Stats.Weight} / {s.Stats.RatedWeight}");
        }
        Link(list, "Return", ClearOverlay);
    }

    void Pickup()
    {
        if (game != null) Apply(game.Pickup());
        else Refresh(string.Join(" ", second.Pickup().Messages));
    }

    bool CanEquip(ItemView item) => game?.CanAutoEquip(item) ?? item.CanEquip;

    void Equip(ushort handle)
    {
        if (game != null) Apply(game.Equip(handle));
        else Refresh(second.Equip(handle).Message);
    }
    void Remove(ushort slot)
    {
        if (game != null) Apply(game.Unequip(slot));
        else Refresh(second.Unequip(slot).Message);
    }

    GearView HeldItem => state.Equipment.FirstOrDefault(i => i.Slot == 7 && i.Handle != 0);
    bool HandEmpty => game != null && HeldItem == null;
    static string ReturnLabel(GearView item) => "Free hand   ·   Return to pack   ·   " + item.Name;

    void BeltSlot(ushort slot)
    {
        var list = Sheet($"Belt slot {slot + 1}", Inventory);
        if (view.Belt[slot] is { } held)
            Link(list, "Return to pack   ·   " + held.Name, () => Apply(game.TransferItem(held.Handle, "bag")), GearIcon(held.Handle));
        else
        {
            Caption(list, state.Bag.Length == 0 ? "Your pack is empty." : "Choose an item from your pack.");
            var choices = Scroll(list, 350);
            foreach (var item in state.Bag)
                Link(choices, "Store   ·   " + item.Name, () => Apply(game.TransferItem(item.Handle, "belt", slot)), GearIcon(item.Handle));
        }
        Link(list, "Back", Inventory);
    }

    string UseLabel(ushort handle) => Kind(handle).Kind switch
    {
        1 => "Drink",
        2 => "Read",
        17 => "Eat",
        _ => "Use"
    };

    void UseCarried(UseMenuView item)
    {
        var result = game.UseSelection(item.SelectionIndex);
        if (result.Casting?.Phase == "animation") { ClearOverlay(); FinishSpell(result, null); }
        else Apply(result);
    }

    void TakeInHand() => Apply(game.TakeFloorItemToFreeHand());

    void Inventory()
    {
        var list = Sheet("Inventory", ClearOverlay);
        Caption(list, $"Purse    {state.Wallet}       ·       Bank    {state.Bank}", 16, "85d4bf");
        var entries = Scroll(list, 450);
        Caption(entries, "EQUIPPED", 15);
        foreach (var item in state.Equipment.Where(i => i.Handle != 0))
            Link(entries, item.Slot == 7 ? ReturnLabel(item) : $"{item.Label}    ·    {item.Name}", () => Remove(item.Slot), GearIcon(item.Handle)).Disabled = !item.CanRemove;
        foreach (var item in state.Equipment.Where(i => i.CanOpen && game != null))
            Link(entries, "Open   ·   " + item.Name, () => Apply(game.OpenContainer(item.Handle)), GearIcon(item.Handle));
        foreach (var item in state.UseMenu ?? [])
            Link(entries, $"{UseLabel(item.Handle)}   ·   {item.Name}", () => UseCarried(item), GearIcon(item.Handle)).Disabled = !item.Enabled;
        for (ushort i = 0; i < view.Belt.Length; i++)
        {
            ushort slot = i;
            var item = view.Belt[i];
            Link(entries, $"Belt {i + 1}   ·   " + (item?.Name ?? "Empty"), () => BeltSlot(slot),
                item == null ? null : GearIcon(item.Handle)).Disabled = game == null;
        }
        Caption(entries, "PACK", 15);
        if (state.Bag.Length == 0) Caption(entries, "Your pack is empty.");
        foreach (var item in state.Bag)
            Link(entries, item.Name, () => Inspect(item), GearIcon(item.Handle));
        if (state.Ground.Length > 0)
        {
            Caption(entries, "AT YOUR FEET", 15);
            foreach (var item in state.Ground) Link(entries, item.Name, Pickup, GearIcon(item.Handle));
            if (HandEmpty && state.Ground.Length == 1)
                Link(entries, "Take in free hand", TakeInHand, GearIcon(state.Ground[0].Handle));
        }
        Link(list, "Return", ClearOverlay);
    }

    void Inspect(ItemView item)
    {
        var list = Sheet(item.Name, Inventory);
        if (CanEquip(item)) Link(list, "Equip", () => Equip(item.Handle));
        if (second != null && item.CanUse) Link(list, UseLabel(item.Handle), () => Refresh(second.Use(item.Handle).Message));
        if (game != null)
        {
            if (Kind(item.Handle).Kind is >= 1 and <= 4 or 17)
            {
                Caption(list, HandEmpty
                    ? $"Move this item to your free hand, then choose {UseLabel(item.Handle)}. Both actions take time and nearby enemies can attack."
                    : "Your free hand is occupied. Return the held item to your pack first.");
                Link(list, "Hold in free hand", () => Apply(game.TransferItem(item.Handle, "hand")), GearIcon(item.Handle)).Disabled = !HandEmpty;
            }
            if (item.CanOpen) Link(list, "Open", () => Apply(game.OpenContainer(item.Handle)));
            Link(list, "Drop", () => Apply(game.Drop(item.Handle)));
        }
        Link(list, "Back", Inventory);
    }

    void Ask(string title, string text, Action<bool> respond)
    {
        var list = Sheet(title, () => respond(false)); Caption(list, text);
        var buttons = Line(list);
        Link(buttons, "Accept", () => respond(true));
        Link(buttons, "Decline", () => respond(false));
    }

    void Shop()
    {
        void Leave() { if (game != null) Apply(game.CloseMerchant()); else ClearOverlay(); }
        var m = state.Merchant;
        var list = Sheet(m.Name, Leave);
        Caption(list, $"Purse   {state.Wallet}      ·      Bank   {state.Bank}", 16, "84d5cd");
        if (!string.IsNullOrEmpty(log.Text)) Caption(list, log.Text, 15).MaxLinesVisible = 2;
        var stock = Scroll(list, 414);
        Caption(stock, "BUY", 15);
        foreach (var item in m.Stock)
            Link(stock, $"{item.Name}    ·    {item.Price}", () =>
            {
                if (game != null) Apply(game.Buy(item.Handle)); else Refresh(string.Join(" ", second.Buy(item.Handle).Messages));
            }, GearIcon(item.Handle));
        Caption(stock, "YOUR ITEMS", 15);
        foreach (var item in state.Bag)
        {
            if (item.CanSell) Link(stock, $"Sell   ·   {item.Name}    ·    {item.Price}", () =>
            {
                if (game != null) Apply(game.Sell(item.Handle)); else Refresh(string.Join(" ", second.Sell(item.Handle).Messages));
            }, GearIcon(item.Handle));
            if (item.CanIdentify) Link(stock, "Identify   ·   " + item.Name, () =>
            {
                if (game != null) Apply(game.Identify(item.Handle)); else Refresh(string.Join(" ", second.IdentifyAtSage(item.Handle).Messages));
            }, GearIcon(item.Handle));
        }
        if (second?.Snapshot().Merchant is { } shop)
            foreach (var item in shop.Appraisals)
                Link(stock, $"Identify   ·   {item.Name}    ·    {item.Price}", () => Refresh(string.Join(" ", second.IdentifyAtSage(item.Handle).Messages)), GearIcon(item.Handle));
        Link(list, "Leave", Leave);
    }

    void Temple(ChurchView church)
    {
        if (church.Confirmation is { } prompt) { Ask(church.Name, prompt.Text, yes => Apply(game.ResolveChurchServiceConfirmation(yes))); return; }
        if (church.SelectingRemoveCurseTarget)
        {
            var targets = Sheet(church.Name);
            foreach (var item in church.RemoveCurseTargets ?? []) Link(targets, item.Name, () => Apply(game.ResolveChurchRemoveCurseTarget(item.Handle)), GearIcon(item.Handle));
            Link(targets, "Cancel", () => Apply(game.ResolveChurchRemoveCurseTarget(null))); return;
        }
        void Leave() => Apply(game.CloseChurch());
        var list = Sheet(church.Name, Leave);
        Caption(list, $"Purse    {state.Wallet}      ·      Bank    {state.Bank}", 16, "84d5cd");
        var entries = Scroll(list, 408);
        foreach (var s in church.Services) Link(entries, $"{s.Name}    ·    {s.Price}", () => Apply(game.UseChurchService(s.Id))).Disabled = !s.Enabled;
        Link(list, "Leave", Leave);
    }

    void Pending()
    {
        if (state.Ending?.Phase == "save")
        {
            var ending = Sheet("The next chapter"); Caption(ending, state.Ending.Text);
            Link(ending, "Save your victory and continue to Act II", Handoff);
            Link(ending, "Main menu", TitleScreen); return;
        }
        if (state.Story is { } story)
        {
            var page = Sheet(story.Title ?? Chapter);
            Caption(Scroll(page, 430), story.Text, 18);
            Link(page, "Continue", () =>
            {
                if (second != null) { second.AdvanceStory(); Refresh(""); }
                else Apply(game.CloseStory());
            }); return;
        }
        if (state.DeathReason != null || state.Terminal != null)
        {
            var end = Sheet(state.Terminal?.Winner == true ? "Victory" : "Your journey has ended");
            Caption(end, state.DeathReason ?? state.Terminal?.Reason ?? state.Message);
            Link(end, "Load checkpoint", Reload); Link(end, "Main menu", TitleScreen); return;
        }
        if (state.SpellChoice is { } choice)
        {
            var list = Sheet("Learn a spell");
            var options = Scroll(list, 398);
            foreach (var s in choice.Choices) Link(options, s.Name, () =>
            {
                if (game != null) Apply(game.ChooseSpell(s.Index)); else Refresh(string.Join(" ", second.ChooseLevelUpSpell(s.Index).Messages));
            }, SpellIcon(s.Index)); return;
        }
        if (state.QuantitySelection is { } q)
        {
            var list = Sheet(q.Name); Caption(list, $"Quantity   ·   Maximum {q.Maximum}");
            var input = new LineEdit { Text = q.DefaultText }; list.AddChild(input);
            Link(list, "Confirm", () => Apply(game.ResolveQuantitySelection(input.Text)));
            Link(list, "Cancel", () => Apply(game.ResolveQuantitySelection(null))); return;
        }
        if (state.SelectionConfirmation is { } selected)
        {
            Ask(selected.Title, selected.Text, yes =>
            {
                if (state.Church != null) Apply(game.ResolveChurchRemoveCurseTarget(null, true, yes));
                else if (state.Casting.SpellIndex == 10) Apply(game.SelectIdentifyItem(state.Casting.Id, null, true, yes));
                else Apply(game.SelectRemoveCurseItem(state.Casting.Id, null, true, yes));
            }); return;
        }
        if (state.Purchase is { } purchase) { Ask(purchase.Title, purchase.Text, yes => Apply(game.ResolvePurchase(yes))); return; }
        if (state.Identification is { } id) { Ask(id.Title, id.Text, yes => Apply(game.ResolveIdentification(yes))); return; }
        if (state.JunkSale is { } sale)
        {
            if (sale.IdentificationNotice) { var l = Sheet(sale.Title); Caption(l, sale.Text); Link(l, "Continue", () => Apply(game.AcknowledgeJunkSale())); }
            else Ask(sale.Title, sale.Text, yes => Apply(game.ResolveJunkSale(yes))); return;
        }
        if (state.BankDeposit is { } bank)
        {
            if (bank.Deposited) { var l = Sheet(bank.Title); Caption(l, bank.Text); Link(l, "Continue", () => Apply(game.CloseBankDeposit())); }
            else Ask(bank.Title, bank.Text, yes => Apply(game.ResolveBankDeposit(yes))); return;
        }
        if (state.Church != null) { Temple(state.Church); return; }
        if (state.Merchant != null) { Shop(); return; }
        if (state.Container is { } bag)
        {
            var list = Sheet(bag.Name);
            var items = Scroll(list, 380);
            foreach (var item in bag.Items) Link(items, "Take   ·   " + item.Name, () => Apply(game.TakeFromContainer(item.Handle)), GearIcon(item.Handle));
            Link(list, "Close", () => Apply(game.CloseContainer())); return;
        }
        if (state.Casting is { Phase: "confirmation" } cast)
            Ask(cast.Title ?? "Cast spell", cast.Text ?? "Continue?", yes => { ClearOverlay(); FinishSpell(game.ConfirmCast(cast.Id, yes), null); });
        else if (state.Casting?.Phase == "item-selection") Book();
        else if (second?.Snapshot().Targeting != null) state = state with { Casting = new(Guid.Empty, "target", 0, state.X, state.Y, [], SpellIndex: secondSpell) };
    }

    int secondSpell;
    void CastSecond(int spell, Vector2I? target)
    {
        secondSpell = spell;
        if (spell is 10 or 17)
        {
            var list = Sheet("Choose an item", ClearOverlay);
            var items = Scroll(list, 320);
            foreach (var item in (spell == 10 ? state.IdentifyTargets : state.RemoveCurseTargets) ?? [])
                Link(items, item.Name, () => Refresh(second.CastSpell(spell, item.Handle).Message), GearIcon(item.Handle));
            Link(list, "Cancel", ClearOverlay); return;
        }
        var result = second.CastSpell(spell);
        Refresh(result.Message);
        if (state.Casting != null && target is { } tile) Shoot(tile);
    }
    void CancelAim()
    {
        if (game != null) Apply(game.CancelTarget(state.Casting.Id));
        else if (second.Snapshot().Targeting == "clairvoyance") Refresh(second.CancelClairvoyanceTarget().Message);
        else Refresh(second.CancelSpellTarget().Message);
    }
}
