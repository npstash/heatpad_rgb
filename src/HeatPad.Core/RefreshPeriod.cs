namespace HeatPad.Core;

/// <summary>Selects the period of the update loop.</summary>
public static class RefreshPeriod
{
    /// <summary>
    /// Gives the preferred period, or the period of the temperature source if the source updates more slowly.
    /// </summary>
    public static TimeSpan Effective(TimeSpan preferred, TimeSpan sourcePeriod) =>
        sourcePeriod > preferred ? sourcePeriod : preferred;
}
