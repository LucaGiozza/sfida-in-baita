using BirthdayGame.Core.Content;
using BirthdayGame.Core.Engines;
using BirthdayGame.Core.Logic;
using BirthdayGame.Core.Models;

namespace BirthdayGame.Tests;

/// <summary>Top 100 e Dove accade?</summary>
public static class NewGamesTests
{
    private static Top100Content Small() => new()
    {
        ListsPerRound = 2,
        AnswersPerTeam = 2,
        Lists =
        [
            new() { Id = "a", Title = "A", Items = [.. Enumerable.Range(1, 100).Select(i => $"a{i}")] },
            new() { Id = "b", Title = "B", Items = [.. Enumerable.Range(1, 100).Select(i => $"b{i}")] },
            new() { Id = "c", Title = "C", Items = [.. Enumerable.Range(1, 100).Select(i => $"c{i}")] }
        ]
    };

    [Test]
    public static void Top100_puntiUgualiAllaPosizione_eFuoriClassificaZero()
    {
        var g = H.NewGame(3);
        var e = new Top100Engine(g, Small());
        e.EnsureStarted();
        Assert.Equal(3, e.AllLists.Count);
        Assert.Equal(2, e.PicksPerRound);
        Assert.Equal(0, e.RoundLists.Count);
        var list = e.AllLists[1];
        Assert.Null(e.Answer(5));
        Assert.True(e.OpenList(list.Id));
        Assert.False(e.OpenList(e.AllLists[0].Id), "una classifica alla volta");
        Assert.False(g.Top100.ListShown);
        e.ShowList();
        var first = e.CurrentTeamId!;
        Assert.Equal(1, e.AnswerNumber);
        Assert.Equal(1, e.Answer(1)!.Points);
        Assert.Equal(1, g.PhaseScoreOf(first, PhaseKey.Top100));
        var second = e.CurrentTeamId!;
        Assert.True(second != first);
        Assert.Equal(100, e.Answer(100)!.Points);
        Assert.Equal(100, g.PhaseScoreOf(second, PhaseKey.Top100));
        var third = e.CurrentTeamId!;
        Assert.Equal(0, e.Answer(0, "non c’è")!.Points);
        Assert.Equal(0, g.PhaseScoreOf(third, PhaseKey.Top100));
        Assert.Equal(first, e.CurrentTeamId, "secondo giro di risposte");
        Assert.Equal(2, e.AnswerNumber);
        Assert.Null(e.Answer(100), "una voce già detta non si può ridare");
        Assert.Null(e.Answer(101));
        Assert.Equal(20, e.Answer(20)!.Points);
        Assert.False(e.CancelList());
        e.Answer(0); e.Answer(37);
        Assert.True(e.CurrentListFinished);
        Assert.Null(e.CurrentTeamId);
        Assert.Null(e.Answer(50), "finite le risposte la classifica è chiusa");
        Assert.Equal(21, e.PointsIn(list.Id, first));
        e.CloseList();
        Assert.Null(e.CurrentList);
        Assert.True(e.IsDone(list.Id));
        Assert.False(e.OpenList(list.Id));
        Assert.False(e.IsComplete);
    }

    [Test]
    public static void Top100_ogniClassificaIniziaUnaSquadraDiversa_eRoundCompleto()
    {
        var g = H.NewGame(3);
        var c = H.Top100();
        var e = new Top100Engine(g, c);
        e.EnsureStarted();
        Assert.Equal(15, e.AllLists.Count);
        Assert.True(e.AllLists.All(l => e.CanChoose(l.Id)), "all'inizio sono tutte disponibili");
        var starters = new List<string>();
        var pickers = new List<string>();
        // i giocatori scelgono quelle che vogliono, non le prime
        foreach (var list in e.AllLists.Where((_, i) => i % 3 == 1).Take(5).ToList())
        {
            pickers.Add(e.PickerTeamId!);
            Assert.True(e.OpenList(list.Id));
            starters.Add(e.CurrentTeamId!);
            for (var k = 0; k < 6; k++)
            {
                g = H.Reload(g); e = new Top100Engine(g, c); e.EnsureStarted();
                Assert.NotNull(e.Answer(k + 1));
            }
            e.CloseList();
        }
        Assert.Equal(3, starters.Distinct().Count());
        Assert.Equal(3, pickers.Distinct().Count(), "a turno sceglie una squadra diversa");
        Assert.True(e.IsComplete);
        Assert.Equal(5, e.RoundLists.Count);
        Assert.True(e.AllLists.All(l => !e.CanChoose(l.Id)), "dopo 5 classifiche non se ne scelgono altre");
        Assert.Null(e.PickerTeamId);
        Assert.Equal(PhaseStatus.Completata, g.StatusOf(PhaseKey.Top100));
        Assert.Equal(30, g.Top100.Answers.Count);
        Assert.True(g.Teams.All(t => g.Top100.Answers.Count(a => a.TeamId == t.Id) == 10), "10 risposte a squadra");
    }

    [Test]
    public static void Top100_treRound_quindiciClassificheDiverse()
    {
        var c = H.Top100();
        var seen = new HashSet<string>();
        var used = new List<string>();
        for (var round = 0; round < 3; round++)
        {
            var g = H.NewGame(3, 700 + round);
            var e = new Top100Engine(g, c, seen);
            e.EnsureStarted();
            Assert.Equal(15 - 5 * round, e.AllLists.Count(l => e.CanChoose(l.Id)), "quelle già giocate non si possono riscegliere");
            foreach (var list in e.AllLists.Where(l => e.CanChoose(l.Id)).Take(5).ToList())
            {
                used.Add(list.Id);
                Assert.True(e.OpenList(list.Id));
                for (var k = 0; k < 6; k++) e.Answer(k + 1);
                e.CloseList();
            }
            seen.UnionWith(SeenHistory.Collect(g));
        }
        Assert.Equal(15, used.Distinct().Count());
        // finite tutte, si possono rigiocare
        var g4 = H.NewGame(3, 999);
        var e4 = new Top100Engine(g4, c, seen);
        e4.EnsureStarted();
        Assert.True(e4.AllLists.All(l => e4.PlayedBefore(l.Id) && e4.CanChoose(l.Id)));
    }

    [Test]
    public static void Top100_annullaSceltaPrimaDiRispondere()
    {
        var g = H.NewGame(2);
        var e = new Top100Engine(g, Small());
        e.EnsureStarted();
        var id = e.AllLists[0].Id;
        e.OpenList(id);
        Assert.True(e.CancelList());
        Assert.Null(e.CurrentList);
        Assert.False(e.IsDone(id));
        Assert.Equal(0, e.RoundLists.Count, "la scelta annullata non conta");
        Assert.True(e.CanChoose(id));
        Assert.True(e.OpenList(e.AllLists[2].Id));
    }

    private static DoveAccadeContent Three() => new()
    {
        QuestionsPerTeam = 1,
        Points = 1,
        Questions =
        [
            new() { Id = "q1", Question = "Dove?", Options = ["A", "B", "C", "D"], Correct = 2 },
            new() { Id = "q2", Question = "Dove?", Options = ["A", "B", "C", "D"], Correct = 0 },
            new() { Id = "q3", Question = "Dove?", Options = ["A", "B", "C", "D"], Correct = 3 }
        ]
    };

    [Test]
    public static void DoveAccade_giustaSubito_puntoAlProprietario()
    {
        var g = H.NewGame(3);
        var e = new DoveAccadeEngine(g, Three());
        e.EnsureStarted();
        Assert.Equal(3, e.TotalQuestions);
        var owner = e.OwnerTeamId!;
        Assert.Equal(owner, e.AnsweringTeamId);
        Assert.False(e.IsSteal);
        Assert.Equal(DoveAccadeOutcome.Correct, e.Choose(e.CurrentQuestion!.Correct));
        Assert.Equal(1, g.PhaseScoreOf(owner, PhaseKey.DoveAccade));
        Assert.Equal(owner, g.DoveAccade.WinnerTeamId);
        Assert.Equal(DoveAccadeOutcome.None, e.Choose(0), "domanda già chiusa");
        e.Next();
        Assert.True(e.OwnerTeamId != owner, "la domanda dopo è di un’altra squadra");
    }

    [Test]
    public static void DoveAccade_sbagliata_laSquadraDopoRubaIlPunto()
    {
        var g = H.NewGame(3);
        var e = new DoveAccadeEngine(g, Three());
        e.EnsureStarted();
        var q = e.CurrentQuestion!;
        var owner = e.OwnerTeamId!;
        var wrong = (q.Correct + 1) % 4;
        Assert.Equal(DoveAccadeOutcome.WrongNextTeam, e.Choose(wrong));
        var thief = e.AnsweringTeamId!;
        Assert.True(thief != owner && e.IsSteal);
        Assert.Equal(DoveAccadeOutcome.None, e.Choose(wrong), "l’opzione già sbagliata non si può ridire");
        g = H.Reload(g); e = new DoveAccadeEngine(g, Three()); e.EnsureStarted();
        Assert.Equal(thief, e.AnsweringTeamId);
        Assert.Equal(DoveAccadeOutcome.Correct, e.Choose(q.Correct));
        Assert.Equal(0, g.PhaseScoreOf(owner, PhaseKey.DoveAccade));
        Assert.Equal(1, g.PhaseScoreOf(thief, PhaseKey.DoveAccade));
    }

    [Test]
    public static void DoveAccade_sbaglianoTutte_zeroPunti_eFaseCompleta()
    {
        var g = H.NewGame(3);
        var c = Three();
        var e = new DoveAccadeEngine(g, c);
        e.EnsureStarted();
        var q = e.CurrentQuestion!;
        var wrongs = Enumerable.Range(0, 4).Where(o => o != q.Correct).ToList();
        Assert.Equal(DoveAccadeOutcome.WrongNextTeam, e.Choose(wrongs[0]));
        Assert.Equal(DoveAccadeOutcome.WrongNextTeam, e.Choose(wrongs[1]));
        Assert.Equal(DoveAccadeOutcome.WrongNobodyLeft, e.Choose(wrongs[2]));
        Assert.True(g.DoveAccade.Resolved);
        Assert.Null(g.DoveAccade.WinnerTeamId);
        Assert.Null(e.AnsweringTeamId);
        Assert.Equal(0, H.Total(g));
        e.Next();
        e.Choose(e.CurrentQuestion!.Correct); e.Next();
        e.Choose(e.CurrentQuestion!.Correct); e.Next();
        Assert.True(e.IsComplete);
        Assert.Equal(PhaseStatus.Completata, g.StatusOf(PhaseKey.DoveAccade));
        Assert.Equal(2, H.Total(g));
    }

    [Test]
    public static void DoveAccade_dueSquadre_unSoloTentativoDiFurto()
    {
        var g = H.NewGame(2);
        var e = new DoveAccadeEngine(g, new DoveAccadeContent { QuestionsPerTeam = 1, Questions = Three().Questions });
        e.EnsureStarted();
        Assert.Equal(2, e.TotalQuestions);
        var q = e.CurrentQuestion!;
        Assert.Equal(DoveAccadeOutcome.WrongNextTeam, e.Choose((q.Correct + 1) % 4));
        Assert.Equal(DoveAccadeOutcome.WrongNobodyLeft, e.Choose((q.Correct + 2) % 4));
    }

    [Test]
    public static void DoveAccade_contenutiVeri_cinqueDomandeATesta_tutteDiverse()
    {
        var c = H.DoveAccade();
        var g = H.NewGame(3);
        var e = new DoveAccadeEngine(g, c);
        e.EnsureStarted();
        Assert.Equal(15, e.TotalQuestions);
        var asked = new List<string>();
        var owners = new List<string>();
        while (!e.IsComplete)
        {
            asked.Add(e.CurrentQuestion!.Id); owners.Add(e.OwnerTeamId!);
            e.Choose(e.CurrentQuestion.Correct); e.Next();
        }
        Assert.Equal(15, asked.Distinct().Count());
        Assert.True(g.Teams.All(t => owners.Count(o => o == t.Id) == 5));
        var seen = SeenHistory.Collect(g).ToHashSet();
        var g2 = H.NewGame(3, 999);
        new DoveAccadeEngine(g2, c, seen).EnsureStarted();
        Assert.True(g2.DoveAccade.QuestionOrder.Take(15).All(id => !seen.Contains(SeenHistory.DoveAccade + id)), "secondo giro: 15 domande nuove");
    }
}
