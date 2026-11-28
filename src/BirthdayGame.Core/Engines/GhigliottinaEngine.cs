using BirthdayGame.Core.Content;
using BirthdayGame.Core.Logic;
using BirthdayGame.Core.Models;

namespace BirthdayGame.Core.Engines;

public sealed record GhigliottinaChoice(bool WasCorrect, int PrizeBefore, int PrizeAfter);

/// <summary>Ghigliottina: una per squadra, montepremi che si dimezza a ogni errore.</summary>
public class GhigliottinaEngine(GameState game, GhigliottinaContent content, IReadOnlySet<string>? seen = null)
{
    private GhigliottinaState S => game.Ghigliottina;
    public GhigliottinaContent Content => content;
    public GhigliottinaState State => S;

    public void EnsureStarted()
    {
        if (game.StatusOf(PhaseKey.Ghigliottina) == PhaseStatus.DaGiocare || S.TeamOrder.Count == 0)
        {
            game.Ghigliottina = new GhigliottinaState
            {
                TeamOrder = game.RotatedTeamOrder(PhaseKey.Ghigliottina),
                PuzzleOrder = SeenHistory.PreferUnseen(content.Puzzles.Select(p => p.Id),
                    id => SeenHistory.Ghigliottina + id, seen, game.RandomFor(PhaseKey.Ghigliottina))
            };
            S.Current = NewTurn(0);
            game.SetStatus(PhaseKey.Ghigliottina, S.Current is null ? PhaseStatus.Completata : PhaseStatus.InCorso);
        }
        else if (S.Current is { TimerStage: TimedStage.Running })
        {
            S.Current.TimerStage = TimedStage.Paused;
        }
    }

    /// <summary>Vero se ci sono meno ghigliottine che squadre (alcune si ripeterebbero).</summary>
    public bool NotEnoughPuzzles => content.Puzzles.Count < game.Teams.Count;

    public GhigliottinaTurn? Current => S.Current;

    public GhigliottinaPuzzle? Puzzle => S.Current is null ? null : content.Find(S.Current.PuzzleId);

    public bool IsComplete => S.Current is null;

    public int CurrentPairIndex => S.Current?.Chosen.Count ?? 0;

    /// <summary>Le squadre che possono giocare al posto di quella di turno: solo prima di «Inizia», e solo chi deve ancora giocare.</summary>
    public List<string> SwitchableTeams =>
        S.Current is { Stage: GhigliottinaStage.Intro } ? [.. S.TeamOrder.Skip(S.TeamPos + 1)] : [];

    public bool SwitchTo(string teamId)
    {
        if (!SwitchableTeams.Contains(teamId) || S.Current is null) return false;
        if (!GameState.SwapTurn(S.TeamOrder, S.TeamPos, teamId)) return false;
        S.Current.TeamId = S.TeamOrder[S.TeamPos];
        return true;
    }

    public void Begin()
    {
        if (S.Current is { Stage: GhigliottinaStage.Intro }) S.Current.Stage = GhigliottinaStage.Choosing;
    }

    public GhigliottinaChoice? Choose(int optionIndex)
    {
        var turn = S.Current;
        var puzzle = Puzzle;
        if (turn is null || puzzle is null || turn.Stage != GhigliottinaStage.Choosing) return null;
        if (turn.Chosen.Count >= puzzle.Pairs.Count) return null;
        if (optionIndex is < 0 or > 1) return null;

        var pair = puzzle.Pairs[turn.Chosen.Count];
        var before = turn.Prize;
        var correct = optionIndex == pair.Correct;
        if (!correct) turn.Prize = GhigliottinaRules.Halve(turn.Prize);
        turn.Chosen.Add(optionIndex);

        if (turn.Chosen.Count == puzzle.Pairs.Count)
        {
            turn.Stage = GhigliottinaStage.Final;
            turn.FinalRemaining = content.FinalSeconds;
            turn.TimerStage = TimedStage.Ready;
        }
        return new GhigliottinaChoice(correct, before, turn.Prize);
    }

    /// <summary>Le parole giuste di ogni coppia: sono gli indizi della risposta finale.</summary>
    public IReadOnlyList<string> Clues =>
        Puzzle?.Pairs.Select(p => p.Options.ElementAtOrDefault(p.Correct) ?? "").ToList() ?? [];

    /// <summary>Indizi con la spiegazione del collegamento, da mostrare a soluzione rivelata.</summary>
    public IReadOnlyList<(string Word, string? Why)> ClueDetails =>
        Puzzle?.Pairs.Select(p => (p.Options.ElementAtOrDefault(p.Correct) ?? "", p.Explanation)).ToList() ?? [];

    public void StartTimer()
    {
        if (S.Current is { Stage: GhigliottinaStage.Final } t && t.TimerStage is TimedStage.Ready or TimedStage.Paused)
            t.TimerStage = TimedStage.Running;
    }

    public void PauseTimer()
    {
        if (S.Current is { TimerStage: TimedStage.Running } t) t.TimerStage = TimedStage.Paused;
    }

    public bool Tick(double seconds)
    {
        if (S.Current is not { TimerStage: TimedStage.Running } t) return false;
        t.FinalRemaining = Math.Max(0, t.FinalRemaining - seconds);
        if (t.FinalRemaining > 0) return false;
        t.TimerStage = TimedStage.TimeUp;
        return true;
    }

    public void ShowAnswer()
    {
        if (S.Current is { Stage: GhigliottinaStage.Final } t)
        {
            t.Stage = GhigliottinaStage.Revealed;
            if (t.TimerStage == TimedStage.Running) t.TimerStage = TimedStage.Paused;
        }
    }

    public ScoreEvent? Resolve(bool correct)
    {
        if (S.Current is not { Stage: GhigliottinaStage.Revealed } t) return null;
        t.Correct = correct;
        t.Stage = GhigliottinaStage.Done;
        if (correct && t.Prize > 0)
            return game.Award(t.TeamId, t.Prize, PhaseKey.Ghigliottina, $"Ghigliottina · {Puzzle?.Answer}");
        return null;
    }

    public void NextTeam()
    {
        if (S.Current is not { Stage: GhigliottinaStage.Done } t) return;
        S.Done.Add(t);
        S.TeamPos++;
        S.Current = NewTurn(S.TeamPos);
        if (S.Current is null) game.SetStatus(PhaseKey.Ghigliottina, PhaseStatus.Completata);
    }

    private GhigliottinaTurn? NewTurn(int pos)
    {
        if (pos >= S.TeamOrder.Count || S.PuzzleOrder.Count == 0) return null;
        return new GhigliottinaTurn
        {
            TeamId = S.TeamOrder[pos],
            PuzzleId = S.PuzzleOrder[pos % S.PuzzleOrder.Count],
            Prize = content.StartingPrize,
            FinalRemaining = content.FinalSeconds
        };
    }
}
