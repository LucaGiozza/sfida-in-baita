namespace BirthdayGame.Core.Models;

// Lo stato di ogni fase è salvato insieme alla partita, così si può
// riprendere esattamente dal punto in cui ci si era fermati.

public class JeopardyState
{
    public List<string> TeamOrder { get; set; } = [];
    public List<string> UsedQuestionIds { get; set; } = [];

    /// <summary>Le domande estratte per il tabellone di questa partita.</summary>
    public List<string> BoardQuestionIds { get; set; } = [];
    public int Turn { get; set; }
    public string? OpenQuestionId { get; set; }
    public bool AnswerShown { get; set; }
    public List<JeopardyOutcome> Outcomes { get; set; } = [];
}

public class JeopardyOutcome
{
    public string QuestionId { get; set; } = "";
    public string TeamId { get; set; } = "";
    public bool Correct { get; set; }
}

public enum TimedStage
{
    Ready,
    Running,
    Paused,
    TimeUp
}

public class IntesaTeamResult
{
    public string TeamId { get; set; } = "";
    public int Correct { get; set; }
    public int Passes { get; set; }
    public int Voided { get; set; }
}

public class IntesaState
{
    public List<string> TeamOrder { get; set; } = [];
    public List<string> WordOrder { get; set; } = [];
    public int WordCursor { get; set; }
    public int TeamPos { get; set; }
    public TimedStage Stage { get; set; } = TimedStage.Ready;
    public double Remaining { get; set; }
    public string? CurrentWord { get; set; }
    public IntesaTeamResult Current { get; set; } = new();
    public List<IntesaTeamResult> Results { get; set; } = [];
}

public enum GhigliottinaStage
{
    Intro,
    Choosing,
    Final,
    Revealed,
    Done
}

public class GhigliottinaTurn
{
    public string TeamId { get; set; } = "";
    public string PuzzleId { get; set; } = "";
    public List<int> Chosen { get; set; } = [];
    public int Prize { get; set; }
    public GhigliottinaStage Stage { get; set; } = GhigliottinaStage.Intro;
    public double FinalRemaining { get; set; }
    public TimedStage TimerStage { get; set; } = TimedStage.Ready;
    public bool? Correct { get; set; }
}

public class GhigliottinaState
{
    public List<string> TeamOrder { get; set; } = [];
    public List<string> PuzzleOrder { get; set; } = [];
    public int TeamPos { get; set; }
    public GhigliottinaTurn? Current { get; set; }
    public List<GhigliottinaTurn> Done { get; set; } = [];
}

public class Top100Answer
{
    public string ListId { get; set; } = "";
    public string TeamId { get; set; } = "";

    /// <summary>Posizione in classifica (1..N); 0 se la risposta non è in classifica.</summary>
    public int Rank { get; set; }
    public string Item { get; set; } = "";
    public int Points { get; set; }
}

public class Top100State
{
    public List<string> TeamOrder { get; set; } = [];

    /// <summary>Le classifiche estratte per questo round.</summary>
    public List<string> RoundListIds { get; set; } = [];
    public List<string> DoneListIds { get; set; } = [];
    public string? CurrentListId { get; set; }
    public bool ListShown { get; set; }

    /// <summary>Risposte già date sulla classifica aperta.</summary>
    public int TurnInList { get; set; }
    public List<Top100Answer> Answers { get; set; } = [];
}

public class DoveAccadeState
{
    public List<string> TeamOrder { get; set; } = [];
    public List<string> QuestionOrder { get; set; } = [];

    /// <summary>Il conduttore ha già passato la schermata di spiegazione del gioco.</summary>
    public bool IntroSeen { get; set; }

    /// <summary>Indice della domanda in corso.</summary>
    public int Cursor { get; set; }

    /// <summary>Quante squadre hanno già provato a rispondere alla domanda in corso.</summary>
    public int Attempt { get; set; }
    public List<int> WrongOptions { get; set; } = [];
    public bool Resolved { get; set; }
    public string? WinnerTeamId { get; set; }
}

public enum SpecialType
{
    Funivia,
    Valanga,
    Rifugio,

    /// <summary>Domanda sui festeggiati: giudicano loro se la risposta è giusta.</summary>
    Festeggiati
}

/// <summary>Una pedina è finita su una casella speciale: va risolta dal conduttore.</summary>
public class PendingSpecial
{
    public string Id { get; set; } = Ids.New();
    public string TeamId { get; set; } = "";
    public int Square { get; set; }
    public SpecialType Type { get; set; }
    public string? QuestionId { get; set; }

    /// <summary>Testo della domanda e della risposta al momento dell’estrazione.</summary>
    public string? QuestionText { get; set; }
    public string? AnswerText { get; set; }

    /// <summary>Il conduttore ha aperto la schermata della domanda (prima c’è solo l’avviso).</summary>
    public bool Opened { get; set; }
    public bool AnswerShown { get; set; }
    public bool Resolved { get; set; }
    public int StepsApplied { get; set; }
}

public class PiuVotataHit
{
    public string QuestionId { get; set; } = "";

    /// <summary>Posizione in classifica della risposta (1 = la più detta).</summary>
    public int Rank { get; set; }

    /// <summary>Chi l’ha indovinata; null se è stata scoperta chiudendo la classifica.</summary>
    public string? TeamId { get; set; }
}

public class PiuVotataState
{
    public List<string> TeamOrder { get; set; } = [];

    /// <summary>Le domande estratte per questa giocata.</summary>
    public List<string> QuestionIds { get; set; } = [];
    public int Cursor { get; set; }
    public bool IntroSeen { get; set; }

    /// <summary>Posizione in TeamOrder della squadra che deve rispondere.</summary>
    public int TurnPos { get; set; }

    /// <summary>Il conduttore sta vedendo le risposte ancora coperte.</summary>
    public bool AnswersShown { get; set; }

    /// <summary>La classifica in corso è chiusa (tutte trovate, oppure conclusa dal conduttore).</summary>
    public bool Closed { get; set; }
    public List<PiuVotataHit> Hits { get; set; } = [];
}

public class IdentikitResult
{
    public string CharacterId { get; set; } = "";

    /// <summary>Chi ha indovinato; null se non l’ha indovinato nessuno.</summary>
    public string? TeamId { get; set; }

    /// <summary>Con quanti indizi scoperti è stato indovinato.</summary>
    public int Clues { get; set; }
    public int Points { get; set; }
}

public class IdentikitState
{
    /// <summary>I personaggi estratti per questa giocata.</summary>
    public List<string> CharacterIds { get; set; } = [];
    public int Cursor { get; set; }
    public bool IntroSeen { get; set; }

    /// <summary>Quanti indizi del personaggio in corso sono scoperti (si parte da 1).</summary>
    public int CluesShown { get; set; } = 1;

    /// <summary>Il personaggio in corso è stato svelato (indovinato oppure no).</summary>
    public bool Resolved { get; set; }
    public List<IdentikitResult> Results { get; set; } = [];
}
