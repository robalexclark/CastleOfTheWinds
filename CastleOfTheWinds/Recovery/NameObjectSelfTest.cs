using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class NameObjectSelfTest
{
    public static void Run(NeImage[] games)
    {
        var world = OpeningGameRecovery.Create(games[0], [45, 45, 45, 45]);
        var items = new ItemStore(world, games[0]);
        ushort handle = Enumerable.Range(0, 15).Select(slot => items.PlayerSlot(slot)).First(value => value != 0);
        ushort old = items.Allocate(System.Text.Encoding.Latin1.GetBytes("Old\0"));
        ItemStore.Put(items.Record(handle), 6, old);
        ushort next = items.NextHandle;
        bool freedBeforeAllocation = false;
        items.FreeObserver = freed => freedBeforeAllocation = freed == old && items.NextHandle == next;
        items.Rename(handle, "Old");
        Require(freedBeforeAllocation && !items.Records.ContainsKey(old) && ItemStore.Word(items.Record(handle), 6) != old,
            "Unchanged OK must free the original name before allocating its replacement.");
        var session = new OpeningGameSession(games[0], [45, 45, 45, 45], timeProvider: new OpeningCastingSelfTest.CastingClock());
        var before = session.Snapshot();
        ushort selected = before.Equipment.First(item => item.CanName).Handle;
        session.BeginNameObject(selected);
        Require(!session.Supports(1) && !session.Supports(9), "Naming dialog advertised movement or stairs.");
        byte[] pending = session.Data.ToArray();
        foreach (Action action in new Action[] { () => session.Move(1), () => session.EncodeApplicationSave(), () => session.ResolveNameObject("\u0100") })
        {
            try { action(); throw new InvalidOperationException("Pending naming accepted invalid command."); }
            catch (NotSupportedException) { }
            catch (ArgumentException) { }
            Require(session.Data.SequenceEqual(pending) && session.Snapshot().NameObject is not null, "Refusal changed pending naming state.");
        }
        var cancelled = session.ResolveNameObject(null);
        Require(cancelled.NameObject is null && cancelled.Clock == before.Clock,
            "Cancellation failed to close without spending time.");
        Console.WriteLine("PASS naming: free-before-allocation and atomic modal refusals.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
