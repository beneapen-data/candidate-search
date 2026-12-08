namespace CandidateSearch.Api.Services;

/// <summary>
/// Canonical education values. Input like "BTech" or "b.tech" is matched ignoring
/// case, dots and spaces, then mapped to the stored spelling ("B.Tech").
/// </summary>
public static class EducationCatalog
{
    public static readonly string[] All =
    {
        "B.Tech", "M.Tech", "MBA", "MCA", "PhD", "BCA", "B.Sc", "M.Sc", "B.Com", "M.Com", "BA", "MA", "Diploma"
    };

    private static readonly Dictionary<string, string> ByKey = All.ToDictionary(Key, v => v);

    private static string Key(string s) =>
        new(s.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());

    public static string? Canonicalize(string? value) =>
        value is not null && ByKey.TryGetValue(Key(value), out var c) ? c : null;

    /// <summary>
    /// "BTech, m.tech ,MBA,," becomes ["B.Tech", "M.Tech", "MBA"]. Unknown values are kept
    /// (trimmed) so they match nothing rather than being silently dropped.
    /// </summary>
    public static string[] ParseList(string? csv)
    {
        if (string.IsNullOrWhiteSpace(csv)) return Array.Empty<string>();
        return csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(v => Canonicalize(v) ?? v)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }
}

public static class GenderCatalog
{
    public static readonly string[] All = { "Male", "Female", "Other" };

    public static string? Canonicalize(string? value) =>
        All.FirstOrDefault(g => string.Equals(g, value?.Trim(), StringComparison.OrdinalIgnoreCase));
}
