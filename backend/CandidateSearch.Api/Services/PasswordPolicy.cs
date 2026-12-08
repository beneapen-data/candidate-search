using System.Text;

namespace CandidateSearch.Api.Services;

public static class PasswordPolicy
{
    public static string? Validate(string? password)
    {
        if (string.IsNullOrEmpty(password)) return "Password is required.";
        if (password.Length < 8) return "Password must be at least 8 characters.";
        // BCrypt silently ignores everything after 72 bytes, so reject instead of truncating.
        if (Encoding.UTF8.GetByteCount(password) > 72) return "Password must be at most 72 bytes.";
        if (!password.Any(char.IsUpper)) return "Password must contain an uppercase letter.";
        if (!password.Any(char.IsLower)) return "Password must contain a lowercase letter.";
        if (!password.Any(char.IsDigit)) return "Password must contain a digit.";
        if (password.All(char.IsLetterOrDigit)) return "Password must contain a special character.";
        return null;
    }
}
