using BirthdayGame.Core.Content;
using BirthdayGame.Core.Logic;
using BirthdayGame.Core.Models;

namespace BirthdayGame.Core.Engines;

/// <summary>
/// Jeopardy a turni: la squadra di turno sceglie categoria e valore,
/// risponde solo lei, poi tocca alla successiva.
/// </summary>
public class JeopardyEngine(GameState game, JeopardyContent content, IReadOnlySet<string>? seen = null)
{
    private JeopardyState S => game.Jeopardy;
    public JeopardyContent Content => content;

    public void EnsureStarted()
    {
        if (game.StatusOf(PhaseKey.Jeopardy) == PhaseStatus.DaGiocare || S.TeamOrder.Count == 0)
        {
            game.Jeopardy = new JeopardyState
            {
                TeamOrder = game.RotatedTeamOrder(PhaseKey.Jeopardy),
                BoardQuestionIds = BuildBoard()
            };
            game.SetStatus(PhaseKey.Jeopardy, IsBoardComplete ? PhaseStatus.Completata : PhaseStatus.InCorso);
        }
        else if (S.BoardQuestionIds.Count == 0)
        {
            // Partita salvata con una versione precedente: il tabellone era tutto il file.
            S.BoardQuestionIds = [.. content.AllQuestions.Select(q => q.Id)];
        }
    }

    /// <summary>
    /// Estrae il tabellone: le categorie "always" più altre a caso (prima quelle
    /// con più domande mai uscite) e, per ogni valore, una domanda mai vista se c'è.
    /// </summary>
    private List<string> BuildBoard()
    {
        var rng = game.RandomFor(PhaseKey.Jeopardy);
        var usable = content.Categories.Where(c => c.Questions.Count > 0).ToList();
        var wanted = content.BoardCategories <= 0 ? usable.Count : Math.Min(content.BoardCategories, usable.Count);

        var fixedOnes = usable.Where(c => c.Always).Take(wanted).ToList();
        var others = Shuffle.Of(usable.Where(c => !c.Always), rng)
            .OrderBy(c => c.Questions.Count(q => IsSeen(q)) / (double)c.Questions.Count)
            .Take(wanted - fixedOnes.Count)
            .ToList();

        var ids = new List<string>();
        foreach (var category in others.Concat(fixedOnes))
        {
            foreach (var byValue in category.Questions.GroupBy(q => q.Value).OrderBy(grp => grp.Key))
            {
                var pick = SeenHistory.PreferUnseen(byValue, q => SeenHistory.Jeopardy + q.Id, seen, rng)[0];
                ids.Add(pick.Id);
            }
        }
        return ids;
    }

    private bool IsSeen(JeopardyQuestion q) => seen is not null && seen.Contains(SeenHistory.Jeopardy + q.Id);

    /// <summary>Il tabellone di questa partita: categorie con le domande estratte.</summary>
    public List<(JeopardyCategory Category, List<JeopardyQuestion> Questions)> Board
    {
        get
        {
            var onBoard = S.BoardQuestionIds.ToHashSet();
            return content.Categories
                .Select(c => (Category: c, Questions: c.Questions.Where(q => onBoard.Contains(q.Id)).OrderBy(q => q.Value).ToList()))
                .Where(x => x.Questions.Count > 0)
                .OrderBy(x => S.BoardQuestionIds.IndexOf(x.Questions[0].Id))
                .ToList();
        }
    }

    public string CurrentTeamId => S.TeamOrder[S.Turn % S.TeamOrder.Count];

    /// <summary>Le squadre a cui il conduttore può passare il turno adesso (solo a tabellone, senza domande aperte).</summary>
    public List<string> SwitchableTeams =>
        OpenQuestion is null && !IsBoardComplete ? [.. S.TeamOrder.Where(id => id != CurrentTeamId)] : [];

    /// <summary>Fa scegliere subito un’altra squadra; poi si prosegue in ordine da lei.</summary>
    public bool SwitchTo(string teamId)
    {
        if (!SwitchableTeams.Contains(teamId)) return false;
        var n = S.TeamOrder.Count;
        S.Turn += ((S.TeamOrder.IndexOf(teamId) - S.Turn % n) + n) % n;
        return true;
    }

    public bool IsUsed(string questionId) => S.UsedQuestionIds.Contains(questionId);

    public int RemainingCount => S.BoardQuestionIds.Count(id => !IsUsed(id));

    public bool IsBoardComplete => RemainingCount == 0;

    public JeopardyQuestion? OpenQuestion =>
        S.OpenQuestionId is null ? null : content.Find(S.OpenQuestionId);

    public bool AnswerShown => S.AnswerShown;

    public JeopardyOutcome? OutcomeOf(string questionId) => S.Outcomes.FirstOrDefault(o => o.QuestionId == questionId);

    public int Turn => S.Turn;

    /// <summary>Si può ancora correggere l’esito di una casella: solo finché il gioco non è stato premiato sul percorso.</summary>
    public bool CanCorrect => !game.AwardedPhases.Contains(PhaseKey.Jeopardy);

    /// <summary>
    /// Cambia l’esito di una casella già giocata (da sbagliata a corretta o viceversa)
    /// e riassegna alla squadra che aveva risposto la differenza di punti.
    /// </summary>
    public ScoreEvent? ChangeOutcome(string questionId, bool correct)
    {
        var outcome = OutcomeOf(questionId);
        var q = content.Find(questionId);
        if (outcome is null || q is null || outcome.Correct == correct || !CanCorrect) return null;
        if (game.FindTeam(outcome.TeamId) is null) return null;

        int Worth(bool ok) => ok ? q.Value : content.PenaltyOnWrong ? -q.Value : 0;
        var difference = Worth(correct) - Worth(outcome.Correct);
        outcome.Correct = correct;
        var category = content.CategoryOf(q.Id)?.Name ?? "";
        return game.Award(outcome.TeamId, difference, PhaseKey.Jeopardy,
            $"Jeopardy · {category} {q.Value} (corretto in {(correct ? "giusta" : "sbagliata")})");
    }

    public bool Open(string questionId)
    {
        if (S.OpenQuestionId is not null || IsUsed(questionId) || content.Find(questionId) is null)
            return false;
        if (!S.BoardQuestionIds.Contains(questionId)) return false;
        S.OpenQuestionId = questionId;
        S.AnswerShown = false;
        return true;
    }

    /// <summary>Chiude la domanda senza giocarla (casella toccata per sbaglio).</summary>
    public bool Cancel()
    {
        if (S.OpenQuestionId is null || S.AnswerShown) return false;
        S.OpenQuestionId = null;
        return true;
    }

    public void ShowAnswer()
    {
        if (S.OpenQuestionId is not null) S.AnswerShown = true;
    }

    public ScoreEvent? Resolve(bool correct)
    {
        var q = OpenQuestion;
        if (q is null) return null;

        var category = content.CategoryOf(q.Id)?.Name ?? "";
        var teamId = CurrentTeamId;
        ScoreEvent? ev = null;

        if (correct)
            ev = game.Award(teamId, q.Value, PhaseKey.Jeopardy, $"Jeopardy · {category} {q.Value}");
        else if (content.PenaltyOnWrong)
            ev = game.Award(teamId, -q.Value, PhaseKey.Jeopardy, $"Jeopardy · {category} {q.Value} (errore)");

        S.UsedQuestionIds.Add(q.Id);
        S.Outcomes.Add(new JeopardyOutcome { QuestionId = q.Id, TeamId = teamId, Correct = correct });
        S.OpenQuestionId = null;
        S.AnswerShown = false;
        S.Turn++;

        if (IsBoardComplete) game.SetStatus(PhaseKey.Jeopardy, PhaseStatus.Completata);
        return ev;
    }
}
