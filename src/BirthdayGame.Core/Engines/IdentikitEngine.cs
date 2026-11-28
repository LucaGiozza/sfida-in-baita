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
            game.Identikit = new IdentikitState
            {
                CharacterIds = [.. SeenHistory
                    .PreferUnseen(valid, c => SeenHistory.Identikit + c.Id, seen, game.RandomFor(PhaseKey.Identikit))
                    .Take(Math.Max(1, content.CharactersPerGame))
                    .Select(c => c.Id)]
            };
            game.SetStatus(PhaseKey.Identikit, IsComplete ? PhaseStatus.Completata : PhaseStatus.InCorso);
        }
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
