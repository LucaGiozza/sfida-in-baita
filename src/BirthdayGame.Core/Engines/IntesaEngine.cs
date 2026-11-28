using BirthdayGame.Core.Logic;
using BirthdayGame.Core.Content;
using BirthdayGame.Core.Models;

namespace BirthdayGame.Core.Engines;

/// <summary>Intesa vincente: una squadra alla volta, a tempo, parole in sequenza.</summary>
public class IntesaEngine(GameState game, IntesaContent content, IReadOnlySet<string>? seen = null)
{
    private IntesaState S => game.Intesa;
    public IntesaContent Content => content;
    public IntesaState State => S;

    public void EnsureStarted()
    {
        if (game.StatusOf(PhaseKey.Intesa) == PhaseStatus.DaGiocare || S.TeamOrder.Count == 0)
        {
            var order = game.RotatedTeamOrder(PhaseKey.Intesa);
            game.Intesa = new IntesaState
            {
                TeamOrder = order,
                WordOrder = SeenHistory.PreferUnseen(content.Words.Where(w => !string.IsNullOrWhiteSpace(w)).Distinct(),
                    SeenHistory.WordKey, seen, game.RandomFor(PhaseKey.Intesa)),
                Remaining = content.SecondsPerTeam,
                Current = new IntesaTeamResult { TeamId = order.FirstOrDefault() ?? "" }
            };
            game.SetStatus(PhaseKey.Intesa, PhaseStatus.InCorso);
        }
        else if (S.Stage == TimedStage.Running)
        {
            // Dopo una riapertura dell’app il tempo riparte solo su comando.
            S.Stage = TimedStage.Paused;
        }
    }

    /// <summary>Turni totali della giocata: le squadre si alternano, ognuna gioca TurnsPerTeam volte.</summary>
    public int TotalTurns => S.TeamOrder.Count * Math.Max(1, content.TurnsPerTeam);

    /// <summary>Quale giro di turni è in corso (1, 2...).</summary>
    public int RoundNumber => S.TeamOrder.Count == 0 ? 1 : Math.Min(S.TeamPos, Math.Max(0, TotalTurns - 1)) / S.TeamOrder.Count + 1;

    public bool IsLastTurn => S.TeamPos + 1 >= TotalTurns;

    public bool IsComplete => S.TeamPos >= TotalTurns;

    public string? CurrentTeamId => IsComplete ? null : S.TeamOrder[S.TeamPos % S.TeamOrder.Count];

    public int PassesLeft => content.MaxPasses <= 0 ? int.MaxValue : Math.Max(0, content.MaxPasses - S.Current.Passes);

    public bool OutOfWords => S.Stage != TimedStage.Ready && S.CurrentWord is null;

    /// <summary>
    /// Le squadre che possono giocare al posto di quella di turno: solo prima che il turno cominci,
    /// e solo quelle che in questo giro non hanno ancora giocato (così nessuna gioca due volte).
    /// </summary>
    public List<string> SwitchableTeams
    {
        get
        {
            if (IsComplete || S.Stage != TimedStage.Ready || S.CurrentWord is not null) return [];
            var n = S.TeamOrder.Count;
            return [.. S.TeamOrder.Skip(S.TeamPos % n + 1)];
        }
    }

    public bool SwitchTo(string teamId)
    {
        if (!SwitchableTeams.Contains(teamId)) return false;
        if (!GameState.SwapTurn(S.TeamOrder, S.TeamPos % S.TeamOrder.Count, teamId)) return false;
        S.Current = new IntesaTeamResult { TeamId = CurrentTeamId ?? "" };
        return true;
    }

    public void Start()
    {
        if (IsComplete || S.Stage == TimedStage.TimeUp) return;
        if (S.CurrentWord is null && S.Stage == TimedStage.Ready) NextWord();
        S.Stage = TimedStage.Running;
    }

    public void Pause()
    {
        if (S.Stage == TimedStage.Running) S.Stage = TimedStage.Paused;
    }

    /// <summary>Fa scorrere il tempo. Restituisce true se il tempo è appena scaduto.</summary>
    public bool Tick(double seconds)
    {
        if (S.Stage != TimedStage.Running) return false;
        S.Remaining = Math.Max(0, S.Remaining - seconds);
        if (S.Remaining > 0) return false;
        S.Stage = TimedStage.TimeUp;
        return true;
    }

    public ScoreEvent? Correct()
    {
        if (S.Stage != TimedStage.Running || S.CurrentWord is null || CurrentTeamId is null) return null;
        var ev = game.Award(CurrentTeamId, content.PointsPerWord, PhaseKey.Intesa, $"Intesa · {S.CurrentWord}");
        S.Current.Correct++;
        NextWord();
        return ev;
    }

    public bool Pass()
    {
        if (S.Stage != TimedStage.Running || S.CurrentWord is null || PassesLeft <= 0) return false;
        S.Current.Passes++;
        NextWord();
        return true;
    }

    /// <summary>
    /// Errore (parola derivata, suggerimento non valido, parola troppo difficile):
    /// si salta la parola e si perde un punto, senza mai scendere sotto zero.
    /// </summary>
    public bool Error()
    {
        if (S.Stage != TimedStage.Running || S.CurrentWord is null || CurrentTeamId is null) return false;
        var penalty = Math.Min(Math.Max(0, content.ErrorPenalty), Math.Max(0, game.PhaseScoreOf(CurrentTeamId, PhaseKey.Intesa)));
        if (penalty > 0)
            game.Award(CurrentTeamId, -penalty, PhaseKey.Intesa, $"Intesa · errore su {S.CurrentWord}");
        S.Current.Voided++;
        NextWord();
        return true;
    }

    /// <summary>Chiude il turno della squadra attuale e prepara la successiva.</summary>
    public void NextTeam()
    {
        if (IsComplete) return;
        S.Results.Add(S.Current);
        S.TeamPos++;
        S.CurrentWord = null;
        S.Remaining = content.SecondsPerTeam;
        S.Stage = TimedStage.Ready;
        S.Current = new IntesaTeamResult { TeamId = CurrentTeamId ?? "" };
        if (IsComplete) game.SetStatus(PhaseKey.Intesa, PhaseStatus.Completata);
    }

    private void NextWord()
    {
        if (S.WordCursor < S.WordOrder.Count)
        {
            S.CurrentWord = S.WordOrder[S.WordCursor];
            S.WordCursor++;
        }
        else
        {
            S.CurrentWord = null;
        }
    }
}
