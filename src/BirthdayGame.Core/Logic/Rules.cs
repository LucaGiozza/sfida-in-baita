namespace BirthdayGame.Core.Logic;

public static class GhigliottinaRules
{
    /// <summary>Ogni errore dimezza il montepremi (arrotondato per difetto).</summary>
    public static int Halve(int prize) => Math.Max(0, prize / 2);
}

public static class Shuffle
{
    public static List<T> Of<T>(IEnumerable<T> items, Random rng)
    {
        var list = items.ToList();
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
        return list;
    }
}

public static class TextMatch
{
    /// <summary>Testo senza accenti, maiuscole e punteggiatura: per cercare una risposta in classifica.</summary>
    public static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        var decomposed = text.Trim().ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD);
        var sb = new System.Text.StringBuilder();
        foreach (var c in decomposed)
        {
            var cat = System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c);
            if (cat == System.Globalization.UnicodeCategory.NonSpacingMark) continue;
            if (char.IsLetterOrDigit(c)) sb.Append(c);
            else if (sb.Length > 0 && sb[^1] != ' ') sb.Append(' ');
        }
        return sb.ToString().Trim();
    }

    public static bool Contains(string item, string query)
    {
        var q = Normalize(query);
        return q.Length == 0 || Normalize(item).Contains(q);
    }
}
