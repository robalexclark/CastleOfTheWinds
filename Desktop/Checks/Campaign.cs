using CastleOfTheWinds.Recovery;
using CastleOfTheWinds.Runtime;

static class Campaign
{
    public static void Verify(NeImage first, NeImage second, byte[] winner)
    {
        void Assert(bool ok, string label)
        {
            if (!ok) throw new Exception(label);
            Console.WriteLine("PASS " + label);
        }
        OpeningGameSession Start(uint seed = 42) => OpeningGameSession.NewCharacter(first, "Eira", [60, 50, 62, 58], true, 0, 0, seed);
        var game = Start();
        var town = game.ResolveTurn();
        Assert(town.State is { Area: 0, X: 13, Y: 17, Female: true } && town.State.Spells.Length == 1 &&
            town.Cells[18 * town.Width + 10].Site?.Contains("Blacksmith") == true, "original village and starting loadout");
        Assert(town.Experience is { Total: 0, Start: 0, Next: 10, Fraction: 0 }, "empty XP bar in the village");
        Assert(new ExperienceView(20, 20, 80).Fraction == 0 && new ExperienceView(50, 20, 80).Fraction == .5 &&
            new ExperienceView(10, 20, 80).Fraction == 0 && new ExperienceView(90, 80, null).Fraction == 1,
            "XP progress within a level, below its starting threshold and at the cap");
        var beforeInventory = game.Save();
        // Act I advances its save state on each write, so compare the first write of two identical loads.
        var inspected = OpeningGameSession.Load(first, beforeInventory, 42);
        var control = OpeningGameSession.Load(first, beforeInventory, 42);
        var inventory = inspected.ReadInventory();
        Assert(inventory.Name == "Eira" && inventory.Carried is { Totals.Weight: 3300, Totals.Word10: 3300, WeightCapacity: 37000 } &&
            inventory.PackName == "Small Pack" && inventory.Pack is { WeightCapacity: 12000, Word10Capacity: 50000 } &&
            inventory.Belt == null && inspected.Save().SequenceEqual(control.Save()), "Act I inventory loads without changing the save");
        TacticalView Walk(string route)
        {
            TacticalView view = null!;
            foreach (var digit in route)
            {
                game.Step(digit - '0');
                view = game.ResolveTurn();
            }
            return view;
        }
        var shop = Walk("7757").State;
        var armor = shop.Merchant!.Stock.First(i => game.GetItemKind(i.Handle) == new ItemKind(7, 1));
        var sword = shop.Merchant.Stock.First(i => game.GetItemKind(i.Handle) == new ItemKind(6, 7));
        Assert(game.CanWieldWeapon(sword.Handle) && !game.CanWieldWeapon(armor.Handle) &&
            shop.Equipment.Any(i => i.Slot == 2 && i.Name.Contains("Dagger")), "weapon compatibility with the starter dagger equipped");
        var blade = game.GetItemDetails(sword.Handle);
        Assert(blade.Weight == 1000 && blade.Bulk == 5000 && blade.MinimumDamage == 1 && blade.MaximumDamage == 6 && game.GetItemDetails(armor.Handle).Armor > 0
            && game.Snapshot().Clock == shop.Clock, "known weapon comparison uses native dice and takes no time");
        game.Buy(armor.Handle);
        Assert(game.ResolveTurn().State.Purchase != null, "shop confirmation");
        game.ResolvePurchase(true);
        game.ResolveTurn();
        game.CloseMerchant();
        game.ResolveTurn();
        game.Equip(armor.Handle);
        game.ResolveTurn();
        var resumed = OpeningGameSession.Load(first, game.Save(), 0);
        var equipped = resumed.ResolveTurn().State;
        Assert(equipped.Wallet == shop.Wallet - armor.Price && equipped.Equipment.Any(i => i.Name == armor.Name)
            && resumed.OpenCharacterDetails().CharacterDetails.Name == "Eira", "purchase, equipment and name survive save");
        game = Start(1);
        game.ResolveTurn();
        var store = Walk("3353").State;
        var potion = store.Merchant.Stock.First(i => i.Name.StartsWith("Elixir"));
        var large = store.Merchant.Stock.First(i => i.Name == "Large Pack");
        game.Buy(potion.Handle);
        game.ResolvePurchase(true);
        game.Buy(large.Handle);
        var ordinary = game.ResolvePurchase(true);
        Assert(ordinary.Wallet == store.Wallet - potion.Price && ordinary.Merchant.Stock.Any(i => i.Handle == large.Handle),
            "buy only leaves an oversized pack at the shop without charging");
        game.Buy(large.Handle);
        game.ResolvePurchase(true, equipPack: true);
        game.CloseMerchant();
        game = OpeningGameSession.Load(first, game.Save(), 42);
        var packed = game.ResolveTurn().State;
        Assert(game.ReadInventory() is { PackName: "Large Pack", Pack.WeightCapacity: 35000 } &&
            packed.Wallet == store.Wallet - large.Price - potion.Price &&
            packed.Bag.Select(i => i.Name).SequenceEqual([potion.Name, "Small Pack"]),
            "buy and equip a larger pack, keeping the contents, price and old pack across reload");
        game.TransferItem(packed.Bag[0].Handle, "hand");
        var occupied = game.ResolveTurn().State;
        var load = game.ReadInventory();
        try
        {
            game.EquipPack(packed.Bag[1].Handle);
            throw new Exception("An oversized old pack needs a free hand.");
        }
        catch (ArgumentException e) when (e.Message.Contains("old pack")) { }
        var refused = game.ResolveTurn().State;
        Assert(game.ReadInventory() == load && refused.Clock == occupied.Clock &&
            refused.Equipment.Single(i => i.Slot == 7).Handle == packed.Bag[0].Handle &&
            refused.Bag.Single().Handle == packed.Bag[1].Handle, "blocked pack exchange preserves gear, contents, load and time");
        game.TransferItem(packed.Bag[0].Handle, "bag");
        game.EquipPack(packed.Bag[1].Handle);
        var hand = game.ResolveTurn().State.Equipment.Single(i => i.Slot == 7);
        Assert(hand.Name == "Large Pack" && game.ReadInventory().PackName == "Small Pack", "oversized previous pack goes into the free hand");
        game.EquipPack(hand.Handle);
        Assert(game.ReadInventory().PackName == "Large Pack" && game.ResolveTurn().State.Bag.Length == 2,
            "equip the large pack directly from a free hand");

        game = Start();
        game.ResolveTurn();
        Assert(Walk("55555").State.Church != null, "Temple of Odin");
        game.CloseChurch();
        game = Start();
        game.ResolveTurn();
        Assert(Walk(new string('1', 17)).State is { Area: 1, X: 10, Y: 39 }, "north to the pass");
        // The same public-input route used by the port's clean-start round trip.
        var cave = Walk(new string('1', 32) + "331333333133331331111");
        Assert(cave.State is { Area: 2, X: 24, Y: 39 } && cave.Cells.Any(c => !c.Explored), "first dungeon and fog of war");
        game = OpeningGameSession.Load(first, game.Save(), 0);
        game.ResolveTurn();
        Assert(Walk("15").State is { Area: 1, X: 24, Y: 0 }, "dungeon checkpoint and return");
        var act = CampaignContent.ContinueCampaign(first, second, winner);
        var keep = act.ResolveTurn();
        Assert(keep.State is { Area: 0, Story: not null } && keep.Cells.Length == keep.Width * keep.Height, "Act II introduction and keep map");
        act.AdvanceStory();
        act.ResolveTurn();
        var character = act.Snapshot();
        var stats = character.Stats;
        Assert(keep.Experience.Total == character.Experience && keep.Experience.Next == stats.NextLevelAt,
            "Act II XP matches character details");
        beforeInventory = act.Save();
        inventory = act.ReadInventory();
        Assert(inventory.Carried.Totals.Weight == stats.Weight && inventory.Carried.Totals.Word10 == stats.Bulk &&
            inventory.Carried.WeightCapacity == stats.RatedWeight && inventory.Carried.Word10Capacity == stats.MaximumBulk &&
            act.Save().SequenceEqual(beforeInventory), "Act II inventory matches character details without changing the save");
        act.Move(1);
        var moved = act.ResolveTurn().State;
        var next = EpisodeTwoStartSession.Load(second, act.Save()).ResolveTurn();
        Assert(next.Experience == keep.Experience, "Act II XP survives checkpoint reload");
        Assert(next.State.Y == keep.State.Y - 1 && next.State.Y == moved.Y && next.State.Clock == moved.Clock, "Act II movement, save and restore");
        TacticalView WalkKeep(EpisodeTwoStartSession session, string route)
        {
            TacticalView dungeon = session.ResolveTurn();
            foreach (char step in route)
            {
                if (!session.Move((ushort)(step - '0')).Moved) throw new Exception("Blocked on Act II route");
                dungeon = session.ResolveTurn();
            }
            return dungeon;
        }
        string descent = new string('8', 15) + "7" + new string('8', 23) + "1" + new string('1', 9) + new string('7', 7);
        var hallway = WalkKeep(act, new string('1', 6) + "87788888" + new string('1', 10) + descent +
            new string('3', 13) + new string('7', 6) + new string('1', 10));
        Assert(hallway.State is { Area: 2, X: 12, Y: 5 }, "imported hero through Act II town, pass and level-two hallway");

        // Imported winner with test funds and 1 HP, after buying two belts and three elixirs in the keep.
        var belts = EpisodeTwoStartSession.Load(second, File.ReadAllBytes("Desktop/Checks/belt-act2.sav"));
        ushort InPack(string name) => belts.Snapshot().Bag.Single(i => i.Name == name).Handle;
        belts.Equip(InPack("2 Slot Belt"));
        var emptyBelt = belts.ResolveTurn();
        var weight = belts.ReadInventory().Carried.Totals;
        const string elixir = "Elixir of Heal Minor Wounds";
        belts.TransferBeltItem(InPack(elixir), 1);
        var stored = belts.ResolveTurn();
        Assert(stored.Belt is [null, { Name: elixir }] && stored.State.Clock == emptyBelt.State.Clock + 100 &&
            stored.State.Bag.All(i => i.Name != elixir) && belts.ReadInventory().Carried.Totals == weight &&
            stored.State.SpellShortcuts!.SequenceEqual(emptyBelt.State.SpellShortcuts!), "Act II belt transfer preserves load and spell shortcuts");
        var savedBelt = belts.Save();
        belts.TransferBeltItem(InPack("Elixir of Healing"), 1);
        belts.TransferBeltItem(InPack("Elixir of Healing"), 2);
        Assert(savedBelt.SequenceEqual(belts.Save()), "Occupied or missing belt slots cost no time or items");
        belts.Unequip(4);
        Assert(belts.ResolveTurn().Belt.Length == 0, "Unequipping the belt hides its shortcuts");
        belts.Equip(InPack("2 Slot Belt"));
        belts = EpisodeTwoStartSession.Load(second, belts.Save());
        var ready = belts.ResolveTurn();
        var drink = ready.State.UseMenu!.Single();
        Assert(ready.Belt is [null, { Name: elixir }] && drink.Handle == ready.Belt[1]!.Handle && drink.Enabled,
            "Act II belt item keeps its physical slot through re-equipping and saving");
        belts.Use(drink.Handle);
        var healed = belts.ResolveTurn();
        Assert(healed.Belt is [null, null] && healed.State.Health >= ready.State.Health + 8 &&
            healed.State.Clock == ready.State.Clock + 100 && healed.State.Bag.Length == ready.State.Bag.Length,
            "Act II quick use heals, advances one action and consumes only the selected item");
        belts.Unequip(4);
        belts.Equip(InPack("4 Slot Belt"));
        belts.TransferBeltItem(InPack("Elixir of Healing"), 3);
        Assert(belts.ResolveTurn().Belt is [null, null, null, { Name: "Elixir of Healing" }],
            "Changing belts makes the fourth slot available");

        // The native encounter capture starts with a different clock and random stream.
        var recorded = EpisodeTwoStartSession.Load(second, File.ReadAllBytes("CastleOfTheWinds/evidence/ghidra/episode-2-application-save-page15.bin"));
        var fight = WalkKeep(recorded, "1" + descent + "771111175");
        Assert(fight.State is { Area: 2, Health: 3 } && fight.Actors.Any(a => a.Name == "Huge Ogre" && a.X == 2 && a.Y == 12), "Act II recorded ogre attack");
    }
}
