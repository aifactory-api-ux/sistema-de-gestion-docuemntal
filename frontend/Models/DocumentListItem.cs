using System;

namespace DocumentManagementSystem.Models
{
    /// <summary>
    /// Lightweight model for displaying a document in lists/tables.
    /// </summary>
    public class DocumentListItem
    {
        /// <summary>
        /// Unique identifier of the document.
        /// </summary>
        public string DocumentId { get; set; } = string.Empty;

        /// <summary>
        /// Title of the document.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Category of the document.
        /// </summary>
        public string Category { get; set; } = string.Empty;

        /// <summary>
        /// Upload timestamp.
        /// </summary>
        public DateTime UploadedAt { get; set; }

        /// <summary>
        /// Current version number of the document.
        /// </summary>
        public int Version { get; set; }
    }
}
