using BirthdayGame.Core.Content;
using BirthdayGame.Core.Engines;
using BirthdayGame.Core.Logic;
using BirthdayGame.Core.Models;

namespace BirthdayGame.Tests;

public static class PiuVotataTests
{
    private static PiuVotataContent Two() => new()
    {
        QuestionsPerGame = 2,
        Questions =
        [
            new() { Id = "a", Question = "Domanda A?", Answers = ["a1", "a2", "a3", "a4", "a5"] },
            new() { Id = "b", Question = "Domanda B?", Answers = ["b1", "b2", "b3", "b4", "b5"] },
            new() { Id = "c", Question = "Domanda C?", Answers = ["c1", "c2", "c3", "c4", "c5"] }
        ]
    };

    [Test]
    public static void Punti_5_4_3_2_1_chiIndovinaContinua_chiSbagliaPassa()
    {
        var g = H.NewGame(3);
        var e = new PiuVotataEngine(g, Two());
        e.EnsureStarted();
        Assert.Equal(2, e.TotalQuestions);
        var first = e.CurrentTeamId!;
        Assert.Equal(5, e.Hit(1)!.Points);
        Assert.Equal(first, e.CurrentTeamId, "chi indovina resta di turno");
        Assert.Equal(1, e.Hit(5)!.Points);
        Assert.Null(e.Hit(5), "una risposta già trovata non si ripete");
        Assert.Null(e.Hit(6));
        Assert.Equal(6, g.PhaseScoreOf(first, PhaseKey.PiuVotata));
        Assert.True(e.Miss());
        var second = e.CurrentTeamId!;
        Assert.True(second != first);
        Assert.Equal(4, e.Hit(2)!.Points);
        e.Miss();
        var third = e.CurrentTeamId!;
        Assert.True(third != first && third != second);
        e.Miss();
        Assert.Equal(first, e.CurrentTeamId, "dopo l'ultima squadra si ricomincia dalla prima");
        Assert.Equal(3, e.Hit(3)!.Points);
        Assert.False(g.PiuVotata.Closed);
        Assert.Equal(2, e.Hit(4)!.Points);
        Assert.True(g.PiuVotata.Closed, "trovate tutte e cinque, la classifica si chiude");
        Assert.Null(e.CurrentTeamId);
        Assert.Null(e.Hit(1));
        Assert.Equal(15, H.Total(g));
    }

    [Test]
    public static void ConcludiClassifica_scopreLeRimasteSenzaPunti()
    {
        var g = H.NewGame(2);
        var e = new PiuVotataEngine(g, Two());
        e.EnsureStarted();
        var team = e.CurrentTeamId!;
        e.Hit(2);
        Assert.True(e.Conclude());
        Assert.True(g.PiuVotata.Closed);
        Assert.Equal(5, g.PiuVotata.Hits.Count, "tutte e cinque scoperte");
        Assert.Equal(team, e.HitAt(2)!.TeamId);
        Assert.Null(e.HitAt(1)!.TeamId);
        Assert.Equal(4, H.Total(g), "le risposte scoperte non danno punti");
        Assert.False(e.Conclude());
        Assert.False(e.Miss());
    }

    [Test]
    public static void ParteSempreChiHaMenoPunti()
    {
        var g = H.NewGame(3);
        g.AwardSteps("t1", 9, null, ""); g.AwardSteps("t2", 2, null, ""); g.AwardSteps("t3", 5, null, "");
        var e = new PiuVotataEngine(g, Two());
        e.EnsureStarted();
        Assert.Equal("t2", e.CurrentTeamId, "a zero punti per tutti parte chi è più indietro sul percorso");
        e.Hit(1); e.Miss();
        Assert.Equal("t3", e.CurrentTeamId);
        e.Hit(3); e.Conclude();
        g = H.Reload(g); e = new PiuVotataEngine(g, Two()); e.EnsureStarted();
        e.Next();
        Assert.Equal("t1", e.CurrentTeamId, "la seconda classifica parte da chi ha meno punti nel gioco");
        e.Conclude(); e.Next();
        Assert.True(e.IsComplete);
        Assert.Equal(PhaseStatus.Completata, g.StatusOf(PhaseKey.PiuVotata));
    }

    [Test]
    public static void CinqueClassifichePerGiocata_eMaiLeStesseAlGiroDopo()
    {
        var c = H.PiuVotata();
        var seen = new HashSet<string>();
        var used = new List<string>();
        for (var round = 0; round < 3; round++)
        {
            var g = H.NewGame(3, 40 + round);
            var e = new PiuVotataEngine(g, c, seen);
            e.EnsureStarted();
            Assert.Equal(5, e.TotalQuestions);
            while (!e.IsComplete)
            {
                used.Add(e.CurrentQuestion!.Id);
                e.Hit(1); e.Conclude(); e.Next();
            }
            seen.UnionWith(SeenHistory.Collect(g));
        }
        Assert.Equal(15, used.Distinct().Count());
    }

    [Test]
    public static void SiPremiaSulPercorsoComeGliAltriGiochi()
    {
        var g = H.NewGame(3);
        var e = new PiuVotataEngine(g, Two());
        e.EnsureStarted();
        var a = e.CurrentTeamId!;
        e.Hit(1); e.Miss();
        var b = e.CurrentTeamId!;
        e.Hit(4); e.Conclude(); e.Next();
        e.Conclude(); e.Next();
        var path = new PathEngine(g, new PathContent { StepsByPlacement = [5, 3, 1, 0] });
        Assert.True(path.PendingPhases.Contains(PhaseKey.PiuVotata));
        path.AwardPhase(PhaseKey.PiuVotata);
        Assert.Equal(5, g.PositionOf(a));
        Assert.Equal(3, g.PositionOf(b));
        Assert.True(path.CanReplay(PhaseKey.PiuVotata));
    }
}
