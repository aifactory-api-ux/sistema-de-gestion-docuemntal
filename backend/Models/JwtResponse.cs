using System;
using System.ComponentModel.DataAnnotations;

namespace DocumentManagementSystem.Models;

/// <summary>
/// Response model containing JWT token after successful MFA verification.
/// </summary>
public class JwtResponse
{
    /// <summary>
    /// The JSON Web Token used for authenticated API requests.
    /// </summary>
    [Required(ErrorMessage = "Token is required.")]
    [StringLength(2000, MinimumLength = 1, ErrorMessage = "Token must be between 1 and 2000 characters.")]
    public string Token { get; set; } = string.Empty;

    /// <summary>
    /// Unique identifier for the user account.
    /// </summary>
    [Required(ErrorMessage = "UserId is required.")]
    [StringLength(50, MinimumLength = 1, ErrorMessage = "UserId must be between 1 and 50 characters.")]
    public string UserId { get; set; } = string.Empty;

    /// <summary>
    /// Username of the authenticated user.
    /// </summary>
    [Required(ErrorMessage = "Username is required.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Username must be between 3 and 100 characters.")]
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// Date and time when the JWT token expires.
    /// </summary>
    [Required(ErrorMessage = "ExpiresAt is required.")]
    public DateTime ExpiresAt { get; set; }
}
