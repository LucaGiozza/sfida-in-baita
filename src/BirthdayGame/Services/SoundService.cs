using Microsoft.JSInterop;

namespace BirthdayGame.Services;

public class SoundService(IJSRuntime js, GameService game)
{
    public async Task PlayAsync(string name)
    {
        if (!game.SoundOn) return;
        try { await js.InvokeVoidAsync("bgSound.play", name); }
        catch (JSException) { }
    }
}
