using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OrderFlow.Application.Features.Orders.Common;

namespace OrderFlow.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);
            // El orden importa: primero se valida, luego (si aplica) se abre la transacción
            cfg.AddOpenBehavior(typeof(Common.Behaviors.ValidationBehavior<,>));
            cfg.AddOpenBehavior(typeof(Common.Behaviors.TransactionBehavior<,>));
        });
        services.AddValidatorsFromAssembly(assembly);

        services.AddScoped<IOrderNumberGenerator, OrderNumberGenerator>();
        // Reloj inyectable: los handlers no llaman DateTime.UtcNow directamente (testeable)
        services.TryAddSingleton(TimeProvider.System);

        return services;
    }
}