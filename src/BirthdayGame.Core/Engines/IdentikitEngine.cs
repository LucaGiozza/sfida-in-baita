using BirthdayGame.Core.Content;
using BirthdayGame.Core.Logic;
using BirthdayGame.Core.Models;

namespace BirthdayGame.Core.Engines;

/// <summary>
/// Identikit: un personaggio famoso da indovinare con cinque indizi, dal più vago al più facile.
/// Giocano tutte le squadre insieme: chi lo indovina prende tanti punti quanti sono gli indizi
/// ancora coperti più uno (5 con un solo indizio, 1 con tutti e cinque).
/// </summary>
public class IdentikitEngine(GameState game, IdentikitContent content, IReadOnlySet<string>? seen = null)
{
    private IdentikitState S => game.Identikit;
    public IdentikitContent Content => content;
    public IdentikitState State => S;

    public void EnsureStarted()
    {
        if (game.StatusOf(PhaseKey.Identikit) == PhaseStatus.DaGiocare || S.CharacterIds.Count == 0)
        {
            var valid = content.Characters.Where(c => c.Clues.Count > 0 && !string.IsNullOrWhiteSpace(c.Name));
            var candidates = SeenHistory
                .PreferUnseen(valid, c => SeenHistory.Identikit + c.Id, seen, game.RandomFor(PhaseKey.Identikit))
                .ToList();
            game.Identikit = new IdentikitState
            {
                CharacterIds = [.. Spread(PickBalanced(candidates, Math.Max(1, content.CharactersPerGame),
                    c => seen is null || !seen.Contains(SeenHistory.Identikit + c.Id))).Select(c => c.Id)]
            };
            game.SetStatus(PhaseKey.Identikit, IsComplete ? PhaseStatus.Completata : PhaseStatus.InCorso);
        }
    }

    /// <summary>Chi non ha una categoria fa categoria a sé: non viene mai trattato come "uguale" a un altro.</summary>
    private static string CategoryOf(IdentikitCharacter c) =>
        string.IsNullOrWhiteSpace(c.Category) ? "#" + c.Id : c.Category.Trim().ToLowerInvariant();

    /// <summary>
    /// Sceglie i personaggi della giocata: prima quelli mai usciti, e da ogni categoria in proporzione
    /// a quanti ne restano. Così nessuna giocata è fatta quasi solo di sportivi, e in tre giocate
    /// escono tutti senza ripetizioni.
    /// </summary>
    public static List<IdentikitCharacter> PickBalanced(IReadOnlyList<IdentikitCharacter> candidates, int count, Func<IdentikitCharacter, bool>? isFresh = null)
    {
        count = Math.Min(count, candidates.Count);
        var fresh = isFresh is null ? candidates.ToList() : candidates.Where(isFresh).ToList();
        if (fresh.Count >= count) return Proportional(fresh, count);

        // i mai usciti non bastano: si prendono tutti, e il resto si completa con quelli già visti
        var rest = candidates.Where(c => !fresh.Contains(c)).ToList();
        return [.. fresh, .. Proportional(rest, count - fresh.Count)];
    }

    /// <summary>Prende «count» personaggi ripartendo i posti tra le categorie in proporzione (metodo dei resti più alti).</summary>
    private static List<IdentikitCharacter> Proportional(List<IdentikitCharacter> pool, int count)
    {
        if (count >= pool.Count) return pool;
        var groups = pool.GroupBy(CategoryOf).Select((g, index) => (Key: g.Key, Size: g.Count(), Index: index)).ToList();
        var seats = groups.ToDictionary(g => g.Key, g => (int)Math.Floor((double)count * g.Size / pool.Count));
        var left = count - seats.Values.Sum();
        // i posti rimasti vanno a chi ha il resto più alto; a parità, a chi ne ha avuti meno (più varietà)
        foreach (var g in groups
            .OrderByDescending(g => (double)count * g.Size / pool.Count - seats[g.Key])
            .ThenBy(g => seats[g.Key]).ThenBy(g => g.Index))
        {
            if (left <= 0) break;
            if (seats[g.Key] >= g.Size) continue;
            seats[g.Key]++;
            left--;
        }
        var taken = new Dictionary<string, int>();
        var picked = new List<IdentikitCharacter>();
        foreach (var c in pool)
        {
            var key = CategoryOf(c);
            if (taken.GetValueOrDefault(key) >= seats[key]) continue;
            taken[key] = taken.GetValueOrDefault(key) + 1;
            picked.Add(c);
        }
        return picked;
    }

    /// <summary>Mette in fila i personaggi in modo che due della stessa categoria non siano mai uno dopo l’altro, se possibile.</summary>
    public static List<IdentikitCharacter> Spread(IReadOnlyList<IdentikitCharacter> picked)
    {
        var groups = picked.GroupBy(CategoryOf).ToDictionary(g => g.Key, g => new Queue<IdentikitCharacter>(g));
        var firstSeen = picked.Select(CategoryOf).Distinct().Select((k, i) => (k, i)).ToDictionary(x => x.k, x => x.i);
        var result = new List<IdentikitCharacter>();
        string? last = null;
        while (result.Count < picked.Count)
        {
            // la categoria con più personaggi rimasti, purché diversa dall’ultima uscita
            var next = groups.Where(g => g.Value.Count > 0 && g.Key != last)
                .OrderByDescending(g => g.Value.Count).ThenBy(g => firstSeen[g.Key])
                .Select(g => g.Key).FirstOrDefault()
                ?? groups.First(g => g.Value.Count > 0).Key;
            result.Add(groups[next].Dequeue());
            last = next;
        }
        return result;
    }

    public int TotalCharacters => S.CharacterIds.Count;

    public bool IsComplete => S.Cursor >= S.CharacterIds.Count;

    public IdentikitCharacter? Current => IsComplete ? null : content.Find(S.CharacterIds[S.Cursor]);

    /// <summary>Indizi scoperti finora, sempre almeno uno.</summary>
    public int CluesShown => Current is { } c ? Math.Clamp(S.CluesShown, 1, c.Clues.Count) : 0;

    public bool HasMoreClues => Current is { } c && !S.Resolved && CluesShown < c.Clues.Count;

    /// <summary>Punti in palio adesso: scendono di uno a ogni indizio scoperto.</summary>
    public int PointsNow => Current is { } c ? c.Clues.Count - CluesShown + 1 : 0;

    public IdentikitResult? ResultOfCurrent =>
        IsComplete ? null : S.Results.FirstOrDefault(r => r.CharacterId == S.CharacterIds[S.Cursor]);

    public bool NextClue()
    {
        if (!HasMoreClues) return false;
        S.CluesShown = CluesShown + 1;
        return true;
    }

    /// <summary>Una squadra ha indovinato: prende i punti in palio in questo momento.</summary>
    public ScoreEvent? Guess(string teamId)
    {
        var c = Current;
        if (c is null || S.Resolved || game.FindTeam(teamId) is null) return null;
        var points = PointsNow;
        S.Results.Add(new IdentikitResult { CharacterId = c.Id, TeamId = teamId, Clues = CluesShown, Points = points });
        S.Resolved = true;
        return game.Award(teamId, points, PhaseKey.Identikit, $"Identikit · {c.Name} (con {CluesShown} {(CluesShown == 1 ? "indizio" : "indizi")})");
    }

    /// <summary>Nessuno l’ha indovinato: si svela il personaggio senza punti.</summary>
    public bool Nobody()
    {
        var c = Current;
        if (c is null || S.Resolved) return false;
        S.Results.Add(new IdentikitResult { CharacterId = c.Id, TeamId = null, Clues = CluesShown, Points = 0 });
        S.CluesShown = c.Clues.Count;
        S.Resolved = true;
        return true;
    }

    public void Next()
    {
        if (!S.Resolved || IsComplete) return;
        S.Cursor++;
        S.CluesShown = 1;
        S.Resolved = false;
        if (IsComplete) game.SetStatus(PhaseKey.Identikit, PhaseStatus.Completata);
    }
}
