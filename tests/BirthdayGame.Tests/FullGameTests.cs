using BirthdayGame.Core.Engines;
using BirthdayGame.Core.Models;

namespace BirthdayGame.Tests;

/// <summary>
/// Partite intere con 2, 3 e 4 squadre, salvando e ricaricando lo stato
/// dopo OGNI azione (come se il tablet si spegnesse continuamente).
/// Alla fine il totale dei punti deve coincidere con quanto assegnato.
/// </summary>
public static class FullGameTests
{
    [Test] public static void PartitaCompleta_2squadre() => Play(2, 11);
    [Test] public static void PartitaCompleta_3squadre() => Play(3, 22);
    [Test] public static void PartitaCompleta_4squadre() => Play(4, 33);

    private static void Play(int teams, int seed)
    {
        var rng = new Random(seed);
        var g = H.NewGame(teams, seed);
        var expected = 0;

        // Jeopardy: si giocano tutte le caselle
        var jc = H.Jeopardy();
        var first = new JeopardyEngine(g, jc); first.EnsureStarted();
        foreach (var id in g.Jeopardy.BoardQuestionIds.ToList())
        {
            g = H.Reload(g);
            var e = new JeopardyEngine(g, jc); e.EnsureStarted();
            e.Open(id);
            g = H.Reload(g); e = new JeopardyEngine(g, jc); e.EnsureStarted();
            e.ShowAnswer();
            var ok = rng.Next(3) > 0;
            e.Resolve(ok);
            expected += ok ? jc.Find(id)!.Value : jc.PenaltyOnWrong ? -jc.Find(id)!.Value : 0;
        }
        Assert.Equal(PhaseStatus.Completata, g.StatusOf(PhaseKey.Jeopardy));
        Assert.Equal(expected, H.Total(g));

        // Intesa
        var ic = H.Intesa();
        for (var t = 0; t < teams * ic.TurnsPerTeam; t++)
        {
            g = H.Reload(g);
            var e = new IntesaEngine(g, ic); e.EnsureStarted();
            e.Start();
            for (var k = 0; k < 8; k++)
            {
                g = H.Reload(g); e = new IntesaEngine(g, ic); e.EnsureStarted(); e.Start();
                switch (rng.Next(4))
                {
                    case 0: e.Pass(); break;
                    case 1:
                        var team = e.CurrentTeamId!;
                        var had = g.PhaseScoreOf(team, PhaseKey.Intesa);
                        e.Error();
                        if (had > 0) expected -= ic.ErrorPenalty;
                        Assert.True(g.PhaseScoreOf(team, PhaseKey.Intesa) >= 0, "mai sotto zero");
                        break;
                    default: e.Correct(); expected += ic.PointsPerWord; break;
                }
                e.Tick(3);
            }
            e.Tick(1000);
            e.NextTeam();
        }
        Assert.Equal(PhaseStatus.Completata, g.StatusOf(PhaseKey.Intesa));
        Assert.Equal(expected, H.Total(g));

        // Ghigliottina
        var gc = H.Ghigliottina();
        for (var t = 0; t < teams; t++)
        {
            g = H.Reload(g);
            var e = new GhigliottinaEngine(g, gc); e.EnsureStarted();
            e.Begin();
            for (var p = 0; p < 5; p++)
            {
                g = H.Reload(g); e = new GhigliottinaEngine(g, gc); e.EnsureStarted();
                e.Choose(rng.Next(2));
            }
            e.StartTimer(); e.Tick(20);
            g = H.Reload(g); e = new GhigliottinaEngine(g, gc); e.EnsureStarted();
            e.ShowAnswer();
            var ok = rng.Next(2) == 0;
            var prize = e.Current!.Prize;
            e.Resolve(ok);
            if (ok) expected += prize;
            e.NextTeam();
        }
        Assert.Equal(PhaseStatus.Completata, g.StatusOf(PhaseKey.Ghigliottina));
        Assert.Equal(expected, H.Total(g));

        // Top 100
        var tc = H.Top100();
        while (true)
        {
            g = H.Reload(g);
            var e = new Top100Engine(g, tc); e.EnsureStarted();
            if (e.IsComplete) break;
            if (e.CurrentList is null) { e.OpenList(e.AllLists.First(l => e.CanChoose(l.Id)).Id); e.ShowList(); continue; }
            if (e.CurrentListFinished) { e.CloseList(); continue; }
            var rank = rng.Next(4) == 0 ? 0 : rng.Next(1, 101);
            if (rank > 0 && e.TakenBy(e.CurrentList.Id, rank) is not null) rank = 0;
            e.Answer(rank, "risposta");
            expected += rank;
        }
        Assert.Equal(PhaseStatus.Completata, g.StatusOf(PhaseKey.Top100));
        Assert.Equal(5 * teams * 2, g.Top100.Answers.Count);
        Assert.Equal(expected, H.Total(g));

        // Dove accade?
        var dc = H.DoveAccade();
        while (true)
        {
            g = H.Reload(g);
            var e = new DoveAccadeEngine(g, dc); e.EnsureStarted();
            if (e.IsComplete) break;
            if (g.DoveAccade.Resolved) { e.Next(); continue; }
            var q = e.CurrentQuestion!;
            var options = Enumerable.Range(0, 4).Where(o => !g.DoveAccade.WrongOptions.Contains(o)).ToList();
            var pick = options[rng.Next(options.Count)];
            if (e.Choose(pick) == DoveAccadeOutcome.Correct) expected += dc.Points;
        }
        Assert.Equal(PhaseStatus.Completata, g.StatusOf(PhaseKey.DoveAccade));
        Assert.Equal(expected, H.Total(g));

        // Correzione manuale e annullamento in mezzo alla partita
        var manual = g.Award(g.Teams[0].Id, 7, null, "Correzione", manual: true);
        g = H.Reload(g);
        g.SetRevoked(manual.Id, true);
        g = H.Reload(g);
        Assert.Equal(expected, H.Total(g));

        // Più votata
        var vc = H.PiuVotata();
        while (true)
        {
            g = H.Reload(g);
            var e = new PiuVotataEngine(g, vc); e.EnsureStarted();
            if (e.IsComplete) break;
            if (g.PiuVotata.Closed) { e.Next(); continue; }
            switch (rng.Next(6))
            {
                case 0: e.Miss(); break;
                case 1: if (g.PiuVotata.Hits.Count(h => h.QuestionId == e.CurrentQuestion!.Id) >= 2) e.Conclude(); else e.Miss(); break;
                default:
                    var free = Enumerable.Range(1, 5).Where(r => e.HitAt(r) is null).ToList();
                    var rank = free[rng.Next(free.Count)];
                    var pts = e.PointsFor(rank);
                    if (e.Hit(rank) is not null) expected += pts;
                    break;
            }
        }
        Assert.Equal(PhaseStatus.Completata, g.StatusOf(PhaseKey.PiuVotata));
        Assert.Equal(expected, H.Total(g));

        // Identikit
        var kc = H.Load("identikit.json", BirthdayGame.Core.Serialization.GameJsonContext.Default.IdentikitContent);
        while (true)
        {
            g = H.Reload(g);
            var e = new IdentikitEngine(g, kc); e.EnsureStarted();
            if (e.IsComplete) break;
            if (g.Identikit.Resolved) { e.Next(); continue; }
            switch (rng.Next(4))
            {
                case 0: if (!e.NextClue()) e.Nobody(); break;
                case 1: e.NextClue(); break;
                default:
                    var pts = e.PointsNow;
                    if (e.Guess(g.Teams[rng.Next(teams)].Id) is not null) expected += pts;
                    break;
            }
        }
        Assert.Equal(PhaseStatus.Completata, g.StatusOf(PhaseKey.Identikit));
        Assert.Equal(expected, H.Total(g));

        // Percorso: premiazione di tutte le fasi giocate e caselle speciali
        var pc = H.Percorso();
        var path = new PathEngine(g, pc); path.EnsureStarted();
        Assert.Equal(7, path.PendingPhases.Count);
        foreach (var phase in path.PendingPhases.ToList())
        {
            g = H.Reload(g); path = new PathEngine(g, pc); path.EnsureStarted();
            path.AwardPhase(phase);
            while (path.CurrentSpecial is not null)
            {
                g = H.Reload(g); path = new PathEngine(g, pc);
                path.ShowSpecialAnswer();
                path.ResolveSpecial(rng.Next(2) == 0);
            }
        }
        Assert.Equal(0, path.PendingPhases.Count);
        Assert.True(g.Teams.All(t => g.PositionOf(t.Id) >= 0 && g.PositionOf(t.Id) <= g.PathLength));
        Assert.True(g.Teams.Any(t => g.PositionOf(t.Id) > 0));
        Assert.Equal(expected, H.Total(g), "le caselle non toccano i punti dei giochi");
        Assert.True(g.AllPhasesCompleted);
        Assert.Null(g.NextPhase());
        Assert.Equal(expected, H.Total(g));
        Assert.Equal(expected, g.Events.Where(e => !e.Revoked).Sum(e => e.Points));
        Assert.True(g.Ranking()[0].Score >= g.Ranking()[^1].Score);
    }
}
