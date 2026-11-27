using System.Globalization;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

public sealed record SpellMenuView(string Title, string AssignText, string DoneText, string NoneText, int[] Slots, string[] SlotTexts, SpellView[] Choices);

public sealed partial class OpeningGameSession
{
    bool spellMenuOpen;
    int[] SpellShortcutSlots() => Enumerable.Range(0,10).Select(index => (int)unchecked((short)Word(0x81c+index*2))).ToArray();
    int[] SpellMenuChoices() => Enumerable.Range(0,32).Where(index => Data[0x63e+index*12] is not (254 or 255)).ToArray();

    SpellMenuView ReadSpellMenu()
    {
        var dialog = image.Dialog(image.Resources.Single(resource => resource.Type == "dialog" && resource.Name == "315"));
        string Text(ushort id) => OriginalTextRecovery.Read(image,id);
        int[] slots = SpellShortcutSlots();
        string Name(int index)
        {
            if (index == -1) return Text(0x372);
            if (index is < 0 or >= 36)
                throw new NotSupportedException("Native10a8:0580 spell shortcut name requires original DS alias storage beyond the shipped table."); // recovery-guard: e1-spell-menu
            return Text(Word(0x63a+index*12));
        }
        return new(dialog.Title,dialog.Controls.Single(control => control.Id == 0x411).Text,
            dialog.Controls.Single(control => control.Id == 1).Text,Text(0x372),slots,
            slots.Select((spell,index) => Text(0x373)+Text(0x6d).Replace("%d",index.ToString(CultureInfo.InvariantCulture),StringComparison.Ordinal).Replace("%i",Name(spell),StringComparison.Ordinal)).ToArray(),
            SpellMenuChoices().Select(index => new SpellView(index,Name(index),unchecked((sbyte)Data[0x63e+index*12]))).ToArray());
    }
    public OpeningSnapshot OpenSpellMenu()
    {
        lock (gate) return AtomicCommand(() =>
        {
            RequireInput();
            _ = ReadSpellMenu();
            spellMenuOpen = true;
            return SnapshotCore("");
        });
    }
    public OpeningSnapshot AssignSpellShortcut(int slot, int? spellIndex)
    {
        lock (gate) return AtomicCommand(() =>
        {
            if (!spellMenuOpen) throw new ArgumentException("Open Customize Spell Menu before assigning a shortcut.");
            if (slot is < 0 or >= 10 || spellIndex is int index && !SpellMenuChoices().Contains(index))
                throw new ArgumentException("Choose one of ten slots and a spell from the original learned-spell list.");
            // Original1030:288e writes immediately; Done only rebuilds the menu.
            ItemStore.Put(Data,0x81c+slot*2,spellIndex is int value ? (ushort)value : ushort.MaxValue);
            return SnapshotCore("");
        });
    }
    void RebuildSpellShortcutCount() => ItemStore.Put(Data,0x81a,(ushort)(Array.FindLastIndex(SpellShortcutSlots(),index => index != -1)+1));

    public OpeningSnapshot CloseSpellMenu()
    {
        lock (gate) return AtomicCommand(() =>
        {
            if (!spellMenuOpen) throw new ArgumentException("No spell menu dialog is pending.");
            RebuildSpellShortcutCount(); //10a8:1e5c retains interior holes and duplicate spells.
            spellMenuOpen = false;
            ContinueQueuedInput();
            return SnapshotCore("");
        },itemCommand:true);
    }
}
