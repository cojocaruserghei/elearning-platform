namespace EducationPlatform.IntegrationTests;

/// <summary>
/// Tests marked <c>[Collection(PostgresCollection.Name)]</c> share one <see cref="PostgresFixture"/>.
/// </summary>
[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "Postgres";
}
