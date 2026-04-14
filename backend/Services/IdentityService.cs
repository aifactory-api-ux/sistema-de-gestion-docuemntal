using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using DocumentManagementSystem.Data;
using DocumentManagementSystem.Data.Repositories;
using DocumentManagementSystem.Models;
using DocumentManagementSystem.Utils;

namespace DocumentManagementSystem.Services;

/// <summary>
/// Settings for JWT token generation.
/// </summary>
public class JwtSettings
{
    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int ExpiryMinutes { get; set; } = 60;
    public int RefreshTokenExpiryDays { get; set; } = 7;
}

/// <summary>
/// Service for identity management including user validation, JWT generation, and MFA verification.
/// Implements owner-only RBAC for document access control.
/// </summary>
public class IdentityService
{
    private readonly ILogger<IdentityService> _logger;
    private readonly IUserRepository _userRepository;
    private readonly HashingService _hashingService;
    private readonly TotpHelper _totpHelper;
    private readonly JwtSettings _jwtSettings;
    private readonly SymmetricSecurityKey _jwtKey;
    private const string RoleClaimType = "role";
    private const string UserIdClaimType = "userId";

    /// <summary>
    /// Initializes a new instance of the IdentityService.
    /// </summary>
    /// <param name="logger">Logger instance for diagnostic messages.</param>
    /// <param name="userRepository">Repository for user data access.</param>
    /// <param name="hashingService">Service for password hashing and verification.</param>
    /// <param name="totpHelper">Helper for TOTP generation and validation.</param>
    /// <param name="jwtSettings">JWT configuration settings.</param>
    /// <exception cref="InvalidOperationException">Thrown when required JWT configuration is missing.</exception>
    public IdentityService(
        ILogger<IdentityService> logger,
        IUserRepository userRepository,
        HashingService hashingService,
        TotpHelper totpHelper,
        IOptions<JwtSettings> jwtSettings)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
        _hashingService = hashingService ?? throw new ArgumentNullException(nameof(hashingService));
        _totpHelper = totpHelper ?? throw new ArgumentNullException(nameof(totpHelper));
        _jwtSettings = jwtSettings?.Value ?? throw new ArgumentNullException(nameof(jwtSettings));

        ValidateJwtSettings();
        
        _jwtKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.Key));
        _logger.LogInformation("IdentityService initialized successfully");
    }

    /// <summary>
    /// Validates the JWT settings configuration.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when required settings are missing or invalid.</exception>
    private void ValidateJwtSettings()
    {
        if (string.IsNullOrWhiteSpace(_jwtSettings.Key))
        {
            const string errorMessage = "JWT Key is not configured. Please set the Jwt:Key configuration.";
            _logger.LogError(errorMessage);
            throw new InvalidOperationException(errorMessage);
        }

        if (_jwtSettings.Key.Length < 32)
        {
            var errorMessage = $"JWT Key must be at least 256 bits (32 characters). Provided length: {_jwtSettings.Key.Length}";
            _logger.LogError(errorMessage);
            throw new InvalidOperationException(errorMessage);
        }

        if (string.IsNullOrWhiteSpace(_jwtSettings.Issuer))
        {
            const string errorMessage = "JWT Issuer is not configured. Please set the Jwt:Issuer configuration.";
            _logger.LogError(errorMessage);
            throw new InvalidOperationException(errorMessage);
        }

        if (string.IsNullOrWhiteSpace(_jwtSettings.Audience))
        {
            const string errorMessage = "JWT Audience is not configured. Please set the Jwt:Audience configuration.";
            _logger.LogError(errorMessage);
            throw new InvalidOperationException(errorMessage);
        }

        if (_jwtSettings.ExpiryMinutes <= 0)
        {
            _logger.LogWarning("JWT ExpiryMinutes is not set or invalid. Using default value of 60 minutes.");
            _jwtSettings.ExpiryMinutes = 60;
        }

        _logger.LogDebug("JWT settings validated: Issuer={Issuer}, Audience={Audience}, ExpiryMinutes={ExpiryMinutes}",
            _jwtSettings.Issuer, _jwtSettings.Audience, _jwtSettings.ExpiryMinutes);
    }

    /// <summary>
    /// Validates a user with the given username and password.
    /// </summary>
    /// <param name="username">The username to validate.</param>
    /// <param name="password">The plain text password to verify.</param>
    /// <returns>The user object if validation is successful, otherwise null.</returns>
    public async Task<User?> ValidateUserAsync(string username, string password)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            _logger.LogWarning("Attempted validation with empty username");
            return null;
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            _logger.LogWarning("Attempted validation with empty password for username: {Username}", username);
            return null;
        }

        try
        {
            var user = await _userRepository.GetByUsernameAsync(username);
            
            if (user == null)
            {
                _logger.LogWarning("User not found: {Username}", username);
                return null;
            }

            if (!user.IsActive)
            {
                _logger.LogWarning("Inactive user attempted login: {Username}", username);
                return null;
            }

            var isPasswordValid = _hashingService.VerifyPassword(password, user.PasswordHash, user.PasswordSalt);
            
            if (!isPasswordValid)
            {
                _logger.LogWarning("Invalid password attempt for username: {Username}", username);
                return null;
            }

            _logger.LogInformation("User validated successfully: {Username}", username);
            return user;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating user: {Username}", username);
            return null;
        }
    }

    /// <summary>
    /// Validates a user by their unique identifier.
    /// </summary>
    /// <param name="userId">The user ID to validate.</param>
    /// <returns>The user object if found and active, otherwise null.</returns>
    public async Task<User?> ValidateUserByIdAsync(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            _logger.LogWarning("Attempted validation with empty userId");
            return null;
        }

        try
        {
            var user = await _userRepository.GetByIdAsync(userId);
            
            if (user == null)
            {
                _logger.LogWarning("User not found with ID: {UserId}", userId);
                return null;
            }

            if (!user.IsActive)
            {
                _logger.LogWarning("Inactive user attempted access: {UserId}", userId);
                return null;
            }

            return user;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating user by ID: {UserId}", userId);
            return null;
        }
    }

    /// <summary>
    /// Generates a JWT token for the specified user.
    /// </summary>
    /// <param name="user">The user to generate the token for.</param>
    /// <returns>A JwtResponse containing the token and user information.</returns>
    /// <exception cref="ArgumentNullException">Thrown when user is null.</exception>
    public JwtResponse GenerateJwt(User user)
    {
        if (user == null)
        {
            throw new ArgumentNullException(nameof(user));
        }

        var expiryMinutes = _jwtSettings.ExpiryMinutes;
        var expiration = DateTime.UtcNow.AddMinutes(expiryMinutes);

        var claims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.UserId),
            new Claim(JwtRegisteredClaimNames.UniqueName, user.Username),
            new Claim(UserIdClaimType, user.UserId),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(RoleClaimType, user.Role ?? "User"),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new Claim(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64)
        };

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = expiration,
            Issuer = _jwtSettings.Issuer,
            Audience = _jwtSettings.Audience,
            SigningCredentials = new SigningCredentials(_jwtKey, SecurityAlgorithms.HmacSha256Signature)
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);
        var tokenString = tokenHandler.WriteToken(token);

        _logger.LogInformation("JWT generated for user: {Username}, expires at: {Expiration}", user.Username, expiration);

        return new JwtResponse
        {
            Token = tokenString,
            UserId = user.UserId,
            Username = user.Username,
            ExpiresAt = expiration
        };
    }

    /// <summary>
    /// Generates a JWT token for a valid user with the specified claims.
    /// </summary>
    /// <param name="userId">The user ID to include in the token.</param>
    /// <param name="username">The username to include in the token.</param>
    /// <param name="role">The role to include in the token.</param>
    /// <returns>A JwtResponse containing the token and user information.</returns>
    /// <exception cref="ArgumentException">Thrown when required parameters are missing.</exception>
    public JwtResponse GenerateJwt(string userId, string username, string role = "User")
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("UserId cannot be null or empty.", nameof(userId));
        }

        if (string.IsNullOrWhiteSpace(username))
        {
            throw new ArgumentException("Username cannot be null or empty.", nameof(username));
        }

        var expiryMinutes = _jwtSettings.ExpiryMinutes;
        var expiration = DateTime.UtcNow.AddMinutes(expiryMinutes);

        var claims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId),
            new Claim(JwtRegisteredClaimNames.UniqueName, username),
            new Claim(UserIdClaimType, userId),
            new Claim(ClaimTypes.Name, username),
            new Claim(RoleClaimType, role ?? "User"),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new Claim(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64)
        };

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = expiration,
            Issuer = _jwtSettings.Issuer,
            Audience = _jwtSettings.Audience,
            SigningCredentials = new SigningCredentials(_jwtKey, SecurityAlgorithms.HmacSha256Signature)
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);
        var tokenString = tokenHandler.WriteToken(token);

        _logger.LogInformation("JWT generated for user: {Username}, expires at: {Expiration}", username, expiration);

        return new JwtResponse
        {
            Token = tokenString,
            UserId = userId,
            Username = username,
            ExpiresAt = expiration
        };
    }

    /// <summary>
    /// Verifies a JWT token and returns whether it is valid.
    /// </summary>
    /// <param name="token">The token to verify.</param>
    /// <returns>True if the token is valid and not expired, otherwise false.</returns>
    public bool VerifyJwt(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            _logger.LogWarning("Attempted verification with empty token");
            return false;
        }

        try
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = _jwtSettings.Issuer,
                ValidAudience = _jwtSettings.Audience,
                IssuerSigningKey = _jwtKey,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            };

            tokenHandler.ValidateToken(token, validationParameters, out _);
            _logger.LogDebug("JWT verification successful");
            return true;
        }
        catch (SecurityTokenExpiredException)
        {
            _logger.LogWarning("JWT token has expired");
            return false;
        }
        catch (SecurityTokenInvalidSignatureException)
        {
            _logger.LogWarning("JWT token has invalid signature");
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "JWT token verification failed");
            return false;
        }
    }

    /// <summary>
    /// Validates a JWT token and extracts the claims principal.
    /// </summary>
    /// <param name="token">The token to validate.</param>
    /// <param name="claimsPrincipal">The claims principal extracted from the token if valid.</param>
    /// <returns>True if the token is valid, otherwise false.</returns>
    public bool ValidateToken(string token, out ClaimsPrincipal? claimsPrincipal)
    {
        claimsPrincipal = null;
        
        if (string.IsNullOrWhiteSpace(token))
        {
            _logger.LogWarning("Attempted validation with empty token");
            return false;
        }

        try
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = _jwtSettings.Issuer,
                ValidAudience = _jwtSettings.Audience,
                IssuerSigningKey = _jwtKey,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            };

            claimsPrincipal = tokenHandler.ValidateToken(token, validationParameters, out var securityToken);
            
            if (securityToken is JwtSecurityToken jwtToken)
            {
                _logger.LogDebug("Token validated successfully for user: {UserId}", 
                    jwtToken.Subject?.FindFirst(UserIdClaimType)?.Value);
            }
            
            return true;
        }
        catch (SecurityTokenExpiredException)
        {
            _logger.LogWarning("JWT token has expired");
            return false;
        }
        catch (SecurityTokenInvalidSignatureException)
        {
            _logger.LogWarning("JWT token has invalid signature");
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Token validation failed");
            return false;
        }
    }

    /// <summary>
    /// Verifies a TOTP code against a user's MFA secret.
    /// </summary>
    /// <param name="mfaSecret">The MFA secret to verify against.</param>
    /// <param name="code">The TOTP code to verify.</param>
    /// <returns>True if the code is valid, otherwise false.</returns>
    public bool VerifyTotpCode(string mfaSecret, string code)
    {
        if (string.IsNullOrWhiteSpace(mfaSecret))
        {
            _logger.LogWarning("Attempted TOTP verification with empty secret");
            return false;
        }

        if (string.IsNullOrWhiteSpace(code))
        {
            _logger.LogWarning("Attempted TOTP verification with empty code");
            return false;
        }

        try
        {
            var result = _totpHelper.VerifyCode(mfaSecret, code);
            _logger.LogDebug("TOTP verification result: {Result}", result);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error verifying TOTP code");
            return false;
        }
    }

    /// <summary>
    /// Checks if a user has owner-only access to a document.
    /// </summary>
    /// <param name="userId">The ID of the user to check.</param>
    /// <param name="documentOwnerUserId">The ID of the document owner.</param>
    /// <returns>True if the user is the owner, otherwise false.</returns>
    public bool HasOwnerAccess(string userId, string documentOwnerUserId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            _logger.LogWarning("Owner access check with empty userId");
            return false;
        }

        if (string.IsNullOrWhiteSpace(documentOwnerUserId))
        {
            _logger.LogWarning("Owner access check with empty documentOwnerUserId");
            return false;
        }

        var hasAccess = userId.Equals(documentOwnerUserId, StringComparison.OrdinalIgnoreCase);
        
        _logger.LogDebug("Owner access check: UserId={UserId}, DocumentOwner={Owner}, HasAccess={HasAccess}",
            userId, documentOwnerUserId, hasAccess);
        
        return hasAccess;
    }

    /// <summary>
    /// Checks if a user has admin role.
    /// </summary>
    /// <param name="role">The role to check.</param>
    /// <returns>True if the user is an admin, otherwise false.</returns>
    public bool IsAdminRole(string role)
    {
        return !string.IsNullOrWhiteSpace(role) && 
               role.Equals("Admin", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Extracts the user ID from the claims principal.
    /// </summary>
    /// <param name="claimsPrincipal">The claims principal to extract from.</param>
    /// <returns>The user ID if found, otherwise null.</returns>
    public string? GetUserIdFromClaims(ClaimsPrincipal claimsPrincipal)
    {
        if (claimsPrincipal == null)
        {
            return null;
        }

        var userIdClaim = claimsPrincipal.FindFirst(UserIdClaimType);
        if (userIdClaim != null)
        {
            return userIdClaim.Value;
        }

        // Fallback to subject claim
        var subjectClaim = claimsPrincipal.FindFirst(JwtRegisteredClaimNames.Sub);
        return subjectClaim?.Value;
    }

    /// <summary>
    /// Extracts the role from the claims principal.
    /// </summary>
    /// <param name="claimsPrincipal">The claims principal to extract from.</param>
    /// <returns>The role if found, otherwise "User".</returns>
    public string GetRoleFromClaims(ClaimsPrincipal claimsPrincipal)
    {
        if (claimsPrincipal == null)
        {
            return "User";
        }

        var roleClaim = claimsPrincipal.FindFirst(RoleClaimType);
        return roleClaim?.Value ?? "User";
    }

    /// <summary>
    /// Extracts the username from the claims principal.
    /// </summary>
    /// <param name="claimsPrincipal">The claims principal to extract from.</param>
    /// <returns>The username if found, otherwise null.</returns>
    public string? GetUsernameFromClaims(ClaimsPrincipal claimsPrincipal)
    {
        if (claimsPrincipal == null)
        {
            return null;
        }

        var usernameClaim = claimsPrincipal.FindFirst(ClaimTypes.Name);
        if (usernameClaim != null)
        {
            return usernameClaim.Value;
        }

        // Fallback to unique name claim
        var uniqueNameClaim = claimsPrincipal.FindFirst(JwtRegisteredClaimNames.UniqueName);
        return uniqueNameClaim?.Value;
    }
}
