namespace OrderFlow.Application.Common.ReadModels.Reporting;

/// <summary>
/// Dimensión calendario (rpt.DimDate), global y precargada de 2000 a 2099. Da a los
/// reportes el día, la semana ISO (lunes) y el mes sin depender de la configuración
/// regional del servidor. <see cref="DayNumber"/> (días desde 2000-01-01) permite medir
/// cuántos días quedó un movimiento en bodega con una resta.
/// </summary>
public class DimDate
{
    /// <summary>Clave AAAAMMDD, la misma que calculan las columnas *DateKey de los hechos.</summary>
    public int DateKey { get; set; }
    public DateOnly Date { get; set; }
    public int Year { get; set; }
    public int Quarter { get; set; }
    public int Month { get; set; }
    public int Day { get; set; }
    public DateOnly WeekStart { get; set; }
    public DateOnly MonthStart { get; set; }
    public int DayNumber { get; set; }

    public static int KeyOf(DateOnly date) => date.Year * 10000 + date.Month * 100 + date.Day;
}
