namespace BirthdayGame.Core.Models;

public class Team
{
    public string Id { get; set; } = Ids.New();
    public string Name { get; set; } = "";
    public string Color { get; set; } = "#FFC94D";
    public string Emoji { get; set; } = "🦊";
    public string? Motto { get; set; }

    /// <summary>La foto è salvata a parte (è pesante): qui solo se esiste.</summary>
    public bool HasPhoto { get; set; }

    /// <summary>Giocatori della squadra, nell’ordine in cui sono stati sorteggiati.</summary>
    public List<string> Members { get; set; } = [];
}

public static class Ids
{
    public static string New() => Guid.NewGuid().ToString("N")[..10];
}

/// <summary>Colori ed emoji proposti in configurazione squadre.</summary>
public static class TeamPalette
{
    public static readonly IReadOnlyList<(string Hex, string Name)> Colors =
    [
        ("#FFC94D", "Oro"),
        ("#FF6B8B", "Corallo"),
        ("#3DDC97", "Menta"),
        ("#4CC9F0", "Ghiaccio"),
        ("#FF9F43", "Arancio"),
        ("#F7F3FF", "Neve"),
        ("#C6F432", "Lime"),
        ("#FF5ED1", "Fucsia")
    ];

    public static readonly IReadOnlyList<string> Emojis =
    [
        "🦊", "🐻", "🦉", "🐺", "🦌", "🐿️", "🦅", "🐐",
        "⛷️", "🏂", "🎿", "⛄", "🔥", "🍷", "🧀", "🍕",
        "🎂", "🎉", "👑", "🚀", "🎸", "🃏", "💣", "🌶️"
    ];
}
