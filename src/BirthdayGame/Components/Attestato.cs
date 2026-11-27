namespace BirthdayGame.Components;

/// <summary>Testi dell'attestato di vittoria che si apre inquadrando il QR sul podio.</summary>
public static class Attestato
{
    public static readonly string[] Frasi =
    [
        "Non vince chi sa tutto: vince chi sbaglia con più convinzione.",
        "La vetta è di chi ci crede. E di chi si ricorda le capitali.",
        "Oggi campioni, domani di nuovo quelli che non sanno dov’è il Lesotho.",
        "Il talento vi ha portati in alto, il vino ha fatto il resto.",
        "Chi dice che l’importante è partecipare è arrivato secondo.",
        "Da grandi quiz derivano grandi responsabilità.",
        "Ricordatevi di questo giorno: difficilmente si ripeterà.",
        "Avete dimostrato che studiare, in fondo, non serviva.",
        "La fortuna aiuta gli audaci, e stasera eravate audacissimi.",
        "Un piccolo passo per la squadra, un grande passo indietro per gli avversari."
    ];

    private static readonly string[] Mesi =
        ["gennaio", "febbraio", "marzo", "aprile", "maggio", "giugno", "luglio", "agosto", "settembre", "ottobre", "novembre", "dicembre"];

    public static string DataEstesa(DateTime d) => $"{d.Day} {Mesi[d.Month - 1]} {d.Year}";

    /// <summary>Indirizzo dell'attestato: tutti i dati sono nel link, così il telefono non ha bisogno della partita.</summary>
    public static string Link(string baseUri, IEnumerable<string> names, int square, int length, DateTime date, int quote) =>
        $"{baseUri}attestato?n={Uri.EscapeDataString(string.Join(" e ", names))}&p={square}&l={length}&d={date:yyyy-MM-dd}&q={quote}";
}
