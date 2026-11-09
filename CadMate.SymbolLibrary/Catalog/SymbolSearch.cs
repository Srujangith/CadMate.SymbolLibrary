namespace CadMate.SymbolLibrary.Core.Catalog;

public static class SymbolSearch
{
    /// summaryCase-insensitive; every word typed must appear in the name. Empty query matches all.summary
    public static bool Matches(string name, string? query)
    {
        if (string.IsNullOrWhiteSpace(query)) return true;
        foreach (var word in query.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            if (name.IndexOf(word, StringComparison.OrdinalIgnoreCase) < 0) return false;
        return true;
    }
}