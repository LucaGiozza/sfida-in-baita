namespace BirthdayGame.Core.Content;

// Formato dei file JSON in wwwroot/data. Tutti i valori di punteggio
// e di tempo sono qui, così si bilancia il gioco senza toccare il codice.

public class JeopardyContent
{
    /// <summary>Se true, una risposta sbagliata toglie il valore della casella.</summary>
    public bool PenaltyOnWrong { get; set; }

    /// <summary>Quante categorie finiscono sul tabellone di una partita (0 = tutte).</summary>
    public int BoardCategories { get; set; } = 5;
    public List<JeopardyCategory> Categories { get; set; } = [];

    public IEnumerable<JeopardyQuestion> AllQuestions => Categories.SelectMany(c => c.Questions);

    public JeopardyQuestion? Find(string id) => AllQuestions.FirstOrDefault(q => q.Id == id);

    public JeopardyCategory? CategoryOf(string id) =>
        Categories.FirstOrDefault(c => c.Questions.Any(q => q.Id == id));
}

public class JeopardyCategory
{
    public string Name { get; set; } = "";

    /// <summary>Se true la categoria è sempre sul tabellone (es. quella sui festeggiati).</summary>
    public bool Always { get; set; }

    /// <summary>Più domande con lo stesso valore: a ogni partita ne esce una per valore.</summary>
    public List<JeopardyQuestion> Questions { get; set; } = [];
}

public class JeopardyQuestion
{
    public string Id { get; set; } = "";
    public int Value { get; set; }
    public string Question { get; set; } = "";
    public string Answer { get; set; } = "";
}

public class IntesaContent
{
    public int SecondsPerTeam { get; set; } = 60;

    /// <summary>Quanti turni gioca ogni squadra, alternandosi con le altre: i punti si sommano.</summary>
    public int TurnsPerTeam { get; set; } = 1;
    public int PointsPerWord { get; set; } = 1;

    /// <summary>Punti tolti dal pulsante "Errore" (mai sotto zero).</summary>
    public int ErrorPenalty { get; set; } = 1;

    /// <summary>Numero massimo di "passo" per turno. 0 = illimitati.</summary>
    public int MaxPasses { get; set; }
    public List<string> Words { get; set; } = [];
}

public class GhigliottinaContent
{
    public int StartingPrize { get; set; } = 100;
    public int FinalSeconds { get; set; } = 60;
    public List<GhigliottinaPuzzle> Puzzles { get; set; } = [];

    public GhigliottinaPuzzle? Find(string id) => Puzzles.FirstOrDefault(p => p.Id == id);
}

public class GhigliottinaPuzzle
{
    public string Id { get; set; } = "";
    public List<GhigliottinaPair> Pairs { get; set; } = [];
    public string Answer { get; set; } = "";
}

public class GhigliottinaPair
{
    /// <summary>Le due parole proposte.</summary>
    public List<string> Options { get; set; } = [];

    /// <summary>Indice (0 o 1) della parola collegata alla soluzione.</summary>
    public int Correct { get; set; }

    /// <summary>Come l’indizio si lega alla soluzione: compare quando la si rivela.</summary>
    public string? Explanation { get; set; }
}

public class Top100Content
{
    /// <summary>Quante classifiche si giocano in un round.</summary>
    public int ListsPerRound { get; set; } = 5;

    /// <summary>Risposte a disposizione di ogni squadra per ciascuna classifica.</summary>
    public int AnswersPerTeam { get; set; } = 2;
    public List<TopList> Lists { get; set; } = [];

    public TopList? Find(string? id) => Lists.FirstOrDefault(l => l.Id == id);
}

public class TopList
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";

    /// <summary>Nota per il conduttore (fonte, anno, cosa si intende).</summary>
    public string? Note { get; set; }

    /// <summary>Dal primo all’ultimo: la posizione è anche il numero di punti.</summary>
    public List<string> Items { get; set; } = [];
}

public class DoveAccadeContent
{
    public int QuestionsPerTeam { get; set; } = 5;
    public int Points { get; set; } = 1;
    public List<DoveAccadeQuestion> Questions { get; set; } = [];

    public DoveAccadeQuestion? Find(string? id) => Questions.FirstOrDefault(q => q.Id == id);
}

public class DoveAccadeQuestion
{
    public string Id { get; set; } = "";

    /// <summary>Il fatto, scritto come domanda («In quale paese…»).</summary>
    public string Question { get; set; } = "";
    public List<string> Options { get; set; } = [];

    /// <summary>Indice (0..3) dell’opzione giusta.</summary>
    public int Correct { get; set; }

    /// <summary>Spiegazione mostrata dopo la risposta.</summary>
    public string? Detail { get; set; }
}

public class PiuVotataContent
{
    /// <summary>Quante classifiche si chiudono in una giocata.</summary>
    public int QuestionsPerGame { get; set; } = 5;
    public List<PiuVotataQuestion> Questions { get; set; } = [];

    public PiuVotataQuestion? Find(string? id) => Questions.FirstOrDefault(q => q.Id == id);
}

public class PiuVotataQuestion
{
    public string Id { get; set; } = "";
    public string Question { get; set; } = "";

    /// <summary>Le risposte dalla più detta alla meno detta: la prima vale più punti.</summary>
    public List<string> Answers { get; set; } = [];
}

public class IdentikitContent
{
    /// <summary>Quanti personaggi si indovinano in una giocata.</summary>
    public int CharactersPerGame { get; set; } = 8;
    public List<IdentikitCharacter> Characters { get; set; } = [];

    public IdentikitCharacter? Find(string? id) => Characters.FirstOrDefault(c => c.Id == id);
}

public class IdentikitCharacter
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";

    /// <summary>Tipo di personaggio (sport, musica, cinema, tv...): serve a non farne uscire due uguali di fila.</summary>
    public string Category { get; set; } = "";

    /// <summary>Gli indizi dal più vago al più facile: con il primo si prendono più punti.</summary>
    public List<string> Clues { get; set; } = [];
}

/// <summary>Domanda con risposta: usata per le domande sui festeggiati e per quelle di riserva.</summary>
public class FinaleQuestion
{
    public string Id { get; set; } = "";
    public string Question { get; set; } = "";
    public string Answer { get; set; } = "";
}
