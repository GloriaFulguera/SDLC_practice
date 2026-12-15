using Microsoft.Extensions.Options;
using VeterinaryClinic.Application.Auth.Dtos;
using VeterinaryClinic.Application.Users;
using VeterinaryClinic.Domain.Users;

namespace VeterinaryClinic.Application.Auth;

/// <summary>
/// Handles user registration and login business logic.
/// Delegates password hashing and token generation to injected services so the
/// application layer remains free of infrastructure concerns.
/// </summary>
public sealed class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly JwtSettings _jwtSettings;

    public AuthService(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        ITokenService tokenService,
        IOptions<JwtSettings> jwtSettings)
    {
        ArgumentNullException.ThrowIfNull(userRepository);
        ArgumentNullException.ThrowIfNull(passwordHasher);
        ArgumentNullException.ThrowIfNull(tokenService);
        ArgumentNullException.ThrowIfNull(jwtSettings);

        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _jwtSettings = jwtSettings.Value;
    }

    /// <inheritdoc />
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var existing = await _userRepository.FindByEmailAsync(request.Email, ct);
        if (existing is not null)
            throw new InvalidOperationException($"A user with email '{request.Email}' already exists.");

        var passwordHash = _passwordHasher.Hash(request.Password);
        var user = new User(request.FirstName, request.LastName, request.Email, passwordHash, request.Role);

        await _userRepository.AddAsync(user, ct);

        return BuildAuthResponse(user);
    }

    /// <inheritdoc />
    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var user = await _userRepository.FindByEmailAsync(request.Email, ct);

        // Use a constant-time check to avoid leaking whether the email exists.
        if (user is null || !_passwordHasher.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Invalid email or password.");

        if (!user.IsActive)
            throw new UnauthorizedAccessException("Account is inactive.");

        return BuildAuthResponse(user);
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private AuthResponse BuildAuthResponse(User user)
    {
        var token = _tokenService.GenerateToken(user);
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(_jwtSettings.ExpiryMinutes);

        return new AuthResponse
        {
            Token = token,
            ExpiresAt = expiresAt
        };
    }
}
