namespace DocumentManagementSystem.Models
{
    /// <summary>
    /// Response model for login attempt.
    /// </summary>
    public class LoginResponse
    {
        /// <summary>
        /// Unique identifier of the user.
        /// </summary>
        public string UserId { get; set; } = string.Empty;

        /// <summary>
        /// Username of the authenticated user.
        /// </summary>
        public string Username { get; set; } = string.Empty;

        /// <summary>
        /// Indicates whether MFA verification is required.
        /// </summary>
        public bool RequiresMfa { get; set; }
    }
}
