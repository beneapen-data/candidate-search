using System.ComponentModel.DataAnnotations;

namespace CandidateSearch.Api.Dtos;

public class RegisterRequest
{
    [Required, EmailAddress, StringLength(254)]
    public string Email { get; set; } = "";

    [Required, StringLength(128)]
    public string Password { get; set; } = "";

    [StringLength(120)] public string? Name { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    [StringLength(120)] public string? Location { get; set; }
    public string? Education { get; set; }
}

public class LoginRequest
{
    [Required, EmailAddress, StringLength(254)]
    public string Email { get; set; } = "";

    [Required, StringLength(128)]
    public string Password { get; set; } = "";
}

public record RegisterResponse(int Id, string Email);
public record LoginResponse(string Token, int ExpiresIn);
