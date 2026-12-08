using CandidateSearch.Api.Data;
using CandidateSearch.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace CandidateSearch.Api.Services;

public class CandidateSearchService(AppDbContext db)
{
    public async Task<PagedResult<CandidateDto>> SearchAsync(
        int currentCandidateId, CandidateSearchQuery query, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var filtered = CandidateQueryBuilder.ApplyFilters(
            db.Candidates.AsNoTracking(), currentCandidateId, query, today);

        var totalCount = await filtered.CountAsync(ct);

        var rows = await CandidateQueryBuilder.ApplySort(filtered, query.SortBy, query.SortOrder)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(c => new Row(c.Id, c.Name, c.DateOfBirth, c.Gender, c.Education, c.Location, c.CreatedAt, c.LastLoginAt))
            .ToListAsync(ct);

        // Age is computed in memory, but only for the current page.
        var items = rows.Select(r => new CandidateDto(
            r.Id, r.Name, CandidateQueryBuilder.AgeOn(r.DateOfBirth, today), r.Gender, r.Education, r.Location,
            DateOnly.FromDateTime(r.CreatedAt),
            r.LastLoginAt is DateTime l ? DateOnly.FromDateTime(l) : null)).ToList();

        return new PagedResult<CandidateDto>(query.Page, query.PageSize, totalCount, items);
    }

    private sealed record Row(
        int Id, string Name, DateOnly? DateOfBirth, string? Gender, string? Education,
        string? Location, DateTime CreatedAt, DateTime? LastLoginAt);
}
