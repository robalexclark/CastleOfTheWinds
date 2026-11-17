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

    internal static HashSet<string> Select(IEnumerable<(string Name, string Category)> registered,
        string suite, string[]? requested)
    {
        Validate(suite);
        var groups = registered.ToArray();
        if (groups.Any(group => group.Category is not ("contract" or "regression" or "evidence")) ||
            groups.Select(group => group.Name).Distinct(StringComparer.Ordinal).Count() != groups.Length)
            throw new InvalidDataException("Self-test registration contains duplicate IDs or unknown categories.");
        var eligible = groups.Where(group => Includes(suite, group.Category))
            .Select(group => group.Name).ToHashSet(StringComparer.Ordinal);
        if (requested is null) return eligible;
        var selected = requested.ToHashSet(StringComparer.Ordinal);
        if (requested.Length == 0 || selected.Count != requested.Length || !selected.IsSubsetOf(eligible))
            throw new InvalidDataException("Self-test selection contains missing, duplicate or ineligible group IDs.");
        return selected;
    }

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
        (string Name, string Category)[] groups = [("core", "contract"), ("story", "regression"), ("oracle", "evidence")];
        if (!Select(groups, "default", null).SetEquals(["core", "story"]) ||
            !Select(groups, "all", ["story"]).SetEquals(["story"]))
            throw new InvalidOperationException("Self-test group filtering changed.");
        foreach (string[] invalid in new[] { Array.Empty<string>(), new[] { "missing" }, new[] { "core", "core" }, new[] { "oracle" } })
        {
            try { Select(groups, "default", invalid); }
            catch (InvalidDataException) { continue; }
            throw new InvalidOperationException("Invalid self-test group selection was accepted.");
        }
        bool duplicateRejected = false;
        try { Select([("duplicate", "contract"), ("duplicate", "regression")], "all", null); }
        catch (InvalidDataException) { duplicateRejected = true; }
        if (!duplicateRejected) throw new InvalidOperationException("Duplicate self-test registration was accepted.");
        try { Validate("unknown"); }
        catch (ArgumentException) { return; }
        throw new InvalidOperationException("Unknown suite was accepted.");
    }
}
