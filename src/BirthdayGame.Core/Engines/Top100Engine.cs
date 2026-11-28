using BirthdayGame.Core.Content;
using BirthdayGame.Core.Logic;
using BirthdayGame.Core.Models;

namespace BirthdayGame.Core.Engines;

/// <summary>
/// Top 100: per ogni classifica le squadre danno a turno le loro risposte.
/// Vale tanti punti quanta è la posizione (1ª = 1 punto, 100ª = 100 punti);
/// una risposta fuori classifica vale zero.
/// </summary>
public class Top100Engine(GameState game, Top100Content content, IReadOnlySet<string>? seen = null)
{
    private Top100State S => game.Top100;
    public Top100Content Content => content;
    public Top100State State => S;

    public void EnsureStarted()
    {
        if (game.StatusOf(PhaseKey.Top100) == PhaseStatus.DaGiocare || S.TeamOrder.Count == 0)
        {
            game.Top100 = new Top100State { TeamOrder = game.RotatedTeamOrder(PhaseKey.Top100) };
            game.SetStatus(PhaseKey.Top100, IsComplete ? PhaseStatus.Completata : PhaseStatus.InCorso);
        }
    }

    /// <summary>Tutte le classifiche: sono sempre in vista, i giocatori scelgono quali giocare.</summary>
    public List<TopList> AllLists => [.. content.Lists.Where(l => l.Items.Count > 0)];

    /// <summary>Quante classifiche si giocano in questa giocata.</summary>
    public int PicksPerRound => Math.Min(Math.Max(1, content.ListsPerRound), AllLists.Count);

    /// <summary>Le classifiche scelte finora in questa giocata, nell’ordine di scelta.</summary>
    public List<TopList> RoundLists => [.. S.RoundListIds.Select(content.Find).OfType<TopList>()];

    public bool IsDone(string listId) => S.DoneListIds.Contains(listId);

    /// <summary>Già giocata in una giocata o partita precedente su questo tablet.</summary>
    public bool PlayedBefore(string listId) =>
        !S.RoundListIds.Contains(listId) && seen is not null && seen.Contains(SeenHistory.Top100 + listId);

    private bool NoFreshLeft => AllLists.All(l => S.RoundListIds.Contains(l.Id) || PlayedBefore(l.Id));

    /// <summary>
    /// Si può scegliere: non già scelta in questa giocata, non già giocata in passato
    /// (a meno che siano finite tutte) e ci sono ancora scelte disponibili.
    /// </summary>
    public bool CanChoose(string listId) =>
        S.CurrentListId is null &&
        content.Find(listId) is { Items.Count: > 0 } &&
        !S.RoundListIds.Contains(listId) &&
        S.RoundListIds.Count < PicksPerRound &&
        (!PlayedBefore(listId) || NoFreshLeft);

    public bool IsComplete => S.DoneListIds.Count >= PicksPerRound;

    /// <summary>La squadra a cui tocca scegliere la prossima classifica.</summary>
    public string? PickerTeamId => S.TeamOrder.Count == 0 || IsComplete ? null : S.TeamOrder[S.DoneListIds.Count % S.TeamOrder.Count];

    public TopList? CurrentList => content.Find(S.CurrentListId);

    public int AnswersPerList => Math.Max(1, content.AnswersPerTeam) * S.TeamOrder.Count;

    /// <summary>Squadra che deve rispondere: a ogni classifica inizia una squadra diversa.</summary>
    public string? CurrentTeamId
    {
        get
        {
            if (S.CurrentListId is null || S.TeamOrder.Count == 0 || S.TurnInList >= AnswersPerList) return null;
            var start = Math.Max(0, S.RoundListIds.IndexOf(S.CurrentListId));
            return S.TeamOrder[(start + S.TurnInList) % S.TeamOrder.Count];
        }
    }

    /// <summary>Quale risposta sta dando la squadra di turno (1, 2...).</summary>
    public int AnswerNumber => S.TeamOrder.Count == 0 ? 1 : S.TurnInList / S.TeamOrder.Count + 1;

    /// <summary>
    /// Le squadre che possono rispondere al posto di quella di turno: quelle che in questo giro
    /// di risposte devono ancora parlare (così ognuna dà sempre lo stesso numero di risposte).
    /// </summary>
    public List<string> SwitchableTeams
    {
        get
        {
            if (S.CurrentListId is null || CurrentTeamId is null) return [];
            var n = S.TeamOrder.Count;
            var start = Math.Max(0, S.RoundListIds.IndexOf(S.CurrentListId));
            var inPass = S.TurnInList % n;
            return [.. Enumerable.Range(inPass + 1, n - inPass - 1).Select(m => S.TeamOrder[(start + S.TurnInList - inPass + m) % n])];
        }
    }

    public bool SwitchTo(string teamId)
    {
        if (!SwitchableTeams.Contains(teamId) || S.CurrentListId is null) return false;
        var n = S.TeamOrder.Count;
        var start = Math.Max(0, S.RoundListIds.IndexOf(S.CurrentListId));
        return GameState.SwapTurn(S.TeamOrder, (start + S.TurnInList) % n, teamId);
    }

    public IEnumerable<Top100Answer> AnswersFor(string listId) => S.Answers.Where(a => a.ListId == listId);

    public Top100Answer? TakenBy(string listId, int rank) =>
        S.Answers.FirstOrDefault(a => a.ListId == listId && a.Rank == rank);

    public bool OpenList(string listId)
    {
        if (!CanChoose(listId)) return false;
        S.RoundListIds.Add(listId);
        S.CurrentListId = listId;
        S.ListShown = false;
        S.TurnInList = 0;
        return true;
    }

    /// <summary>Torna alla scelta delle classifiche (solo se nessuno ha ancora risposto).</summary>
    public bool CancelList()
    {
        if (S.CurrentListId is null || S.TurnInList > 0) return false;
        S.RoundListIds.Remove(S.CurrentListId);
        S.CurrentListId = null;
        S.ListShown = false;
        return true;
    }

    public void ShowList()
    {
        if (S.CurrentListId is not null) S.ListShown = true;
    }

    /// <summary>
    /// Registra la risposta della squadra di turno. rank = posizione in classifica (1..N),
    /// oppure 0 se la risposta non è in classifica.
    /// </summary>
    public Top100Answer? Answer(int rank, string? said = null)
    {
        var list = CurrentList;
        var teamId = CurrentTeamId;
        if (list is null || teamId is null) return null;
        if (rank < 0 || rank > list.Items.Count) return null;
        if (rank > 0 && TakenBy(list.Id, rank) is not null) return null;

        var answer = new Top100Answer
        {
            ListId = list.Id,
            TeamId = teamId,
            Rank = rank,
            Item = rank > 0 ? list.Items[rank - 1] : (said ?? "").Trim(),
            Points = rank
        };
        S.Answers.Add(answer);
        if (rank > 0)
            game.Award(teamId, rank, PhaseKey.Top100, $"Top 100 · {list.Title}: {answer.Item} ({rank}ª)");

        S.TurnInList++;
        if (S.TurnInList >= AnswersPerList)
        {
            S.DoneListIds.Add(list.Id);
            if (IsComplete) game.SetStatus(PhaseKey.Top100, PhaseStatus.Completata);
        }
        return answer;
    }

    /// <summary>La classifica aperta ha ricevuto tutte le risposte.</summary>
    public bool CurrentListFinished => S.CurrentListId is not null && IsDone(S.CurrentListId);

    public void CloseList()
    {
        if (!CurrentListFinished) return;
        S.CurrentListId = null;
        S.ListShown = false;
        S.TurnInList = 0;
    }

    public int PointsIn(string listId, string teamId) => AnswersFor(listId).Where(a => a.TeamId == teamId).Sum(a => a.Points);
}
