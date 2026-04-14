using System.ComponentModel.DataAnnotations;

namespace DocumentManagementSystem.Models
{
    /// <summary>
    /// Request model for document upload.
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
        /// Description of the document.
        /// </summary>
        [StringLength(1000, ErrorMessage = "Description cannot exceed 1000 characters.")]
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Category of the document.
        /// </summary>
        [Required(ErrorMessage = "Category is required.")]
        [StringLength(50, ErrorMessage = "Category cannot exceed 50 characters.")]
        public string Category { get; set; } = string.Empty;

        /// <summary>
        /// File to upload.
        /// </summary>
        public IBrowserFile? File { get; set; }
    }
}
