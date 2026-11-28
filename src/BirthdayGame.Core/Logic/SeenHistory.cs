using BirthdayGame.Core.Models;

namespace BirthdayGame.Core.Logic;

/// <summary>
/// Memoria dei contenuti già usciti nelle partite precedenti: a ogni nuova
/// partita si pescano prima quelli mai visti, poi (se finiscono) gli altri.
/// </summary>
public static class SeenHistory
{
    public const string Jeopardy = "j:";
    public const string Intesa = "i:";
    public const string Ghigliottina = "g:";
    public const string Top100 = "t:";
    public const string DoveAccade = "a:";
    public const string PiuVotata = "v:";
    public const string Identikit = "i:";
    public const string Bonus = "b:";

    public static string WordKey(string word) => Intesa + word.Trim().ToLowerInvariant();

    /// <summary>Tutto ciò che in questa partita è già stato mostrato.</summary>
    public static IEnumerable<string> Collect(GameState g)
    {
        foreach (var id in g.Jeopardy.UsedQuestionIds) yield return Jeopardy + id;
        foreach (var w in g.Intesa.WordOrder.Take(g.Intesa.WordCursor)) yield return WordKey(w);
        foreach (var t in g.Ghigliottina.Done) yield return Ghigliottina + t.PuzzleId;
        if (g.Ghigliottina.Current is { Stage: not GhigliottinaStage.Intro } current) yield return Ghigliottina + current.PuzzleId;
        foreach (var id in g.Top100.DoneListIds) yield return Top100 + id;
        if (g.Top100.CurrentListId is { } open && g.Top100.TurnInList > 0) yield return Top100 + open;
        var asked = g.DoveAccade.Cursor + (g.DoveAccade.Attempt > 0 || g.DoveAccade.Resolved ? 1 : 0);
        foreach (var id in g.DoveAccade.QuestionOrder.Take(asked)) yield return DoveAccade + id;
        var voted = g.PiuVotata.Cursor + (g.PiuVotata.Closed || g.PiuVotata.Hits.Any(h => h.QuestionId == g.PiuVotata.QuestionIds.ElementAtOrDefault(g.PiuVotata.Cursor)) ? 1 : 0);
        foreach (var id in g.PiuVotata.QuestionIds.Take(voted)) yield return PiuVotata + id;
        // un personaggio conta come già uscito appena compare il suo primo indizio
        var shown = g.Identikit.IntroSeen ? g.Identikit.Cursor + 1 : g.Identikit.Cursor;
        foreach (var id in g.Identikit.CharacterIds.Take(shown)) yield return Identikit + id;
        foreach (var s in g.Specials.Where(s => s.Resolved && s.QuestionId is not null)) yield return Bonus + s.QuestionId;
    }

    /// <summary>Mescola mettendo prima gli elementi mai usciti.</summary>
    public static List<T> PreferUnseen<T>(IEnumerable<T> items, Func<T, string> key, IReadOnlySet<string>? seen, Random rng)
    {
        var all = items.ToList();
        if (seen is null || seen.Count == 0) return Shuffle.Of(all, rng);
        var fresh = Shuffle.Of(all.Where(x => !seen.Contains(key(x))), rng);
        var old = Shuffle.Of(all.Where(x => seen.Contains(key(x))), rng);
        fresh.AddRange(old);
        return fresh;
    }
}
