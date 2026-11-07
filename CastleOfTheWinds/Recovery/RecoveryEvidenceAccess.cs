namespace CastleOfTheWinds.Recovery;

// Existing runtime oracle debt passes here so differential runs can observe every attempted read.
internal static class RecoveryEvidenceAccess
{
    [ThreadStatic] internal static Action<string>? Trace;

    internal static Stream? Open(string name)
    {
        Trace?.Invoke(name);
        return typeof(RecoveryEvidenceAccess).Assembly.GetManifestResourceStream(name);
    }
}
