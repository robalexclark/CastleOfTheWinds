using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

public sealed record HighScoreView(string[] Lines, string DoneText, string ResetText);

public sealed partial class OpeningGameSession
{
    HighScoreStore scoreStore=new();
    byte[]? pendingScores;
    HighScoreWindow? scoreWindow;
    string[] scoreLines=[];
    TerminalView? terminalView;
    internal void BindHighScoreStore(HighScoreStore store)
    {
        scoreStore=store; PaintHost.TerminalPainter=PaintTerminal;
    }
    (byte[]? File,bool Opened) ReadScores() => pendingScores is null ? scoreStore.Read() : (pendingScores,true);
    void CommitScores()
    {
        if (pendingScores is null) return;
        scoreStore.Commit(pendingScores); pendingScores=null;
    }
    bool TerminalWorldReleased => Data[0x4eb6] is 5 or 6 ||
        Data[0x4eb6] == 4 && terminalView is not null && Word(0x96) == ushort.MaxValue;
    void PaintTerminal(bool beginSucceeded,bool virtualResources)
    {
        bool finalize=Data[0x4eb6] == 4 && !TerminalWorldReleased;
        var painted=levels.PaintTerminalWindow(beginSucceeded,virtualResources);
        if (painted.View is not null) terminalView=painted.View;
        if (!finalize) return;
        var read=Data[0x4d8e] == 0 ? (File:(byte[]?)null,Opened:false) : ReadScores();
        bool write=false;
        if (Data[0x4d8e] != 0)
        {
            byte[] preview=world.Player.Data.ToArray();
            uint wealth=unchecked(CurrencyRules.WalletTotal(items.Wallet())+items.Wallet().Bank);
            if (HighScoreRules.Update(preview,read.File,()=>wealth,false,read.Opened).Inserted) write=scoreStore.CanWrite();
        }
        var updated=levels.CompleteTerminalGame(read.File,write,read.Opened,(_,_)=>{},()=>
        {
            scoreWindow=new(world.Player.Data,image,new(1,2,3,1,2));
            scoreWindow.Create(true);
        });
        if (updated.Inserted && !updated.WriteFailed) pendingScores=updated.File;
    }
    HighScoreView? ReadScoreView()
    {
        if (scoreWindow is not { IsOpen:true }) return null;
        return new(scoreLines,ReadScoreButton(0x3038),ReadScoreButton(0x3045));
    }
    string ReadScoreButton(int offset)
    {
        byte[] code=image.Data(image.Segments.Single(segment=>segment.Number == 2));
        return System.Text.Encoding.Latin1.GetString(code.AsSpan(offset,code.AsSpan(offset).IndexOf((byte)0)));
    }
    void PaintScores()
    {
        if (scoreWindow is not { IsOpen:true }) return;
        var read=ReadScores();
        scoreLines=scoreWindow.Paint(read.File,read.Opened,true,virtualResources:true);
    }
    public OpeningSnapshot ResolveHighScores(string action)
    {
        lock (gate) return AtomicCommand(() =>
        {
            if (scoreWindow is not { IsOpen:true }) throw new ArgumentException("No high-score window is open.");
            if (action == "reset")
            {
                var read=ReadScores();var reset=scoreWindow.Reset(read.File,scoreStore.CanWrite());
                if (reset.WriteFailed) levels.AppendScoreWriteFailure(); else pendingScores=reset.File;
                PaintScores();
            }
            else if (action == "done") { scoreWindow.Done(); scoreWindow.DispatchPosted(); }
            else if (action == "close") scoreWindow.Close();
            else throw new ArgumentException("Choose Done, Reset or Close.");
            return SnapshotCore("");
        });
    }
    RecoveredSceneGraphics ReadTerminalScene()
    {
        ushort bitmap=terminalView?.BitmapResourceId ?? (Data[0x4eb6] == 6 ? (ushort)14 : (ushort)12);
        int index=image.Resources.FindIndex(resource=>resource.Type == "bitmap" && resource.Name == bitmap.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (index < 0) throw new InvalidDataException("Missing original terminal artwork.");
        byte[] dib=image.Data(image.Resources[index]);
        short width=checked((short)System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(dib.AsSpan(4)));
        short height=checked((short)System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(dib.AsSpan(8)));
        short columns=checked((short)((Math.Max((int)width,480)+31)/32)),rows=checked((short)((Math.Max((int)height,400)+31)/32));
        return new(new(columns,rows,new(0,0),[],[],[]),
            [new(1,0,0,0,(short)(columns*32),(short)(rows*32)),new(3,bitmap,(short)((columns*32-width)/2),0,width,height)],
            [new(3,bitmap,index)],[new(0,"#ffffff",null)],[]);
    }
}
