using System;
using System.ComponentModel.DataAnnotations;

namespace DocumentManagementSystem.Models;

/// <summary>
/// Model representing a document list item for displaying in lists/tables.
/// </summary>
public class DocumentListItem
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
    /// Category for document classification.
    /// </summary>
    [StringLength(100, ErrorMessage = "Category cannot exceed 100 characters.")]
    public string Category { get; set; } = string.Empty;

    /// <summary>
    /// Date and time when the document was uploaded.
    /// </summary>
    [Required(ErrorMessage = "UploadedAt is required.")]
    public DateTime UploadedAt { get; set; }

    /// <summary>
    /// Current version number of the document.
    /// </summary>
    [Required(ErrorMessage = "Version is required.")]
    [Range(1, int.MaxValue, ErrorMessage = "Version must be at least 1.")]
    public int Version { get; set; }
}
