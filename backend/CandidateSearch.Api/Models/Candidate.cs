namespace CandidateSearch.Api.Models;

public class Candidate
{
    public int Id { get; set; }
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Name { get; set; } = "";
    public DateOnly? DateOfBirth { get; set; }       // age is derived from this, never stored
    public string? Gender { get; set; }
    public string? Location { get; set; }
    public string? Education { get; set; }
    public DateTime CreatedAt { get; set; }          // UTC
    public DateTime? LastLoginAt { get; set; }       // UTC, null = never logged in
}
