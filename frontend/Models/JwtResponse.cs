using System;

namespace DocumentManagementSystem.Frontend.Models
{
    /// <summary>
    /// Response model containing JWT token after successful authentication.
    /// </summary>
    public class JwtResponse
    {
        /// <summary>
        /// JWT access token.
        /// </summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>
        /// Unique identifier of the user.
        /// </summary>
        public string UserId { get; set; } = string.Empty;

        /// <summary>
        /// Username of the authenticated user.
        /// </summary>
        public string Username { get; set; } = string.Empty;

        /// <summary>
        /// Token expiration timestamp.
        /// </summary>
        public DateTime ExpiresAt { get; set; }
    }
}
