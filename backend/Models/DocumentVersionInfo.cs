using System;
using System.ComponentModel.DataAnnotations;

namespace DocumentManagementSystem.Models;

/// <summary>
/// Model representing version information for a document.
/// </summary>
public class DocumentVersionInfo
{
    /// <summary>
    /// Version number of the document. Increments with each new upload of the same document.
    /// </summary>
    [Required(ErrorMessage = "Version is required.")]
    [Range(1, int.MaxValue, ErrorMessage = "Version must be at least 1.")]
    public int Version { get; set; }

    /// <summary>
    /// Date and time when this version was created.
    /// </summary>
    [Required(ErrorMessage = "CreatedAt is required.")]
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// SHA-256 hash of the file content for integrity verification.
    /// </summary>
    [Required(ErrorMessage = "FileHash is required.")]
    [StringLength(64, MinimumLength = 64, ErrorMessage = "FileHash must be exactly 64 characters (SHA-256).")]
    public string FileHash { get; set; } = string.Empty;

    /// <summary>
    /// URL of the document version stored in Azure Blob Storage.
    /// </summary>
    [Required(ErrorMessage = "BlobUrl is required.")]
    [StringLength(2000, MinimumLength = 1, ErrorMessage = "BlobUrl must be between 1 and 2000 characters.")]
    public string BlobUrl { get; set; } = string.Empty;
}
