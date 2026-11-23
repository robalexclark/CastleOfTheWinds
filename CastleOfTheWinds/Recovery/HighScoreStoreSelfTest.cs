using CastleOfTheWinds.Game;
using CastleOfTheWinds.Runtime;

namespace CastleOfTheWinds.Recovery;

public static class HighScoreStoreSelfTest
{
    public static void Run()
    {
        string directory=Path.Combine(Path.GetTempPath(),"cotw-score-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var store=new HighScoreStore(directory);
            string path=Path.Combine(directory,"castle1.scr");
            if (store.Read().Opened || !store.CanWrite() || File.Exists(path)) throw new InvalidDataException("Score-open probe changed the target.");
            byte[] scores=Enumerable.Range(0,HighScoreRules.TableSize).Select(i=>(byte)i).ToArray();
            store.Commit(scores);
            if (!new HighScoreStore(directory).Read().File!.SequenceEqual(scores)) throw new InvalidDataException("Fresh score-store read changed bytes.");
            File.WriteAllBytes(path,new byte[HighScoreRules.TableSize-1]);
            var rejected=store.Read();
            if (!rejected.Opened || rejected.File!.Length != 0 || new FileInfo(path).Length != HighScoreRules.TableSize-1) throw new InvalidDataException("Malformed score file was accepted or rewritten.");
            byte[] extended=new byte[65536+HighScoreRules.TableSize];scores.CopyTo(extended,0);File.WriteAllBytes(path,extended);
            if (!store.Read().File!.SequenceEqual(scores)) throw new InvalidDataException("Native low-word length behavior changed.");
        }
        finally { Directory.Delete(directory,true); }
        Console.WriteLine("PASS isolated score-store open, round-trip and native length semantics.");
    }
}
