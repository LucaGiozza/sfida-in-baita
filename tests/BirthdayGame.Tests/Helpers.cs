using System.Text.Json;
using BirthdayGame.Core.Content;
using BirthdayGame.Core.Models;
using BirthdayGame.Core.Serialization;

namespace BirthdayGame.Tests;

public static class H
{
    public static GameState NewGame(int teams, int seed = 12345)
    {
        var g = new GameState { Seed = seed, Started = true };
        string[] colors = ["#FFC94D", "#FF6B8B", "#3DDC97", "#4CC9F0"];
        for (var i = 0; i < teams; i++)
            g.Teams.Add(new Team { Id = $"t{i + 1}", Name = $"Squadra {i + 1}", Color = colors[i] });
        return g;
    }

    /// <summary>Simula la chiusura e riapertura dell'app: salva in JSON e ricarica.</summary>
    public static GameState Reload(GameState g)
    {
        var json = JsonSerializer.Serialize(g, GameJsonContext.Default.GameState);
        return JsonSerializer.Deserialize(json, GameJsonContext.Default.GameState)!;
    }

    public static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BirthdayGame.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Cartella della soluzione non trovata");
    }

    /// <summary>
    /// Partita in cui la prima squadra è da sola in fondo alla classifica: così comincia lei
    /// (regola «parte chi è più indietro») e l’ordine dei turni è quello di inserimento.
    /// </summary>
    public static GameState NewGameT1Last(int teams, int seed = 12345)
    {
        var g = NewGame(teams, seed);
        foreach (var t in g.Teams.Skip(1)) g.AwardSteps(t.Id, 1, null, "vantaggio di partenza");
        return g;
    }

    public static string Wwwroot => Path.Combine(RepoRoot(), "src", "BirthdayGame", "wwwroot");

    public static T Load<T>(string file, System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> type)
    {
        var json = File.ReadAllText(Path.Combine(Wwwroot, "data", file));
        return JsonSerializer.Deserialize(json, type) ?? throw new InvalidOperationException(file);
    }

    public static JeopardyContent Jeopardy() => Load("jeopardy.json", GameJsonContext.Default.JeopardyContent);
    public static IntesaContent Intesa() => Load("intesa.json", GameJsonContext.Default.IntesaContent);
    public static GhigliottinaContent Ghigliottina() => Load("ghigliottina.json", GameJsonContext.Default.GhigliottinaContent);
    public static Top100Content Top100() => Load("top100.json", GameJsonContext.Default.Top100Content);
    public static DoveAccadeContent DoveAccade() => Load("dove-accade.json", GameJsonContext.Default.DoveAccadeContent);
    public static PiuVotataContent PiuVotata() => Load("piu-votata.json", GameJsonContext.Default.PiuVotataContent);
    public static PathContent Percorso() => Load("percorso.json", GameJsonContext.Default.PathContent);

    public static int Total(GameState g) => g.Teams.Sum(t => g.ScoreOf(t.Id));
}
