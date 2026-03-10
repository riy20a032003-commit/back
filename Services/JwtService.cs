using Microsoft.IdentityModel.Tokens;
using Samadhan.API.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Samadhan.API.Services;

/// <summary>
/// Service for generating and managing JWT tokens.
/// </summary>
public class JwtService
{
    private readonly IConfiguration _cfg;

    public JwtService(IConfiguration cfg) => _cfg = cfg;

    /// <summary>
    /// Generates a JWT token for the given user with a 12-hour expiry.
    /// </summary>
    /// <param name="u">The user entity to create a token for</param>
    /// <returns>Tuple containing the token string and expiry datetime</returns>
    public (string token, DateTime expiry) Generate(User u)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_cfg["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expiry = DateTime.UtcNow.AddHours(12);

        var claims = new Claim[]
        {
            new(ClaimTypes.NameIdentifier, u.Id.ToString()),
            new(ClaimTypes.Email,          u.Email),
            new(ClaimTypes.Name,           u.Name),
            new(ClaimTypes.Role,           u.Role)
        };

        var jwt = new JwtSecurityToken(
            issuer: "SamadhanAPI",
            audience: "SamadhanClient",
            claims: claims,
            expires: expiry,
            signingCredentials: creds
        );

        return (new JwtSecurityTokenHandler().WriteToken(jwt), expiry);
    }   
}