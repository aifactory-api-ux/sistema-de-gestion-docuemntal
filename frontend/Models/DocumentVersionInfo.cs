using System;

namespace DocumentManagementSystem.Frontend.Models
{
    /// <summary>
    /// Model representing version information for a document.
    /// </summary>
    public class DocumentVersionInfo
    {
        /// <summary>
        /// Version number of the document.
        /// </summary>
        public int Version { get; set; }

        /// <summary>
        /// Timestamp when this version was created.
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// SHA-256 hash of the file content for integrity verification.
        /// </summary>
        public string FileHash { get; set; } = string.Empty;

        /// <summary>
        /// URL to the document file in Azure Blob Storage.
        /// </summary>
        public string BlobUrl { get; set; } = string.Empty;
    }
}
