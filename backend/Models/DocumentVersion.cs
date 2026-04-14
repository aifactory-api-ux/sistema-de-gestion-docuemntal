using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DocumentManagementSystem.Models
{
    /// <summary>
    /// Entity representing a document version history entry.
    /// </summary>
    [Table("DOCUMENT_VERSIONS")]
    public class DocumentVersion
    {
        /// <summary>
        /// Unique identifier (GUID).
        /// </summary>
        [Key]
        [Column("VERSION_ID")]
        public string VersionId { get; set; } = Guid.NewGuid().ToString();

        /// <summary>
        /// Reference to the parent document.
        /// </summary>
        [Required]
        [Column("DOCUMENT_ID")]
        public string DocumentId { get; set; } = string.Empty;

        /// <summary>
        /// Version number (starts at 1).
        /// </summary>
        [Required]
        [Column("VERSION_NUMBER")]
        public int VersionNumber { get; set; }

        /// <summary>
        /// Timestamp when this version was created.
        /// </summary>
        [Column("CREATED_AT")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// User who created this version.
        /// </summary>
        [Column("CREATED_BY_USER_ID")]
        public string CreatedByUserId { get; set; } = string.Empty;

        /// <summary>
        /// File size in bytes for this version.
        /// </summary>
        [Column("FILE_SIZE")]
        public long FileSize { get; set; }

        /// <summary>
        /// Original file name for this version.
        /// </summary>
        [Column("FILE_NAME")]
        [MaxLength(255)]
        public string FileName { get; set; } = string.Empty;

        /// <summary>
        /// MIME type for this version.
        /// </summary>
        [Column("MIME_TYPE")]
        [MaxLength(100)]
        public string? MimeType { get; set; }

        /// <summary>
        /// SHA-256 hash of the file for this version.
        /// </summary>
        [Column("FILE_HASH")]
        [MaxLength(64)]
        public string FileHash { get; set; } = string.Empty;

        /// <summary>
        /// Azure Blob Storage URL for this version.
        /// </summary>
        [Column("BLOB_URL")]
        [MaxLength(1000)]
        public string BlobUrl { get; set; } = string.Empty;

        /// <summary>
        /// Encryption key ID used for this version.
        /// </summary>
        [Column("ENCRYPTION_KEY_ID")]
        [MaxLength(50)]
        public string? EncryptionKeyId { get; set; }

        /// <summary>
        /// Version comment/notes.
        /// </summary>
        [Column("COMMENT")]
        [MaxLength(500)]
        public string? Comment { get; set; }

        /// <summary>
        /// Navigation property to parent document.
        /// </summary>
        [ForeignKey("DocumentId")]
        public virtual Document? Document { get; set; }
    }
}
