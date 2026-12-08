using CandidateSearch.Api.Dtos;
using CandidateSearch.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CandidateSearch.Api.Services;

/// <summary>Composes IQueryable only; nothing is materialised here, so filtering and sorting run in PostgreSQL.</summary>
public static class CandidateQueryBuilder
{
    public static readonly string[] SortFields = { "createdAt", "lastLoginAt", "age" };

    public static IQueryable<Candidate> ApplyFilters(
        IQueryable<Candidate> q, int currentCandidateId, CandidateSearchQuery f, DateOnly today)
    {
        q = q.Where(c => c.Id != currentCandidateId);

        // Age is derived from date of birth, so the range becomes a date range:
        // age >= n  <=>  dob <= today - n years;  age <= n  <=>  dob > today - (n + 1) years.
        // Candidates without a DOB never match.
        if (f.MinAge is int minAge)
        {
            var latestDob = today.AddYears(-minAge);
            q = q.Where(c => c.DateOfBirth <= latestDob);
        }
        if (f.MaxAge is int maxAge)
        {
            var earliestDobExclusive = today.AddYears(-(maxAge + 1));
            q = q.Where(c => c.DateOfBirth > earliestDobExclusive);
        }

        if (GenderCatalog.Canonicalize(f.Gender) is string gender)
            q = q.Where(c => c.Gender == gender);

        if (!string.IsNullOrWhiteSpace(f.Location))
        {
            var pattern = "%" + EscapeLike(f.Location.Trim()) + "%";
            q = q.Where(c => EF.Functions.ILike(c.Location!, pattern, "\\"));
        }

        var education = EducationCatalog.ParseList(f.Education);
        if (education.Length > 0)
            q = q.Where(c => education.Contains(c.Education!));

        // "To" dates are inclusive: compare against the next midnight (UTC) with <.
        // A NULL last_login_at never satisfies a comparison, so never-logged-in candidates
        // are excluded whenever a last-login filter is set.
        if (f.CreatedFrom is DateOnly cf)
        {
            var from = StartOfDayUtc(cf);
            q = q.Where(c => c.CreatedAt >= from);
        }
        if (f.CreatedTo is DateOnly ct)
        {
            var to = StartOfDayUtc(ct).AddDays(1);
            q = q.Where(c => c.CreatedAt < to);
        }
        if (f.LastLoginFrom is DateOnly lf)
        {
            var from = StartOfDayUtc(lf);
            q = q.Where(c => c.LastLoginAt >= from);
        }
        if (f.LastLoginTo is DateOnly lt)
        {
            var to = StartOfDayUtc(lt).AddDays(1);
            q = q.Where(c => c.LastLoginAt < to);
        }

        return q;
    }

    /// <summary>Defaults to createdAt DESC. Nulls sort last; Id breaks ties so pages stay stable.</summary>
    public static IOrderedQueryable<Candidate> ApplySort(IQueryable<Candidate> q, string? sortBy, string? sortOrder)
    {
        var asc = string.Equals(sortOrder, "asc", StringComparison.OrdinalIgnoreCase);
        var field = SortFields.FirstOrDefault(s => string.Equals(s, sortBy, StringComparison.OrdinalIgnoreCase)) ?? "createdAt";

        IOrderedQueryable<Candidate> ordered = field switch
        {
            "lastLoginAt" => asc
                ? q.OrderBy(c => c.LastLoginAt == null).ThenBy(c => c.LastLoginAt)
                : q.OrderBy(c => c.LastLoginAt == null).ThenByDescending(c => c.LastLoginAt),
            // Older date of birth = older age, so the direction flips.
            "age" => asc
                ? q.OrderBy(c => c.DateOfBirth == null).ThenByDescending(c => c.DateOfBirth)
                : q.OrderBy(c => c.DateOfBirth == null).ThenBy(c => c.DateOfBirth),
            _ => asc
                ? q.OrderBy(c => c.CreatedAt)
                : q.OrderByDescending(c => c.CreatedAt),
        };
        return ordered.ThenBy(c => c.Id);
    }

    public static int? AgeOn(DateOnly? dob, DateOnly today)
    {
        if (dob is not DateOnly d) return null;
        var age = today.Year - d.Year;
        if (d > today.AddYears(-age)) age--;
        return age;
    }

    private static DateTime StartOfDayUtc(DateOnly d) =>
        DateTime.SpecifyKind(d.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);

    private static string EscapeLike(string s) =>
        s.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
