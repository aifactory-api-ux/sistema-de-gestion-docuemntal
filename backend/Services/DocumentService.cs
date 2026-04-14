using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using DocumentManagementSystem.Models;
using DocumentManagementSystem.Data;
using DocumentManagementSystem.Data.Repositories;

namespace DocumentManagementSystem.Services;

/// <summary>
/// Interface for document management business logic.
/// </summary>
public interface IDocumentService
{
    /// <summary>
    /// Creates a new document with initial version.
    /// </summary>
    /// <param name="request">The document upload request containing metadata and file.</param>
    /// <param name="userId">The ID of the user creating the document.</param>
    /// <returns>The created document metadata.</returns>
    Task<DocumentMetadata> CreateDocumentAsync(DocumentUploadRequest request, string userId);

    /// <summary>
    /// Gets all documents owned by the specified user.
    /// </summary>
    /// <param name="userId">The ID of the user whose documents to retrieve.</param>
    /// <returns>List of document list items.</returns>
    Task<IEnumerable<DocumentListItem>> GetDocumentsAsync(string userId);

    /// <summary>
    /// Gets a specific document by ID with owner access enforcement.
    /// </summary>
    /// <param name="documentId">The ID of the document to retrieve.</param>
    /// <param name="userId">The ID of the user requesting the document.</param>
    /// <returns>The document metadata.</returns>
    Task<DocumentMetadata> GetDocumentAsync(string documentId, string userId);

    /// <summary>
    /// Gets a document by ID without ownership check (for download operations).
    /// </summary>
    /// <param name="documentId">The ID of the document to retrieve.</param>
    /// <returns>The document entity or null if not found.</returns>
    Task<Document?> GetDocumentEntityAsync(string documentId);

    /// <summary>
    /// Updates document metadata.
    /// </summary>
    /// <param name="documentId">The ID of the document to update.</param>
    /// <param name="metadata">The updated metadata.</param>
    /// <param name="userId">The ID of the user updating the document.</param>
    /// <returns>The updated document metadata.</returns>
    Task<DocumentMetadata> UpdateDocumentMetadataAsync(string documentId, DocumentMetadata metadata, string userId);

    /// <summary>
    /// Deletes a document and all its versions.
    /// </summary>
    /// <param name="documentId">The ID of the document to delete.</param>
    /// <param name="userId">The ID of the user deleting the document.</param>
    Task DeleteDocumentAsync(string documentId, string userId);

    /// <summary>
    /// Gets all versions for a specific document.
    /// </summary>
    /// <param name="documentId">The ID of the document.</param>
    /// <param name="userId">The ID of the user requesting the versions.</param>
    /// <returns>List of version information.</returns>
    Task<IEnumerable<DocumentVersionInfo>> GetDocumentVersionsAsync(string documentId, string userId);

    /// <summary>
    /// Creates a new version of an existing document.
    /// </summary>
    /// <param name="documentId">The ID of the document to version.</param>
    /// <param name="file">The new file version.</param>
    /// <param name="userId">The ID of the user creating the new version.</param>
    /// <returns>The created version information.</returns>
    Task<DocumentVersionInfo> CreateNewVersionAsync(string documentId, IFormFile file, string userId);

    /// <summary>
    /// Gets the decrypted file stream for download.
    /// </summary>
    /// <param name="documentId">The ID of the document to download.</param>
    /// <param name="userId">The ID of the user downloading the document.</param>
    /// <returns>Tuple containing file stream, content type, and filename.</returns>
    Task<(Stream FileStream, string ContentType, string FileName)> DownloadDocumentAsync(string documentId, string userId);
}

/// <summary>
/// Service implementation for document management operations.
/// Handles document CRUD, versioning, metadata management, and Azure Blob Storage integration.
/// Enforces owner-only access for all operations.
/// </summary>
public class DocumentService : IDocumentService
{
    private readonly ILogger<DocumentService> _logger;
    private readonly IDocumentRepository _documentRepository;
    private readonly IBlobStorageService _blobStorageService;
    private readonly IEncryptionService _encryptionService;
    private readonly IHashingService _hashingService;

    /// <summary>
    /// Initializes a new instance of the DocumentService.
    /// </summary>
    /// <param name="logger">Logger instance for diagnostic messages.</param>
    /// <param name="documentRepository">Repository for document data access.</param>
    /// <param name="blobStorageService">Service for Azure Blob Storage operations.</param>
    /// <param name="encryptionService">Service for file encryption/decryption.</param>
    /// <param name="hashingService">Service for file hashing.</param>
    public DocumentService(
        ILogger<DocumentService> logger,
        IDocumentRepository documentRepository,
        IBlobStorageService blobStorageService,
        IEncryptionService encryptionService,
        IHashingService hashingService)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _documentRepository = documentRepository ?? throw new ArgumentNullException(nameof(documentRepository));
        _blobStorageService = blobStorageService ?? throw new ArgumentNullException(nameof(blobStorageService));
        _encryptionService = encryptionService ?? throw new ArgumentNullException(nameof(encryptionService));
        _hashingService = hashingService ?? throw new ArgumentNullException(nameof(hashingService));
    }

    /// <inheritdoc/>
    public async Task<DocumentMetadata> CreateDocumentAsync(DocumentUploadRequest request, string userId)
    {
        _logger.LogInformation("Creating new document for user {UserId} with title: {Title}", userId, request.Title);

        if (request.File == null || request.File.Length == 0)
        {
            _logger.LogError("No file provided in upload request");
            throw new ArgumentException("File is required for document upload.");
        }

        // Generate unique document ID
        var documentId = Guid.NewGuid().ToString("N").ToUpperInvariant();
        var versionId = Guid.NewGuid().ToString("N").ToUpperInvariant();

        // Read file content and compute hash
        using var memoryStream = new MemoryStream();
        await request.File.CopyToAsync(memoryStream);
        var fileBytes = memoryStream.ToArray();
        var fileHash = _hashingService.ComputeHash(fileBytes);

        // Generate blob path for the file
        var blobPath = $"{userId}/{documentId}/v1/{request.File.FileName}";

        // Encrypt file before uploading to blob storage
        var encryptedBytes = _encryptionService.EncryptBytes(fileBytes);
        using var encryptedStream = new MemoryStream(encryptedBytes);

        // Upload encrypted file to Azure Blob Storage
        var blobUrl = await _blobStorageService.UploadFileAsync(blobPath, encryptedStream, request.File.ContentType);

        // Get encryption key ID from service
        var encryptionKeyId = Environment.GetEnvironmentVariable("ENCRYPTION_KEY_ID") ?? "default-key";

        // Create document entity
        var document = new Document
        {
            DocumentId = documentId,
            Title = request.Title,
            Description = request.Description,
            Category = request.Category,
            OwnerUserId = userId,
            Version = 1,
            UploadedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            IsDeleted = false
        };

        // Create initial version record
        var documentVersion = new DocumentVersion
        {
            VersionId = versionId,
            DocumentId = documentId,
            Version = 1,
            FileHash = fileHash,
            BlobUrl = blobUrl,
            EncryptionKeyId = encryptionKeyId,
            FileSize = fileBytes.Length,
            ContentType = request.File.ContentType,
            OriginalFileName = request.File.FileName,
            CreatedAt = DateTime.UtcNow
        };

        // Save to database
        document.Versions.Add(documentVersion);
        await _documentRepository.CreateDocumentAsync(document);

        _logger.LogInformation("Document created successfully with ID: {DocumentId}, Version: {Version}", documentId, 1);

        return MapToDocumentMetadata(document, documentVersion);
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<DocumentListItem>> GetDocumentsAsync(string userId)
    {
        _logger.LogInformation("Retrieving all documents for user: {UserId}", userId);

        var documents = await _documentRepository.GetDocumentsByOwnerAsync(userId);

        var result = documents
            .Where(d => !d.IsDeleted)
            .Select(d => new DocumentListItem
            {
                DocumentId = d.DocumentId,
                Title = d.Title,
                Category = d.Category ?? string.Empty,
                UploadedAt = d.UploadedAt,
                Version = d.Version
            })
            .ToList();

        _logger.LogInformation("Retrieved {Count} documents for user: {UserId}", result.Count, userId);

        return result;
    }

    /// <inheritdoc/>
    public async Task<DocumentMetadata> GetDocumentAsync(string documentId, string userId)
    {
        _logger.LogInformation("Retrieving document {DocumentId} for user: {UserId}", documentId, userId);

        var document = await _documentRepository.GetDocumentByIdAndOwnerAsync(documentId, userId);

        if (document == null)
        {
            _logger.LogWarning("Document {DocumentId} not found or access denied for user: {UserId}", documentId, userId);
            throw new UnauthorizedAccessException("Access denied. You do not own this document or it does not exist.");
        }

        if (document.IsDeleted)
        {
            _logger.LogWarning("Document {DocumentId} has been deleted", documentId);
            throw new InvalidOperationException("Document has been deleted.");
        }

        var latestVersion = document.Versions?.OrderByDescending(v => v.Version).FirstOrDefault();

        if (latestVersion == null)
        {
            _logger.LogError("No version found for document {DocumentId}", documentId);
            throw new InvalidOperationException("No version information found for this document.");
        }

        return MapToDocumentMetadata(document, latestVersion);
    }

    /// <inheritdoc/>
    public async Task<Document?> GetDocumentEntityAsync(string documentId)
    {
        return await _documentRepository.GetDocumentByIdAsync(documentId);
    }

    /// <inheritdoc/>
    public async Task<DocumentMetadata> UpdateDocumentMetadataAsync(string documentId, DocumentMetadata metadata, string userId)
    {
        _logger.LogInformation("Updating metadata for document {DocumentId} by user: {UserId}", documentId, userId);

        var document = await _documentRepository.GetDocumentByIdAndOwnerAsync(documentId, userId);

        if (document == null)
        {
            _logger.LogWarning("Document {DocumentId} not found or access denied for user: {UserId}", documentId, userId);
            throw new UnauthorizedAccessException("Access denied. You do not own this document or it does not exist.");
        }

        // Update metadata fields
        document.Title = metadata.Title;
        document.Description = metadata.Description;
        document.Category = metadata.Category;
        document.UpdatedAt = DateTime.UtcNow;

        await _documentRepository.UpdateDocumentAsync(document);

        var latestVersion = document.Versions?.OrderByDescending(v => v.Version).FirstOrDefault();

        _logger.LogInformation("Document metadata updated successfully for document: {DocumentId}", documentId);

        return MapToDocumentMetadata(document, latestVersion!);
    }

    /// <inheritdoc/>
    public async Task DeleteDocumentAsync(string documentId, string userId)
    {
        _logger.LogInformation("Deleting document {DocumentId} by user: {UserId}", documentId, userId);

        var document = await _documentRepository.GetDocumentByIdAndOwnerAsync(documentId, userId);

        if (document == null)
        {
            _logger.LogWarning("Document {DocumentId} not found or access denied for user: {UserId}", documentId, userId);
            throw new UnauthorizedAccessException("Access denied. You do not own this document or it does not exist.");
        }

        // Soft delete the document
        document.IsDeleted = true;
        document.UpdatedAt = DateTime.UtcNow;

        await _documentRepository.UpdateDocumentAsync(document);

        // Optionally delete blob storage files
        if (document.Versions != null)
        {
            foreach (var version in document.Versions)
            {
                try
                {
                    // Extract blob path from URL for deletion
                    var uri = new Uri(version.BlobUrl);
                    var blobPath = uri.Segments.Skip(2).Aggregate((a, b) => a + "/" + b).TrimEnd('/');
                    await _blobStorageService.DeleteFileAsync(blobPath);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to delete blob for version {Version} of document {DocumentId}", version.Version, documentId);
                }
            }
        }

        _logger.LogInformation("Document {DocumentId} deleted successfully", documentId);
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<DocumentVersionInfo>> GetDocumentVersionsAsync(string documentId, string userId)
    {
        _logger.LogInformation("Retrieving versions for document {DocumentId} by user: {UserId}", documentId, userId);

        var document = await _documentRepository.GetDocumentByIdAndOwnerAsync(documentId, userId);

        if (document == null)
        {
            _logger.LogWarning("Document {DocumentId} not found or access denied for user: {UserId}", documentId, userId);
            throw new UnauthorizedAccessException("Access denied. You do not own this document or it does not exist.");
        }

        var versions = document.Versions?
            .OrderByDescending(v => v.Version)
            .Select(v => new DocumentVersionInfo
            {
                Version = v.Version,
                CreatedAt = v.CreatedAt,
                FileHash = v.FileHash,
                BlobUrl = v.BlobUrl
            })
            .ToList() ?? new List<DocumentVersionInfo>();

        _logger.LogInformation("Retrieved {Count} versions for document {DocumentId}", versions.Count, documentId);

        return versions;
    }

    /// <inheritdoc/>
    public async Task<DocumentVersionInfo> CreateNewVersionAsync(string documentId, IFormFile file, string userId)
    {
        _logger.LogInformation("Creating new version for document {DocumentId} by user: {UserId}", documentId, userId);

        if (file == null || file.Length == 0)
        {
            _logger.LogError("No file provided for new version");
            throw new ArgumentException("File is required for creating a new version.");
        }

        var document = await _documentRepository.GetDocumentByIdAndOwnerAsync(documentId, userId);

        if (document == null)
        {
            _logger.LogWarning("Document {DocumentId} not found or access denied for user: {UserId}", documentId, userId);
            throw new UnauthorizedAccessException("Access denied. You do not own this document or it does not exist.");
        }

        // Get current version and increment
        var currentVersion = document.Version;
        var newVersionNumber = currentVersion + 1;
        var versionId = Guid.NewGuid().ToString("N").ToUpperInvariant();

        // Read file content and compute hash
        using var memoryStream = new MemoryStream();
        await file.CopyToAsync(memoryStream);
        var fileBytes = memoryStream.ToArray();
        var fileHash = _hashingService.ComputeHash(fileBytes);

        // Generate blob path for the new version
        var blobPath = $"{userId}/{documentId}/v{newVersionNumber}/{file.FileName}";

        // Encrypt file before uploading
        var encryptedBytes = _encryptionService.EncryptBytes(fileBytes);
        using var encryptedStream = new MemoryStream(encryptedBytes);

        // Upload to blob storage
        var blobUrl = await _blobStorageService.UploadFileAsync(blobPath, encryptedStream, file.ContentType);

        // Get encryption key ID
        var encryptionKeyId = Environment.GetEnvironmentVariable("ENCRYPTION_KEY_ID") ?? "default-key";

        // Create new version record
        var documentVersion = new DocumentVersion
        {
            VersionId = versionId,
            DocumentId = documentId,
            Version = newVersionNumber,
            FileHash = fileHash,
            BlobUrl = blobUrl,
            EncryptionKeyId = encryptionKeyId,
            FileSize = fileBytes.Length,
            ContentType = file.ContentType,
            OriginalFileName = file.FileName,
            CreatedAt = DateTime.UtcNow
        };

        // Save version to database
        await _documentRepository.CreateVersionAsync(documentVersion);

        // Update document version number
        document.Version = newVersionNumber;
        document.UpdatedAt = DateTime.UtcNow;
        await _documentRepository.UpdateDocumentAsync(document);

        _logger.LogInformation("New version {Version} created for document {DocumentId}", newVersionNumber, documentId);

        return new DocumentVersionInfo
        {
            Version = newVersionNumber,
            CreatedAt = documentVersion.CreatedAt,
            FileHash = fileHash,
            BlobUrl = blobUrl
        };
    }

    /// <inheritdoc/>
    public async Task<(Stream FileStream, string ContentType, string FileName)> DownloadDocumentAsync(string documentId, string userId)
    {
        _logger.LogInformation("Downloading document {DocumentId} by user: {UserId}", documentId, userId);

        var document = await _documentRepository.GetDocumentByIdAndOwnerAsync(documentId, userId);

        if (document == null)
        {
            _logger.LogWarning("Document {DocumentId} not found or access denied for user: {UserId}", documentId, userId);
            throw new UnauthorizedAccessException("Access denied. You do not own this document or it does not exist.");
        }

        if (document.IsDeleted)
        {
            _logger.LogWarning("Document {DocumentId} has been deleted", documentId);
            throw new InvalidOperationException("Document has been deleted.");
        }

        var latestVersion = document.Versions?.OrderByDescending(v => v.Version).FirstOrDefault();

        if (latestVersion == null)
        {
            _logger.LogError("No version found for document {DocumentId}", documentId);
            throw new InvalidOperationException("No version information found for this document.");
        }

        // Extract blob path from URL
        var uri = new Uri(latestVersion.BlobUrl);
        var blobPath = uri.Segments.Skip(2).Aggregate((a, b) => a + "/" + b).TrimEnd('/');

        // Download encrypted file from blob storage
        var encryptedStream = await _blobStorageService.DownloadFileAsync(blobPath);

        // Decrypt the file
        using var memoryStream = new MemoryStream();
        await encryptedStream.CopyToAsync(memoryStream);
        var encryptedBytes = memoryStream.ToArray();

        var decryptedBytes = _encryptionService.DecryptBytes(encryptedBytes);
        var decryptedStream = new MemoryStream(decryptedBytes);

        _logger.LogInformation("Document {DocumentId} downloaded successfully by user: {UserId}", documentId, userId);

        return (decryptedStream, latestVersion.ContentType ?? "application/octet-stream", latestVersion.OriginalFileName ?? document.Title);
    }

    /// <summary>
    /// Maps a Document entity and its version to DocumentMetadata.
    /// </summary>
    private DocumentMetadata MapToDocumentMetadata(Document document, DocumentVersion version)
    {
        return new DocumentMetadata
        {
            DocumentId = document.DocumentId,
            Title = document.Title,
            Description = document.Description ?? string.Empty,
            Category = document.Category ?? string.Empty,
            OwnerUserId = document.OwnerUserId,
            UploadedAt = document.UploadedAt,
            BlobUrl = version.BlobUrl,
            FileHash = version.FileHash,
            EncryptionKeyId = version.EncryptionKeyId ?? string.Empty,
            Version = document.Version
        };
    }
}
