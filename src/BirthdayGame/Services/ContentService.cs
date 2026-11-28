using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using BirthdayGame.Core.Content;
using BirthdayGame.Core.Serialization;

namespace BirthdayGame.Services;

/// <summary>Carica i contenuti delle fasi dai file JSON in wwwroot/data.</summary>
public class ContentService(HttpClient http)
{
    private readonly Dictionary<string, object> _cache = [];

    public Task<ContentResult<JeopardyContent>> JeopardyAsync() => LoadAsync("data/jeopardy.json", GameJsonContext.Default.JeopardyContent);
    public Task<ContentResult<IntesaContent>> IntesaAsync() => LoadAsync("data/intesa.json", GameJsonContext.Default.IntesaContent);
    public Task<ContentResult<GhigliottinaContent>> GhigliottinaAsync() => LoadAsync("data/ghigliottina.json", GameJsonContext.Default.GhigliottinaContent);
    public Task<ContentResult<Top100Content>> Top100Async() => LoadAsync("data/top100.json", GameJsonContext.Default.Top100Content);
    public Task<ContentResult<DoveAccadeContent>> DoveAccadeAsync() => LoadAsync("data/dove-accade.json", GameJsonContext.Default.DoveAccadeContent);
    public Task<ContentResult<PiuVotataContent>> PiuVotataAsync() => LoadAsync("data/piu-votata.json", GameJsonContext.Default.PiuVotataContent);
    public Task<ContentResult<IdentikitContent>> IdentikitAsync() => LoadAsync("data/identikit.json", GameJsonContext.Default.IdentikitContent);
    public Task<ContentResult<PathContent>> PathAsync() => LoadAsync("data/percorso.json", GameJsonContext.Default.PathContent);

    private async Task<ContentResult<T>> LoadAsync<T>(string path, JsonTypeInfo<T> type) where T : class
    {
        if (_cache.TryGetValue(path, out var cached)) return new((T)cached, null);
        try
        {
            var value = await http.GetFromJsonAsync(path, type);
            if (value is null) return new(null, $"Il file {path} è vuoto.");
            _cache[path] = value;
            return new(value, null);
        }
        catch (JsonException ex)
        {
            var where = ex.LineNumber is { } line ? $" alla riga {line + 1}" : "";
            return new(null, $"Il file {path} contiene un errore{where}: controlla virgole, parentesi e virgolette.");
        }
        catch (HttpRequestException)
        {
            return new(null, $"Il file {path} non è stato trovato.");
        }
    }
}

public sealed record ContentResult<T>(T? Value, string? Error) where T : class;
