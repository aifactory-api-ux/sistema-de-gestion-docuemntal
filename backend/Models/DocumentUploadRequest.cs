using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace DocumentManagementSystem.Models;

/// <summary>
/// Request model for document upload operation.
/// </summary>
public class DocumentUploadRequest
{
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
    /// The file to be uploaded.
    /// </summary>
    [Required(ErrorMessage = "File is required.")]
    public IFormFile File { get; set; } = null!;
}
