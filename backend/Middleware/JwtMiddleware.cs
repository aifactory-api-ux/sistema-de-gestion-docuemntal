using System;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace DocumentManagementSystem.Middleware;

/// <summary>
/// Middleware for JWT token validation and RBAC enforcement.
/// Validates JWT tokens from Authorization header.
/// </summary>
public class JwtMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<JwtMiddleware> _logger;
    private readonly JwtSettings _jwtSettings;
    private const string AuthorizationHeader = "Authorization";
    private const string BearerPrefix = "Bearer ";

    /// <summary>
    /// JWT configuration settings.
    /// </summary>
    public class JwtSettings
    {
        public string Key { get; set; } = string.Empty;
        public string Issuer { get; set; } = string.Empty;
        public string Audience { get; set; } = string.Empty;
        public int ExpiryMinutes { get; set; } = 60;
    }

    /// <summary>
    /// Initializes a new instance of the JwtMiddleware.
    /// </summary>
    /// <param name="next">Next middleware in the pipeline.</param>
    /// <param name="logger">Logger instance for diagnostic messages.</param>
    /// <param name="jwtSettings">JWT configuration settings.</param>
    public JwtMiddleware(
        RequestDelegate next,
        ILogger<JwtMiddleware> logger,
        IOptions<JwtSettings> jwtSettings)
    {
        _next = next ?? throw new ArgumentNullException(nameof(next));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _jwtSettings = jwtSettings?.Value ?? throw new ArgumentNullException(nameof(jwtSettings));

        if (string.IsNullOrWhiteSpace(_jwtSettings.Key))
        {
            throw new InvalidOperationException("JWT Key is not configured. Set JWT__Key environment variable.");
        }
    }

    /// <summary>
    /// Invokes the middleware to process the HTTP request.
    /// </summary>
    /// <param name="context">HTTP context for the current request.</param>
    public async Task InvokeAsync(HttpContext context)
    {
        // Skip validation for auth endpoints and health check
        var path = context.Request.Path.Value?.ToLowerInvariant() ?? string.Empty;
        if (path.StartsWith("/api/auth") || path.Equals("/health") || path.Equals("/api/health"))
        {
            await _next(context);
            return;
        }

        // Check for Authorization header
        if (!context.Request.Headers.ContainsKey(AuthorizationHeader))
        {
            _logger.LogWarning("Authorization header missing from request");
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { error = "Authorization header is required." });
            return;
        }

        var authHeader = context.Request.Headers[AuthorizationHeader].ToString();

        // Check Bearer prefix
        if (!authHeader.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning("Invalid Authorization header format");
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { error = "Invalid Authorization header format. Use 'Bearer <token>'." });
            return;
        }

        var token = authHeader.Substring(BearerPrefix.Length);

        if (string.IsNullOrWhiteSpace(token))
        {
            _logger.LogWarning("JWT token is empty");
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { error = "JWT token is required." });
            return;
        }

        // Validate JWT token
        var validationResult = ValidateJwtToken(token);
        
        if (!validationResult.IsValid)
        {
            _logger.LogWarning("JWT validation failed: {Error}", validationResult.Error);
            
            if (validationResult.IsExpired)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new { error = "JWT token has expired." });
            }
            else
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new { error = "Invalid JWT token." });
            }
            return;
        }

        // Set user context with claims
        context.User = validationResult.Principal!;
        
        // Store claims in HttpContext.Items for downstream access
        context.Items["UserId"] = validationResult.UserId;
        context.Items["Username"] = validationResult.Username;
        context.Items["Role"] = validationResult.Role;

        // RBAC logic removed: do not enforce 'owner' role here
        // Owner-only access must be enforced by checking document ownership in the repository/service layer

        await _next(context);
    }

    /// <summary>
    /// Validates a JWT token and extracts claims.
    /// </summary>
    /// <param name="token">The JWT token to validate.</param>
    /// <returns>Validation result containing the principal and extracted claims.</returns>
    private TokenValidationResult ValidateJwtToken(string token)
    {
        try
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.UTF8.GetBytes(_jwtSettings.Key);

            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = !string.IsNullOrWhiteSpace(_jwtSettings.Issuer),
                ValidIssuer = _jwtSettings.Issuer,
                ValidateAudience = !string.IsNullOrWhiteSpace(_jwtSettings.Audience),
                ValidAudience = _jwtSettings.Audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero,
                RoleClaimType = ClaimTypes.Role,
                NameClaimType = ClaimTypes.Name,
                ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 }
            };

            var principal = tokenHandler.ValidateToken(token, validationParameters, out var validatedToken);

            if (validatedToken is not JwtSecurityToken jwtToken)
            {
                return new TokenValidationResult
                {
                    IsValid = false,
                    Error = "Invalid token format"
                };
            }

            // Check if token is expired
            if (jwtToken.ValidTo < DateTime.UtcNow)
            {
                return new TokenValidationResult
                {
                    IsValid = false,
                    IsExpired = true,
                    Error = "Token has expired"
                };
            }

            // Extract claims
            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? 
                         principal.FindFirstValue("userId") ?? 
                         principal.FindFirstValue("sub");
            var username = principal.FindFirstValue(ClaimTypes.Name) ?? principal.FindFirstValue("username");
            var role = principal.FindFirstValue(ClaimTypes.Role) ?? principal.FindFirstValue("role");

            return new TokenValidationResult
            {
                IsValid = true,
                Principal = principal,
                UserId = userId,
                Username = username,
                Role = role
            };
        }
        catch (SecurityTokenExpiredException)
        {
            return new TokenValidationResult
            {
                IsValid = false,
                IsExpired = true,
                Error = "Token has expired"
            };
        }
        catch (Exception ex)
        {
            return new TokenValidationResult
            {
                IsValid = false,
                Error = ex.Message
            };
        }
    }

    /// <summary>
    /// Result of JWT token validation.
    /// </summary>
    private class TokenValidationResult
    {
        public bool IsValid { get; set; }
        public bool IsExpired { get; set; }
        public string? Error { get; set; }
        public ClaimsPrincipal? Principal { get; set; }
        public string? UserId { get; set; }
        public string? Username { get; set; }
        public string? Role { get; set; }
    }
}
