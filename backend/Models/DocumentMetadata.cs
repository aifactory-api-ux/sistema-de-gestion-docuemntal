using System;
using System.ComponentModel.DataAnnotations;

namespace DocumentManagementSystem.Models;

/// <summary>
/// Metadata model for a document in the system.
/// </summary>
public class DocumentMetadata
{
    /// <summary>
    /// Unique identifier for the document.
    /// </summary>
    [Required(ErrorMessage = "DocumentId is required.")]
    [StringLength(50, MinimumLength = 1, ErrorMessage = "DocumentId must be between 1 and 50 characters.")]
    public string DocumentId { get; set; } = string.Empty;

    /// <summary>
    /// Title of the document.
    /// </summary>
    [Required(ErrorMessage = "Title is required.")]
    [StringLength(200, MinimumLength = 1, ErrorMessage = "Title must be between 1 and 200 characters.")]
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Description of the document contents.
    /// </summary>
    [StringLength(1000, ErrorMessage = "Description cannot exceed 1000 characters.")]
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Category for document classification.
    /// </summary>
    [StringLength(100, ErrorMessage = "Category cannot exceed 100 characters.")]
    public string Category { get; set; } = string.Empty;

    /// <summary>
    /// Unique identifier of the user who owns this document.
    /// </summary>
    [Required(ErrorMessage = "OwnerUserId is required.")]
    [StringLength(50, MinimumLength = 1, ErrorMessage = "OwnerUserId must be between 1 and 50 characters.")]
    public string OwnerUserId { get; set; } = string.Empty;

    /// <summary>
    /// Date and time when the document was uploaded.
    /// </summary>
    [Required(ErrorMessage = "UploadedAt is required.")]
    public DateTime UploadedAt { get; set; }

    /// <summary>
    /// URL of the document stored in Azure Blob Storage.
    /// </summary>
    [Required(ErrorMessage = "BlobUrl is required.")]
    [StringLength(2000, MinimumLength = 1, ErrorMessage = "BlobUrl must be between 1 and 2000 characters.")]
    public string BlobUrl { get; set; } = string.Empty;

    /// <summary>
    /// SHA-256 hash of the document file for integrity verification.
    /// </summary>
    [Required(ErrorMessage = "FileHash is required.")]
    [StringLength(64, MinimumLength = 64, ErrorMessage = "FileHash must be exactly 64 characters (SHA-256).")]
    public string FileHash { get; set; } = string.Empty;

    /// <summary>
    /// Unique identifier for the encryption key used to encrypt this document.
    /// </summary>
    [StringLength(100, ErrorMessage = "EncryptionKeyId cannot exceed 100 characters.")]
    public string EncryptionKeyId { get; set; } = string.Empty;

    /// <summary>
    /// Version number of the document (starts at 1 for the first version).
    /// </summary>
    [Required(ErrorMessage = "Version is required.")]
    [Range(1, int.MaxValue, ErrorMessage = "Version must be at least 1.")]
    public int Version { get; set; }
}
