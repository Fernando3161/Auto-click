using System.Globalization;

namespace AutoClick.Core;

/// <summary>Immutable interval settings, in decimal seconds.</summary>
public sealed record ClickSettings(decimal BaseSeconds, decimal RandomSeconds)
{
    public const decimal MinimumBaseSeconds = 0.1m;
    public const decimal MaximumIntervalSeconds = 86400m;
    public static ClickSettings Default { get; } = new(10m, 0m);

    public decimal MaximumSeconds => BaseSeconds + RandomSeconds;

    public bool TryValidate(out string error)
    {
        if (BaseSeconds < MinimumBaseSeconds || BaseSeconds > MaximumIntervalSeconds)
            error = "Base interval must be between 0.1 and 86400 seconds.";
        else if (RandomSeconds < 0 || RandomSeconds > MaximumIntervalSeconds - BaseSeconds)
            error = "Random delay must be nonnegative; total must not exceed 86400 seconds.";
        else
        {
            error = string.Empty;
            return true;
        }
        return false;
    }

    public static bool TryParse(string? baseText, string? randomText, out ClickSettings settings, out string error)
    {
        settings = Default;
        if (!TryDecimal(baseText, out var baseSeconds) || !TryDecimal(randomText, out var randomSeconds))
        {
            error = "Enter decimal seconds using a period, e.g. 10.5.";
            return false;
        }
        var candidate = new ClickSettings(baseSeconds, randomSeconds);
        if (!candidate.TryValidate(out error))
            return false;
        settings = candidate;
        return true;
    }

    private static bool TryDecimal(string? input, out decimal value) =>
        decimal.TryParse(input?.Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value);
}
