using CandidateSearch.Api.Data;
using CandidateSearch.Api.Dtos;
using CandidateSearch.Api.Models;
using CandidateSearch.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CandidateSearch.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(AppDbContext db, JwtTokenService jwt) : ControllerBase
{
    // Verified against when the email is unknown, so "no such user" and "wrong password"
    // take the same time and return the same 401.
    private static readonly string DummyHash = BCrypt.Net.BCrypt.HashPassword("not-a-real-password");

    [HttpPost("register")]
    [ProducesResponseType(typeof(RegisterResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(RegisterRequest req, CancellationToken ct)
    {
        var email = req.Email.Trim().ToLowerInvariant();

        if (PasswordPolicy.Validate(req.Password) is string pwError)
            ModelState.AddModelError(nameof(req.Password), pwError);

        string? gender = null, education = null;
        if (!string.IsNullOrWhiteSpace(req.Gender))
        {
            gender = GenderCatalog.Canonicalize(req.Gender);
            if (gender is null) ModelState.AddModelError(nameof(req.Gender), $"Gender must be one of: {string.Join(", ", GenderCatalog.All)}.");
        }
        if (!string.IsNullOrWhiteSpace(req.Education))
        {
            education = EducationCatalog.Canonicalize(req.Education);
            if (education is null) ModelState.AddModelError(nameof(req.Education), $"Education must be one of: {string.Join(", ", EducationCatalog.All)}.");
        }
        if (req.DateOfBirth is DateOnly dob &&
            (dob > DateOnly.FromDateTime(DateTime.UtcNow) || dob.Year < 1900))
            ModelState.AddModelError(nameof(req.DateOfBirth), "Date of birth is not valid.");

        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        if (await db.Candidates.AnyAsync(c => c.Email == email, ct))
            return EmailTaken();

        var candidate = new Candidate
        {
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
            Name = string.IsNullOrWhiteSpace(req.Name) ? email.Split('@')[0] : req.Name.Trim(),
            DateOfBirth = req.DateOfBirth,
            Gender = gender,
            Location = string.IsNullOrWhiteSpace(req.Location) ? null : req.Location.Trim(),
            Education = education,
            CreatedAt = DateTime.UtcNow
        };
        db.Candidates.Add(candidate);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return EmailTaken(); // concurrent registration won the race; the unique index is authoritative
        }

        return StatusCode(StatusCodes.Status201Created, new RegisterResponse(candidate.Id, candidate.Email));
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(LoginRequest req, CancellationToken ct)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        var candidate = await db.Candidates.FirstOrDefaultAsync(c => c.Email == email, ct);

        var passwordOk = BCrypt.Net.BCrypt.Verify(req.Password, candidate?.PasswordHash ?? DummyHash);
        if (candidate is null || !passwordOk)
            return Unauthorized(new ProblemDetails { Status = 401, Title = "Invalid email or password." });

        candidate.LastLoginAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        var (token, expiresIn) = jwt.Create(candidate);
        return Ok(new LoginResponse(token, expiresIn));
    }

    private ObjectResult EmailTaken() =>
        Problem(statusCode: StatusCodes.Status409Conflict, title: "Email already registered.",
            detail: "An account with this email already exists.");
}
