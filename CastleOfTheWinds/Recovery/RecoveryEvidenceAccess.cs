namespace CastleOfTheWinds.Recovery;

// Existing runtime oracle debt passes here so differential runs can observe every attempted read.
internal static class RecoveryEvidenceAccess
{
#if !GAME_DISTRIBUTION
    [ThreadStatic] internal static Action<string>? Trace;
#endif

    internal static Stream? Open(string name)
    {
#if !GAME_DISTRIBUTION
        Trace?.Invoke(name);
        return typeof(RecoveryEvidenceAccess).Assembly.GetManifestResourceStream(name);
#else
        return null;
#endif
    }
}
