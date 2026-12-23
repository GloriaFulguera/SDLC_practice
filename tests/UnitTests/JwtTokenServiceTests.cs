using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using VeterinaryClinic.Application.Auth;
using VeterinaryClinic.Domain.Users;
using VeterinaryClinic.Infrastructure.Auth;

namespace UnitTests;

/// <summary>
/// Unit tests for <see cref="JwtTokenService"/>.
/// Verifies token generation, claim contents, and expiry without HTTP infrastructure.
/// </summary>
[Trait("Category", "Unit")]
public class JwtTokenServiceTests
{
    // ── Helpers ───────────────────────────────────────────────────────────────

    private static JwtSettings CreateSettings(int expiryMinutes = 60) => new()
    {
        Key = "unit-test-secret-key-must-be-at-least-32-chars!!",
        Issuer = "TestIssuer",
        Audience = "TestAudience",
        ExpiryMinutes = expiryMinutes
    };

    private static IOptions<JwtSettings> CreateOptions(JwtSettings? settings = null) =>
        Options.Create(settings ?? CreateSettings());

    private static User CreateUser(Role role = Role.Veterinarian) =>
        new("Jane", "Doe", "jane@example.com", "hashedpassword", role);

    /// <summary>Validates a JWT using the given settings, without HTTP infrastructure.</summary>
    private static ClaimsPrincipal ValidateToken(string token, JwtSettings settings)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Key));
        var handler = new JwtSecurityTokenHandler();

        // Clear the default inbound claim type map so claim names stay as the
        // original short JWT names (e.g. "sub", "email") instead of being
        // remapped to the long WS-Federation ClaimTypes URIs.
        handler.InboundClaimTypeMap.Clear();

        var parameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = settings.Issuer,
            ValidAudience = settings.Audience,
            IssuerSigningKey = key,
            // Use a small clock skew to avoid flaky tests near expiry boundaries.
            ClockSkew = TimeSpan.Zero
        };
        return handler.ValidateToken(token, parameters, out _);
    }

    // ── GenerateToken — structural checks ────────────────────────────────────

    [Fact]
    public void GenerateToken_ValidUser_ReturnsNonEmptyString()
    {
        var sut = new JwtTokenService(CreateOptions());
        var token = sut.GenerateToken(CreateUser());
        Assert.False(string.IsNullOrWhiteSpace(token));
    }

    [Fact]
    public void GenerateToken_ValidUser_ProducesThreePartJwtStructure()
    {
        var sut = new JwtTokenService(CreateOptions());
        var token = sut.GenerateToken(CreateUser());

        // A well-formed compact-serialised JWT has exactly three dot-separated segments.
        var parts = token.Split('.');
        Assert.Equal(3, parts.Length);
    }

    [Fact]
    public void GenerateToken_ValidUser_TokenPassesSignatureValidation()
    {
        var settings = CreateSettings();
        var sut = new JwtTokenService(Options.Create(settings));
        var token = sut.GenerateToken(CreateUser());

        // Should not throw — proves the token is well-formed and correctly signed.
        var principal = ValidateToken(token, settings);
        Assert.NotNull(principal);
    }

    // ── GenerateToken — claim contents ───────────────────────────────────────

    [Fact]
    public void GenerateToken_ValidUser_ContainsSubClaim_MatchingUserId()
    {
        var user = CreateUser();
        var settings = CreateSettings();
        var sut = new JwtTokenService(Options.Create(settings));
        var token = sut.GenerateToken(user);

        var principal = ValidateToken(token, settings);
        var sub = principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        Assert.Equal(user.Id.ToString(), sub);
    }

    [Fact]
    public void GenerateToken_ValidUser_ContainsEmailClaim()
    {
        var user = CreateUser();
        var settings = CreateSettings();
        var sut = new JwtTokenService(Options.Create(settings));
        var token = sut.GenerateToken(user);

        var principal = ValidateToken(token, settings);
        var email = principal.FindFirst(JwtRegisteredClaimNames.Email)?.Value;
        Assert.Equal(user.Email, email);
    }

    [Fact]
    public void GenerateToken_AdminUser_ContainsAdminRoleClaim()
    {
        var user = CreateUser(Role.Admin);
        var settings = CreateSettings();
        var sut = new JwtTokenService(Options.Create(settings));
        var token = sut.GenerateToken(user);

        var principal = ValidateToken(token, settings);
        var role = principal.FindFirst(ClaimTypes.Role)?.Value;
        Assert.Equal(Role.Admin.ToString(), role);
    }

    [Fact]
    public void GenerateToken_VeterinarianUser_ContainsVeterinarianRoleClaim()
    {
        var user = CreateUser(Role.Veterinarian);
        var settings = CreateSettings();
        var sut = new JwtTokenService(Options.Create(settings));
        var token = sut.GenerateToken(user);

        var principal = ValidateToken(token, settings);
        var role = principal.FindFirst(ClaimTypes.Role)?.Value;
        Assert.Equal(Role.Veterinarian.ToString(), role);
    }

    [Fact]
    public void GenerateToken_ValidUser_ContainsNonEmptyJtiClaim()
    {
        var settings = CreateSettings();
        var sut = new JwtTokenService(Options.Create(settings));
        var token = sut.GenerateToken(CreateUser());

        var principal = ValidateToken(token, settings);
        var jti = principal.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
        Assert.False(string.IsNullOrWhiteSpace(jti));
    }

    [Fact]
    public void GenerateToken_TwoCalls_ProduceDifferentJtis()
    {
        var user = CreateUser();
        var sut = new JwtTokenService(CreateOptions());

        var token1 = sut.GenerateToken(user);
        var token2 = sut.GenerateToken(user);

        var jti1 = new JwtSecurityTokenHandler().ReadJwtToken(token1).Id;
        var jti2 = new JwtSecurityTokenHandler().ReadJwtToken(token2).Id;

        Assert.NotEqual(jti1, jti2);
    }

    // ── GenerateToken — expiry ────────────────────────────────────────────────

    [Fact]
    public void GenerateToken_TokenExpiry_MatchesConfiguredMinutes()
    {
        var settings = CreateSettings(expiryMinutes: 30);
        var sut = new JwtTokenService(Options.Create(settings));

        var before = DateTimeOffset.UtcNow;
        var token = sut.GenerateToken(CreateUser());
        var after = DateTimeOffset.UtcNow;

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        var expiry = new DateTimeOffset(jwt.ValidTo, TimeSpan.Zero);

        // Allow 2-second tolerance for test execution time.
        Assert.True(expiry >= before.AddMinutes(settings.ExpiryMinutes).AddSeconds(-2));
        Assert.True(expiry <= after.AddMinutes(settings.ExpiryMinutes).AddSeconds(2));
    }

    // ── GenerateToken — guard clauses ─────────────────────────────────────────

    [Fact]
    public void GenerateToken_NullUser_ThrowsArgumentNullException()
    {
        var sut = new JwtTokenService(CreateOptions());
        Assert.Throws<ArgumentNullException>(() => sut.GenerateToken(null!));
    }

    // ── Token validation — wrong key ──────────────────────────────────────────

    [Fact]
    public void GenerateToken_WrongSigningKey_FailsValidation()
    {
        var settings = CreateSettings();
        var sut = new JwtTokenService(Options.Create(settings));
        var token = sut.GenerateToken(CreateUser());

        var wrongSettings = settings with { Key = "wrong-key-that-does-not-match-00000000000" };
        Assert.Throws<SecurityTokenSignatureKeyNotFoundException>(
            () => ValidateToken(token, wrongSettings));
    }
}
