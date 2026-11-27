using BirthdayGame.Core.Engines;
using BirthdayGame.Core.Logic;
using BirthdayGame.Core.Models;

namespace BirthdayGame.Tests;

/// <summary>Estrazione casuale dagli archivi e memoria di ciò che è già uscito.</summary>
public static class SeenTests
{
    [Test]
    public static void Jeopardy_tabellone_5temi_unaDomandaPerValore()
    {
        for (var seed = 1; seed <= 30; seed++)
        {
            var g = H.NewGame(3, seed);
            var e = new JeopardyEngine(g, H.Jeopardy());
            e.EnsureStarted();
            var board = e.Board;
            Assert.Equal(5, board.Count);
            Assert.Equal("Cinema,Geografia,Scienza,Sport,Storia", string.Join(",", board.Select(b => b.Category.Name).OrderBy(n => n)));
            foreach (var col in board)
                Assert.Equal("100,200,300,400,500", string.Join(",", col.Questions.Select(q => q.Value)));
            Assert.Equal(25, e.RemainingCount);
        }
    }

    [Test]
    public static void Jeopardy_partiteDiverse_tabelloniDiversi()
    {
        var boards = Enumerable.Range(1, 20).Select(seed =>
        {
            var g = H.NewGame(2, seed);
            new JeopardyEngine(g, H.Jeopardy()).EnsureStarted();
            return string.Join(",", g.Jeopardy.BoardQuestionIds);
        }).Distinct().Count();
        Assert.True(boards >= 18, $"solo {boards} tabelloni diversi su 20");
    }

    [Test]
    public static void Jeopardy_cinquePartiteDiFila_nessunaDomandaRipetuta()
    {
        var seen = new HashSet<string>();
        var asked = new List<string>();
        for (var game = 0; game < 5; game++)
        {
            var g = H.NewGame(4, 1000 + game);
            var e = new JeopardyEngine(g, H.Jeopardy(), seen);
            e.EnsureStarted();
            foreach (var id in g.Jeopardy.BoardQuestionIds.ToList())
            {
                e.Open(id); e.ShowAnswer(); e.Resolve(true);
                asked.Add(id);
            }
            seen.UnionWith(SeenHistory.Collect(g));
        }
        Assert.Equal(125, asked.Count);
        Assert.Equal(125, asked.Distinct().Count(), "in 5 partite escono 125 domande tutte diverse");
    }

    [Test]
    public static void Jeopardy_archivioEsaurito_continuaAFunzionare()
    {
        var c = H.Jeopardy();
        var seen = c.AllQuestions.Select(q => SeenHistory.Jeopardy + q.Id).ToHashSet();
        var g = H.NewGame(2);
        var e = new JeopardyEngine(g, c, seen);
        e.EnsureStarted();
        Assert.Equal(25, e.RemainingCount);
    }

    [Test]
    public static void Jeopardy_salvataggioVecchioSenzaTabellone_usaTutteLeDomande()
    {
        var g = H.NewGame(2);
        var c = H.Jeopardy();
        g.SetStatus(PhaseKey.Jeopardy, PhaseStatus.InCorso);
        g.Jeopardy.TeamOrder = ["t1", "t2"];
        var e = new JeopardyEngine(g, c);
        e.EnsureStarted();
        Assert.Equal(c.AllQuestions.Count(), g.Jeopardy.BoardQuestionIds.Count);
    }

    [Test]
    public static void Intesa_partitaSuccessiva_parolePrimaMaiViste()
    {
        var c = H.Intesa();
        var g1 = H.NewGame(4, 5);
        var e1 = new IntesaEngine(g1, c);
        e1.EnsureStarted();
        for (var t = 0; t < 4; t++)
        {
            e1.Start();
            for (var k = 0; k < 12; k++) e1.Correct();
            e1.Tick(999); e1.NextTeam();
        }
        var seen = SeenHistory.Collect(g1).ToHashSet();
        Assert.True(seen.Count >= 48);

        var g2 = H.NewGame(4, 6);
        new IntesaEngine(g2, c, seen).EnsureStarted();
        var fresh = c.Words.Count - seen.Count;
        Assert.True(g2.Intesa.WordOrder.Take(fresh).All(w => !seen.Contains(SeenHistory.WordKey(w))));
        Assert.Equal(c.Words.Count, g2.Intesa.WordOrder.Count);
    }

    [Test]
    public static void Ghigliottina_trePartiteDaTre_noveDiverse()
    {
        var c = H.Ghigliottina();
        var seen = new HashSet<string>();
        var used = new List<string>();
        for (var game = 0; game < 3; game++)
        {
            var g = H.NewGame(3, 50 + game);
            var e = new GhigliottinaEngine(g, c, seen);
            e.EnsureStarted();
            for (var t = 0; t < 3; t++)
            {
                e.Begin();
                used.Add(e.Current!.PuzzleId);
                foreach (var p in e.Puzzle!.Pairs) e.Choose(p.Correct);
                e.ShowAnswer(); e.Resolve(true); e.NextTeam();
            }
            seen.UnionWith(SeenHistory.Collect(g));
        }
        Assert.Equal(9, used.Distinct().Count());
    }

    [Test]
    public static void Storico_raccoglieSoloCioCheEStatoMostrato()
    {
        var g = H.NewGame(2, 9);
        Assert.Equal(0, SeenHistory.Collect(g).Count());
        var e = new JeopardyEngine(g, H.Jeopardy());
        e.EnsureStarted();
        Assert.Equal(0, SeenHistory.Collect(g).Count(), "il tabellone estratto non conta finché le domande non escono");
        var id = g.Jeopardy.BoardQuestionIds[0];
        e.Open(id); e.ShowAnswer(); e.Resolve(false);
        Assert.Equal(SeenHistory.Jeopardy + id, SeenHistory.Collect(g).Single());

        var i = new IntesaEngine(g, H.Intesa());
        i.EnsureStarted(); i.Start();
        Assert.Equal(2, SeenHistory.Collect(g).Count());
    }
}
