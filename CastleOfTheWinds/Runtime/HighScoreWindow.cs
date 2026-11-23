using CastleOfTheWinds.Recovery;
using CastleOfTheWinds.Game;
using System.Globalization;
using System.Text.RegularExpressions;

namespace CastleOfTheWinds.Runtime;

internal readonly record struct HighScoreWindowBinding(ushort Handle, ushort DoneHandle, ushort ResetHandle,
    uint OriginalButtonProcedure, uint ProcedureInstance);

// Owned software window identities replace process-local HWND/procedure identities.
internal sealed class HighScoreWindow(byte[] data, NeImage image, HighScoreWindowBinding binding)
{
    bool attempted;
    bool closePosted;
    internal ushort Handle => binding.Handle;
    internal bool IsOpen { get; private set; }
    internal bool OwnerEnabled { get; private set; } = true;

    //1008:29e6 ->2a74 WM_CREATE for the owned parent and standard buttons.
    internal void Create(bool creationSucceeded)
    {
        attempted=true;
        if (!creationSucceeded) return;
        foreach (ushort child in new[] { binding.DoneHandle,binding.ResetHandle })
            ItemStore.Put32(data,0x4c5c,child == 0 ? 0 : binding.OriginalButtonProcedure);
        IsOpen=true;
        OwnerEnabled=false;
    }

    internal string[] Paint(byte[]? file, bool readOpenSuccess, bool beginPaintSucceeded, bool virtualResources=false)
    {
        RequireOpen();
        HighScoreRules.Load(data,file,readOpenSuccess);
        if (!beginPaintSucceeded) return [];
        if (!virtualResources) LiveSceneGraphics.RequireNativePaintResources(data);
        byte[] code=image.Data(image.Segments.Single(segment=>segment.Number == 2));
        var lines=new List<string>();
        for (int n=0;n<8;n++)
        {
            int row=HighScoreRules.TableOffset+n*HighScoreRules.RecordSize;
            if (data[row] == 0) break;
            string ReadString(int offset)
            {
                var bytes=new List<byte>();
                for (int i=0;i<65535 && data[(offset+i)&65535] != 0;i++) bytes.Add(data[(offset+i)&65535]);
                return System.Text.Encoding.Latin1.GetString(bytes.ToArray());
            }
            string name=ReadString(row),reason=ReadString(row+0x60);
            ushort difficultyId=ItemStore.Word(code,0x303d+(data[row+0x5c]&14));
            string first=Regex.Replace(OriginalTextRecovery.Read(image,0x39),"%s|%lu|%i",match=>match.Value switch
            {
                "%s"=>name,"%lu"=>ItemStore.Read32(data,row+0x50).ToString(CultureInfo.InvariantCulture),
                _=>OriginalTextRecovery.Read(image,difficultyId)
            });
            uint minutes=ItemStore.Read32(data,row+0x58)/10/60;
            uint hours=minutes/60,days=hours/24;
            int timePart=0;
            string second=Regex.Replace(OriginalTextRecovery.Read(image,0xdb),"%s|%d|%z|%D",match=>match.Value switch
            {
                "%s"=>reason,"%d"=>days.ToString(CultureInfo.InvariantCulture),"%z"=>days == 1 ? "" : "s",
                _=>(timePart++ == 0 ? hours%24 : minutes%60).ToString("D2",CultureInfo.InvariantCulture)
            });
            lines.Add(first); lines.Add(second);
        }
        return lines.ToArray();
    }

    internal (byte[]? File, bool WriteFailed) Reset(byte[]? file, bool writeOpenSuccess)
    {
        RequireOpen();
        data.AsSpan(HighScoreRules.TableOffset,HighScoreRules.TableSize).Clear();
        return HighScoreRules.Write(data,file,writeOpenSuccess);
    }
    internal void Done() { RequireOpen(); closePosted=true; }
    internal void Close() { RequireOpen(); OwnerEnabled=true; IsOpen=false; closePosted=false; }
    internal void DispatchPosted() { if (closePosted) Close(); }
    void RequireOpen()
    {
        if (!IsOpen) throw new ArgumentException("No high-score window is open.");
    }

    internal Action CaptureRollback()
    {
        bool wasAttempted=attempted,wasPosted=closePosted,wasOpen=IsOpen,wasEnabled=OwnerEnabled;
        return () => { attempted=wasAttempted; closePosted=wasPosted; IsOpen=wasOpen; OwnerEnabled=wasEnabled; };
    }

    internal object Snapshot()
    {
        byte[] code=image.Data(image.Segments.Single(segment=>segment.Number == 2));
        string Text(int offset) => System.Text.Encoding.Latin1.GetString(code.AsSpan(offset,code.AsSpan(offset).IndexOf((byte)0)));
        object[] buttons=IsOpen ? new[] { (binding.DoneHandle,1,0x3038,true),(binding.ResetHandle,2,0x3045,false) }
            .Where(button=>button.Item1 != 0).Select(button=>(object)new { handle=button.Item1,command=button.Item2,
                text=Text(button.Item3),defaultButton=button.Item4,procedure=binding.ProcedureInstance }).ToArray() : [];
        return new { attempted,open=IsOpen,owner=ItemStore.Word(data,0x4cc0),ownerEnabled=OwnerEnabled,
            handle=IsOpen ? binding.Handle : (ushort)0,buttons };
    }
}
