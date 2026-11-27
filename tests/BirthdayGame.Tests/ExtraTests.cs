using BirthdayGame.Core.Content;
using BirthdayGame.Core.Engines;
using BirthdayGame.Core.Models;

namespace BirthdayGame.Tests;

/// <summary>Sorteggio delle squadre, doppi punti, correzione delle caselle del Jeopardy.</summary>
public static class ExtraTests
{
    [Test]
    public static void Sorteggio_dieciGiocatoriInTreSquadre_4_3_3()
    {
        var g = H.NewGame(3);
        g.SetPlayers(["Luca", " Marco ", "", "Sara", "luca", "Anna", "Gio", "Teo", "Mia", "Leo", "Zoe", "Ugo"]);
        Assert.Equal(10, g.Players.Count, "niente doppioni né righe vuote");
        Assert.Equal("Marco", g.Players[1]);
        var rng = new Random(5);
        var order = new List<string>();
        while (g.UnassignedPlayers.Count > 0)
        {
            var pool = g.UnassignedPlayers;
            var pick = pool[rng.Next(pool.Count)];
            var team = g.AssignPlayer(pick)!;
            order.Add(team.Id);
            Assert.Null(g.AssignPlayer(pick), "un giocatore non si sorteggia due volte");
        }
        Assert.Equal("4,3,3", string.Join(",", g.Teams.Select(t => t.Members.Count)));
        Assert.Equal("t1,t2,t3,t1,t2,t3,t1,t2,t3,t1", string.Join(",", order), "uno alla volta, a turno");
        Assert.Equal(10, g.Teams.SelectMany(t => t.Members).Distinct().Count());
        g = H.Reload(g);
        Assert.Equal(4, g.Teams[0].Members.Count);
        Assert.Null(g.AssignPlayer("Nessuno"));
    }

    [Test]
    public static void Sorteggio_modificaElenco_eRicomincia()
    {
        var g = H.NewGame(2);
        g.SetPlayers(["A", "B", "C", "D"]);
        g.AssignPlayer("A"); g.AssignPlayer("B"); g.AssignPlayer("C");
        g.SetPlayers(["A", "C", "D", "E"]);
        Assert.Equal("A,C", string.Join(",", g.Teams.SelectMany(t => t.Members).OrderBy(x => x)), "chi è stato tolto esce dalla squadra");
        Assert.Equal("D,E", string.Join(",", g.UnassignedPlayers));
        Assert.Equal("t2", g.NextDrawTeam!.Id, "tocca alla squadra con meno giocatori");
        g.ResetDraw();
        Assert.Equal(4, g.UnassignedPlayers.Count);
        g.Restart();
        Assert.Equal(4, g.Players.Count, "riavviare la partita non tocca le squadre");
    }

    [Test]
    public static void DoppiPunti_raddoppianoLeCaselleDeiGiochi()
    {
        var g = H.NewGame(3);
        g.Award("t1", 30, PhaseKey.Jeopardy, ""); g.Award("t2", 20, PhaseKey.Jeopardy, ""); g.Award("t3", 10, PhaseKey.Jeopardy, "");
        g.SetStatus(PhaseKey.Jeopardy, PhaseStatus.Completata);
        var e = new PathEngine(g, new PathContent { StepsByPlacement = [5, 3, 1, 0] });
        Assert.Equal("5,3,1", string.Join(",", e.Placements(PhaseKey.Jeopardy).Select(p => p.Steps)));
        g.DoubleSteps = true;
        Assert.Equal("10,6,2", string.Join(",", e.Placements(PhaseKey.Jeopardy).Select(p => p.Steps)));
        e.AwardPhase(PhaseKey.Jeopardy);
        Assert.Equal(10, g.PositionOf("t1"));
        g = H.Reload(g);
        Assert.True(g.DoubleSteps);
        g.DoubleSteps = false;
        Assert.Equal(10, g.PositionOf("t1"), "tornare ai punti normali non tocca ciò che è già stato assegnato");
    }

    [Test]
    public static void Jeopardy_correggiEsito_riassegnaLaDifferenza()
    {
        var g = H.NewGame(2);
        var c = H.Jeopardy();
        var e = new JeopardyEngine(g, c);
        e.EnsureStarted();
        var q = e.Board[0].Questions.First(x => x.Value == 300);
        e.Open(q.Id); e.ShowAnswer(); e.Resolve(false);
        var team = g.Jeopardy.Outcomes[0].TeamId;
        Assert.Equal(-300, g.PhaseScoreOf(team, PhaseKey.Jeopardy));
        Assert.Null(e.ChangeOutcome(q.Id, false), "già sbagliata: niente da cambiare");

        var ev = e.ChangeOutcome(q.Id, true)!;
        Assert.Equal(600, ev.Points);
        Assert.Equal(300, g.PhaseScoreOf(team, PhaseKey.Jeopardy), "da −300 a +300");
        Assert.True(e.OutcomeOf(q.Id)!.Correct);
        Assert.True(e.IsUsed(q.Id), "la casella resta giocata");
        Assert.Equal(1, g.Jeopardy.Turn, "il turno non cambia");

        e.ChangeOutcome(q.Id, false);
        Assert.Equal(-300, g.PhaseScoreOf(team, PhaseKey.Jeopardy));
        Assert.Null(e.ChangeOutcome("inesistente", true));

        c.PenaltyOnWrong = false;
        Assert.Equal(300, e.ChangeOutcome(q.Id, true)!.Points);
        g.SetStatus(PhaseKey.Jeopardy, PhaseStatus.Completata);
        g.AwardedPhases.Add(PhaseKey.Jeopardy);
        Assert.False(e.CanCorrect);
        Assert.Null(e.ChangeOutcome(q.Id, false), "dopo la premiazione non si corregge più");
    }
}
