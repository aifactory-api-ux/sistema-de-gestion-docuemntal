using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using DocumentManagementSystem.Data;

namespace DocumentManagementSystem.Data.Repositories;

/// <summary>
/// Interface for document repository operations.
/// </summary>
public interface IDocumentRepository
{
    /// <summary>
    /// Gets all documents for a specific user (owner-only access).
    /// </summary>
    Task<IEnumerable<Document>> GetDocumentsByOwnerAsync(string ownerUserId);

    /// <summary>
    /// Gets a document by its ID.
    /// </summary>
    Task<Document?> GetDocumentByIdAsync(string documentId);

    /// <summary>
    /// Gets a document by its ID and verifies ownership.
    /// </summary>
    Task<Document?> GetDocumentByIdAndOwnerAsync(string documentId, string ownerUserId);

    /// <summary>
    /// Creates a new document.
    /// </summary>
    Task<Document> CreateDocumentAsync(Document document);

    /// <summary>
    /// Updates an existing document.
    /// </summary>
    Task UpdateDocumentAsync(Document document);

    /// <summary>
    /// Deletes a document by its ID.
    /// </summary>
    Task DeleteDocumentAsync(string documentId);

    /// <summary>
    /// Gets all versions for a specific document.
    /// </summary>
    Task<IEnumerable<DocumentVersion>> GetVersionsByDocumentIdAsync(string documentId);

    /// <summary>
    /// Gets a specific version of a document.
    /// </summary>
    Task<DocumentVersion?> GetVersionByIdAsync(string documentId, int version);

    /// <summary>
    /// Gets the latest version of a document.
    /// </summary>
    Task<DocumentVersion?> GetLatestVersionAsync(string documentId);

    /// <summary>
    /// Creates a new document version.
    /// </summary>
    Task<DocumentVersion> CreateVersionAsync(DocumentVersion version);

    /// <summary>
    /// Gets the current version number for a document.
    /// </summary>
    Task<int> GetCurrentVersionNumberAsync(string documentId);
}

/// <summary>
/// Repository implementation for document operations.
/// </summary>
public class DocumentRepository : IDocumentRepository
{
    private readonly DocumentDbContext _context;

    /// <summary>
    /// Initializes a new instance of the DocumentRepository.
    /// </summary>
    /// <param name="context">The database context.</param>
    public DocumentRepository(DocumentDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<Document>> GetDocumentsByOwnerAsync(string ownerUserId)
    {
        if (string.IsNullOrWhiteSpace(ownerUserId))
        {
            throw new ArgumentException("Owner user ID cannot be null or empty.", nameof(ownerUserId));
        }

        return await _context.Documents
            .Where(d => d.OwnerUserId == ownerUserId)
            .OrderByDescending(d => d.UploadedAt)
            .ToListAsync();
    }

    /// <inheritdoc/>
    public async Task<Document?> GetDocumentByIdAsync(string documentId)
    {
        if (string.IsNullOrWhiteSpace(documentId))
        {
            return null;
        }

        return await _context.Documents
            .Include(d => d.Versions)
            .FirstOrDefaultAsync(d => d.DocumentId == documentId);
    }

    /// <inheritdoc/>
    public async Task<Document?> GetDocumentByIdAndOwnerAsync(string documentId, string ownerUserId)
    {
        if (string.IsNullOrWhiteSpace(documentId) || string.IsNullOrWhiteSpace(ownerUserId))
        {
            return null;
        }

        return await _context.Documents
            .Include(d => d.Versions)
            .FirstOrDefaultAsync(d => d.DocumentId == documentId && d.OwnerUserId == ownerUserId);
    }

    /// <inheritdoc/>
    public async Task<Document> CreateDocumentAsync(Document document)
    {
        if (document == null)
        {
            throw new ArgumentNullException(nameof(document));
        }

        if (string.IsNullOrWhiteSpace(document.DocumentId))
        {
            document.DocumentId = Guid.NewGuid().ToString("N").ToUpperInvariant();
        }

        document.UploadedAt = DateTime.UtcNow;
        document.CreatedAt = DateTime.UtcNow;
        document.UpdatedAt = DateTime.UtcNow;

        _context.Documents.Add(document);
        await _context.SaveChangesAsync();

        return document;
    }

    /// <inheritdoc/>
    public async Task UpdateDocumentAsync(Document document)
    {
        if (document == null)
        {
            throw new ArgumentNullException(nameof(document));
        }

        var existingDocument = await _context.Documents
            .FirstOrDefaultAsync(d => d.DocumentId == document.DocumentId);

        if (existingDocument == null)
        {
            throw new InvalidOperationException($"Document with ID '{document.DocumentId}' not found.");
        }

        existingDocument.Title = document.Title;
        existingDocument.Description = document.Description;
        existingDocument.Category = document.Category;
        existingDocument.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
    }

    /// <inheritdoc/>
    public async Task DeleteDocumentAsync(string documentId)
    {
        if (string.IsNullOrWhiteSpace(documentId))
        {
            throw new ArgumentException("Document ID cannot be null or empty.", nameof(documentId));
        }

        var document = await _context.Documents
            .Include(d => d.Versions)
            .FirstOrDefaultAsync(d => d.DocumentId == documentId);

        if (document == null)
        {
            throw new InvalidOperationException($"Document with ID '{documentId}' not found.");
        }

        _context.Documents.Remove(document);
        await _context.SaveChangesAsync();
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<DocumentVersion>> GetVersionsByDocumentIdAsync(string documentId)
    {
        if (string.IsNullOrWhiteSpace(documentId))
        {
            return Enumerable.Empty<DocumentVersion>();
        }

        return await _context.DocumentVersions
            .Where(v => v.DocumentId == documentId)
            .OrderByDescending(v => v.Version)
            .ToListAsync();
    }

    /// <inheritdoc/>
    public async Task<DocumentVersion?> GetVersionByIdAsync(string documentId, int version)
    {
        if (string.IsNullOrWhiteSpace(documentId))
        {
            return null;
        }

        return await _context.DocumentVersions
            .FirstOrDefaultAsync(v => v.DocumentId == documentId && v.Version == version);
    }

    /// <inheritdoc/>
    public async Task<DocumentVersion?> GetLatestVersionAsync(string documentId)
    {
        if (string.IsNullOrWhiteSpace(documentId))
        {
            return null;
        }

        return await _context.DocumentVersions
            .Where(v => v.DocumentId == documentId)
            .OrderByDescending(v => v.Version)
            .FirstOrDefaultAsync();
    }

    /// <inheritdoc/>
    public async Task<DocumentVersion> CreateVersionAsync(DocumentVersion version)
    {
        if (version == null)
        {
            throw new ArgumentNullException(nameof(version));
        }

        if (string.IsNullOrWhiteSpace(version.DocumentId))
        {
            throw new ArgumentException("Document ID cannot be null or empty.", nameof(version.DocumentId));
        }

        version.CreatedAt = DateTime.UtcNow;

        _context.DocumentVersions.Add(version);
        await _context.SaveChangesAsync();

        return version;
    }

    /// <inheritdoc/>
    public async Task<int> GetCurrentVersionNumberAsync(string documentId)
    {
        if (string.IsNullOrWhiteSpace(documentId))
        {
            return 0;
        }

        var latestVersion = await GetLatestVersionAsync(documentId);
        return latestVersion?.Version ?? 0;
    }
}
