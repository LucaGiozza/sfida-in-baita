using BirthdayGame.Core.Content;
using BirthdayGame.Core.Logic;
using BirthdayGame.Core.Models;

namespace BirthdayGame.Core.Engines;

public enum DoveAccadeOutcome
{
    None,
    Correct,
    WrongNextTeam,
    WrongNobodyLeft
}

/// <summary>
/// Dove accade?: ogni squadra ha la sua domanda a quattro opzioni. Se sbaglia,
/// la squadra successiva può rubare il punto; se sbagliano tutte, nessun punto.
/// </summary>
public class DoveAccadeEngine(GameState game, DoveAccadeContent content, IReadOnlySet<string>? seen = null)
{
    private DoveAccadeState S => game.DoveAccade;
    public DoveAccadeContent Content => content;
    public DoveAccadeState State => S;

    public void EnsureStarted()
    {
        if (game.StatusOf(PhaseKey.DoveAccade) == PhaseStatus.DaGiocare || S.TeamOrder.Count == 0)
        {
            var valid = content.Questions.Where(q => q.Options.Count >= 2 && q.Correct >= 0 && q.Correct < q.Options.Count);
            game.DoveAccade = new DoveAccadeState
            {
                TeamOrder = game.RotatedTeamOrder(PhaseKey.DoveAccade),
                QuestionOrder = [.. SeenHistory
                    .PreferUnseen(valid, q => SeenHistory.DoveAccade + q.Id, seen, game.RandomFor(PhaseKey.DoveAccade))
                    .Select(q => q.Id)]
            };
            game.SetStatus(PhaseKey.DoveAccade, IsComplete ? PhaseStatus.Completata : PhaseStatus.InCorso);
        }
    }

    /// <summary>Tutti hanno lo stesso numero di domande; se non bastano, si riducono in modo equo.</summary>
    public int TotalQuestions
    {
        get
        {
            var teams = Math.Max(1, S.TeamOrder.Count);
            return Math.Min(Math.Max(0, content.QuestionsPerTeam), S.QuestionOrder.Count / teams) * teams;
        }
    }

    public bool IsComplete => S.Cursor >= TotalQuestions;

    public DoveAccadeQuestion? CurrentQuestion => IsComplete ? null : content.Find(S.QuestionOrder[S.Cursor]);

    /// <summary>La squadra a cui è destinata la domanda.</summary>
    public string? OwnerTeamId => IsComplete ? null : S.TeamOrder[S.Cursor % S.TeamOrder.Count];

    /// <summary>La squadra che deve rispondere ora (il proprietario o chi prova a rubare).</summary>
    public string? AnsweringTeamId =>
        IsComplete || S.Resolved ? null : S.TeamOrder[(S.Cursor + S.Attempt) % S.TeamOrder.Count];

    public bool IsSteal => !S.Resolved && S.Attempt > 0;

    /// <summary>
    /// Le squadre a cui si può dare questa domanda al posto di quella di turno: solo prima di una
    /// risposta, e solo quelle che in questo giro non hanno ancora avuto la loro domanda.
    /// </summary>
    public List<string> SwitchableTeams =>
        IsComplete || S.Resolved || S.Attempt > 0 ? [] : [.. S.TeamOrder.Skip(S.Cursor % S.TeamOrder.Count + 1)];

    public bool SwitchTo(string teamId) =>
        SwitchableTeams.Contains(teamId) && GameState.SwapTurn(S.TeamOrder, S.Cursor % S.TeamOrder.Count, teamId);

    public DoveAccadeOutcome Choose(int option)
    {
        var q = CurrentQuestion;
        var teamId = AnsweringTeamId;
        if (q is null || teamId is null) return DoveAccadeOutcome.None;
        if (option < 0 || option >= q.Options.Count || S.WrongOptions.Contains(option)) return DoveAccadeOutcome.None;

        if (option == q.Correct)
        {
            game.Award(teamId, content.Points, PhaseKey.DoveAccade,
                $"Dove accade? · {q.Options[q.Correct]}{(S.Attempt > 0 ? " (rubata)" : "")}");
            S.WinnerTeamId = teamId;
            S.Resolved = true;
            return DoveAccadeOutcome.Correct;
        }

        S.WrongOptions.Add(option);
        S.Attempt++;
        // Finisce quando hanno provato tutte le squadre o resta una sola opzione
        if (S.Attempt >= S.TeamOrder.Count || S.WrongOptions.Count >= q.Options.Count - 1)
        {
            S.Resolved = true;
            return DoveAccadeOutcome.WrongNobodyLeft;
        }
        return DoveAccadeOutcome.WrongNextTeam;
    }

    public void Next()
    {
        if (!S.Resolved || IsComplete) return;
        S.Cursor++;
        S.Attempt = 0;
        S.WrongOptions = [];
        S.Resolved = false;
        S.WinnerTeamId = null;
        if (IsComplete) game.SetStatus(PhaseKey.DoveAccade, PhaseStatus.Completata);
    }
}
