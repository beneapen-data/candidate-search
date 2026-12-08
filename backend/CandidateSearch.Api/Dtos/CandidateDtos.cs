using System.ComponentModel.DataAnnotations;

namespace CandidateSearch.Api.Dtos;

public class CandidateSearchQuery
{
    [Range(1, int.MaxValue)] public int Page { get; set; } = 1;
    [Range(1, 100)] public int PageSize { get; set; } = 20;

    [Range(0, 150)] public int? MinAge { get; set; }
    [Range(0, 150)] public int? MaxAge { get; set; }
    public string? Gender { get; set; }
    public string? Location { get; set; }
    /// <summary>Comma-separated, e.g. "BTech,MTech,MBA".</summary>
    public string? Education { get; set; }

    public DateOnly? CreatedFrom { get; set; }
    public DateOnly? CreatedTo { get; set; }
    public DateOnly? LastLoginFrom { get; set; }
    public DateOnly? LastLoginTo { get; set; }

    public string? SortBy { get; set; }
    public string? SortOrder { get; set; }
}

public record CandidateDto(
    int Id,
    string Name,
    int? Age,
    string? Gender,
    string? Education,
    string? Location,
    DateOnly CreatedAt,
    DateOnly? LastLoginAt);

public record PagedResult<T>(int Page, int PageSize, int TotalCount, IReadOnlyList<T> Items);
