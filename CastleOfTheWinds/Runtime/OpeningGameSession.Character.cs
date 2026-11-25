using System.Globalization;
using System.Text;
using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

public sealed record CharacterAttributeView(string Label, int Current, int Base);
public sealed record CharacterDetailView(string Label, string Value);
public sealed record CharacterAttributesView(string Title, string[] Entries);
public sealed record CharacterDetailsView(string Title, string NameLabel, string Name, CharacterAttributeView[] Attributes, CharacterDetailView[] Fields, int? AvatarResourceIndex, int DifficultyResourceIndex, CharacterAttributesView? Descriptions = null);

public sealed partial class OpeningGameSession
{
    bool characterDetailsOpen, characterAttributesOpen;
    string CharacterName => Encoding.Latin1.GetString(Data.Slice(0x40ae,80)).Split('\0')[0];

    CharacterDetailsView ReadCharacterDetails()
    {
        var template = image.Dialog(image.Resources.Single(resource => resource.Type == "dialog" && resource.Name == "309"));
        string Label(ushort id, bool last = false) => (last ? template.Controls.Last(control => control.Id == id) : template.Controls.First(control => control.Id == id)).Text;
        static string Number(long value) => value.ToString(CultureInfo.InvariantCulture);
        static string Pair(long value, long maximum) => Number(value) + " (" + Number(maximum) + ")";
        var attributes = new ushort[] { 0x64,0x99,0x9a,0x9b }.Select((id,index) =>
            new CharacterAttributeView(Label(id,last:true),unchecked((sbyte)Data[0x4cec+index]),unchecked((sbyte)Data[0x4ce8+index]))).ToArray();
        byte[]? player = items.Records.GetValueOrDefault(items.PlayerHandle);
        uint Size(int offset) => player is null ? 0 : ItemStore.Read32(player,offset);
        var wallet = items.Wallet();
        return new(template.Title,Label(0x64),CharacterName,attributes,
        [
            new(Label(0x86),Pair(Word(0x4cfc),Word(0x4cfe))),
            new(Label(0x87),Pair(unchecked((short)Word(0x4d00)),unchecked((short)Word(0x4d02)))),
            new(Label(0x8f),Number(unchecked((short)Word(0x4d0e)))),
            new(Label(0x8c),Number(unchecked((short)Word(0x4d04)))),
            new(Label(0x8d),Number(unchecked((int)ItemStore.Read32(Data,0x4d06)))),
            new(Label(0x3fd),Number(unchecked((int)ExperienceRules.Threshold(Word(0x4d04),Word(0x4c60),Word(0xae))))),
            new(Label(0x88),Pair(Size(12),Size(20))),
            new(Label(0x89),Pair(Size(16),Size(24))),
            new(Label(0x8a),Number(unchecked((ushort)(100*Word(0x4d14)))/Word(0x4d16))+"% / "+Number(10000/Word(0x4d18))+"%"),
            new(Label(0x8b),Number(unchecked(CurrencyRules.WalletTotal(wallet)+wallet.Bank))),
            new(Label(0x141),OriginalTextRecovery.Read(image,(ushort)(1054+Word(0x4c60))))
        ],Data[0x4d23] == 0 ? Images.GroupIconIndex(image,Data[0x4d22] < 1 ? (ushort)323 : (ushort)324) : null,
            Images.GroupIconIndex(image,(ushort)(253+Word(0x4c60))),characterAttributesOpen ? ReadCharacterAttributes() : null);
    }

    CharacterAttributesView ReadCharacterAttributes()
    {
        var template = image.Dialog(image.Resources.Single(resource => resource.Type == "dialog" && resource.Name == "320"));
        byte[] code = image.Data(image.Segments[6]); List<string> descriptions = [];
        string Format(ushort id, params ushort[] arguments)
        {
            string text = OriginalTextRecovery.Read(image,id);
            foreach (ushort argument in arguments)
            {
                int token = text.IndexOf("%i",StringComparison.Ordinal);
                if (token < 0) throw new InvalidDataException("Original character attribute format lacks its argument.");
                text = text[..token] + OriginalTextRecovery.Read(image,argument) + text[(token+2)..];
            }
            return text;
        }
        for (int index = 0; index < 32; index++)
        {
            ushort value = Word(0x4918+index*2);
            if (value == 0) continue;
            int offset = 0x2cfd+index*4;
            if (offset > code.Length-4)
                throw new NotSupportedException("Native1030:2bf0 attribute description requires the original CS table storage beyond its shipped allocation."); // recovery-guard: e1-character-details
            ushort kind = ItemStore.Word(code,offset), target = ItemStore.Word(code,offset+2);
            if (kind == 0xdd)
            {
                if (unchecked((short)value) < 0) { kind = 0xde; value = unchecked((ushort)-value); }
                descriptions.Add(Format(kind,value < 3 ? (ushort)300 : (ushort)741,value == 1 ? (ushort)300 : (ushort)742,target));
            }
            else if (kind is 0xdf or 0xe0) descriptions.Add(Format(kind,target));
        }
        return new(template.Title,descriptions.ToArray());
    }

    public OpeningSnapshot OpenCharacterAttributes()
    {
        lock (gate) return AtomicCommand(() =>
        {
            if (!characterDetailsOpen || characterAttributesOpen) throw new ArgumentException("Open Character Details before its Attributes dialog.");
            _ = ReadCharacterAttributes();
            characterAttributesOpen = true;
            return SnapshotCore("");
        });
    }
    public OpeningSnapshot CloseCharacterAttributes()
    {
        lock (gate) return AtomicCommand(() =>
        {
            if (!characterAttributesOpen) throw new ArgumentException("No character attributes dialog is pending.");
            characterAttributesOpen = false;
            return SnapshotCore("");
        });
    }

    public OpeningSnapshot OpenCharacterDetails()
    {
        lock (gate) return AtomicCommand(() =>
        {
            RequireInput();
            characterDetailsOpen = true;
            return SnapshotCore("");
        });
    }

    public OpeningSnapshot ResolveCharacterDetails(string? text)
    {
        lock (gate) return AtomicCommand(() =>
        {
            if (!characterDetailsOpen) throw new ArgumentException("No character dialog is pending.");
            if (characterAttributesOpen) throw new NotSupportedException("Close Character Attributes before its parent dialog."); // recovery-guard: e1-character-details
            if (text is not null)
            {
                if (text.Any(character => character > 255)) throw new ArgumentException("Use the original single-byte character set for a name.");
                byte[] name = Encoding.Latin1.GetBytes(text.Split('\0')[0]);
                int count = Math.Min(79,name.Length);
                name.AsSpan(0,count).CopyTo(Data.Slice(0x40ae)); Data[0x40ae+count] = 0;
                if (Data[0x418e] == 0) Data[0x4d23] = 0;
                if (Data[0x4d23] == 0) Data[0x418e] = 0;
                // Native default HICON identity is process-local; the scene already selects the original sex-specific asset.
                InvalidatePaintTile(Position);
            }
            characterDetailsOpen = false;
            ContinueQueuedInput();
            return SnapshotCore("");
        },itemCommand:true);
    }
}
