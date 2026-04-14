using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using DocumentManagementSystem.Models;
using DocumentManagementSystem.Services;
using DocumentManagementSystem.Data.Repositories;

namespace DocumentManagementSystem.Controllers;

/// <summary>
/// Controller for document management operations including CRUD, versioning, and file downloads.
/// All operations enforce owner-only access to documents.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DocumentController : ControllerBase
{
    private readonly ILogger<DocumentController> _logger;
    private readonly IDocumentRepository _documentRepository;
    private readonly IBlobStorageService _blobStorageService;
    private readonly IEncryptionService _encryptionService;
    private readonly IHashingService _hashingService;

    /// <summary>
    /// Initializes a new instance of the DocumentController.
    /// </summary>
    /// <param name="logger">Logger instance for diagnostic messages.</param>
    /// <param name="documentRepository">Repository for document data access.</param>
    /// <param name="blobStorageService">Service for Azure Blob Storage operations.</param>
    /// <param name="encryptionService">Service for file encryption.</param>
    /// <param name="hashingService">Service for file hashing.</param>
    public DocumentController(
        ILogger<DocumentController> logger,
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

    /// <summary>
    /// Gets the authenticated user's ID from the JWT claims.
    /// </summary>
    /// <returns>The user's ID.</returns>
    /// <exception cref="UnauthorizedAccessException">Thrown when user ID claim is not found.</exception>
    private string GetUserId()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new UnauthorizedAccessException("User ID not found in token claims.");
        }
        return userId;
    }

    /// <summary>
    /// Gets the authenticated user's username from the JWT claims.
    /// </summary>
    /// <returns>The username.</returns>
    private string GetUsername()
    {
        return User.FindFirst(ClaimTypes.Name)?.Value ?? "unknown";
    }

    /// <summary>
    /// Uploads a new document.
    /// POST /api/documents
    /// </summary>
    /// <param name="request">The document upload request containing title, description, category, and file.</param>
    /// <returns>The metadata of the uploaded document.</returns>
    [HttpPost]
    [ProducesResponseType(typeof(DocumentMetadata), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [RequestSizeLimit(100 * 1024 * 1024)] // 100MB limit
    public async Task<IActionResult> UploadDocument([FromForm] DocumentUploadRequest request)
    {
        try
        {
            // Validate request
            if (request == null)
            {
                return BadRequest("Request body is required.");
            }

            if (string.IsNullOrWhiteSpace(request.Title))
            {
                return BadRequest(new { error = "Title is required." });
            }

            if (request.File == null || request.File.Length == 0)
            {
                return BadRequest(new { error = "File is required." });
            }

            var userId = GetUserId();
            var username = GetUsername();

            _logger.LogInformation("User {UserId} is uploading document: {Title}", userId, request.Title);

            // Generate document ID
            var documentId = Guid.NewGuid().ToString("N").ToUpperInvariant();
            var versionId = Guid.NewGuid().ToString("N").ToUpperInvariant();

            // Read file content for encryption and hashing
            using var memoryStream = new MemoryStream();
            await request.File.CopyToAsync(memoryStream);
            var fileBytes = memoryStream.ToArray();

            // Hash the original file (before encryption)
            var fileHash = _hashingService.ComputeHash(fileBytes);

            // Encrypt the file
            var (encryptedBytes, encryptionKeyId) = _encryptionService.Encrypt(fileBytes);

            // Upload encrypted file to blob storage
            using var encryptedStream = new MemoryStream(encryptedBytes);
            var blobFileName = $"{documentId}/{versionId}/{request.File.FileName}";
            var (blobUrl, _) = await _blobStorageService.UploadEncryptedAsync(encryptedStream, blobFileName, request.File.ContentType);

            // Create document and version entities
            var document = new Document
            {
                DocumentId = documentId,
                OwnerId = userId,
                Title = request.Title,
                Description = request.Description,
                Category = request.Category,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                Versions = new List<DocumentVersion>
                {
                    new DocumentVersion
                    {
                        VersionId = versionId,
                        DocumentId = documentId,
                        FileName = request.File.FileName,
                        ContentType = request.File.ContentType,
                        BlobUrl = blobUrl,
                        FileHash = fileHash,
                        EncryptionKeyId = encryptionKeyId,
                        UploadedAt = DateTime.UtcNow
                    }
                }
            };

            await _documentRepository.AddDocumentAsync(document);

            var metadata = new DocumentMetadata
            {
                DocumentId = document.DocumentId,
                Title = document.Title,
                Description = document.Description,
                Category = document.Category,
                CreatedAt = document.CreatedAt,
                UpdatedAt = document.UpdatedAt,
                OwnerId = document.OwnerId,
                Versions = document.Versions.Select(v => new DocumentVersionInfo
                {
                    VersionId = v.VersionId,
                    FileName = v.FileName,
                    ContentType = v.ContentType,
                    UploadedAt = v.UploadedAt
                }).ToList()
            };

            return Ok(metadata);
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogWarning(ex, "Unauthorized access during document upload");
            return Unauthorized(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading document");
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "An error occurred while uploading the document." });
        }
    }

    // ... Other controller actions would go here ...
}
