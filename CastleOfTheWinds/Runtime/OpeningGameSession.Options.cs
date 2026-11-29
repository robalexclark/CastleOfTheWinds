using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Runtime;

internal sealed record ApplicationLoadContext(ushort[] Options, ushort ClientWidth, ushort ClientHeight, ushort FontHeight,
    uint RandomState, MapView View, ushort Right, ushort Bottom);

public sealed partial class OpeningGameSession
{
    static ReadOnlySpan<int> OptionOffsets => [0x4c6e, 0xb2, 0x5b2, 0xb4, 0xb6, 0x4c5a, 0x9e];
    bool optionsOpen;

    internal ApplicationLoadContext CaptureApplicationLoadContext()
    {
        lock (gate)
        {
            var options = new ushort[OptionOffsets.Length];
            for (int index = 0; index < options.Length; index++) options[index] = Word(OptionOffsets[index]);
            return new(options, Word(0x412c), Word(0x412e), Word(0x4134), ItemStore.Read32(Data, 0x4eb2),
                new(unchecked((short)Word(0x3d84)), unchecked((short)Word(0x4be8)), unchecked((short)Word(0x495e)), unchecked((short)Word(0x4d68)),
                    unchecked((short)Word(0x336)), unchecked((short)Word(0x334)), unchecked((short)Word(0x33a)), unchecked((short)Word(0x338))),
                Word(0x4dde), Word(0x3cf6));
        }
    }

    public OpeningSnapshot OpenGameplayOptions()
    {
        lock (gate) return AtomicCommand(() =>
        {
            RequireInput();
            optionsOpen = true;
            return SnapshotCore("");
        });
    }

    public OpeningSnapshot ResolveGameplayOptions(bool[] checks)
    {
        lock (gate) return AtomicCommand(() =>
        {
            if (!optionsOpen) throw new ArgumentException("No options dialog is pending.");
            if (checks is not { Length: 7 }) throw new ArgumentException("Supply all seven original options.", nameof(checks));
            bool barChanged = Word(0x9e) != (checks[6] ? 1 : 0);
            bool resizeDescription = barChanged && Word(0x4958) != 0;
            if (resizeDescription && Word(0x4134) == 0)
                throw new NotSupportedException("Native1000:1810 zero-font-height division failure is not modelled."); // recovery-guard: e1-gameplay-options
            if (resizeDescription && Enumerable.Range(0, 30).Any(index => Word(0x3d2a + index * 2) != 0))
                throw new NotSupportedException("Native1048:020a description-window text measurement during1000:1ab8 layout requires its owned host."); // recovery-guard: e1-gameplay-options
            for (int index = 0; index < checks.Length; index++)
                ItemStore.Put(Data, OptionOffsets[index], checks[index] ? (ushort)1 : (ushort)0);
            if (barChanged)
            {
                // Original1000:1ab8 retains word-width arithmetic before moving child windows.
                ItemStore.Put(Data, 0x412c, Word(0x4128));
                ushort bar = checks[6] ? unchecked((ushort)(Math.Max(26, unchecked((ushort)(Word(0x4134) * 3)) >> 1) + 5)) : (ushort)0;
                ItemStore.Put(Data, 0x412e, unchecked((ushort)(Word(0x413a) - bar)));
                if (Word(0x4eae) != 0 || PaintHost.IsConfigured)
                {
                    DungeonWindowSizeRules.Apply(Data, Word(0x412c), Word(0x412e));
                    PaintHost.ResizeClient(Word(0x412c), Word(0x412e));
                }
                if (Word(0x4bea) != 0)
                    DungeonWindowSizeRules.ApplyStatus(Data, unchecked((ushort)(Word(0x412a) - Word(0x413a))));
                if (resizeDescription)
                {
                    ushort rows = (ushort)(unchecked((ushort)(Word(0x412a) - Word(0x413a))) / Word(0x4134));
                    ItemStore.Put(Data, 0x48c0, rows);
                    ItemStore.Put(Data, 0x4cba, unchecked((ushort)(30 - rows)));
                }
            }
            optionsOpen = false;
            return SnapshotCore("");
        });
    }
}
