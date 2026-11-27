using BirthdayGame.Core.Models;

namespace BirthdayGame.Core.Content;

/// <summary>Il percorso dalla baita alla vetta (file percorso.json).</summary>
public class PathContent
{
    public int Length { get; set; } = 40;

    /// <summary>Caselle per il primo, secondo, terzo... classificato di ogni gioco.</summary>
    public List<int> StepsByPlacement { get; set; } = [5, 3, 1, 0];

    /// <summary>Caselle per chi vince e chi perde quando le squadre sono solo due (in parità: la via di mezzo a entrambe).</summary>
    public List<int> StepsByPlacementTwoTeams { get; set; } = [5, 2];

    public int FuniviaSteps { get; set; } = 2;
    public int ValangaSteps { get; set; } = 1;
    public int RifugioSteps { get; set; } = 1;

    /// <summary>Caselle guadagnate rispondendo bene a una domanda sui festeggiati.</summary>
    public int FesteggiatiSteps { get; set; } = 2;

    /// <summary>Caselle perse sbagliando una domanda sui festeggiati (0 = nessuna penalità).</summary>
    public int FesteggiatiWrongSteps { get; set; } = 2;
    public List<PathSpecial> Specials { get; set; } = [];

    /// <summary>Domande di riserva, usate se quelle sui festeggiati inserite dall’app sono finite.</summary>
    public List<FinaleQuestion> BonusQuestions { get; set; } = [];

    public PathSpecial? SpecialAt(int square) => Specials.FirstOrDefault(s => s.Square == square);
}

public class PathSpecial
{
    public int Square { get; set; }
    public SpecialType Type { get; set; }
}
