namespace OrderFlow.IntegrationTests.Infrastructure;

/// <summary>Todas las clases de test comparten la misma API y el mismo contenedor.</summary>
[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<OrderFlowApiFactory>
{
    public const string Name = "API sobre PostgreSQL y SQL Server";
}
