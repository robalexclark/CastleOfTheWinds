using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Runtime;

// Native260c/26ec file ownership; callers publish bytes only after the complete command succeeds.
internal sealed class HighScoreStore(string? directory=null)
{
    readonly string? path=directory is null ? null : Path.Combine(directory,"castle1.scr");
    readonly object gate=new();
    byte[]? memory;
    internal (byte[]? File,bool Opened) Read()
    {
        lock (gate)
        {
            if (path is null) return (memory?.ToArray(),memory is not null);
            FileStream stream;
            try { stream=new(path,FileMode.Open,FileAccess.ReadWrite,FileShare.Read); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return (null,false); }
            using (stream)
            {
                try
                {
                    if ((stream.Length&0xffff) != HighScoreRules.TableSize) return ([],true);
                    var bytes=new byte[HighScoreRules.TableSize]; stream.ReadExactly(bytes); return (bytes,true);
                }
                catch (IOException error) { throw new NotSupportedException("Native1008:260c partial score-file transfer requires its failure continuation.",error); } // recovery-guard: e1-run-scroll-paint
            }
        }
    }
    internal bool CanWrite()
    {
        if (path is null) return true;
        lock (gate)
        {
            try
            {
                bool existing=File.Exists(path);
                string candidate=existing ? path : Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!,Path.GetRandomFileName());
                using var file=new FileStream(candidate,existing ? FileMode.Open : FileMode.CreateNew,
                    FileAccess.ReadWrite,existing ? FileShare.Read : FileShare.None,1,
                    existing ? FileOptions.None : FileOptions.DeleteOnClose);
                return true;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return false; }
        }
    }
    internal void Commit(byte[] bytes)
    {
        if (bytes.Length != HighScoreRules.TableSize) throw new ArgumentException("Expected ten native high-score records.");
        lock (gate)
        {
            if (path is null) { memory=bytes.ToArray(); return; }
            string temporary=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!,Path.GetRandomFileName());
            try { File.WriteAllBytes(temporary,bytes); File.Move(temporary,path,true); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            { throw new NotSupportedException("Native1008:26ec score-file publication failed; partial-transfer behavior is unrecovered.",error); } // recovery-guard: e1-run-scroll-paint
            finally
            {
                try { if (File.Exists(temporary)) File.Delete(temporary); }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
            }
        }
    }
}
