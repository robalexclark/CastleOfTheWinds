namespace CastleOfTheWinds.Recovery;

public static class RecoveryEvidenceSelfTest
{
    public static void Run(NeImage[] games)
    {
        var previous = RecoveryEvidenceAccess.Trace;
        var reads = new List<string>();
        RecoveryEvidenceAccess.Trace = reads.Add;
        try
        {
            // Exercise the real legacy scene path, rather than calling the observer directly.
            var world = EpisodeTwoStartWorldRecovery.Create(games[1], new byte[] { 45, 45, 45, 45 });
            _ = EpisodeTwoSceneGraphicsRecovery.Read(games[1], world);
            if (!reads.SequenceEqual(new[] { "CastleOfTheWinds.EpisodeTwoSceneOracle.gz" }))
                throw new InvalidDataException("Existing scene evidence access escaped observation.");
            if (RecoveryEvidenceAccess.Open("missing-resource-for-access-test") != null ||
                reads[^1] != "missing-resource-for-access-test")
                throw new InvalidDataException("Failed evidence-read attempts were not observed.");
            var outside = RecoveryEvidenceAccess.Trace;
            using var request = System.Text.Json.JsonDocument.Parse(
                "{\"operation\":\"random\",\"state\":{\"data\":\"" + new string('0', 65536 * 2) +
                "\",\"records\":{},\"nextHandle\":24576},\"input\":{\"bound\":0}}");
            _ = TurnStepDriver.Step(games[0], request.RootElement);
            if (RecoveryEvidenceAccess.Trace != outside || reads.Count != 2)
                throw new InvalidDataException("Turn driver leaked its evidence observer.");
        }
        finally { RecoveryEvidenceAccess.Trace = previous; }
        Console.WriteLine("PASS runtime evidence detector: real scene lookup, missing-resource attempt and observer restoration.");
    }
}
