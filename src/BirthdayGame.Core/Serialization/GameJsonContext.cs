using System.Text.Json;
using System.Text.Json.Serialization;
using BirthdayGame.Core.Content;
using BirthdayGame.Core.Models;

namespace BirthdayGame.Core.Serialization;

/// <summary>
/// Serializzazione generata in compilazione: veloce e sicura anche
/// quando l’app WebAssembly viene ridotta (trimming) in pubblicazione.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    PropertyNameCaseInsensitive = true,
    UseStringEnumConverter = true,
    ReadCommentHandling = JsonCommentHandling.Skip,
    AllowTrailingCommas = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.Never)]
[JsonSerializable(typeof(GameState))]
[JsonSerializable(typeof(Dictionary<string, string>))]
[JsonSerializable(typeof(List<string>))]
[JsonSerializable(typeof(List<FinaleQuestion>))]
[JsonSerializable(typeof(BackupFile))]
[JsonSerializable(typeof(JeopardyContent))]
[JsonSerializable(typeof(IntesaContent))]
[JsonSerializable(typeof(GhigliottinaContent))]
[JsonSerializable(typeof(Top100Content))]
[JsonSerializable(typeof(DoveAccadeContent))]
[JsonSerializable(typeof(PiuVotataContent))]
[JsonSerializable(typeof(IdentikitContent))]
[JsonSerializable(typeof(PathContent))]
public partial class GameJsonContext : JsonSerializerContext;

/// <summary>File di backup esportato: partita completa con le foto delle squadre.</summary>
public class BackupFile
{
    public string App { get; set; } = "BirthdayGame";
    public DateTime ExportedAt { get; set; } = DateTime.Now;
    public GameState Game { get; set; } = new();
    public Dictionary<string, string> Photos { get; set; } = [];

    /// <summary>Domande sui festeggiati scritte dal conduttore nell’app.</summary>
    public List<FinaleQuestion> Festeggiati { get; set; } = [];
}
