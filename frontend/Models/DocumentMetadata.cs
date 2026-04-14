using System;

namespace DocumentManagementSystem.Models
{
    /// <summary>
    /// Metadata model for a document.
    /// Shared between backend and frontend.
    /// </summary>
    public class DocumentMetadata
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
        /// Description of the document.
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Category of the document.
        /// </summary>
        public string Category { get; set; } = string.Empty;

        /// <summary>
        /// User ID of the document owner.
        /// </summary>
        public string OwnerUserId { get; set; } = string.Empty;

        /// <summary>
        /// Upload timestamp.
        /// </summary>
        public DateTime UploadedAt { get; set; }

        /// <summary>
        /// URL of the document in Azure Blob Storage.
        /// </summary>
        public string BlobUrl { get; set; } = string.Empty;

        /// <summary>
        /// SHA-256 hash of the document file for integrity verification.
        /// </summary>
        public string FileHash { get; set; } = string.Empty;

        /// <summary>
        /// Identifier of the encryption key used to encrypt the document.
        /// </summary>
        public string EncryptionKeyId { get; set; } = string.Empty;

        /// <summary>
        /// Current version number of the document.
        /// </summary>
        public int Version { get; set; }
    }
}
