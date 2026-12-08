using EducationPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.IntegrationTests.Persistence;

/// <summary>020 research R1: the search ignores letter case and accents, and wildcards are literal.</summary>
[Collection(PostgresCollection.Name)]
public sealed class TextSearchTests(PostgresFixture fixture)
{
    [Theory]
    [InlineData("stefan", "Ștefan Ionescu")]
    [InlineData("stefan", "Ştefan Ionescu")]
    [InlineData("Ștefan", "Stefan Ionescu")]
    [InlineData("SANATATE", "Sănătate publică")]
    [InlineData("ежик", "Ёжик в тумане")]
    [InlineData("50%", "Algebra 50% off")]
    [InlineData("o_1", "Intro_101")]
    public async Task Matches(string search, string value)
    {
        Assert.True(await MatchesAsync(search, value));
    }

    [Theory]
    [InlineData("50%", "Algebra 500 off")]
    [InlineData("o_1", "Intro 101")]
    [InlineData("chemistry", "Algebra")]
    public async Task DoesNotMatch(string search, string value)
    {
        Assert.False(await MatchesAsync(search, value));
    }

    [Fact]
    public async Task NullNeverMatches()
    {
        Assert.False(await MatchesAsync("a", null));
    }

    [Fact]
    public void Pattern_TrimsAndEscapes()
    {
        Assert.Equal(@"%50\% off%", TextSearch.Pattern("  50% off "));
    }

    private async Task<bool> MatchesAsync(string search, string? value)
    {
        await using var context = PostgresFixture.CreateDbContext(await fixture.CreateDatabaseAsync());
        var pattern = TextSearch.Pattern(search);

        return await context.Database
            .SqlQuery<bool>($@"SELECT coalesce(unaccent({value}::text) ILIKE unaccent({pattern}::text) ESCAPE '\', false) AS ""Value""")
            .SingleAsync();
    }
}
