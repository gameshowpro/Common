namespace GameshowPro.Common.Blazor;

/// <summary>
/// Formats version text for standalone UI display. Use bare values in rows labeled Version
/// and keep original machine values for storage, comparisons, and transport.
/// </summary>
public static class GspVersionText
{
    /// <summary>
    /// Trims the version and prefixes digit-leading text with <c>v</c>. Returns an empty string
    /// for null or blank input and preserves existing <c>v</c> and <c>V</c> prefixes.
    /// </summary>
    public static string Display(string? version)
    {
        string text = version?.Trim() ?? "";
        return text.Length > 0 && char.IsDigit(text[0]) ? "v" + text : text;
    }
}
