using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DocumentManagementSystem.Models
{
    /// <summary>
    /// Entity representing a document in the system.
    /// </summary>
    [Table("DOCUMENTS")]
    public class Document
    {
        /// <summary>
        /// Unique identifier (GUID).
        /// </summary>
        [Key]
        [Column("DOCUMENT_ID")]
        public string DocumentId { get; set; } = Guid.NewGuid().ToString();

        /// <summary>
        /// Document title.
        /// </summary>
        [Required]
        [Column("TITLE")]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Document description.
        /// </summary>
        [Column("DESCRIPTION")]
        [MaxLength(1000)]
        public string? Description { get; set; }

        /// <summary>
        /// Document category.
        /// </summary>
        [Column("CATEGORY")]
        [MaxLength(50)]
        public string Category { get; set; } = string.Empty;

        /// <summary>
        /// Owner user ID (RBAC - owner-only access).
        /// </summary>
        [Required]
        [Column("OWNER_USER_ID")]
        public string OwnerUserId { get; set; } = string.Empty;

        /// <summary>
        /// Upload timestamp.
        /// </summary>
        [Column("UPLOADED_AT")]
        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Current version number.
        /// </summary>
        [Column("VERSION")]
        public int Version { get; set; } = 1;

        /// <summary>
        /// File size in bytes.
        /// </summary>
        [Column("FILE_SIZE")]
        public long FileSize { get; set; }

        /// <summary>
        /// Original file name.
        /// </summary>
        [Column("FILE_NAME")]
        [MaxLength(255)]
        public string FileName { get; set; } = string.Empty;

        /// <summary>
        /// MIME type of the file.
        /// </summary>
        [Column("MIME_TYPE")]
        [MaxLength(100)]
        public string? MimeType { get; set; }

        /// <summary>
        /// Latest file hash (SHA-256).
        /// </summary>
        [Column("FILE_HASH")]
        [MaxLength(64)]
        public string FileHash { get; set; } = string.Empty;

        /// <summary>
        /// Azure Blob Storage URL.
        /// </summary>
        [Column("BLOB_URL")]
        [MaxLength(1000)]
        public string BlobUrl { get; set; } = string.Empty;

        /// <summary>
        /// Encryption key ID used.
        /// </summary>
        [Column("ENCRYPTION_KEY_ID")]
        [MaxLength(50)]
        public string? EncryptionKeyId { get; set; }

        /// <summary>
        /// Indicates if the document is deleted (soft delete).
        /// </summary>
        [Column("IS_DELETED")]
        public bool IsDeleted { get; set; }

        /// <summary>
        /// Navigation property to owner user.
        /// </summary>
        [ForeignKey("OwnerUserId")]
        public virtual User? Owner { get; set; }

        /// <summary>
        /// Navigation property to document versions.
        /// </summary>
        public virtual ICollection<DocumentVersion> Versions { get; set; } = new List<DocumentVersion>();
    }
}
