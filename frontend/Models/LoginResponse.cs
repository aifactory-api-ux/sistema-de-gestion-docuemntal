using System.Text.Json.Serialization;

namespace DocumentManagementSystem.Frontend.Models
{
    /// <summary>
    /// Response model for login attempt.
    /// </summary>
    public class LoginResponse
    {
        /// <summary>
        /// Unique identifier of the user.
        /// </summary>
        [JsonPropertyName("userId")]
        public string UserId { get; set; } = string.Empty;

        /// <summary>
        /// Username of the authenticated user.
        /// </summary>
        [JsonPropertyName("username")]
        public string Username { get; set; } = string.Empty;

        /// <summary>
        /// Indicates whether MFA verification is required.
        /// </summary>
        [JsonPropertyName("requiresMfa")]
        public bool RequiresMfa { get; set; }
    }
}
