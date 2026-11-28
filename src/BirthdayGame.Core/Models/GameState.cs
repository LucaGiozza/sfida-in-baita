namespace BirthdayGame.Core.Models;

public class GameState
{
    public int SchemaVersion { get; set; } = 1;
    public string GameId { get; set; } = Ids.New();
    public int Seed { get; set; } = Random.Shared.Next(1, int.MaxValue);
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
    public bool Started { get; set; }

    public List<Team> Teams { get; set; } = [];
    public List<ScoreEvent> Events { get; set; } = [];

    /// <summary>Fasi attive, nell’ordine di gioco.</summary>
    public List<PhaseKey> Phases { get; set; } = [.. Models.Phases.All.Select(p => p.Key)];

    public Dictionary<PhaseKey, PhaseStatus> Status { get; set; } = [];

    /// <summary>Giri completi di tutti i giochi iniziati finora.</summary>
    public int Lap { get; set; } = 1;

    /// <summary>Quante volte è stato iniziato ogni gioco (1 = prima giocata).</summary>
    public Dictionary<PhaseKey, int> Rounds { get; set; } = [];

    public int RoundOf(PhaseKey phase) => Rounds.TryGetValue(phase, out var r) ? Math.Max(1, r) : 1;

    /// <summary>Se attivo, ogni gioco vinto fa avanzare del doppio (per accorciare la serata).</summary>
    public bool DoubleSteps { get; set; }

    /// <summary>Nomi dei giocatori da sorteggiare nelle squadre.</summary>
    public List<string> Players { get; set; } = [];

    /// <summary>Numero di caselle del percorso (dalla baita alla vetta).</summary>
    public int PathLength { get; set; } = 40;

    /// <summary>Fasi per cui le caselle sono già state assegnate.</summary>
    public List<PhaseKey> AwardedPhases { get; set; } = [];

    /// <summary>Caselle speciali su cui le pedine sono finite.</summary>
    public List<PendingSpecial> Specials { get; set; } = [];

    public JeopardyState Jeopardy { get; set; } = new();
    public IntesaState Intesa { get; set; } = new();
    public GhigliottinaState Ghigliottina { get; set; } = new();
    public Top100State Top100 { get; set; } = new();
    public DoveAccadeState DoveAccade { get; set; } = new();
    public PiuVotataState PiuVotata { get; set; } = new();
    public IdentikitState Identikit { get; set; } = new();

    // ---------- Squadre e punteggi ----------

    public Team? FindTeam(string? id) => Teams.FirstOrDefault(t => t.Id == id);

    public Team TeamById(string id) =>
        FindTeam(id) ?? throw new InvalidOperationException($"Squadra {id} non trovata");

    public int ScoreOf(string teamId) =>
        Events.Where(e => e.TeamId == teamId && !e.Revoked).Sum(e => e.Points);

    /// <summary>Punti fatti da una squadra in un gioco, nella giocata in corso.</summary>
    public int PhaseScoreOf(string teamId, PhaseKey phase)
    {
        var round = RoundOf(phase);
        return Events.Where(e => e.TeamId == teamId && e.Phase == phase && e.Lap == round && !e.Revoked).Sum(e => e.Points);
    }

    /// <summary>Vero se almeno una pedina è arrivata in vetta.</summary>
    public bool SummitReached => Teams.Any(t => PositionOf(t.Id) >= PathLength);

    /// <summary>
    /// Nuovo giro: i giochi a piazzamento tornano da giocare (con contenuti nuovi),
    /// pedine e registro restano. La corsa finale non viene toccata.
    /// </summary>
    public void StartNewLap()
    {
        Lap++;
        foreach (var phase in Phases.ToList())
            ReplayPhase(phase);
    }

    /// <summary>
    /// Rimette un gioco "da giocare" per una nuova giocata: punti del gioco da zero
    /// e contenuti nuovi. Pedine e registro restano.
    /// </summary>
    public void ReplayPhase(PhaseKey phase)
    {
        Rounds[phase] = RoundOf(phase) + 1;
        Status[phase] = PhaseStatus.DaGiocare;
        AwardedPhases.Remove(phase);
        ResetPhaseState(phase);
    }

    private void ResetPhaseState(PhaseKey phase)
    {
        switch (phase)
        {
            case PhaseKey.Jeopardy: Jeopardy = new JeopardyState(); break;
            case PhaseKey.Intesa: Intesa = new IntesaState(); break;
            case PhaseKey.Ghigliottina: Ghigliottina = new GhigliottinaState(); break;
            case PhaseKey.Top100: Top100 = new Top100State(); break;
            case PhaseKey.DoveAccade: DoveAccade = new DoveAccadeState(); break;
            case PhaseKey.PiuVotata: PiuVotata = new PiuVotataState(); break;
            case PhaseKey.Identikit: Identikit = new IdentikitState(); break;
        }
    }

    /// <summary>
    /// Ricomincia la partita da capo con le stesse squadre: pedine alla baita,
    /// tutti i giochi da giocare, registro vuoto.
    /// </summary>
    public void Restart()
    {
        GameId = Ids.New();
        Seed = Random.Shared.Next(1, int.MaxValue);
        CreatedAt = DateTime.Now;
        Lap = 1;
        Events = [];
        Status = [];
        Rounds = [];
        AwardedPhases = [];
        Specials = [];
        foreach (var info in Models.Phases.All) ResetPhaseState(info.Key);
    }

    /// <summary>Casella della pedina sul percorso (0 = baita, PathLength = vetta).</summary>
    public int PositionOf(string teamId) =>
        Math.Clamp(Events.Where(e => e.TeamId == teamId && !e.Revoked).Sum(e => e.Steps), 0, Math.Max(1, PathLength));

    /// <summary>Classifica della serata: chi è più avanti sul percorso; a parità stessa posizione.</summary>
    public List<RankingRow> Ranking()
    {
        var ordered = Teams
            .Select((t, i) => (Team: t, Score: PositionOf(t.Id), Index: i))
            .OrderByDescending(x => x.Score)
            .ThenBy(x => x.Index)
            .ToList();

        var result = new List<RankingRow>();
        for (var i = 0; i < ordered.Count; i++)
        {
            var position = i > 0 && ordered[i].Score == ordered[i - 1].Score
                ? result[i - 1].Position
                : i + 1;
            result.Add(new RankingRow(ordered[i].Team, ordered[i].Score, position));
        }
        return result;
    }

    public ScoreEvent Award(string teamId, int points, PhaseKey? phase, string note, bool manual = false)
    {
        if (FindTeam(teamId) is null)
            throw new InvalidOperationException($"Squadra {teamId} non trovata");

        var ev = new ScoreEvent
        {
            TeamId = teamId,
            Points = points,
            Phase = phase,
            Note = note,
            Manual = manual,
            Lap = phase is { } p ? RoundOf(p) : 1,
            At = DateTime.Now
        };
        Events.Add(ev);
        return ev;
    }

    public ScoreEvent AwardSteps(string teamId, int steps, PhaseKey? phase, string note, bool manual = false)
    {
        // La pedina non esce mai dal percorso, nemmeno "di nascosto": se si registrassero passi oltre
        // la baita o oltre la vetta resterebbe un debito (o un credito) invisibile, e la mossa dopo
        // darebbe un risultato diverso da quello che si vede sul tabellone.
        var sum = Events.Where(e => e.TeamId == teamId && !e.Revoked).Sum(e => e.Steps);
        var max = Math.Max(1, PathLength);
        var target = Math.Clamp(Math.Clamp(sum, 0, max) + steps, 0, max);

        var ev = Award(teamId, 0, phase, note, manual);
        ev.Steps = target - sum;
        return ev;
    }

    public bool SetRevoked(string eventId, bool revoked)
    {
        var ev = Events.FirstOrDefault(e => e.Id == eventId);
        if (ev is null || ev.Revoked == revoked) return false;
        ev.Revoked = revoked;
        return true;
    }

    // ---------- Sorteggio delle squadre ----------

    /// <summary>Imposta l’elenco dei giocatori (senza doppioni né righe vuote); chi non c’è più esce dalle squadre.</summary>
    public void SetPlayers(IEnumerable<string> names)
    {
        Players = [.. names.Select(n => n.Trim()).Where(n => n.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase)];
        foreach (var team in Teams)
            team.Members.RemoveAll(m => !Players.Contains(m));
    }

    public List<string> UnassignedPlayers => [.. Players.Where(p => !Teams.Any(t => t.Members.Contains(p)))];

    /// <summary>La squadra che riceve il prossimo sorteggiato: quella con meno giocatori (a parità la prima).</summary>
    public Team? NextDrawTeam => Teams.Count == 0 ? null : Teams.OrderBy(t => t.Members.Count).First();

    /// <summary>Assegna un giocatore sorteggiato alla squadra di turno.</summary>
    public Team? AssignPlayer(string player)
    {
        if (!UnassignedPlayers.Contains(player)) return null;
        var team = NextDrawTeam;
        team?.Members.Add(player);
        return team;
    }

    public void ResetDraw()
    {
        foreach (var team in Teams) team.Members.Clear();
    }

    // ---------- Fasi ----------

    public PhaseStatus StatusOf(PhaseKey key) =>
        Status.TryGetValue(key, out var s) ? s : PhaseStatus.DaGiocare;

    public void SetStatus(PhaseKey key, PhaseStatus status) => Status[key] = status;

    public PhaseKey? NextPhase()
    {
        foreach (var p in Phases)
            if (StatusOf(p) != PhaseStatus.Completata) return p;
        return null;
    }

    public bool AllPhasesCompleted => Phases.Count > 0 && Phases.All(p => StatusOf(p) == PhaseStatus.Completata);

    /// <summary>
    /// Ordine dei turni di una fase: ruota la squadra che inizia in base
    /// alla posizione della fase, così non comincia sempre la stessa.
    /// </summary>
    public List<string> RotatedTeamOrder(PhaseKey key)
    {
        // Regola in uso: comincia la squadra più indietro sul percorso (se le ultime sono in più d’una,
        // una di loro a sorte), poi si prosegue nell’ordine in cui le squadre sono state inserite.
        if (Teams.Count == 0) return [];
        var ids = Teams.Select(t => t.Id).ToList();
        var lowest = ids.Min(PositionOf);
        var last = ids.Where(id => PositionOf(id) == lowest).ToList();
        // sorteggio riproducibile: riaprendo l’app la squadra estratta resta la stessa
        var starter = last[new Random(unchecked(Seed * 131 + ((int)key + 1) * 6151 + RoundOf(key) * 389)).Next(last.Count)];
        var shift = ids.IndexOf(starter);
        return [.. ids.Skip(shift), .. ids.Take(shift)];
    }

    /// <summary>
    /// Fa giocare subito un’altra squadra scambiandola di posto con quella di turno: nessuno
    /// perde il turno, chi cede il posto gioca quando sarebbe toccato all’altra.
    /// </summary>
    public static bool SwapTurn(List<string> order, int currentIndex, string teamId)
    {
        var other = order.IndexOf(teamId);
        if (other < 0 || currentIndex < 0 || currentIndex >= order.Count || other == currentIndex) return false;
        (order[currentIndex], order[other]) = (order[other], order[currentIndex]);
        return true;
    }

    /// <summary>Generatore casuale riproducibile per una fase.</summary>
    public Random RandomFor(PhaseKey key) => new(unchecked(Seed * 31 + ((int)key + 1) * 7919 + (RoundOf(key) - 1) * 104729));
}

public sealed record RankingRow(Team Team, int Score, int Position);
