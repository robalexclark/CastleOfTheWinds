using Northkeep;
using CastleOfTheWinds.Recovery;
using CastleOfTheWinds.Runtime;

if (args is ["--parity", var host])
{
    await Parity.Run(host);
    return;
}

static void Check(bool ok, string label)
{
    if (!ok) throw new Exception(label);
    Console.WriteLine("PASS " + label);
}
var g = Encounter.Start(".");
var view = g.ResolveTurn();
var initial = view.State;
Check(initial.X == 54 && initial.Y == 7 && view.Actors.Length == 4 && view.Actors.All(a => a.Species == 7 && a.Name == "Kobold"), "level six opening");
Check(view.Cells[10 * view.Width + 52].Loot == new GroundStack(new ItemKind(2, 1), 1, "A Book of Spells")
      && view.Cells.Where(c => c.Loot != null).Select(c => c.Loot.Value.Icon.Kind).Distinct().Count() == 4, "book, coins, potion and parchment on the floor");
Check(view.Actors.All(a => a.Handle != 0 && a.Health > 0 && a.Health <= a.MaximumHealth) &&
    view.Actors.DistinctBy(a => a.Handle).Count() == view.Actors.Length, "visible combatants have distinct identities and valid health");
var cast = g.CastSpell(3).Casting!;
var cancelled = g.CancelTarget(cast.Id);
Check(cancelled.Casting == null && cancelled.Mana == 4 && cancelled.Clock == initial.Clock, "cancel exits targeting");
g = Encounter.Start("."); g.ResolveTurn();
cast = g.CastSpell(3).Casting!;
var shot = g.TargetSpell(cast.Id, 54, 9);
for (int i = 0; i < 100 && shot.Casting is { } frame; i++) shot = g.AdvanceCast(frame.Id, frame.Sequence);
var afterShot = g.ResolveTurn();
Check(shot.Casting == null && shot.Mana == 4 && shot.Health == 7 && afterShot.Actors.Length == 3, "projectile and counterattack");
var path = Path.GetTempFileName();
try
{
    g.OpenSpellMenu();
    g.AssignSpellShortcut(0, null);
    g.AssignSpellShortcut(9, 3);
    g.CloseSpellMenu();
    File.WriteAllBytes(path, g.Save());
    var loaded = Encounter.Load(".", path).Snapshot();
    Check(loaded.SpellShortcuts is { Length: 10 } slots && slots[0] == -1 && slots[9] == 3 && loaded.Clock == shot.Clock, "quick slots survive reload without advancing time");
    Check(loaded.Health == shot.Health && loaded.Mana == shot.Mana && loaded.X == shot.X && loaded.Y == shot.Y && loaded.Spells.Select(x => x.Index).SequenceEqual(initial.Spells.Select(x => x.Index)), "save and restart");
}
finally { File.Delete(path); }
g = Encounter.Start(".");
view = g.ResolveTurn();
var armor = view.State.Bag.First(x => x.CanEquip);
Check(g.GetItemKind(armor.Handle) == new ItemKind(7, 1), "leather armor icon source");
var worn = g.Equip(armor.Handle);
Check(worn.Equipment.Any(x => x.Handle == armor.Handle), "equip");
g = Encounter.Start(".");
g.ResolveTurn();
var dropped = g.Snapshot().Bag.First();
var icon = g.GetItemKind(dropped.Handle);
g.Drop(dropped.Handle);
var droppedView = g.ResolveTurn();
int here = droppedView.State.Y * droppedView.Width + droppedView.State.X;
Check(droppedView.Cells[here].Loot?.Icon == icon, "dropped item keeps inventory icon");
Check(droppedView.Cells[here].Loot?.Name == dropped.Name, "floor label uses the known inventory name");
var taken = g.Pickup();
Check(g.ResolveTurn().Cells[here].Loot == null, "pickup clears the floor icon");
Check(taken.Bag.Any(item => item.Name == dropped.Name), "drop and pick up");
g = Encounter.Start(".");
g.ResolveTurn();
var moved = g.Step(5);
Check(moved.Y == 8, "step south");
g.ResolveTurn();
var melee = g.Step(5);
Check(melee.Clock != moved.Clock && melee.Message.Length > 0, "melee");
g = Encounter.Start(".");
g.ResolveTurn();
foreach (int step in new[] { 5, 6, 6 }) { g.Step(step); g.ResolveTurn(); }
var floorBook = g.Snapshot().Ground.Single();
var hand = g.TakeFloorItemToFreeHand();
Check(hand.UseMenu!.Any(item => item.Enabled && item.Handle == floorBook.Handle)
      && g.ResolveTurn().State.Ground.Length == 0, "take a floor book straight into the free hand");
var winner = File.ReadAllBytes("CastleOfTheWinds/evidence/ghidra/application-save-page15-winner-episode-1.bin");
var first = new NeImage("castwind/castle1/CASTLE1.EXE");
var second = new NeImage("castwind/castle2/CASTLE2.EXE");
Campaign.Verify(first, second, winner);
var next = CampaignContent.ContinueCampaign(first, second, winner).Snapshot();
Check(next.Level == 0 && next.Health == 10 && next.Mana == 5 && next.Story != null, "winning save starts act two");
var names = CampaignContent.Names(first, second).ToArray();
Check(names.Contains(new(1, "entity", 7, "Kobold")) && names.Any(x => x.Name == "Hrungnir") && names.Contains(new(2, "entity", 131, "Surtur")), "creature register");
Check(names.Any(x => x.Act == 1 && x.Category == "equipment" && x.Id == 7 && x.Variant == 1) &&
      names.Any(x => x.Act == 1 && x.Category == "spell" && x.Id == 3 && x.Name == "Magic Arrow"), "equipment and spell identifiers");
if (args.Contains("--catalog")) foreach (var row in names)
{
    var key = row.Variant is int variant ? $"{row.Id}.{variant}" : row.Id.ToString();
    Console.WriteLine($"{row.Act}\t{row.Category}\t{key}\t{row.Name}");
}
Check(initial.Spells.Select(s => s.Index).SequenceEqual(new[] { 0, 1, 2, 3, 4, 5, 7 }), "demo spellbook");
foreach (var spell in initial.Spells.Where(s => s.Index != 3))
{
    g = Encounter.Start(".");
    g.ResolveTurn();
    var response = g.CastSpell(spell.Index);
    if (response.Casting is { Phase: "target" } target) response = g.TargetSpell(target.Id, 54, 9);
    for (int i = 0; i < 160 && response.Casting is { Phase: "animation" } frame; i++)
    {
        Thread.Sleep(16);
        response = g.AdvanceCast(frame.Id, frame.Sequence);
    }
    if (spell.Index == 5) Check(g.ResolveTurn().Effects.Shielded, "shield status after casting");
    Check(response.Casting == null && response.Mana == initial.Mana - spell.ManaCost, spell.Name + " resolves at learned cost");
}
g = Encounter.Start(".");
g.ResolveTurn();
Check(g.Step(40).Clock != initial.Clock, "wait command");
