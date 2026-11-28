using BirthdayGame.Core.Content;
using BirthdayGame.Core.Engines;
using BirthdayGame.Core.Models;

namespace BirthdayGame.Tests;

/// <summary>Il percorso: piazzamenti, caselle, caselle speciali, errore nell’intesa.</summary>
public static class PathTests
{
    private static GameState GameWithPhase(int teams, params int[] points)
    {
        var g = H.NewGame(teams);
        for (var i = 0; i < points.Length; i++)
            if (points[i] != 0) g.Award($"t{i + 1}", points[i], PhaseKey.Jeopardy, "");
        g.SetStatus(PhaseKey.Jeopardy, PhaseStatus.Completata);
        return g;
    }

    private static PathContent Plain() => new() { Length = 40, StepsByPlacement = [5, 3, 1, 0] };

    [Test]
    public static void Piazzamenti_5_3_1()
    {
        var g = GameWithPhase(3, 120, 300, 40);
        var e = new PathEngine(g, Plain());
        var p = e.Placements(PhaseKey.Jeopardy);
        Assert.Equal("t2:1:5,t1:2:3,t3:3:1", string.Join(",", p.Select(x => $"{x.Team.Id}:{x.Place}:{x.Steps}")));
        e.AwardPhase(PhaseKey.Jeopardy);
        Assert.Equal(5, g.PositionOf("t2")); Assert.Equal(3, g.PositionOf("t1")); Assert.Equal(1, g.PositionOf("t3"));
        Assert.Equal(300, g.PhaseScoreOf("t2", PhaseKey.Jeopardy));
    }

    [Test]
    public static void Piazzamenti_ilDistaccoNonConta_soloLaPosizione()
    {
        var a = GameWithPhase(2, 1000, 10);
        var b = GameWithPhase(2, 11, 10);
        Assert.Equal(new PathEngine(a, Plain()).Placements(PhaseKey.Jeopardy)[0].Steps,
                     new PathEngine(b, Plain()).Placements(PhaseKey.Jeopardy)[0].Steps);
    }

    [Test]
    public static void Piazzamenti_pariMerito_stesseCaselle_eZeroNonAvanza()
    {
        var g = GameWithPhase(4, 50, 50, 0, 20);
        var p = new PathEngine(g, Plain()).Placements(PhaseKey.Jeopardy);
        Assert.Equal("1:5,1:5,3:1,4:0", string.Join(",", p.Select(x => $"{x.Place}:{x.Steps}")));
        var zero = GameWithPhase(3, 0, 0, 0);
        Assert.True(new PathEngine(zero, Plain()).Placements(PhaseKey.Jeopardy).All(x => x.Steps == 0));
    }

    [Test]
    public static void Piazzamenti_conPuntiNegativi_chiEInRossoNonAvanza()
    {
        var g = GameWithPhase(3, 300, -200, -500);
        var p = new PathEngine(g, Plain()).Placements(PhaseKey.Jeopardy);
        Assert.Equal("t1:1:5,t2:2:0,t3:3:0", string.Join(",", p.Select(x => $"{x.Team.Id}:{x.Place}:{x.Steps}")));
    }

    [Test]
    public static void Premiazione_unaVoltaSola_eSoloAFaseConclusa()
    {
        var g = GameWithPhase(2, 30, 10);
        var e = new PathEngine(g, Plain());
        Assert.Equal(1, e.PendingPhases.Count);
        Assert.Equal(2, e.AwardPhase(PhaseKey.Jeopardy).Count);
        Assert.Equal(0, e.AwardPhase(PhaseKey.Jeopardy).Count);
        Assert.Equal(0, e.PendingPhases.Count);
        Assert.Equal(5, g.PositionOf("t1"));
        g.SetStatus(PhaseKey.Intesa, PhaseStatus.InCorso);
        g.Award("t1", 3, PhaseKey.Intesa, "");
        Assert.Equal(0, e.AwardPhase(PhaseKey.Intesa).Count);
    }

    [Test]
    public static void CaselleSpeciali_funiviaValangaRifugio()
    {
        var c = Plain();
        c.Specials = [new() { Square = 5, Type = SpecialType.Funivia }, new() { Square = 3, Type = SpecialType.Valanga }, new() { Square = 1, Type = SpecialType.Rifugio }];
        c.BonusQuestions = [new() { Id = "b1", Question = "?", Answer = "!" }, new() { Id = "b2", Question = "?", Answer = "!" }];
        var g = GameWithPhase(3, 90, 60, 30);
        var e = new PathEngine(g, c);
        e.AwardPhase(PhaseKey.Jeopardy);
        Assert.Equal(3, g.Specials.Count);

        var s1 = e.CurrentSpecial!;
        Assert.Equal(SpecialType.Funivia, s1.Type);
        Assert.Equal(2, e.ResolveSpecial());
        Assert.Equal(7, g.PositionOf("t1"));

        g = H.Reload(g); e = new PathEngine(g, c);
        Assert.Equal(SpecialType.Valanga, e.CurrentSpecial!.Type);
        Assert.Equal(-1, e.ResolveSpecial());
        Assert.Equal(2, g.PositionOf("t2"));

        var s3 = e.CurrentSpecial!;
        Assert.Equal(SpecialType.Rifugio, s3.Type);
        Assert.True(PathEngine.HasQuestion(s3));
        e.ShowSpecialAnswer();
        Assert.True(s3.AnswerShown);
        Assert.Equal(0, e.ResolveSpecial(correct: false));
        Assert.Equal(1, g.PositionOf("t3"));
        Assert.Null(e.CurrentSpecial);
        Assert.Equal(0, e.ResolveSpecial());
    }

    [Test]
    public static void CaselleSpeciali_nonSiConcatenano_eLaVettaNonNeHa()
    {
        var c = Plain();
        c.Length = 7;
        c.Specials = [new() { Square = 5, Type = SpecialType.Funivia }, new() { Square = 7, Type = SpecialType.Valanga }];
        var g = GameWithPhase(2, 90, 0);
        var e = new PathEngine(g, c);
        e.EnsureStarted();
        e.AwardPhase(PhaseKey.Jeopardy);
        e.ResolveSpecial();
        Assert.Equal(7, g.PositionOf("t1"));
        Assert.Null(e.CurrentSpecial, "arrivare su una speciale grazie a un’altra speciale non la attiva");
    }

    [Test]
    public static void Posizione_maiSottoZero_maiOltreLaVetta()
    {
        var g = H.NewGame(2);
        g.PathLength = 10;
        g.AwardSteps("t1", -4, null, "");
        Assert.Equal(0, g.PositionOf("t1"));
        g.AwardSteps("t2", 25, null, "");
        Assert.Equal(10, g.PositionOf("t2"));
        var ev = g.AwardSteps("t2", 3, null, "", manual: true);
        g.SetRevoked(ev.Id, true);
        Assert.Equal(10, g.PositionOf("t2"));
    }

    [Test]
    public static void Rifugi_domandeBonusDiverse()
    {
        var c = H.Percorso();
        var g = H.NewGame(4);
        var e = new PathEngine(g, c);
        var rifugio = c.Specials.First(s => s.Type == SpecialType.Festeggiati).Square;
        foreach (var phase in new[] { PhaseKey.Jeopardy, PhaseKey.Intesa, PhaseKey.Ghigliottina })
        {
            g.SetStatus(phase, PhaseStatus.Completata);
        }
        // tutte e 4 le squadre finiscono sullo stesso rifugio
        c.StepsByPlacement = [rifugio, rifugio, rifugio, rifugio];
        foreach (var t in g.Teams) g.Award(t.Id, 10, PhaseKey.Jeopardy, "");
        e.AwardPhase(PhaseKey.Jeopardy);
        var questions = g.Specials.Select(s => s.QuestionId).ToList();
        Assert.Equal(4, questions.Count);
        Assert.Equal(4, questions.Distinct().Count());
        Assert.True(questions.All(q => q is not null));
    }

    [Test]
    public static void Festeggiati_usaLeDomandeDelConduttore_poiLaRiserva()
    {
        var c = Plain();
        c.Specials = [new() { Square = 5, Type = SpecialType.Festeggiati }];
        c.StepsByPlacement = [5, 5, 5, 5];
        c.FesteggiatiSteps = 2;
        c.BonusQuestions = [new() { Id = "b1", Question = "Riserva?", Answer = "sì" }];
        List<FinaleQuestion> mine = [new() { Id = "x1", Question = "Dove è nato Samuele?", Answer = "" }, new() { Id = "x2", Question = "Il piatto preferito di Christian?", Answer = "Pizza" }];
        var g = GameWithPhase(4, 10, 10, 10, 10);
        var e = new PathEngine(g, c, null, mine);
        e.AwardPhase(PhaseKey.Jeopardy);
        Assert.Equal(4, g.Specials.Count);
        var texts = g.Specials.Select(s => s.QuestionText).ToList();
        Assert.True(texts.Take(2).All(t => t!.Contains("Samuele") || t.Contains("Christian")), "prima escono le mie");
        Assert.Equal(2, texts.Take(2).Distinct().Count());
        Assert.Equal("Riserva?", texts[2]);
        Assert.Equal(1, texts.Count(t => t == "Riserva?"), "finite le mie, esce la riserva");
        Assert.True(texts.All(t => !string.IsNullOrWhiteSpace(t)), "quando sono uscite tutte si ricomincia");

        Assert.Equal(2, e.ResolveSpecial(correct: true));
        Assert.Equal(7, g.PositionOf(g.Specials[0].TeamId));
        c.FesteggiatiWrongSteps = 0;
        Assert.Equal(0, e.ResolveSpecial(correct: false));
        Assert.Equal(5, g.PositionOf(g.Specials[1].TeamId));
        c.FesteggiatiWrongSteps = 2;
        Assert.False(g.Specials[2].Opened);
        e.OpenSpecial();
        Assert.True(g.Specials[2].Opened);
        Assert.Equal(-2, e.ResolveSpecial(correct: false));
        Assert.Equal(3, g.PositionOf(g.Specials[2].TeamId), "la risposta sbagliata toglie 2 caselle");
    }

    [Test]
    public static void Festeggiati_domandaModificataDopo_nonCambiaQuellaInCorso()
    {
        var c = Plain();
        c.Specials = [new() { Square = 5, Type = SpecialType.Festeggiati }];
        List<FinaleQuestion> mine = [new() { Id = "x1", Question = "Versione uno", Answer = "A" }];
        var g = GameWithPhase(2, 10, 0);
        var e = new PathEngine(g, c, null, mine);
        e.AwardPhase(PhaseKey.Jeopardy);
        mine[0].Question = "Versione due";
        g = H.Reload(g);
        Assert.Equal("Versione uno", g.Specials[0].QuestionText);
        Assert.Equal("A", g.Specials[0].AnswerText);
    }

    [Test]
    public static void NuovoGiro_soloATuttiIGiochiPremiati_ePuntiDelGiroAzzerati()
    {
        var g = H.NewGame(3);
        var e = new PathEngine(g, Plain());
        PhaseKey[] games = [PhaseKey.Jeopardy, PhaseKey.Intesa, PhaseKey.Ghigliottina, PhaseKey.Top100, PhaseKey.DoveAccade, PhaseKey.PiuVotata, PhaseKey.Identikit];
        Assert.False(e.CanStartNewLap);
        foreach (var phase in games)
        {
            g.Award("t1", 30, phase, ""); g.Award("t2", 20, phase, "");
            g.SetStatus(phase, PhaseStatus.Completata);
            Assert.False(e.StartNewLap(), "non prima di aver giocato e premiato tutto");
            e.AwardPhase(phase);
        }
        Assert.True(e.CanStartNewLap);
        Assert.Equal(35, g.PositionOf("t1")); Assert.Equal(21, g.PositionOf("t2"));

        Assert.True(e.StartNewLap());
        Assert.Equal(2, g.Lap);
        Assert.Equal(35, g.PositionOf("t1"), "le pedine restano dove sono");
        Assert.True(games.All(p => g.StatusOf(p) == PhaseStatus.DaGiocare));
        Assert.Equal(0, g.AwardedPhases.Count);
        Assert.Equal(0, g.PhaseScoreOf("t1", PhaseKey.Jeopardy), "i punti del giro precedente non contano");
        Assert.Equal(PhaseKey.Jeopardy, g.NextPhase());

        g.Award("t2", 5, PhaseKey.Jeopardy, "");
        g.SetStatus(PhaseKey.Jeopardy, PhaseStatus.Completata);
        var p2 = e.Placements(PhaseKey.Jeopardy);
        Assert.Equal("t2", p2[0].Team.Id);
        Assert.Equal(0, p2.First(x => x.Team.Id == "t1").Steps);
        e.AwardPhase(PhaseKey.Jeopardy);
        Assert.Equal(26, g.PositionOf("t2"));
        g = H.Reload(g);
        Assert.Equal(2, g.Lap);
        Assert.Equal(2, g.Events.Last().Lap);
    }

    [Test]
    public static void NuovoGiro_contenutiDiversiDalGiroPrima()
    {
        var seen = new HashSet<string>();
        var g = H.NewGame(3, 321);
        var jc = H.Jeopardy(); var gc = H.Ghigliottina();
        var j = new JeopardyEngine(g, jc, seen); j.EnsureStarted();
        var board1 = g.Jeopardy.BoardQuestionIds.ToList();
        Assert.Equal(25, board1.Count);
        foreach (var id in g.Jeopardy.BoardQuestionIds.ToList()) { j.Open(id); j.ShowAnswer(); j.Resolve(true); }
        var gh = new GhigliottinaEngine(g, gc, seen); gh.EnsureStarted();
        var puzzles1 = new List<string>();
        for (var t = 0; t < 3; t++) { gh.Begin(); puzzles1.Add(gh.Current!.PuzzleId); foreach (var p in gh.Puzzle!.Pairs) gh.Choose(p.Correct); gh.ShowAnswer(); gh.Resolve(true); gh.NextTeam(); }
        seen.UnionWith(BirthdayGame.Core.Logic.SeenHistory.Collect(g));

        g.StartNewLap();
        j = new JeopardyEngine(g, jc, seen); j.EnsureStarted();
        var board2 = g.Jeopardy.BoardQuestionIds.ToList();
        Assert.Equal(0, board1.Intersect(board2).Count(), "tabellone tutto nuovo al secondo giro");
        gh = new GhigliottinaEngine(g, gc, seen); gh.EnsureStarted();
        Assert.False(puzzles1.Contains(gh.Current!.PuzzleId));
        Assert.Equal(PhaseStatus.InCorso, g.StatusOf(PhaseKey.Jeopardy));
    }

    [Test]
    public static void Rigioca_unGiocoSubito_senzaAspettareGliAltri()
    {
        var g = H.NewGame(3, 55);
        var e = new PathEngine(g, Plain());
        var jc = H.Jeopardy();
        var seen = new HashSet<string>();
        var j = new JeopardyEngine(g, jc, seen); j.EnsureStarted();
        var board1 = g.Jeopardy.BoardQuestionIds.ToList();
        foreach (var id in board1) { j.Open(id); j.ShowAnswer(); j.Resolve(true); }
        seen.UnionWith(BirthdayGame.Core.Logic.SeenHistory.Collect(g));
        Assert.False(e.CanReplay(PhaseKey.Jeopardy), "prima va premiato sul percorso");
        Assert.False(e.CanReplay(PhaseKey.Intesa), "un gioco mai giocato non si rigioca");
        e.AwardPhase(PhaseKey.Jeopardy);
        var positions = g.Teams.ToDictionary(t => t.Id, t => g.PositionOf(t.Id));

        Assert.True(e.Replay(PhaseKey.Jeopardy));
        Assert.Equal(2, g.RoundOf(PhaseKey.Jeopardy));
        Assert.Equal(1, g.RoundOf(PhaseKey.Intesa));
        Assert.Equal(PhaseStatus.DaGiocare, g.StatusOf(PhaseKey.Jeopardy));
        Assert.Equal(PhaseKey.Jeopardy, g.NextPhase());
        Assert.True(g.Teams.All(t => g.PositionOf(t.Id) == positions[t.Id]), "le pedine non si muovono");
        Assert.True(g.Teams.All(t => g.PhaseScoreOf(t.Id, PhaseKey.Jeopardy) == 0), "punti del gioco da zero");

        j = new JeopardyEngine(g, jc, seen); j.EnsureStarted();
        Assert.Equal(0, board1.Intersect(g.Jeopardy.BoardQuestionIds).Count(), "domande tutte nuove");
        var first = g.Jeopardy.BoardQuestionIds[0];
        j.Open(first); j.ShowAnswer(); j.Resolve(true);
        g.SetStatus(PhaseKey.Jeopardy, PhaseStatus.Completata);
        e.AwardPhase(PhaseKey.Jeopardy);
        Assert.True(g.Teams.Sum(t => g.PositionOf(t.Id)) > positions.Values.Sum(), "la seconda giocata fa avanzare ancora");

        // terza volta di fila
        Assert.True(e.Replay(PhaseKey.Jeopardy));
        g = H.Reload(g);
        Assert.Equal(3, g.RoundOf(PhaseKey.Jeopardy));
    }

    [Test]
    public static void Riavvia_partitaDaCapo_stesseSquadre()
    {
        var g = H.NewGame(3);
        g.Teams[0].Name = "Lupi"; g.Teams[0].HasPhoto = true;
        g.Phases.Remove(PhaseKey.DoveAccade);
        g.PathLength = 30;
        g.Award("t1", 300, PhaseKey.Jeopardy, ""); g.AwardSteps("t1", 12, null, "");
        g.SetStatus(PhaseKey.Jeopardy, PhaseStatus.Completata);
        g.AwardedPhases.Add(PhaseKey.Jeopardy);
        g.ReplayPhase(PhaseKey.Intesa);
        g.Specials.Add(new PendingSpecial { TeamId = "t1" });
        g.Jeopardy.UsedQuestionIds.Add("x");
        var oldId = g.GameId;

        g.Restart();
        g = H.Reload(g);
        Assert.Equal(3, g.Teams.Count);
        Assert.Equal("Lupi", g.Teams[0].Name);
        Assert.True(g.Teams[0].HasPhoto && g.Started);
        Assert.Equal(30, g.PathLength);
        Assert.False(g.Phases.Contains(PhaseKey.DoveAccade), "restano i giochi scelti");
        Assert.Equal(0, g.Events.Count);
        Assert.True(g.Teams.All(t => g.PositionOf(t.Id) == 0 && g.ScoreOf(t.Id) == 0));
        Assert.True(g.Phases.All(p => g.StatusOf(p) == PhaseStatus.DaGiocare && g.RoundOf(p) == 1));
        Assert.Equal(0, g.AwardedPhases.Count + g.Specials.Count + g.Jeopardy.UsedQuestionIds.Count);
        Assert.Equal(1, g.Lap);
        Assert.True(g.GameId != oldId);
    }

    [Test]
    public static void Vetta_raggiunta()
    {
        var g = H.NewGame(2);
        g.PathLength = 8;
        Assert.False(g.SummitReached);
        g.AwardSteps("t1", 7, null, "");
        Assert.False(g.SummitReached);
        g.AwardSteps("t1", 5, null, "");
        Assert.True(g.SummitReached);
        Assert.Equal(8, g.PositionOf("t1"));
    }

    [Test]
    public static void Intesa_errore_toglieUnPunto_maMaiSottoZero()
    {
        var g = H.NewGame(2);
        var c = H.Intesa();
        var e = new IntesaEngine(g, c);
        e.EnsureStarted();
        e.Start();
        var team = e.CurrentTeamId!;
        Assert.Equal(1, c.PointsPerWord);
        var w1 = e.State.CurrentWord;
        Assert.True(e.Error());
        Assert.Equal(0, g.PhaseScoreOf(team, PhaseKey.Intesa), "da zero resta zero");
        Assert.True(e.State.CurrentWord != w1, "la parola viene saltata");
        e.Correct(); e.Correct();
        Assert.Equal(2, g.PhaseScoreOf(team, PhaseKey.Intesa));
        e.Error();
        Assert.Equal(1, g.PhaseScoreOf(team, PhaseKey.Intesa));
        e.Error(); e.Error(); e.Error();
        Assert.Equal(0, g.PhaseScoreOf(team, PhaseKey.Intesa));
        Assert.Equal(c.MaxPasses, e.PassesLeft, "gli errori non consumano i passo");
        Assert.True(e.Pass());
        Assert.Equal(0, g.PhaseScoreOf(team, PhaseKey.Intesa), "il passo non toglie punti");
    }
}
