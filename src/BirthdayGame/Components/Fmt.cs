using System.Globalization;

namespace BirthdayGame.Components;

/// <summary>Formattazione all’italiana senza dipendere dalle impostazioni del tablet.</summary>
public static class Fmt
{
    private static readonly NumberFormatInfo It = new()
    {
        NumberDecimalSeparator = ",",
        NumberGroupSeparator = ".",
        NumberGroupSizes = [3]
    };

    public static string Score(double value) => value.ToString("0.00", It);

    public static string Km(double km) => km < 10
        ? $"{km.ToString("0.0", It)} km"
        : $"{Math.Round(km).ToString("#,0", It)} km";

    public static string Years(int diff) => Math.Abs(diff) switch
    {
        0 => "anno esatto",
        1 => "1 anno di differenza",
        var n => $"{n} anni di differenza"
    };

    public static string Pct(double fraction) =>
        (Math.Clamp(fraction, 0, 1) * 100).ToString("0.###", CultureInfo.InvariantCulture) + "%";

    public static string Inv(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);
}
