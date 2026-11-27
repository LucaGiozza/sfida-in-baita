using BirthdayGame.Core.Models;
using BirthdayGame.Services;
using Microsoft.AspNetCore.Components;

namespace BirthdayGame.Components;

/// <summary>Base comune delle schermate delle fasi.</summary>
public abstract class PhasePage : ComponentBase, IDisposable
{
    [Inject] protected GameService Game { get; set; } = default!;
    [Inject] protected ContentService Content { get; set; } = default!;
    [Inject] protected SoundService Sound { get; set; } = default!;
    [Inject] protected NavigationManager Nav { get; set; } = default!;

    protected GameState G => Game.Game!;
    protected string? Error { get; set; }
    protected bool Ready { get; set; }
    protected GameClock Clock { get; } = new();

    protected int FlashKey { get; set; }
    protected string FlashClass { get; set; } = "";

    protected abstract PhaseKey Phase { get; }

    private int _lastWholeSecond = -1;
    private DateTime _lastClockSave = DateTime.MinValue;

    protected override async Task OnInitializedAsync()
    {
        await Game.LoadAsync();
        if (!Game.HasGame)
        {
            Nav.NavigateTo("", replace: true);
            return;
        }
        Error = await InitAsync();
        if (Error is null) await Game.SaveAsync();
        Ready = true;
    }

    /// <summary>Carica i contenuti e prepara il motore. Restituisce un errore o null.</summary>
    protected abstract Task<string?> InitAsync();

    protected Task SaveAsync() => Game.SaveAsync();

    protected void Flash(bool ok)
    {
        FlashKey++;
        FlashClass = ok ? "flash-ok" : "flash-ko";
    }

    protected Team TeamOf(string id) => G.TeamById(id);

    protected void GoHub() => Nav.NavigateTo("gioco");

    /// <summary>
    /// Battito del timer: aggiorna il tempo, suona gli ultimi 5 secondi,
    /// salva al massimo una volta al secondo.
    /// </summary>
    protected async Task ClockTickAsync(Func<double, bool> tick, Func<double> remaining, double delta)
    {
        await InvokeAsync(async () =>
        {
            var timeUp = tick(delta);
            var whole = (int)Math.Ceiling(remaining());
            if (whole != _lastWholeSecond)
            {
                _lastWholeSecond = whole;
                if (whole is > 0 and <= 5 && !timeUp) await Sound.PlayAsync("tick");
            }
            if (timeUp)
            {
                Clock.Stop();
                await Sound.PlayAsync("timeup");
                await SaveAsync();
            }
            else if (DateTime.UtcNow - _lastClockSave > TimeSpan.FromSeconds(1))
            {
                _lastClockSave = DateTime.UtcNow;
                await SaveAsync();
            }
            StateHasChanged();
        });
    }

    public virtual void Dispose()
    {
        Clock.Dispose();
        GC.SuppressFinalize(this);
    }
}
