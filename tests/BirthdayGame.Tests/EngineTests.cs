using BirthdayGame.Core.Content;
using BirthdayGame.Core.Engines;
using BirthdayGame.Core.Models;

namespace BirthdayGame.Tests;

public static class EngineTests
{
    // ---------------- Jeopardy ----------------

    [Test]
    public static void Jeopardy_turniAlternati_soloLaSquadraDiTurnoPrendePunti()
    {
        var g = H.NewGameT1Last(3);
        var e = new JeopardyEngine(g, H.Jeopardy());
        e.EnsureStarted();
        Assert.Equal("t1", e.CurrentTeamId);
        var q30 = e.Board[0].Questions.First(q => q.Value == 300).Id;
        var q50 = e.Board[1].Questions.First(q => q.Value == 500).Id;
        Assert.True(e.Open(q30));
        e.ShowAnswer();
        e.Resolve(true);
        Assert.Equal(300, g.ScoreOf("t1"));
        Assert.Equal("t2", e.CurrentTeamId);
        Assert.True(e.Open(q50));
        e.ShowAnswer();
        e.Resolve(false);
        Assert.Equal(-500, g.ScoreOf("t2"), "la risposta sbagliata toglie il valore della casella");
        Assert.Equal("t3", e.CurrentTeamId);
        Assert.True(e.IsUsed(q30));
        Assert.False(e.Open(q30));
    }

    [Test]
    public static void Jeopardy_penalitaSeAttivata()
    {
        var g = H.NewGameT1Last(2);
        var c = H.Jeopardy();
        c.PenaltyOnWrong = true;
        var e = new JeopardyEngine(g, c);
        e.EnsureStarted();
        e.Open(e.Board[0].Questions.First(q => q.Value == 400).Id);
        e.ShowAnswer();
        e.Resolve(false);
        Assert.Equal(-400, g.ScoreOf("t1"));
        c.PenaltyOnWrong = false;
        e.Open(e.Board[1].Questions.First(q => q.Value == 400).Id);
        e.ShowAnswer();
        e.Resolve(false);
        Assert.Equal(0, g.ScoreOf("t2"), "senza penalità l'errore non toglie nulla");
    }

    [Test]
    public static void Jeopardy_annullaPrimaDellaRisposta_nonConsumaIlTurno()
    {
        var g = H.NewGameT1Last(2);
        var e = new JeopardyEngine(g, H.Jeopardy());
        e.EnsureStarted();
        var a = e.Board[0].Questions[0].Id;
        var b = e.Board[0].Questions[1].Id;
        Assert.True(e.Open(a));
        Assert.False(e.Open(b));
        Assert.True(e.Cancel());
        Assert.Equal("t1", e.CurrentTeamId);
        Assert.False(e.IsUsed(a));
        e.Open(a);
        e.ShowAnswer();
        Assert.False(e.Cancel());
    }

    [Test]
    public static void Jeopardy_tabelloneCompleto_chiudeLaFase()
    {
        var g = H.NewGame(4);
        var e = new JeopardyEngine(g, H.Jeopardy());
        e.EnsureStarted();
        var all = g.Jeopardy.BoardQuestionIds.ToList();
        Assert.Equal(25, all.Count);
        var i = 0;
        foreach (var id in all)
        {
            Assert.True(e.Open(id));
            e.ShowAnswer();
            e.Resolve(i++ % 2 == 0);
            g = H.Reload(g);
            e = new JeopardyEngine(g, e.Content);
            e.EnsureStarted();
        }
        Assert.True(e.IsBoardComplete);
        Assert.Equal(PhaseStatus.Completata, g.StatusOf(PhaseKey.Jeopardy));
        Assert.Equal(all.Count, g.Jeopardy.Outcomes.Count);
        Assert.Equal(all.Count, g.Jeopardy.Turn);
    }

    [Test]
    public static void Jeopardy_ripresaDopoRiapertura_domandaAperta()
    {
        var g = H.NewGameT1Last(2);
        var e = new JeopardyEngine(g, H.Jeopardy());
        e.EnsureStarted();
        var open = e.Board[2].Questions.First(q => q.Value == 300).Id;
        var boardBefore = string.Join(",", g.Jeopardy.BoardQuestionIds);
        e.Open(open);
        e.ShowAnswer();
        g = H.Reload(g);
        e = new JeopardyEngine(g, H.Jeopardy());
        e.EnsureStarted();
        Assert.Equal(boardBefore, string.Join(",", g.Jeopardy.BoardQuestionIds));
        Assert.Equal(open, e.OpenQuestion!.Id);
        Assert.True(e.AnswerShown);
        e.Resolve(true);
        Assert.Equal(300, g.ScoreOf("t1"));
    }

    // ---------------- Intesa ----------------

    [Test]
    public static void Intesa_paroleGiusteAssegnateSubito_eLimitePasso()
    {
        var g = H.NewGameT1Last(2);
        var c = H.Intesa();
        var e = new IntesaEngine(g, c);
        e.EnsureStarted();
        Assert.Null(e.State.CurrentWord);
        Assert.Null(e.Correct());
        e.Start();
        var first = e.State.CurrentWord;
        Assert.NotNull(first);
        var team = e.CurrentTeamId!;
        Assert.Equal("t1", team, "comincia la squadra più indietro");
        e.Correct(); e.Correct();
        Assert.Equal(2 * c.PointsPerWord, g.ScoreOf(team));
        for (var i = 0; i < c.MaxPasses; i++) Assert.True(e.Pass());
        Assert.False(e.Pass());
        Assert.Equal(0, e.PassesLeft);
        Assert.True(e.Error());
        Assert.Equal(2 * c.PointsPerWord - c.ErrorPenalty, g.ScoreOf(team));
        Assert.Equal(0, g.ScoreOf("t2"));
    }

    [Test]
    public static void Intesa_tempoScaduto_bloccaLeAzioni()
    {
        var g = H.NewGame(2);
        var e = new IntesaEngine(g, H.Intesa());
        e.EnsureStarted();
        e.Start();
        Assert.False(e.Tick(30));
        Assert.True(e.Tick(31));
        Assert.Equal(TimedStage.TimeUp, e.State.Stage);
        Assert.Equal(0.0, e.State.Remaining);
        Assert.Null(e.Correct());
        Assert.False(e.Pass());
        Assert.False(e.Tick(1));
    }

    [Test]
    public static void Intesa_pausaFermaIlTempo_eRiaperturaMetteInPausa()
    {
        var g = H.NewGame(2);
        var e = new IntesaEngine(g, H.Intesa());
        e.EnsureStarted();
        e.Start();
        e.Tick(10);
        e.Pause();
        e.Tick(20);
        Assert.Near(50, e.State.Remaining, 1e-9);
        e.Start();
        e.Tick(5);
        var word = e.State.CurrentWord;
        g = H.Reload(g);
        e = new IntesaEngine(g, H.Intesa());
        e.EnsureStarted();
        Assert.Equal(TimedStage.Paused, e.State.Stage);
        Assert.Equal(word, e.State.CurrentWord);
        Assert.Near(45, e.State.Remaining, 1e-9);
    }

    [Test]
    public static void Intesa_tutteLeSquadre_poiFaseCompletata_paroleMaiRipetute()
    {
        var g = H.NewGame(4);
        var e = new IntesaEngine(g, H.Intesa());
        e.EnsureStarted();
        var seen = new List<string>();
        var turns = e.TotalTurns;
        Assert.Equal(4 * H.Intesa().TurnsPerTeam, turns);
        for (var t = 0; t < turns; t++)
        {
            Assert.Equal(g.Intesa.TeamOrder[t % 4], e.CurrentTeamId);
            e.Start();
            for (var k = 0; k < 5; k++) { seen.Add(e.State.CurrentWord!); e.Correct(); }
            e.Tick(999);
            e.NextTeam();
        }
        Assert.True(e.IsComplete);
        Assert.Equal(PhaseStatus.Completata, g.StatusOf(PhaseKey.Intesa));
        Assert.Equal(seen.Count, seen.Distinct().Count());
        Assert.True(g.Teams.All(t => g.ScoreOf(t.Id) == 5 * H.Intesa().PointsPerWord * H.Intesa().TurnsPerTeam));
        Assert.Equal(turns, g.Intesa.Results.Count);
    }

    [Test]
    public static void Intesa_paroleFinite_nonVaInErrore()
    {
        var g = H.NewGame(2);
        var c = new IntesaContent { Words = ["uno", "due"], SecondsPerTeam = 60, PointsPerWord = 1 };
        var e = new IntesaEngine(g, c);
        e.EnsureStarted();
        e.Start();
        e.Correct(); e.Correct();
        Assert.True(e.OutOfWords);
        Assert.Null(e.Correct());
        e.NextTeam();
        e.Start();
        Assert.True(e.OutOfWords);
        e.NextTeam();
        Assert.True(e.IsComplete);
    }

    // ---------------- Ghigliottina ----------------

    [Test]
    public static void Ghigliottina_dimezzaAdOgniErrore_eAssegnaIlMontepremi()
    {
        var g = H.NewGameT1Last(2);
        var c = H.Ghigliottina();
        var e = new GhigliottinaEngine(g, c);
        e.EnsureStarted();
        var turn = e.Current!;
        Assert.Equal("t1", turn.TeamId);
        Assert.Null(e.Choose(0));
        e.Begin();
        var pairs = e.Puzzle!.Pairs;
        // giusta, sbagliata, sbagliata, giusta, sbagliata -> 100 -> 50 -> 25 -> 25 -> 12
        bool[] plan = [true, false, false, true, false];
        for (var i = 0; i < 5; i++)
        {
            var option = plan[i] ? pairs[i].Correct : 1 - pairs[i].Correct;
            var res = e.Choose(option)!;
            Assert.Equal(plan[i], res.WasCorrect);
        }
        Assert.Equal(12, turn.Prize);
        Assert.Equal(GhigliottinaStage.Final, turn.Stage);
        Assert.Null(e.Choose(0));
        Assert.Equal(5, e.Clues.Count);
        Assert.True(e.Clues.SequenceEqual(pairs.Select(p => p.Options[p.Correct])));
        Assert.True(e.ClueDetails.Select(d => d.Word).SequenceEqual(e.Clues));
        Assert.True(e.ClueDetails.All(d => !string.IsNullOrWhiteSpace(d.Why)), "ogni indizio ha la sua spiegazione");
        Assert.Null(e.Resolve(true));
        e.ShowAnswer();
        var ev = e.Resolve(true);
        Assert.Equal(12, ev!.Points);
        Assert.Equal(12, g.ScoreOf("t1"));
        e.NextTeam();
        Assert.Equal("t2", e.Current!.TeamId);
        Assert.Equal(c.StartingPrize, e.Current.Prize);
        Assert.True(e.Current.PuzzleId != turn.PuzzleId);
    }

    [Test]
    public static void Ghigliottina_rispostaSbagliata_nessunPunto_eFaseCompletata()
    {
        var g = H.NewGame(3);
        var e = new GhigliottinaEngine(g, H.Ghigliottina());
        e.EnsureStarted();
        for (var t = 0; t < 3; t++)
        {
            e.Begin();
            foreach (var p in e.Puzzle!.Pairs) e.Choose(p.Correct);
            e.StartTimer();
            e.Tick(70);
            Assert.Equal(TimedStage.TimeUp, e.Current!.TimerStage);
            e.ShowAnswer();
            e.Resolve(false);
            e.NextTeam();
        }
        Assert.True(e.IsComplete);
        Assert.Equal(0, H.Total(g));
        Assert.Equal(PhaseStatus.Completata, g.StatusOf(PhaseKey.Ghigliottina));
        Assert.Equal(3, g.Ghigliottina.Done.Select(d => d.PuzzleId).Distinct().Count());
    }

    [Test]
    public static void Ghigliottina_riaperturaAMetaScelta()
    {
        var g = H.NewGame(2);
        var e = new GhigliottinaEngine(g, H.Ghigliottina());
        e.EnsureStarted();
        e.Begin();
        var p = e.Puzzle!.Pairs;
        e.Choose(1 - p[0].Correct);
        e.Choose(p[1].Correct);
        g = H.Reload(g);
        e = new GhigliottinaEngine(g, H.Ghigliottina());
        e.EnsureStarted();
        Assert.Equal(2, e.CurrentPairIndex);
        Assert.Equal(50, e.Current!.Prize);
        Assert.Equal(GhigliottinaStage.Choosing, e.Current.Stage);
    }

    [Test]
    public static void Ghigliottina_menoPuzzleCheSquadre_siRipetono()
    {
        var g = H.NewGame(4);
        var c = H.Ghigliottina();
        c.Puzzles = c.Puzzles.Take(2).ToList();
        var e = new GhigliottinaEngine(g, c);
        e.EnsureStarted();
        Assert.True(e.NotEnoughPuzzles);
        for (var t = 0; t < 4; t++)
        {
            e.Begin();
            foreach (var p in e.Puzzle!.Pairs) e.Choose(p.Correct);
            e.ShowAnswer(); e.Resolve(true); e.NextTeam();
        }
        Assert.True(e.IsComplete);
        Assert.Equal(400, H.Total(g));
    }
}
