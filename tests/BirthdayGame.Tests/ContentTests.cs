namespace BirthdayGame.Tests;

/// <summary>
/// Controlli sui file in wwwroot/data: utili ogni volta che modifichi i contenuti.
/// Lancia "dotnet run" nella cartella dei test dopo aver cambiato un JSON.
/// </summary>
public static class ContentTests
{
    [Test]
    public static void Jeopardy_valido()
    {
        var c = H.Jeopardy();
        Assert.True(c.BoardCategories is >= 1 and <= 6, "da 1 a 6 categorie sul tabellone");
        Assert.True(c.Categories.Count >= c.BoardCategories, "servono almeno tante categorie quante ne escono");
        Assert.True(c.Categories.Count(x => x.Always) <= c.BoardCategories);
        foreach (var cat in c.Categories)
        {
            var values = cat.Questions.Select(q => q.Value).Distinct().Count();
            Assert.True(values <= 6, $"{cat.Name}: al massimo 6 valori diversi");
        }
        foreach (var cat in c.Categories)
            foreach (var byValue in cat.Questions.GroupBy(q => q.Value))
                Assert.True(byValue.Count() >= 5, $"{cat.Name} {byValue.Key}: servono 5 domande per avere 5 tabelloni diversi");
        Assert.True(c.PenaltyOnWrong, "nel Jeopardy l'errore deve togliere punti");
        var ids = c.AllQuestions.Select(q => q.Id).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count(), "id duplicati");
        Assert.True(c.AllQuestions.All(q => q.Value > 0 && q.Question.Length > 0 && q.Answer.Length > 0));
        Assert.True(c.Categories.All(cat => cat.Name.Length > 0 && cat.Questions.Count > 0));
    }

    [Test]
    public static void Intesa_valida_eParoleSufficienti()
    {
        var c = H.Intesa();
        Assert.True(c.Words.Count >= 200, "archivio ampio per più partite");
        Assert.Equal(c.Words.Count, c.Words.Select(w => w.Trim().ToLowerInvariant()).Distinct().Count(), "parole ripetute");
        Assert.True(c.SecondsPerTeam > 0 && c.PointsPerWord > 0);
    }

    [Test]
    public static void Ghigliottina_valida()
    {
        var c = H.Ghigliottina();
        Assert.True(c.Puzzles.Count >= 4, "almeno una per squadra con 4 squadre");
        Assert.Equal(c.Puzzles.Count, c.Puzzles.Select(p => p.Answer).Distinct().Count());
        Assert.Equal(c.Puzzles.Count, c.Puzzles.Select(p => p.Id).Distinct().Count());
        foreach (var p in c.Puzzles)
        {
            Assert.Equal(5, p.Pairs.Count, p.Id);
            Assert.True(p.Answer.Length > 0, p.Id);
            foreach (var pair in p.Pairs)
            {
                Assert.Equal(2, pair.Options.Count, p.Id);
                Assert.True(pair.Correct is 0 or 1, p.Id);
                Assert.True(pair.Options[0] != pair.Options[1], p.Id);
                Assert.True(!string.IsNullOrWhiteSpace(pair.Explanation), $"{p.Id}: manca la spiegazione di un indizio");
            }
        }
    }

    [Test]
    public static void Top100_valido()
    {
        var c = H.Top100();
        Assert.True(c.Lists.Count >= 15, "servono 15 classifiche: 3 round da 5");
        Assert.True(c.ListsPerRound == 5 && c.AnswersPerTeam == 2);
        Assert.Equal(c.Lists.Count, c.Lists.Select(l => l.Id).Distinct().Count());
        foreach (var l in c.Lists)
        {
            Assert.Equal(100, l.Items.Count, l.Id);
            Assert.True(l.Title.Length > 0, l.Id);
            Assert.Equal(100, l.Items.Select(BirthdayGame.Core.Logic.TextMatch.Normalize).Distinct().Count(), $"{l.Id}: voci doppie");
            Assert.True(l.Items.All(i => i.Trim().Length > 0), l.Id);
        }
    }

    [Test]
    public static void DoveAccade_valido()
    {
        var c = H.DoveAccade();
        Assert.True(c.Questions.Count >= 15, "almeno 15 domande");
        Assert.True(c.Questions.Count >= 4 * c.QuestionsPerTeam, "abbastanza anche per 4 squadre");
        Assert.Equal(c.Questions.Count, c.Questions.Select(q => q.Id).Distinct().Count());
        foreach (var q in c.Questions)
        {
            Assert.Equal(4, q.Options.Count, q.Id);
            Assert.Equal(4, q.Options.Distinct().Count(), q.Id);
            Assert.True(q.Correct is >= 0 and <= 3, q.Id);
            Assert.True(q.Question.Length > 10 && !string.IsNullOrWhiteSpace(q.Detail), q.Id);
        }
        var positions = c.Questions.GroupBy(q => q.Correct).Count();
        Assert.Equal(4, positions, "la risposta giusta deve capitare in tutte e quattro le posizioni");
    }

    [Test]
    public static void Percorso_valido()
    {
        var c = H.Percorso();
        Assert.True(c.Length is >= 20 and <= 60);
        Assert.True(c.StepsByPlacement.Count >= 3 && c.StepsByPlacement[0] > 0);
        Assert.True(c.StepsByPlacement.Zip(c.StepsByPlacement.Skip(1)).All(p => p.First >= p.Second), "caselle decrescenti col piazzamento");
        Assert.Equal(c.Specials.Count, c.Specials.Select(s => s.Square).Distinct().Count());
        Assert.True(c.Specials.All(s => s.Square > 0 && s.Square < c.Length));
        Assert.True(c.BonusQuestions.Count >= c.Specials.Count, "domande di riserva sufficienti");
        Assert.Equal(2, c.FesteggiatiSteps);
        Assert.Equal(2, c.FesteggiatiWrongSteps, "la domanda sbagliata sui festeggiati toglie 2 caselle");
        Assert.Equal(c.BonusQuestions.Count, c.BonusQuestions.Select(q => q.Id).Distinct().Count());

    }

    [Test]
    public static void PiuVotata_valida()
    {
        var c = H.PiuVotata();
        Assert.Equal(5, c.QuestionsPerGame);
        Assert.True(c.Questions.Count >= 15, "almeno tre giocate senza ripetizioni");
        Assert.Equal(c.Questions.Count, c.Questions.Select(q => q.Id).Distinct().Count());
        Assert.Equal(c.Questions.Count, c.Questions.Select(q => q.Question).Distinct().Count());
        foreach (var q in c.Questions)
        {
            Assert.Equal(5, q.Answers.Count, q.Id);
            Assert.Equal(5, q.Answers.Distinct().Count(), q.Id);
            Assert.True(q.Answers.All(a => a.Trim().Length > 0) && q.Question.Length > 10, q.Id);
        }
    }
}
