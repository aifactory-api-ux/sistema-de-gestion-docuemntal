using System.ComponentModel.DataAnnotations;

namespace DocumentManagementSystem.Models
{
    /// <summary>
    /// Request model for MFA verification.
    /// </summary>
    public class MfaVerifyRequest
    {
        /// <summary>
        /// User ID to verify.
        /// </summary>
        [Required(ErrorMessage = "UserId is required.")]
        public string UserId { get; set; } = string.Empty;

        /// <summary>
        /// TOTP code from authenticator app.
        /// </summary>
        [Required(ErrorMessage = "MFA code is required.")]
        [StringLength(6, MinimumLength = 6, ErrorMessage = "MFA code must be 6 digits.")]
        [RegularExpression(@"^\d{6}$", ErrorMessage = "MFA code must contain only digits.")]
        public string MfaCode { get; set; } = string.Empty;
    }
}
