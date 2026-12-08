using CandidateSearch.Api.Data;
using CandidateSearch.Api.Dtos;
using CandidateSearch.Api.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CandidateSearch.Tests;

/// <summary>
/// These tests translate the LINQ to SQL with the real Npgsql provider and inspect the text
/// (ToQueryString never opens a connection), so they prove what PostgreSQL will be asked to run.
/// </summary>
public class QueryBuilderTests
{
    private static readonly DateOnly Today = new(2026, 9, 22);

    private static AppDbContext NewDb() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=unused;Username=u;Password=p").Options);

    private static string Sql(CandidateSearchQuery q, int me = 7)
    {
        using var db = NewDb();
        var filtered = CandidateQueryBuilder.ApplyFilters(db.Candidates, me, q, Today);
        return CandidateQueryBuilder.ApplySort(filtered, q.SortBy, q.SortOrder)
            .Skip((q.Page - 1) * q.PageSize).Take(q.PageSize).ToQueryString();
    }

    [Fact]
    public void Education_list_is_one_set_membership_predicate()
    {
        var sql = Sql(new() { Education = "BTech,MTech,MBA" });
        Assert.Contains("education", sql);
        Assert.True(sql.Contains("ANY", StringComparison.OrdinalIgnoreCase) || sql.Contains(" IN ", StringComparison.OrdinalIgnoreCase), sql);
    }

    [Fact]
    public void Current_candidate_is_excluded_in_sql()
    {
        var sql = Sql(new(), me: 42);
        Assert.Contains("<>", sql);
        Assert.Contains("42", sql);
    }

    [Fact]
    public void Paging_and_default_sort_happen_in_sql()
    {
        var sql = Sql(new() { Page = 3, PageSize = 20 });
        Assert.Contains("LIMIT", sql);
        Assert.Contains("OFFSET", sql);
        Assert.Contains("ORDER BY", sql);
        Assert.Contains("created_at DESC", sql);
    }

    [Fact]
    public void Age_range_becomes_a_date_of_birth_range()
    {
        var sql = Sql(new() { MinAge = 25, MaxAge = 32 });
        Assert.Contains("date_of_birth", sql);
    }

    [Fact]
    public void No_filters_means_no_education_or_location_predicate()
    {
        var sql = Sql(new());
        var where = sql.Split("WHERE")[1].Split("ORDER BY")[0];
        Assert.DoesNotContain("education", where);
        Assert.DoesNotContain("ILIKE", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Education_parsing_normalises_spelling_and_drops_blanks()
    {
        Assert.Equal(new[] { "B.Tech", "M.Tech", "MBA" }, EducationCatalog.ParseList("BTech, m.tech ,MBA,,"));
        Assert.Equal(new[] { "B.Tech" }, EducationCatalog.ParseList("B.Tech,btech"));
        Assert.Empty(EducationCatalog.ParseList(" , "));
    }

    [Theory]
    [InlineData("2000-09-22", 26)] // birthday is today
    [InlineData("2000-09-23", 25)] // birthday tomorrow
    [InlineData("2000-02-29", 26)] // leap-day birthday
    public void Age_is_computed_from_date_of_birth(string dob, int expected) =>
        Assert.Equal(expected, CandidateQueryBuilder.AgeOn(DateOnly.Parse(dob), Today));

    [Theory]
    [InlineData("Passw0rd!", true)]
    [InlineData("password", false)]
    [InlineData("PASSWORD1!", false)]
    [InlineData("Password1", false)]
    [InlineData("Pa1!", false)]
    public void Password_policy(string pw, bool ok) => Assert.Equal(ok, PasswordPolicy.Validate(pw) is null);
}
