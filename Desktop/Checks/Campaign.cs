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
        OpeningGameSession Start() => OpeningGameSession.NewCharacter(first, "Eira", [60, 50, 62, 58], true, 0, 0, 42);
        var game = Start();
        var town = game.ResolveTurn();
        Assert(town.State is { Area: 0, X: 13, Y: 17, Female: true } && town.State.Spells.Length == 1 &&
            town.Cells[18 * town.Width + 10].Site?.Contains("Blacksmith") == true, "original village and starting loadout");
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
        var stats = act.Snapshot().Stats;
        beforeInventory = act.Save();
        inventory = act.ReadInventory();
        Assert(inventory.Carried.Totals.Weight == stats.Weight && inventory.Carried.Totals.Word10 == stats.Bulk &&
            inventory.Carried.WeightCapacity == stats.RatedWeight && inventory.Carried.Word10Capacity == stats.MaximumBulk &&
            act.Save().SequenceEqual(beforeInventory), "Act II inventory matches character details without changing the save");
        act.Move(1);
        var moved = act.ResolveTurn().State;
        var next = EpisodeTwoStartSession.Load(second, act.Save()).ResolveTurn();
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

        // The native encounter capture starts with a different clock and random stream.
        var recorded = EpisodeTwoStartSession.Load(second, File.ReadAllBytes("CastleOfTheWinds/evidence/ghidra/episode-2-application-save-page15.bin"));
        var fight = WalkKeep(recorded, "1" + descent + "771111175");
        Assert(fight.State is { Area: 2, Health: 3 } && fight.Actors.Any(a => a.Name == "Huge Ogre" && a.X == 2 && a.Y == 12), "Act II recorded ogre attack");
    }
}
