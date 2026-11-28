using BirthdayGame.Core.Content;
using BirthdayGame.Core.Logic;
using BirthdayGame.Core.Models;

namespace BirthdayGame.Core.Engines;

/// <summary>
/// Più votata: ogni domanda ha una classifica di risposte. Si risponde a turno:
/// la più detta vale più punti, l’ultima ne vale uno. Chi indovina continua,
/// chi sbaglia passa la mano alla squadra successiva.
/// </summary>
public class PiuVotataEngine(GameState game, PiuVotataContent content, IReadOnlySet<string>? seen = null)
{
    private PiuVotataState S => game.PiuVotata;
    public PiuVotataContent Content => content;
    public PiuVotataState State => S;

    public void EnsureStarted()
    {
        if (game.StatusOf(PhaseKey.PiuVotata) == PhaseStatus.DaGiocare || S.TeamOrder.Count == 0)
        {
            var valid = content.Questions.Where(q => q.Answers.Count > 0 && !string.IsNullOrWhiteSpace(q.Question));
            game.PiuVotata = new PiuVotataState
            {
                TeamOrder = game.RotatedTeamOrder(PhaseKey.PiuVotata),
                QuestionIds = [.. SeenHistory
                    .PreferUnseen(valid, q => SeenHistory.PiuVotata + q.Id, seen, game.RandomFor(PhaseKey.PiuVotata))
                    .Take(Math.Max(1, content.QuestionsPerGame))
                    .Select(q => q.Id)]
            };
            S.TurnPos = StartingPos();
            game.SetStatus(PhaseKey.PiuVotata, IsComplete ? PhaseStatus.Completata : PhaseStatus.InCorso);
        }
    }

    /// <summary>
    /// Comincia sempre chi ha meno punti in questo gioco; a parità chi è più
    /// indietro sul percorso, poi l’ordine delle squadre.
    /// </summary>
    private int StartingPos()
    {
        if (S.TeamOrder.Count == 0) return 0;
        var first = S.TeamOrder
            .Select((id, i) => (Id: id, Index: i))
            .OrderBy(x => game.PhaseScoreOf(x.Id, PhaseKey.PiuVotata))
            .ThenBy(x => game.PositionOf(x.Id))
            .ThenBy(x => x.Index)
            .First();
        return first.Index;
    }

    public int TotalQuestions => S.QuestionIds.Count;

    public bool IsComplete => S.Cursor >= S.QuestionIds.Count;

    public PiuVotataQuestion? CurrentQuestion => IsComplete ? null : content.Find(S.QuestionIds[S.Cursor]);

    public string? CurrentTeamId =>
        IsComplete || S.Closed || S.TeamOrder.Count == 0 ? null : S.TeamOrder[S.TurnPos % S.TeamOrder.Count];

    /// <summary>Le squadre a cui il conduttore può passare la mano adesso.</summary>
    public List<string> SwitchableTeams => CurrentTeamId is { } cur ? [.. S.TeamOrder.Where(id => id != cur)] : [];

    public bool SwitchTo(string teamId)
    {
        if (!SwitchableTeams.Contains(teamId)) return false;
        S.TurnPos = S.TeamOrder.IndexOf(teamId);
        return true;
    }

    /// <summary>Punti di una posizione: con 5 risposte la prima vale 5, l’ultima 1.</summary>
    public int PointsFor(int rank) => CurrentQuestion is { } q ? Math.Max(1, q.Answers.Count - rank + 1) : 0;

    public PiuVotataHit? HitAt(int rank) =>
        IsComplete ? null : S.Hits.FirstOrDefault(h => h.QuestionId == S.QuestionIds[S.Cursor] && h.Rank == rank);

    public void ToggleAnswers() => S.AnswersShown = !S.AnswersShown;

    /// <summary>La squadra di turno ha detto la risposta in quella posizione: prende i punti e continua.</summary>
    public ScoreEvent? Hit(int rank)
    {
        var q = CurrentQuestion;
        var teamId = CurrentTeamId;
        if (q is null || teamId is null || rank < 1 || rank > q.Answers.Count || HitAt(rank) is not null) return null;

        var points = PointsFor(rank);
        S.Hits.Add(new PiuVotataHit { QuestionId = q.Id, Rank = rank, TeamId = teamId });
        var ev = game.Award(teamId, points, PhaseKey.PiuVotata, $"Più votata · {q.Answers[rank - 1]} ({rank}ª)");
        if (Enumerable.Range(1, q.Answers.Count).All(r => HitAt(r) is not null))
        {
            S.Closed = true;
            S.AnswersShown = false;
        }
        return ev;
    }

    /// <summary>Risposta sbagliata: la mano passa alla squadra successiva.</summary>
    public bool Miss()
    {
        if (CurrentTeamId is null) return false;
        S.TurnPos = (S.TurnPos + 1) % S.TeamOrder.Count;
        return true;
    }

    /// <summary>Nessuno la sa: scopre le risposte rimaste senza dare punti e chiude la classifica.</summary>
    public bool Conclude()
    {
        var q = CurrentQuestion;
        if (q is null || S.Closed) return false;
        for (var rank = 1; rank <= q.Answers.Count; rank++)
            if (HitAt(rank) is null)
                S.Hits.Add(new PiuVotataHit { QuestionId = q.Id, Rank = rank, TeamId = null });
        S.Closed = true;
        S.AnswersShown = false;
        return true;
    }

    /// <summary>La classifica è stata chiusa dal conduttore e si può riaprire (ci sono risposte scoperte senza punti).</summary>
    public bool CanReopen =>
        !IsComplete && S.Closed && S.Hits.Any(h => h.QuestionId == S.QuestionIds[S.Cursor] && h.TeamId is null);

    /// <summary>Annulla «Concludi classifica»: ricopre le risposte scoperte senza punti e si torna a giocare.</summary>
    public bool Reopen()
    {
        if (!CanReopen) return false;
        var id = S.QuestionIds[S.Cursor];
        S.Hits.RemoveAll(h => h.QuestionId == id && h.TeamId is null);
        S.Closed = false;
        return true;
    }

    public void Next()
    {
        if (!S.Closed || IsComplete) return;
        S.Cursor++;
        S.Closed = false;
        S.AnswersShown = false;
        if (IsComplete) game.SetStatus(PhaseKey.PiuVotata, PhaseStatus.Completata);
        else S.TurnPos = StartingPos();
    }
}
