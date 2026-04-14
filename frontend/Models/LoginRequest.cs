using System.ComponentModel.DataAnnotations;

namespace DocumentManagementSystem.Client.Models
{
    /// <summary>
    /// Request model for user login (Frontend).
    /// </summary>
    public class LoginRequest
    {
        /// <summary>
        /// Username of the user attempting to log in.
        /// </summary>
        [Required(ErrorMessage = "Username is required.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Username must be between 3 and 100 characters.")]
        public string Username { get; set; } = string.Empty;

        /// <summary>
        /// Password of the user attempting to log in.
        /// </summary>
        [Required(ErrorMessage = "Password is required.")]
        [StringLength(200, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters.")]
        public string Password { get; set; } = string.Empty;
    }
}
