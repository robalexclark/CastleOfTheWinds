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
            Message = "Finish or cancel casting before searching.";
            return;
        }
        Step(42);
        if (string.IsNullOrWhiteSpace(Message)) Message = "You search nearby and find nothing this time.";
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
        Caption(list, "Click explored ground to walk there. Esc stops you. Use the arrows for a single step. Diagonals use Home, End, Page Up and Page Down. Right-click for doors, stairs, traps and spell shortcuts. Hold Alt to show loot. Rotate with Q / E or right drag. Zoom with the wheel.");
        var options = Line(list);
        Link(options, "M    Map", ShowMap);
        Link(options, "C    Character", Character);
        Link(options, "Esc    Menu", TitleScreen);
        Link(list, SearchLabel, Search, SpellIcon(10)).AccessibilityDescription = SearchHint;
        Link(list, "Wait one turn", () => Step(40));
        var rest = Line(list);
        Link(rest, "Rest for health", () => Step(59));
        Link(rest, "Rest for mana", () => Step(80));
        if (game != null) Link(list, "Drink from fountain", () => Apply(game.DrinkFromFountain()));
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
            string[] attributes = ["Strength", "Intelligence", "Constitution", "Dexterity"];
            for (int i = 0; i < attributes.Length; i++)
                Caption(list, $"{attributes[i]}   {s.Attributes[i + 4]}     /     Base   {s.Attributes[i]}", 16, "86dacb");
            Caption(list, $"Level   {s.CharacterLevel}     ·     Experience   {s.Experience}\nArmor   {s.Stats.Armor}     ·     Speed   {s.Stats.Speed}\nWeight   {s.Stats.Weight} / {s.Stats.RatedWeight}");
        }
    }

    void Pickup()
    {
        if (game != null) Apply(game.Pickup());
        else Refresh(string.Join(" ", second.Pickup().Messages));
    }

    GearView Worn(int slot) => state.Equipment.FirstOrDefault(g => g.Slot == slot && g.Handle != 0);
    bool CanWield(ushort handle) => Worn(2) is not { CanRemove: false } &&
        (game?.CanWieldWeapon(handle) ?? second.CanWieldWeapon(handle));

    bool CanEquip(ItemView item) => Kind(item.Handle) switch
    {
        { IsPack: true } => true,
        { Kind: 6 } => CanWield(item.Handle),
        _ => game?.CanAutoEquip(item) ?? item.CanEquip
    };

    void SelectPackItem(ItemView item)
    {
        if (Kind(item.Handle).IsPack || !CanEquip(item) || Kind(item.Handle).Kind == 6 && Worn(2) != null) Inspect(item);
        else Equip(item.Handle);
    }

    bool OnBelt(ushort handle) => view.Belt.Any(i => i?.Handle == handle);

    static string NoWeaponSpace(GearView weapon) =>
        $"No room for {weapon.Name}. Empty your free hand or make space in your pack first.";

    void Equip(ushort handle, ushort? slot = null)
    {
        var health = state.Health;
        var enemies = view.Actors.Length;
        bool CanContinue() => state.Health >= health && view.Actors.Length <= enemies &&
            (state.Bag.Any(i => i.Handle == handle) || HeldItem?.Handle == handle || OnBelt(handle));

        if (state.Ground.Any(i => i.Handle == handle))
        {
            if (HandEmpty && state.Ground.Length == 1) TakeInHand();
            else Pickup();
            if (overlay.Visible || state.DeathReason != null || !CanContinue()) return;
        }
        string handNotice = null;
        if (Kind(handle).Kind == 6 && Worn(2) is { } old)
        {
            if (game != null && !game.EquippedWeaponFitsPack())
            {
                if (!HandEmpty)
                {
                    error.Text = NoWeaponSpace(old);
                    return;
                }
                Apply(game.TransferItem(old.Handle, "hand"));
                if (HeldItem?.Handle == old.Handle) handNotice = $"{old.Name} is in your free hand.";
            }
            else Remove(2);
            // Each half costs a turn. Don't queue the second action across an interruption.
            if (overlay.Visible || state.DeathReason != null) return;
            if (Worn(2) != null)
            {
                if (string.IsNullOrWhiteSpace(Message)) Message = $"Could not return {old.Name} to your pack.";
                return;
            }
            if (!CanContinue())
            {
                Message += "\n" + (handNotice ?? $"{old.Name} is in your pack.") + " Equip the new weapon when ready.";
                return;
            }
        }
        if (second != null)
        {
            if (slot == null && Kind(handle).Kind == 13)
                slot = state.Bag.First(i => i.Handle == handle).EquipmentSlots.First();
            Refresh(second.Equip(handle, slot).Message);
        }
        else if (HeldItem?.Handle == handle || OnBelt(handle))
            Apply(game.TransferItem(handle, "equipment", slot));
        else Apply(game.Equip(handle, slot));
        if (handNotice != null) Message = (Message + "\n" + handNotice).Trim();
    }

    void Remove(ushort slot)
    {
        if (game != null) Apply(game.Unequip(slot));
        else Refresh(second.Unequip(slot).Message);
    }

    GearView HeldItem => Worn(7);
    bool HandEmpty => game != null && HeldItem == null;
    static string ReturnLabel(GearView item) => "Free hand   ·   Return to pack   ·   " + item.Name;

    void TransferBelt(ushort handle, ushort? slot = null)
    {
        if (second != null) Refresh(second.TransferBeltItem(handle, slot).Message);
        else Apply(game.TransferItem(handle, slot.HasValue ? "belt" : "bag", slot));
    }

    void BeltSlot(ushort slot)
    {
        var list = Sheet($"Belt slot {slot + 1}", Inventory);
        if (view.Belt[slot] is { } held)
        {
            IdentifyOption(list, held.Handle);
            UseOption(list, held.Handle);
            if (second?.ItemUseHint(held.Handle) is { Length: > 0 } hint) Caption(list, hint);
            Link(list, "Return to pack   ·   " + held.Name, () => TransferBelt(held.Handle), GearIcon(held.Handle));
        }
        else
        {
            Caption(list, state.Bag.Length == 0 ? "Your pack is empty." : "Choose an item from your pack.");
            var choices = Scroll(list, 350);
            foreach (var item in state.Bag)
                Link(choices, "Store   ·   " + item.Name, () => TransferBelt(item.Handle, slot), GearIcon(item.Handle));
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
        if (second != null) { UseSecond(item.Handle); return; }
        var result = game.UseSelection(item.SelectionIndex);
        if (result.Casting?.Phase == "animation") { ClearOverlay(); FinishSpell(result, null); }
        else Apply(result);
    }

    void UseSecond(ushort handle)
    {
        int spell = second.ItemTargetSpell(handle);
        if (spell is 10 or 17)
        {
            var list = Sheet(spell == 10 ? "Choose an item to identify" : "Choose a cursed item", ClearOverlay);
            var targets = Scroll(list, 320);
            foreach (var item in (spell == 10 ? state.IdentifyTargets : state.RemoveCurseTargets) ?? [])
                if (item.Handle != handle)
                    Link(targets, item.Name, () => Refresh(second.Use(handle, item.Handle).Message), GearIcon(item.Handle));
            if (targets.GetChildCount() == 0) Caption(targets, "No eligible items.");
            Link(list, "Cancel", ClearOverlay);
            return;
        }
        Refresh(second.Use(handle).Message);
    }

    void TakeInHand() => Apply(game.TakeFloorItemToFreeHand());

    bool CanIdentify(ushort handle) => state.IdentifyTargets?.Any(i => i.Handle == handle) == true;
    string Sage => second == null ? "Snorri the Sage in the village" : "Geirmund the Sage in the keep";

    void IdentifyOption(Container list, ushort handle)
    {
        if (!CanIdentify(handle)) return;
        var spell = state.Spells.FirstOrDefault(s => s.Index == 10);
        bool ready = spell != null && ReadyToCast(spell);
        if (spell != null)
        {
            Link(list, $"Cast Identify   ·   {Cost(spell)}", () =>
            {
                Cast(10, item: handle);
                if (!overlay.Visible && state.Casting == null && view.Actors.Length == 0 &&
                    state.Bag.FirstOrDefault(i => i.Handle == handle) is { } result && !CanIdentify(handle))
                    Inspect(result);
            }, SpellIcon(10)).Disabled = !ready;
        }
        string reason = spell == null ? "You haven't learned Identify."
            : ready ? "Casting takes time and can be interrupted."
            : spell.ManaCost > state.Mana ? $"You need {spell.ManaCost - state.Mana} more mana."
            : "Identify is unavailable right now.";
        Caption(list, $"{reason} For a paid appraisal, take this item in your pack to {Sage} and choose Identify.", 15, "f4c08a");
    }

    void Inspect(ItemView item)
    {
        var list = Sheet(item.Name, Inventory);
        Compare(list, item, inspecting: true);
        IdentifyOption(list, item.Handle);
        var kind = Kind(item.Handle);
        if (kind.IsPack) PackOption(list, item.Handle);
        else if (CanEquip(item))
        {
            if (kind.Kind == 6 && Worn(2) is { } old)
            {
                Caption(list, "Changing weapons takes two actions. Taking damage or spotting more enemies can interrupt the change.");
                if (game != null && !game.EquippedWeaponFitsPack())
                    Caption(list, HandEmpty ? $"Your pack is too full. {old.Name} will go into your free hand."
                        : NoWeaponSpace(old));
                Link(list, "Equip   ·   Replace " + old.Name, () => Equip(item.Handle), GearIcon(item.Handle));
            }
            else Link(list, "Equip", () => Equip(item.Handle));
        }
        else if (kind.Kind == 6)
            Caption(list, kind.Variant == 17 && Worn(5) != null ? "Remove your shield to wield a two-handed sword." :
                Worn(2) is { CanRemove: false } weapon ? $"You cannot remove {weapon.Name} right now." : "This weapon cannot be equipped right now.");
        if (second != null && item.CanUse) Link(list, UseLabel(item.Handle), () => UseSecond(item.Handle));
        else if (second?.ItemUseHint(item.Handle) is { Length: > 0 } hint) Caption(list, hint);
        if (game != null)
        {
            if (kind.Kind is >= 1 and <= 4 or 17)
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

    void ChangePack(ushort handle, bool buying = false)
    {
        string message;
        try
        {
            if (game != null)
                message = (buying ? game.ResolvePurchase(true, equipPack: true) : game.EquipPack(handle)).Message;
            else message = buying ? string.Join(" ", second.Buy(handle, equipPack: true).Messages) : second.EquipPack(handle).Message;
        }
        catch (ArgumentException error)
        {
            if (buying && game != null) game.ResolvePurchase(false);
            message = error.Message;
        }
        Refresh(message);
    }

    void PackPurchase(ushort handle, uint price)
    {
        void Cancel() { if (game != null) Apply(game.ResolvePurchase(false)); else Shop(); }
        var item = state.Merchant.Stock.First(i => i.Handle == handle);
        var list = Sheet($"{item.Name}   ·   {price} copper", Cancel);
        Caption(list, "Equipping this pack transfers your items and keeps the old pack inside it or in your free hand.");
        Link(list, "Buy and equip", () => ChangePack(handle, buying: true), GearIcon(handle));
        Link(list, "Buy only", () =>
        {
            if (game != null) Apply(game.ResolvePurchase(true));
            else Refresh(string.Join(" ", second.Buy(handle).Messages));
        });
        Link(list, "Decline", Cancel);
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
        list.AddChild(Trader("Temple", 126));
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
            Caption(Scroll(page, 430), story.Text, ReadingSize);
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
            var list = Sheet($"Level {choice.Level}   ·   Learn a spell");
            list.CustomMinimumSize = new(740, 0);
            if (levelGain != null) Caption(list, levelGain, 19, "8be0cb");
            Caption(list, "Choose a spell to add to your spellbook.");
            var options = Scroll(list, 418);
            foreach (var s in choice.Choices) Link(options, $"{s.Name}    ·    {School(s.Index)}\n{Lesson(s.Index)}", () =>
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
        if (state.Purchase is { } purchase)
        {
            if (Kind(purchase.Handle).IsPack) PackPurchase(purchase.Handle, purchase.Price);
            else Ask(purchase.Title, purchase.Text, yes => Apply(game.ResolvePurchase(yes)));
            return;
        }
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
    }

    void CastSecond(int spell, Vector2I? target, ushort? itemHandle)
    {
        if (itemHandle == null && spell is (10 or 17))
        {
            var list = Sheet("Choose an item", ClearOverlay);
            var items = Scroll(list, 320);
            foreach (var item in (spell == 10 ? state.IdentifyTargets : state.RemoveCurseTargets) ?? [])
                Link(items, item.Name, () => Refresh(second.CastSpell(spell, item.Handle).Message), GearIcon(item.Handle));
            Link(list, "Cancel", ClearOverlay); return;
        }
        var result = second.CastSpell(spell, itemHandle);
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
