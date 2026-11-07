namespace CastleOfTheWinds.Recovery;

internal static class SelfTestSuites
{
    internal static void Validate(string suite)
    {
        if (suite is not ("all" or "default" or "contract" or "regression" or "evidence"))
            throw new ArgumentException("Suite must be all, default, contract, regression or evidence.", nameof(suite));
    }

    internal static bool Includes(string suite, string category) =>
        suite == "all" || suite == category || suite == "default" && category is "contract" or "regression";

    internal static void CheckSelection()
    {
        foreach (string category in new[] { "contract", "regression", "evidence" })
        {
            if (!Includes("all", category) || Includes("default", category) != (category != "evidence"))
                throw new InvalidOperationException("Suite selection omits required groups.");
            foreach (string selected in new[] { "contract", "regression", "evidence" })
                if (Includes(selected, category) != (selected == category))
                    throw new InvalidOperationException("Suite categories overlap.");
        }
        try { Validate("unknown"); }
        catch (ArgumentException) { return; }
        throw new InvalidOperationException("Unknown suite was accepted.");
    }
}
