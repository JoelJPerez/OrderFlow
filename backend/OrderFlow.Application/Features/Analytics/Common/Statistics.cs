namespace OrderFlow.Application.Features.Analytics.Common;

internal static class Statistics
{
    /// <summary>
    /// Percentil con interpolación lineal entre rangos (como PERCENTILE.INC de Excel). Se
    /// calcula en memoria: el conjunto es una columna de pedidos entregados en el rango.
    /// </summary>
    public static double? Percentile(IReadOnlyList<double> sorted, double percentile)
    {
        if (sorted.Count == 0) return null;

        var position = (sorted.Count - 1) * percentile;
        var lower = (int)Math.Floor(position);
        var upper = (int)Math.Ceiling(position);
        return Round(sorted[lower] + (sorted[upper] - sorted[lower]) * (position - lower));
    }

    public static double? Average(IReadOnlyCollection<double> values) =>
        values.Count == 0 ? null : Round(values.Average());

    public static double Round(double value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    public static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
