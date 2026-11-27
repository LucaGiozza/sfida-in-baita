using System.Net.Http.Json;
using System.Text.Json;
using BirthdayGame.Core.Content;
using BirthdayGame.Core.Logic;
using BirthdayGame.Core.Models;
using BirthdayGame.Core.Serialization;

namespace BirthdayGame.Services;

/// <summary>
/// Custode della partita: tiene lo stato in memoria e lo salva sul tablet
/// a ogni modifica, prima di aggiornare lo schermo.
/// </summary>
public class GameService(BrowserStorage storage, HttpClient http)
{
    public const string StateKey = "bg.state";
    public const string PreviousKey = "bg.state.previous";
    public const string PhotosKey = "bg.photos";
    public const string SettingsKey = "bg.settings";
    public const string SeenKey = "bg.seen";
    public const string FesteggiatiKey = "bg.festeggiati";

    public GameState? Game { get; private set; }
    public Dictionary<string, string> Photos { get; private set; } = [];
    public bool Loaded { get; private set; }
    public string? LastSaveError { get; private set; }
    public string? LoadWarning { get; private set; }
    public bool SoundOn { get; private set; } = true;

    /// <summary>
    /// Domande, parole e foto già uscite nelle partite giocate su questo tablet:
    /// le nuove partite pescano prima ciò che non si è mai visto.
    /// </summary>
    public HashSet<string> Seen { get; private set; } = [];

    /// <summary>
    /// Domande sui festeggiati scritte dal conduttore nell'app: escono sulle caselle
    /// con la torta. Restano sul tablet anche tra una partita e l'altra.
    /// </summary>
    public List<FinaleQuestion> Festeggiati { get; private set; } = [];

    /// <summary>Notifica le schermate che lo stato è cambiato.</summary>
    public event Action? Changed;

    public async Task LoadAsync()
    {
        if (Loaded) return;
        try
        {
            var json = await storage.GetAsync(StateKey);
            if (!string.IsNullOrWhiteSpace(json))
                Game = JsonSerializer.Deserialize(json, GameJsonContext.Default.GameState);

            var photos = await storage.GetAsync(PhotosKey);
            if (!string.IsNullOrWhiteSpace(photos))
                Photos = JsonSerializer.Deserialize(photos, GameJsonContext.Default.DictionaryStringString) ?? [];

            var seen = await storage.GetAsync(SeenKey);
            if (!string.IsNullOrWhiteSpace(seen))
                Seen = [.. JsonSerializer.Deserialize(seen, GameJsonContext.Default.ListString) ?? []];

            var own = await storage.GetAsync(FesteggiatiKey);
            if (!string.IsNullOrWhiteSpace(own))
                Festeggiati = JsonSerializer.Deserialize(own, GameJsonContext.Default.ListFinaleQuestion) ?? [];
            else if (own is null)
                await SeedFesteggiatiAsync();

            var settings = await storage.GetAsync(SettingsKey);
            SoundOn = settings is null || !settings.Contains("\"sound\":false");
        }
        catch (JsonException)
        {
            // Salvataggio illeggibile: lo conserviamo da parte invece di perderlo.
            var broken = await storage.GetAsync(StateKey);
            if (broken is not null) await storage.SetAsync($"bg.state.broken.{DateTime.Now:yyyyMMddHHmmss}", broken);
            LoadWarning = "Il salvataggio precedente non era leggibile ed è stato messo da parte.";
            Game = null;
        }
        Loaded = true;
    }

    public bool HasGame => Game is not null && Game.Teams.Count > 0;

    public string? PhotoOf(string teamId) => Photos.TryGetValue(teamId, out var p) ? p : null;

    /// <summary>Crea una nuova partita. Quella vecchia resta come copia di sicurezza.</summary>
    public async Task NewGameAsync()
    {
        if (Game is not null)
        {
            var old = JsonSerializer.Serialize(Game, GameJsonContext.Default.GameState);
            await storage.SetAsync(PreviousKey, old);
        }

        Game = new GameState();
        var colors = TeamPalette.Colors;
        var emojis = new[] { "🦊", "🐻", "🦉", "🐺" };
        for (var i = 0; i < 2; i++)
            Game.Teams.Add(new Team { Name = $"Squadra {i + 1}", Color = colors[i].Hex, Emoji = emojis[i] });
        Photos = [];
        await SavePhotosAsync();
        await SaveAsync();
    }

    public async Task SaveAsync()
    {
        if (Game is null) return;
        Game.UpdatedAt = DateTime.Now;
        var json = JsonSerializer.Serialize(Game, GameJsonContext.Default.GameState);
        LastSaveError = await storage.SetAsync(StateKey, json);

        var before = Seen.Count;
        Seen.UnionWith(SeenHistory.Collect(Game));
        if (Seen.Count != before)
            await storage.SetAsync(SeenKey, JsonSerializer.Serialize(Seen.ToList(), GameJsonContext.Default.ListString));

        Changed?.Invoke();
    }

    /// <summary>Dimentica i contenuti già usciti: dalla prossima partita si riparte da zero.</summary>
    public async Task ForgetSeenAsync()
    {
        Seen = [];
        await storage.RemoveAsync(SeenKey);
        Changed?.Invoke();
    }

    /// <summary>
    /// Primo avvio su questo dispositivo: parte dalle domande incluse nell'app
    /// (wwwroot/data/festeggiati.json), così non si perdono cambiando versione o tablet.
    /// </summary>
    private async Task SeedFesteggiatiAsync()
    {
        try
        {
            var seed = await http.GetFromJsonAsync("data/festeggiati.json", GameJsonContext.Default.ListFinaleQuestion);
            if (seed is { Count: > 0 })
            {
                Festeggiati = seed;
                await storage.SetAsync(FesteggiatiKey, JsonSerializer.Serialize(Festeggiati, GameJsonContext.Default.ListFinaleQuestion));
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or NotSupportedException)
        {
            // Nessun file di partenza (o non leggibile): si parte senza domande.
        }
    }

    /// <summary>Ricomincia la partita da capo con le stesse squadre. Quella di prima resta come copia.</summary>
    public async Task RestartAsync()
    {
        if (Game is null) return;
        await storage.SetAsync(PreviousKey, JsonSerializer.Serialize(Game, GameJsonContext.Default.GameState));
        Game.Restart();
        await SaveAsync();
    }

    public async Task SaveFesteggiatiAsync()
    {
        var json = JsonSerializer.Serialize(Festeggiati, GameJsonContext.Default.ListFinaleQuestion);
        LastSaveError = await storage.SetAsync(FesteggiatiKey, json);
        Changed?.Invoke();
    }

    public async Task<FinaleQuestion> AddFesteggiatiAsync()
    {
        var q = new FinaleQuestion { Id = "fq-" + Ids.New() };
        Festeggiati.Add(q);
        await SaveFesteggiatiAsync();
        return q;
    }

    public async Task RemoveFesteggiatiAsync(string id)
    {
        Festeggiati.RemoveAll(q => q.Id == id);
        await SaveFesteggiatiAsync();
    }

    public async Task SavePhotosAsync()
    {
        var json = JsonSerializer.Serialize(Photos, GameJsonContext.Default.DictionaryStringString);
        LastSaveError = await storage.SetAsync(PhotosKey, json);
        Changed?.Invoke();
    }

    /// <summary>Applica una modifica allo stato e salva subito.</summary>
    public async Task UpdateAsync(Action<GameState> change)
    {
        if (Game is null) return;
        change(Game);
        await SaveAsync();
    }

    public async Task SetPhotoAsync(string teamId, string? dataUrl)
    {
        if (Game?.FindTeam(teamId) is not { } team) return;
        if (dataUrl is null) Photos.Remove(teamId);
        else Photos[teamId] = dataUrl;
        team.HasPhoto = dataUrl is not null;
        await SavePhotosAsync();
        await SaveAsync();
    }

    public async Task<ScoreEvent?> AdjustAsync(string teamId, int points, PhaseKey? phase)
    {
        if (Game is null || points == 0) return null;
        var ev = Game.Award(teamId, points, phase, "Correzione del conduttore", manual: true);
        await SaveAsync();
        return ev;
    }

    /// <summary>Sposta a mano una pedina sul percorso (caselle positive o negative).</summary>
    public async Task<ScoreEvent?> AdjustStepsAsync(string teamId, int steps)
    {
        if (Game is null || steps == 0) return null;
        var ev = Game.AwardSteps(teamId, steps, null, "Pedina spostata dal conduttore", manual: true);
        await SaveAsync();
        return ev;
    }

    public async Task SetRevokedAsync(string eventId, bool revoked)
    {
        if (Game is null) return;
        if (Game.SetRevoked(eventId, revoked)) await SaveAsync();
    }

    public async Task SetSoundAsync(bool on)
    {
        SoundOn = on;
        await storage.SetAsync(SettingsKey, on ? "{\"sound\":true}" : "{\"sound\":false}");
        Changed?.Invoke();
    }

    public string ExportBackup()
    {
        var backup = new BackupFile { Game = Game ?? new GameState(), Photos = Photos, Festeggiati = Festeggiati };
        return JsonSerializer.Serialize(backup, GameJsonContext.Default.BackupFile);
    }

    /// <summary>Carica un backup. Restituisce null se ok, altrimenti il motivo.</summary>
    public async Task<string?> ImportBackupAsync(string json)
    {
        try
        {
            var backup = JsonSerializer.Deserialize(json, GameJsonContext.Default.BackupFile);
            if (backup?.Game is null || (backup.Game.Teams.Count == 0 && backup.Festeggiati is not { Count: > 0 }))
                return "Il file non contiene una partita valida.";
            if (backup.Game.Teams.Count == 0)
            {
                // Backup con le sole domande (preparate su un altro dispositivo)
                Festeggiati = backup.Festeggiati;
                await SaveFesteggiatiAsync();
                return null;
            }
            if (Game is not null)
                await storage.SetAsync(PreviousKey, JsonSerializer.Serialize(Game, GameJsonContext.Default.GameState));
            Game = backup.Game;
            Photos = backup.Photos ?? [];
            if (backup.Festeggiati is { Count: > 0 })
            {
                Festeggiati = backup.Festeggiati;
                await SaveFesteggiatiAsync();
            }
            await SavePhotosAsync();
            await SaveAsync();
            return null;
        }
        catch (JsonException ex)
        {
            return $"Il file non è un backup valido ({ex.Message}).";
        }
    }
}
