using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using DocumentManagementSystem.Models;
using DocumentManagementSystem.Data.Repositories;
using DocumentManagementSystem.Services;
using DocumentManagementSystem.Utils;

namespace DocumentManagementSystem.Controllers;

/// <summary>
/// Controller for handling authentication operations including login and MFA verification.
/// </summary>
[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly ILogger<AuthController> _logger;
    private readonly IUserRepository _userRepository;
    private readonly HashingService _hashingService;
    private readonly JwtSettings _jwtSettings;

    /// <summary>
    /// Initializes a new instance of the AuthController.
    /// </summary>
    /// <param name="logger">Logger instance for diagnostic messages.</param>
    /// <param name="userRepository">Repository for user data access.</param>
    /// <param name="hashingService">Service for password hashing and verification.</param>
    /// <param name="jwtSettings">JWT configuration settings.</param>
    public AuthController(
        ILogger<AuthController> logger,
        IUserRepository userRepository,
        HashingService hashingService,
        IOptions<JwtSettings> jwtSettings)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
        _hashingService = hashingService ?? throw new ArgumentNullException(nameof(hashingService));
        _jwtSettings = jwtSettings?.Value ?? throw new ArgumentNullException(nameof(jwtSettings));
    }

    /// <summary>
    /// Handles user login request. Validates credentials and returns whether MFA is required.
    /// </summary>
    /// <param name="request">Login request containing username and password.</param>
    /// <returns>Login response with user ID and MFA requirement status.</returns>
    /// <response code="200">Login successful, returns user ID and MFA requirement.</response>
    /// <response code="400">Invalid request format or missing required fields.</response>
    /// <response code="401">Invalid username or password.</response>
    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        try
        {
            // Validate request
            if (request == null)
            {
                _logger.LogWarning("Login request is null");
                return BadRequest(new { message = "Invalid request body" });
            }

            if (string.IsNullOrWhiteSpace(request.Username))
            {
                _logger.LogWarning("Login attempt with missing username");
                return BadRequest(new { message = "Username is required" });
            }

            if (string.IsNullOrWhiteSpace(request.Password))
            {
                _logger.LogWarning("Login attempt with missing password for user: {Username}", request.Username);
                return BadRequest(new { message = "Password is required" });
            }

            // Find user by username
            var user = await _userRepository.GetByUsernameAsync(request.Username);
            
            if (user == null)
            {
                _logger.LogWarning("Login attempt for non-existent user: {Username}", request.Username);
                return Unauthorized(new { message = "Invalid username or password" });
            }

            // Check if user account is active
            if (!user.IsActive)
            {
                _logger.LogWarning("Login attempt for inactive user: {Username}", request.Username);
                return Unauthorized(new { message = "User account is disabled" });
            }

            // Verify password
            var isPasswordValid = _hashingService.VerifyPassword(
                request.Password,
                user.PasswordHash,
                user.PasswordSalt);

            if (!isPasswordValid)
            {
                _logger.LogWarning("Invalid password attempt for user: {Username}", request.Username);
                return Unauthorized(new { message = "Invalid username or password" });
            }

            // Update last login time
            user.LastLoginAt = DateTime.UtcNow;
            await _userRepository.UpdateAsync(user);

            // Return response with MFA requirement flag
            var loginResponse = new LoginResponse
            {
                UserId = user.UserId, // FIXED: changed from user.Id to user.UserId
                RequiresMfa = user.MfaEnabled
            };

            return Ok(loginResponse);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during login");
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Internal server error" });
        }
    }

    /// <summary>
    /// Handles MFA verification request. Validates TOTP code and returns JWT if successful.
    /// </summary>
    /// <param name="request">MFA verification request containing user ID and TOTP code.</param>
    /// <returns>JWT response if MFA is successful.</returns>
    /// <response code="200">MFA verification successful, returns JWT.</response>
    /// <response code="400">Invalid request format or missing required fields.</response>
    /// <response code="401">Invalid MFA code or user not found.</response>
    [HttpPost("verify-mfa")]
    [ProducesResponseType(typeof(JwtResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> VerifyMfa([FromBody] MfaVerifyRequest request)
    {
        try
        {
            if (request == null)
            {
                _logger.LogWarning("MFA verify request is null");
                return BadRequest(new { message = "Invalid request body" });
            }

            if (request.UserId == Guid.Empty)
            {
                _logger.LogWarning("MFA verify attempt with missing userId");
                return BadRequest(new { message = "UserId is required" });
            }

            if (string.IsNullOrWhiteSpace(request.MfaCode)) // FIXED: changed from request.Code to request.MfaCode
            {
                _logger.LogWarning("MFA verify attempt with missing code for user: {UserId}", request.UserId);
                return BadRequest(new { message = "MFA code is required" });
            }

            var user = await _userRepository.GetByIdAsync(request.UserId);
            if (user == null)
            {
                _logger.LogWarning("MFA verify attempt for non-existent user: {UserId}", request.UserId);
                return Unauthorized(new { message = "Invalid user or MFA code" });
            }

            if (!user.MfaEnabled || string.IsNullOrWhiteSpace(user.MfaSecret))
            {
                _logger.LogWarning("MFA verify attempt for user without MFA enabled: {UserId}", request.UserId);
                return Unauthorized(new { message = "MFA is not enabled for this user" });
            }

            // Validate TOTP code
            var totpHelper = new TotpHelper();
            var isValid = totpHelper.ValidateTotp(user.MfaSecret, request.MfaCode); // FIXED: changed from request.Code to request.MfaCode
            if (!isValid)
            {
                _logger.LogWarning("Invalid MFA code for user: {UserId}", request.UserId);
                return Unauthorized(new { message = "Invalid MFA code" });
            }

    
