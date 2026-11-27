namespace BirthdayGame.Core.Models;

/// <summary>
/// Ogni variazione di punteggio è un evento. Il punteggio di una squadra
/// è sempre la somma dei suoi eventi non annullati: niente viene mai perso.
/// </summary>
public class ScoreEvent
{
    public string Id { get; set; } = Ids.New();
    public string TeamId { get; set; } = "";
    /// <summary>Punti dentro il gioco: servono solo a stabilire il piazzamento in quella fase.</summary>
    public int Points { get; set; }

    /// <summary>Caselle guadagnate (o perse) sul percorso: è questo che decide chi vince la serata.</summary>
    public int Steps { get; set; }
    public PhaseKey? Phase { get; set; }

    /// <summary>Numero della giocata di quel gioco (ogni gioco si può rigiocare più volte).</summary>
    public int Lap { get; set; } = 1;
    public string Note { get; set; } = "";
    public DateTime At { get; set; } = DateTime.Now;
    public bool Manual { get; set; }
    public bool Revoked { get; set; }
}
