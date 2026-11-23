using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

public sealed record TerminalView(bool Winner, string Name, string Date, string? Reason, ushort BitmapResourceId);
internal sealed record TerminalFormatter(string Format, string Text, string DestinationIdentity, int Position, ushort Remaining, byte Flags);
internal sealed record TerminalWindowPaint(string NativeEntry, string[] Lines, TerminalView? View, TerminalFormatter? Formatter);

internal sealed partial class LevelWorld
{
    //1008:18b8/1b94. Native stack addresses are diagnostic identities, not managed pointers.
    internal TerminalWindowPaint PaintTerminalWindow(bool beginSucceeded, bool virtualResources=false)
    {
        byte phase=Data[0x4eb6];
        if (phase is not (4 or 5 or 6)) throw new ArgumentException("Expected a native terminal paint phase.");
        bool winner=phase == 6 || phase == 4 && (Data[0x4eb7]&1) != 0;
        string entry=winner ? "1008:1b94" : "1008:18b8";
        if (!beginSucceeded) return new(entry,[],null,null);
        if (!virtualResources) LiveSceneGraphics.RequireNativePaintResources(Data);
        if (!winner && Data[0x40ae] == 0) Data.AsSpan(0x169,9).CopyTo(Data.AsSpan(0x40ae));
        string ReadString(int offset) => Encoding.Latin1.GetString(Data.AsSpan(offset,Data.AsSpan(offset).IndexOf((byte)0)));
        DateTime date=readLocalClock();
        string format=ReadString(winner ? 0x17b : 0x172);
        int[] values=[date.Month,date.Day,date.Year]; int argument=0;
        string dated=Regex.Replace(format,"%d",_=>values[argument++].ToString(CultureInfo.InvariantCulture));
        int length=Encoding.Latin1.GetByteCount(dated);
        ushort remaining=unchecked((ushort)(0x7ffe-length));
        ItemStore.Put(Data,0xcce,remaining); Data[0xcd2]=0x42;
        string name=ReadString(0x40ae),reason=ReadString(0x4d8e);
        string[] lines=winner ? [name,dated] : [name,OriginalTextRecovery.Read(image,0x226),dated,reason];
        return new(entry,lines,new(winner,name,dated,winner ? null : reason,winner ? (ushort)14 : (ushort)12),
            new(format,dated,"terminal-date-output",length+1,remaining,0x42));
    }
}
