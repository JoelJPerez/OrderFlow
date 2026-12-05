namespace OrderFlow.Infrastructure;

/// <summary>Etiquetas de los health checks: /health/ready ejecuta solo los marcados como Ready.</summary>
public static class HealthTags
{
    public const string Ready = "ready";
}
