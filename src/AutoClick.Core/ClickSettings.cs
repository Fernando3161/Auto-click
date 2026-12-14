namespace AutoClick.Core;

/// <summary>Default interval settings; validation and scheduling arrive in Phase 02.</summary>
public sealed record ClickSettings(decimal BaseSeconds, decimal RandomSeconds)
{
    public static ClickSettings Default { get; } = new(10m, 0m);
}
