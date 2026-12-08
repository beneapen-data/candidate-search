using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CandidateSearch.Api.Models;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace CandidateSearch.Api.Services;

public class JwtOptions
{
    public string Issuer { get; set; } = "";
    public string Audience { get; set; } = "";
    public string SigningKey { get; set; } = "";
    public int ExpiresInSeconds { get; set; } = 3600;
    public int ClockSkewSeconds { get; set; } = 30;
}

public class JwtTokenService(IOptions<JwtOptions> options)
{
    private readonly JwtOptions _o = options.Value;

    public static SymmetricSecurityKey KeyFrom(JwtOptions o) => new(Encoding.UTF8.GetBytes(o.SigningKey));

    /// <summary>expiresIn is the same value used for the token's exp claim.</summary>
    public (string Token, int ExpiresIn) Create(Candidate candidate)
    {
        var now = DateTime.UtcNow;
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, candidate.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, candidate.Email),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        var jwt = new JwtSecurityToken(
            issuer: _o.Issuer,
            audience: _o.Audience,
            claims: claims,
            notBefore: now,
            expires: now.AddSeconds(_o.ExpiresInSeconds),
            signingCredentials: new SigningCredentials(KeyFrom(_o), SecurityAlgorithms.HmacSha256));

        return (new JwtSecurityTokenHandler().WriteToken(jwt), _o.ExpiresInSeconds);
    }
}
