using CastleOfTheWinds.Runtime;

static void Check(bool ok, string label)
{
    if (!ok) throw new Exception(label);
    Console.WriteLine("PASS " + label);
}
var g = OpeningGameSession.Encounter(".");
g.Scene();
var initial = g.Snapshot();
Check(initial.X == 54 && initial.Y == 7 && g.Actors().Count() == 4 && g.Species(7) == "Kobold", "level six opening");
var cast = g.CastSpell(3).Casting!;
var cancelled = g.CancelTarget(cast.Id);
Check(cancelled.Casting == null && cancelled.Mana == 4 && cancelled.Clock == initial.Clock, "cancel exits targeting");
g = OpeningGameSession.Encounter("."); g.Scene();
cast = g.CastSpell(3).Casting!;
var shot = g.TargetSpell(cast.Id, 54, 9);
for (int i = 0; i < 100 && shot.Casting is { } frame; i++) shot = g.AdvanceCast(frame.Id, frame.Sequence);
Check(shot.Casting == null && shot.Mana == 4 && shot.Health == 7 && g.Actors().Count() == 3, "projectile and counterattack");
g.Scene();
var path = Path.GetTempFileName();
try
{
    File.WriteAllBytes(path, g.SaveDesktop());
    var loaded = OpeningGameSession.LoadDesktop(".", path).Snapshot();
    Check(loaded.Health == shot.Health && loaded.Mana == shot.Mana && loaded.X == shot.X && loaded.Y == shot.Y && loaded.Spells.Any(x => x.Index == 3), "save and restart");
}
finally { File.Delete(path); }
g = OpeningGameSession.Encounter(".");
g.Scene();
var armor = g.Snapshot().Bag.First(x => x.CanEquip);
var worn = g.Equip(armor.Handle);
Check(worn.Equipment.Any(x => x.Handle == armor.Handle), "equip");
g = OpeningGameSession.Encounter(".");
g.Scene();
var dropped = g.Snapshot().Bag.First();
g.Drop(dropped.Handle);
g.Scene();
var taken = g.Pickup();
Check(taken.Bag.Any(item => item.Name == dropped.Name), "drop and pick up");
g = OpeningGameSession.Encounter(".");
g.Scene();
var moved = g.Step(5);
Check(moved.Y == 8, "step south");
g.Scene();
var melee = g.Step(5);
Check(melee.Clock != moved.Clock && melee.Message.Length > 0, "melee");
var winner = File.ReadAllBytes("CastleOfTheWinds/evidence/ghidra/application-save-page15-winner-episode-1.bin");
var next = OpeningGameSession.ContinueCampaign(".", winner).Snapshot();
Check(next.Level == 0 && next.Health == 10 && next.Mana == 5 && next.Story != null, "winning save starts act two");
var names = DesktopContent.Names(".").ToArray();
Check(names.Contains("1\tentity\t7\tKobold") && names.Any(x => x.EndsWith("\tHrungnir")) && names.Contains("2\tentity\t131\tSurtur"), "creature register");
if (args.Contains("--catalog")) foreach (var row in names) Console.WriteLine(row);
