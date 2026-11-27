using Microsoft.JSInterop;

namespace BirthdayGame.Services;

/// <summary>Accesso alla memoria locale del browser (localStorage) del tablet.</summary>
public class BrowserStorage(IJSRuntime js)
{
    public ValueTask<string?> GetAsync(string key) => js.InvokeAsync<string?>("bgStore.get", key);

    /// <summary>Restituisce null se il salvataggio è riuscito, altrimenti il motivo dell'errore.</summary>
    public ValueTask<string?> SetAsync(string key, string value) => js.InvokeAsync<string?>("bgStore.set", key, value);

    public ValueTask RemoveAsync(string key) => js.InvokeVoidAsync("bgStore.remove", key);
}
