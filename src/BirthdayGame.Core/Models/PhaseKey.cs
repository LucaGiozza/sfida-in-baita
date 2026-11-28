namespace BirthdayGame.Core.Models;

/// <summary>Le fasi del gioco, nell’ordine standard.</summary>
public enum PhaseKey
{
    Jeopardy,
    Intesa,
    Ghigliottina,
    Top100,
    DoveAccade,
    PiuVotata,
    Identikit
}

public enum PhaseStatus
{
    DaGiocare,
    InCorso,
    Completata
}

public sealed record PhaseInfo(PhaseKey Key, string Title, string Description, string Icon, string Route);

public static class Phases
{
    public static readonly IReadOnlyList<PhaseInfo> All =
    [
        new(PhaseKey.Jeopardy, "Jeopardy", "Scegliete categoria e valore: più alto, più difficile.", "🎯", "fase/jeopardy"),
        new(PhaseKey.Intesa, "Intesa vincente", "Due suggeriscono una parola alla volta, uno indovina.", "🤝", "fase/intesa"),
        new(PhaseKey.Ghigliottina, "Ghigliottina", "Cinque coppie di parole e un montepremi che si dimezza.", "🪓", "fase/ghigliottina"),
        new(PhaseKey.Top100, "Top 100", "Una classifica, due risposte a testa: più in basso è, più punti vale.", "💯", "fase/top100"),
        new(PhaseKey.DoveAccade, "Dove accade?", "Fatti assurdi ma veri: in quale paese succede? Chi sbaglia si fa rubare il punto.", "🌍", "fase/dove-accade"),
        new(PhaseKey.PiuVotata, "Più votata", "Cinque risposte in classifica: più è stata detta, più punti vale. Chi sbaglia passa la mano.", "📊", "fase/piu-votata"),
        new(PhaseKey.Identikit, "Identikit", "Un personaggio famoso, cinque indizi dal più vago al più facile: prima indovinate, più punti fate.", "🕵️", "fase/identikit")
    ];

    public static PhaseInfo Get(PhaseKey key) => All.First(p => p.Key == key);
}
