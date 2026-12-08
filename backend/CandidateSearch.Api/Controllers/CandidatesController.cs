using CandidateSearch.Api.Dtos;
using CandidateSearch.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CandidateSearch.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/candidates")]
public class CandidatesController(CandidateSearchService search) : ControllerBase
{
    [HttpGet("search")]
    [ProducesResponseType(typeof(PagedResult<CandidateDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Search([FromQuery] CandidateSearchQuery query, CancellationToken ct)
    {
        // JwtBearer is configured with MapInboundClaims = false, so the claim is literally "sub".
        if (!int.TryParse(User.FindFirst("sub")?.Value, out var currentCandidateId))
            return Unauthorized();

        Validate(query);
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        return Ok(await search.SearchAsync(currentCandidateId, query, ct));
    }

    private void Validate(CandidateSearchQuery q)
    {
        if (q.MinAge > q.MaxAge)
            ModelState.AddModelError(nameof(q.MinAge), "minAge cannot be greater than maxAge.");
        if (q.CreatedFrom > q.CreatedTo)
            ModelState.AddModelError(nameof(q.CreatedFrom), "createdFrom cannot be after createdTo.");
        if (q.LastLoginFrom > q.LastLoginTo)
            ModelState.AddModelError(nameof(q.LastLoginFrom), "lastLoginFrom cannot be after lastLoginTo.");

        if (!string.IsNullOrWhiteSpace(q.Gender) && GenderCatalog.Canonicalize(q.Gender) is null)
            ModelState.AddModelError(nameof(q.Gender), $"gender must be one of: {string.Join(", ", GenderCatalog.All)}.");

        if (!string.IsNullOrWhiteSpace(q.SortBy) &&
            !CandidateQueryBuilder.SortFields.Contains(q.SortBy, StringComparer.OrdinalIgnoreCase))
            ModelState.AddModelError(nameof(q.SortBy), $"sortBy must be one of: {string.Join(", ", CandidateQueryBuilder.SortFields)}.");

        if (!string.IsNullOrWhiteSpace(q.SortOrder) &&
            !new[] { "asc", "desc" }.Contains(q.SortOrder, StringComparer.OrdinalIgnoreCase))
            ModelState.AddModelError(nameof(q.SortOrder), "sortOrder must be asc or desc.");
    }
}
