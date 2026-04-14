using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DocumentManagementSystem.Models
{
    /// <summary>
    /// Entity representing a user in the system.
    /// </summary>
    [Table("USERS")]
    public class User
    {
        /// <summary>
        /// Unique identifier (GUID).
        /// </summary>
        [Key]
        [Column("USER_ID")]
        public string UserId { get; set; } = Guid.NewGuid().ToString();

        /// <summary>
        /// Unique username.
        /// </summary>
        [Required]
        [Column("USERNAME")]
        [MaxLength(100)]
        public string Username { get; set; } = string.Empty;

        /// <summary>
        /// Hashed password.
        /// </summary>
        [Required]
        [Column("PASSWORD_HASH")]
        [MaxLength(256)]
        public string PasswordHash { get; set; } = string.Empty;

        /// <summary>
        /// User's email.
        /// </summary>
        [Column("EMAIL")]
        [MaxLength(200)]
        public string? Email { get; set; }

        /// <summary>
        /// Indicates if MFA is enabled.
        /// </summary>
        [Column("MFA_ENABLED")]
        public bool MfaEnabled { get; set; }

        /// <summary>
        /// TOTP secret key (Base32 encoded).
        /// </summary>
        [Column("MFA_SECRET")]
        [MaxLength(100)]
        public string? MfaSecret { get; set; }

        /// <summary>
        /// User role (Admin, Editor, Viewer).
        /// </summary>
        [Column("ROLE")]
        [MaxLength(50)]
        public string Role { get; set; } = "Viewer";

        /// <summary>
        /// Creation timestamp.
        /// </summary>
        [Column("CREATED_AT")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Last login timestamp.
        /// </summary>
        [Column("LAST_LOGIN_AT")]
        public DateTime? LastLoginAt { get; set; }

        /// <summary>
        /// Indicates if the user is active.
        /// </summary>
        [Column("IS_ACTIVE")]
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Navigation property to user's documents.
        /// </summary>
        public virtual ICollection<Document> Documents { get; set; } = new List<Document>();
    }
}
