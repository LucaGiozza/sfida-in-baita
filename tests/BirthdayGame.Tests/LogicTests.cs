using BirthdayGame.Core.Logic;
using BirthdayGame.Core.Models;

namespace BirthdayGame.Tests;

public static class LogicTests
{
    [Test]
    public static void Ricerca_ignoraAccentiMaiuscoleEPunteggiatura()
    {
        Assert.True(TextMatch.Contains("Città del Messico", "citta del mess"));
        Assert.True(TextMatch.Contains("L’Aquila", "l aquila"));
        Assert.True(TextMatch.Contains("L’Aquila", "AQUILA"));
        Assert.True(TextMatch.Contains("São Paulo", "sao"));
        Assert.True(TextMatch.Contains("Qualsiasi", ""));
        Assert.False(TextMatch.Contains("Roma", "milano"));
        Assert.Equal("d angelo", TextMatch.Normalize("  D’Angelo "));
    }

    [Test]
    public static void Ghigliottina_dimezzamenti()
    {
        var p = 100;
        int[] expected = [50, 25, 12, 6, 3, 1, 0, 0];
        foreach (var e in expected) { p = GhigliottinaRules.Halve(p); Assert.Equal(e, p); }
    }

    [Test]
    public static void Mescolamento_riproducibile_eCompleto()
    {
        var a = Shuffle.Of(Enumerable.Range(0, 50), new Random(7));
        var b = Shuffle.Of(Enumerable.Range(0, 50), new Random(7));
        Assert.True(a.SequenceEqual(b));
        Assert.True(a.OrderBy(x => x).SequenceEqual(Enumerable.Range(0, 50)));
        Assert.False(a.SequenceEqual(Enumerable.Range(0, 50)));
    }

    [Test]
    public static void Punti_eventi_annullaERipristina()
    {
        var g = H.NewGame(2);
        var e1 = g.Award("t1", 30, PhaseKey.Jeopardy, "a");
        g.Award("t1", 10, null, "b", manual: true);
        g.Award("t2", -5, null, "c", manual: true);
        Assert.Equal(40, g.ScoreOf("t1"));
        Assert.Equal(-5, g.ScoreOf("t2"));
        Assert.True(g.SetRevoked(e1.Id, true));
        Assert.False(g.SetRevoked(e1.Id, true));
        Assert.Equal(10, g.ScoreOf("t1"));
        Assert.True(g.SetRevoked(e1.Id, false));
        Assert.Equal(40, g.ScoreOf("t1"));
        Assert.Equal(3, g.Events.Count);
    }

    [Test]
    public static void Punti_squadraInesistenteRifiutata()
    {
        var g = H.NewGame(2);
        try { g.Award("nessuna", 10, null, "x"); }
        catch (InvalidOperationException) { return; }
        throw new AssertException("Doveva rifiutare la squadra inesistente");
    }

    [Test]
    public static void Classifica_pariMerito()
    {
        var g = H.NewGame(4);
        g.AwardSteps("t1", 5, null, "");
        g.AwardSteps("t2", 8, null, "");
        g.AwardSteps("t3", 5, null, "");
        g.Award("t4", 999, PhaseKey.Jeopardy, "i punti dei giochi non fanno classifica");
        var r = g.Ranking();
        Assert.Equal("t2", r[0].Team.Id); Assert.Equal(1, r[0].Position);
        Assert.Equal(2, r[1].Position); Assert.Equal(2, r[2].Position);
        Assert.Equal("t4", r[3].Team.Id); Assert.Equal(4, r[3].Position);
    }

    [Test]
    public static void OrdineTurni_parteChiEPiuIndietro_poiOrdineDiInserimento()
    {
        var g = H.NewGame(3);
        g.AwardSteps("t1", 8, null, ""); g.AwardSteps("t2", 3, null, ""); g.AwardSteps("t3", 5, null, "");
        foreach (var phase in g.Phases)
            Assert.Equal("t2,t3,t1", string.Join(",", g.RotatedTeamOrder(phase)), "ultima la t2: parte lei, poi t3 e t1");
        g.AwardSteps("t2", 10, null, "");
        Assert.Equal("t3,t1,t2", string.Join(",", g.RotatedTeamOrder(PhaseKey.Jeopardy)), "ora l’ultima è la t3");

        // ultime a pari merito: parte una di loro a sorte, mai chi è davanti, e riaprendo resta la stessa
        var starters = new HashSet<string>();
        for (var seed = 1; seed <= 40; seed++)
        {
            var tie = H.NewGame(3, seed);
            tie.AwardSteps("t1", 6, null, "");
            var order = tie.RotatedTeamOrder(PhaseKey.Intesa);
            Assert.True(order[0] is "t2" or "t3", $"seme {seed}: è partita {order[0]}");
            Assert.Equal(string.Join(",", order), string.Join(",", H.Reload(tie).RotatedTeamOrder(PhaseKey.Intesa)), "riaprendo non cambia");
            starters.Add(order[0]);
        }
        Assert.Equal(2, starters.Count, "su tante partite capitano entrambe");
    }

    [Test]
    public static void Salvataggio_andataERitorno_conservaTutto()
    {
        var g = H.NewGame(3);
        g.Award("t2", 20, PhaseKey.Top100, "x");
        g.SetStatus(PhaseKey.Jeopardy, PhaseStatus.Completata);
        g.SetStatus(PhaseKey.Intesa, PhaseStatus.InCorso);
        g.Phases.Remove(PhaseKey.DoveAccade);
        g.Teams[0].Motto = "Forza!";
        g.Teams[1].HasPhoto = true;
        g.PiuVotata.Hits.Add(new PiuVotataHit { QuestionId = "q", Rank = 2, TeamId = "t1" });
        g.Top100.Answers.Add(new Top100Answer { ListId = "l", TeamId = "t1", Rank = 42, Item = "Voce", Points = 42 });
        var r = H.Reload(g);
        Assert.Equal(g.Seed, r.Seed);
        Assert.Equal(20, r.ScoreOf("t2"));
        Assert.Equal(PhaseStatus.Completata, r.StatusOf(PhaseKey.Jeopardy));
        Assert.Equal(PhaseStatus.InCorso, r.StatusOf(PhaseKey.Intesa));
        Assert.False(r.Phases.Contains(PhaseKey.DoveAccade));
        Assert.Equal("Forza!", r.Teams[0].Motto);
        Assert.True(r.Teams[1].HasPhoto);
        Assert.Equal(2, r.PiuVotata.Hits[0].Rank);
        Assert.Equal(42, r.Top100.Answers[0].Rank);
        Assert.Equal(PhaseKey.Top100, r.Events[0].Phase);
    }
}
