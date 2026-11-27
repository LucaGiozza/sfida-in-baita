using BirthdayGame.Core.Content;
using BirthdayGame.Core.Logic;
using BirthdayGame.Core.Models;

namespace BirthdayGame.Core.Engines;

public sealed record Placement(Team Team, int Points, int Place, int Steps);

/// <summary>
/// Il percorso: a fine gioco il piazzamento diventa caselle (i punti servono
/// solo dentro il gioco). Vince la serata chi arriva più in alto.
/// </summary>
public class PathEngine(GameState game, PathContent content, IReadOnlySet<string>? seen = null, IReadOnlyList<FinaleQuestion>? festeggiati = null)
{
    public PathContent Content => content;

    public void EnsureStarted()
    {
        if (content.Length > 0) game.PathLength = content.Length;
    }

    /// <summary>
    /// Classifica di una fase con le caselle che spettano a ciascuno.
    /// A pari punti stesso piazzamento; chi ha fatto zero punti non avanza.
    /// </summary>
    public List<Placement> Placements(PhaseKey phase)
    {
        var ordered = game.Teams
            .Select((t, i) => (Team: t, Points: game.PhaseScoreOf(t.Id, phase), Index: i))
            .OrderByDescending(x => x.Points).ThenBy(x => x.Index)
            .ToList();

        // Con due sole squadre si usa una tabella a parte (di base 5 a chi vince, 2 a chi perde)
        var twoTeams = ordered.Count == 2 && content.StepsByPlacementTwoTeams.Count > 0;
        var table = twoTeams ? content.StepsByPlacementTwoTeams : content.StepsByPlacement;
        var twoTeamsTie = twoTeams && ordered[0].Points == ordered[1].Points;

        var result = new List<Placement>();
        for (var i = 0; i < ordered.Count; i++)
        {
            var place = i > 0 && ordered[i].Points == ordered[i - 1].Points ? result[i - 1].Place : i + 1;
            var steps = ordered[i].Points > 0 ? table.ElementAtOrDefault(place - 1) : 0;
            // parità a due: nessuna ha vinto, quindi la via di mezzo a entrambe
            if (twoTeamsTie && ordered[i].Points > 0)
                steps = (table.ElementAtOrDefault(0) + table.ElementAtOrDefault(1)) / 2;
            if (game.DoubleSteps) steps *= 2;
            result.Add(new Placement(ordered[i].Team, ordered[i].Points, place, Math.Max(0, steps)));
        }
        return result;
    }

    /// <summary>Tutti i giochi si chiudono con la premiazione sul percorso.</summary>
    public static bool AwardsByPlacement(PhaseKey phase) => true;

    public bool IsAwarded(PhaseKey phase) => game.AwardedPhases.Contains(phase);

    /// <summary>Fasi concluse che aspettano la premiazione sul percorso.</summary>
    public List<PhaseKey> PendingPhases =>
        [.. game.Phases.Where(p => AwardsByPlacement(p) && game.StatusOf(p) == PhaseStatus.Completata && !IsAwarded(p))];

    /// <summary>Fa avanzare le pedine e registra le caselle speciali raggiunte.</summary>
    public List<Placement> AwardPhase(PhaseKey phase)
    {
        if (!AwardsByPlacement(phase) || IsAwarded(phase) || game.StatusOf(phase) != PhaseStatus.Completata) return [];

        var placements = Placements(phase);
        var title = Phases.Get(phase).Title;
        foreach (var p in placements.Where(p => p.Steps > 0))
        {
            game.AwardSteps(p.Team.Id, p.Steps, phase, $"{title} · {p.Place}° posto");
            var special = content.SpecialAt(game.PositionOf(p.Team.Id));
            if (special is not null && game.PositionOf(p.Team.Id) < game.PathLength)
                game.Specials.Add(NewSpecial(p.Team.Id, special));
        }
        game.AwardedPhases.Add(phase);
        return placements;
    }

    private PendingSpecial NewSpecial(string teamId, PathSpecial special)
    {
        var pending = new PendingSpecial { TeamId = teamId, Square = special.Square, Type = special.Type };
        if (special.Type is SpecialType.Rifugio or SpecialType.Festeggiati)
        {
            var asked = game.Specials.Select(s => s.QuestionId).ToHashSet();
            var rng = new Random(unchecked(game.Seed * 17 + game.Specials.Count * 101 + special.Square));
            FinaleQuestion? Pick(IEnumerable<FinaleQuestion> pool) => SeenHistory
                .PreferUnseen(pool.Where(q => !asked.Contains(q.Id) && !string.IsNullOrWhiteSpace(q.Question)),
                    q => SeenHistory.Bonus + q.Id, seen, rng)
                .FirstOrDefault();

            // Prima le domande sui festeggiati scritte dal conduttore, poi quelle di riserva;
            // se in questa partita sono uscite tutte, si ricomincia.
            var own = special.Type == SpecialType.Festeggiati ? festeggiati ?? [] : [];
            var question = Pick(own) ?? Pick(content.BonusQuestions);
            if (question is null)
            {
                asked = [];
                question = Pick(own) ?? Pick(content.BonusQuestions);
            }
            pending.QuestionId = question?.Id;
            pending.QuestionText = question?.Question;
            pending.AnswerText = question?.Answer;
        }
        return pending;
    }

    public PendingSpecial? CurrentSpecial => game.Specials.FirstOrDefault(s => !s.Resolved);

    public static bool HasQuestion(PendingSpecial special) => !string.IsNullOrWhiteSpace(special.QuestionText);

    /// <summary>Dall’avviso alla schermata con la domanda.</summary>
    public void OpenSpecial()
    {
        if (CurrentSpecial is { } s) s.Opened = true;
    }

    public void ShowSpecialAnswer()
    {
        if (CurrentSpecial is { } s && HasQuestion(s)) s.AnswerShown = true;
    }

    /// <summary>Tutti i giochi a piazzamento sono conclusi e premiati: si può fare un altro giro.</summary>
    public bool CanStartNewLap =>
        CurrentSpecial is null &&
        game.Phases.Any(AwardsByPlacement) &&
        game.Phases.Where(AwardsByPlacement).All(p => game.StatusOf(p) == PhaseStatus.Completata && IsAwarded(p));

    /// <summary>Un gioco concluso (e già premiato) si può rigiocare subito, con contenuti nuovi.</summary>
    public bool CanReplay(PhaseKey phase) =>
        CurrentSpecial is null &&
        game.StatusOf(phase) == PhaseStatus.Completata &&
        (IsAwarded(phase) || !AwardsByPlacement(phase));

    public bool Replay(PhaseKey phase)
    {
        if (!CanReplay(phase)) return false;
        game.ReplayPhase(phase);
        return true;
    }

    public bool StartNewLap()
    {
        if (!CanStartNewLap) return false;
        game.StartNewLap();
        return true;
    }

    /// <summary>
    /// Applica la casella speciale. Per il rifugio "correct" dice se la domanda
    /// bonus è stata indovinata. Le caselle speciali non si concatenano.
    /// </summary>
    public int ResolveSpecial(bool correct = true)
    {
        var s = CurrentSpecial;
        if (s is null) return 0;

        var steps = s.Type switch
        {
            SpecialType.Funivia => content.FuniviaSteps,
            SpecialType.Valanga => -content.ValangaSteps,
            SpecialType.Rifugio => correct ? content.RifugioSteps : 0,
            SpecialType.Festeggiati => correct ? content.FesteggiatiSteps : -Math.Max(0, content.FesteggiatiWrongSteps),
            _ => 0
        };
        if (steps != 0)
        {
            var label = s.Type switch
            {
                SpecialType.Funivia => "Funivia",
                SpecialType.Valanga => "Valanga",
                SpecialType.Festeggiati => "Domanda sui festeggiati",
                _ => "Rifugio"
            };
            game.AwardSteps(s.TeamId, steps, null, $"{label} · casella {s.Square}");
        }
        s.StepsApplied = steps;
        s.Resolved = true;
        return steps;
    }
}
