using System;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using System.Collections.Generic;

namespace DocumentManagementSystem.Data;

/// <summary>
/// Entity representing a user in the system.
/// </summary>
public class User
{
    /// <summary>
    /// Unique identifier for the user.
    /// </summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>
    /// Username for login.
    /// </summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// Hashed password.
    /// </summary>
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>
    /// Salt used for password hashing.
    /// </summary>
    public string PasswordSalt { get; set; } = string.Empty;

    /// <summary>
    /// Indicates if MFA is enabled for this user.
    /// </summary>
    public bool IsMfaEnabled { get; set; }

    /// <summary>
    /// Secret key for TOTP MFA.
    /// </summary>
    public string? MfaSecret { get; set; }

    /// <summary>
    /// User's role (Admin, Editor, User, Auditor).
    /// </summary>
    public string Role { get; set; } = "User";

    /// <summary>
    /// Indicates if the user account is active.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Date and time when the user was created.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Date and time of last login.
    /// </summary>
    public DateTime? LastLoginAt { get; set; }

    /// <summary>
    /// Navigation property to documents owned by this user.
    /// </summary>
    public virtual ICollection<Document> Documents { get; set; } = new List<Document>();
}

/// <summary>
/// Entity representing a document in the system.
/// </summary>
public class Document
{
    /// <summary>
    /// Unique identifier for the document.
    /// </summary>
    public string DocumentId { get; set; } = string.Empty;

    /// <summary>
    /// Title of the document.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Description of the document contents.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Category for document classification.
    /// </summary>
    public string? Category { get; set; }

    /// <summary>
    /// ID of the user who owns this document.
    /// </summary>
    public string OwnerUserId { get; set; } = string.Empty;

    /// <summary>
    /// Current version number of the document.
    /// </summary>
    public int Version { get; set; } = 1;

    /// <summary>
    /// Indicates if the document is deleted (soft delete).
    /// </summary>
    public bool IsDeleted { get; set; }

    /// <summary>
    /// Date and time when the document was uploaded.
    /// </summary>
    public DateTime UploadedAt { get; set; }

    /// <summary>
    /// Date and time of last modification.
    /// </summary>
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Date and time when the document was created.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Navigation property to the owner user.
    /// </summary>
    public virtual User? OwnerUser { get; set; }

    /// <summary>
    /// Navigation property to document versions.
    /// </summary>
    public virtual ICollection<DocumentVersion> Versions { get; set; } = new List<DocumentVersion>();
}

/// <summary>
/// Entity representing a version of a document.
/// </summary>
public class DocumentVersion
{
    /// <summary>
    /// Unique identifier for the document version.
    /// </summary>
    public string VersionId { get; set; } = string.Empty;

    /// <summary>
    /// ID of the document this version belongs to.
    /// </summary>
    public string DocumentId { get; set; } = string.Empty;

    /// <summary>
    /// Version number.
    /// </summary>
    public int Version { get; set; }

    /// <summary>
    /// SHA-256 hash of the file content.
    /// </summary>
    public string FileHash { get; set; } = string.Empty;

    /// <summary>
    /// URL in Azure Blob Storage.
    /// </summary>
    public string BlobUrl { get; set; } = string.Empty;

    /// <summary>
    /// Original file name.
    /// </summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// MIME type of the file.
    /// </summary>
    public string ContentType { get; set; } = string.Empty;

    /// <summary>
    /// Size of the file in bytes.
    /// </summary>
    public long FileSize { get; set; }

    /// <summary>
    /// ID of the encryption key used.
    /// </summary>
    public string? EncryptionKeyId { get; set; }

    /// <summary>
    /// ID of the user who uploaded this version.
    /// </summary>
    public string UploadedByUserId { get; set; } = string.Empty;

    /// <summary>
    /// Date and time when this version was created.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Navigation property to the document.
    /// </summary>
    public virtual Document? Document { get; set; }
}

/// <summary>
/// The Entity Framework Core database context for the document management system.
/// </summary>
public class DocumentDbContext : DbContext
{
    public DocumentDbContext(DbContextOptions<DocumentDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users { get; set; } = null!;
    public DbSet<Document> Documents { get; set; } = null!;
    public DbSet<DocumentVersion> DocumentVersions { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // User entity
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(u => u.UserId);
            entity.HasIndex(u => u.Username).IsUnique();
            entity.Property(u => u.UserId).HasMaxLength(50);
            entity.Property(u => u.Username).HasMaxLength(100);
            entity.Property(u => u.PasswordHash).IsRequired();
            entity.Property(u => u.PasswordSalt).IsRequired();
            entity.Property(u => u.Role).HasMaxLength(50);
            entity.Property(u => u.IsActive).HasDefaultValue(true);
            entity.Property(u => u.CreatedAt).IsRequired();
        });

        // Document entity
        modelBuilder.Entity<Document>(entity =>
        {
            entity.HasKey(d => d.DocumentId);
            entity.Property(d => d.DocumentId).HasMaxLength(50);
            entity.Property(d => d.Title).HasMaxLength(200);
            entity.Property(d => d.Description).HasMaxLength(1000);
            entity.Property(d => d.Category).HasMaxLength(100);
            entity.Property(d => d.OwnerUserId).HasMaxLength(50);
            entity.Property(d => d.Version).IsRequired();
            entity.Property(d => d.IsDeleted).HasDefaultValue(false);
            entity.Property(d => d.UploadedAt).IsRequired();
            entity.Property(d => d.CreatedAt).IsRequired();
            entity.HasOne(d => d.OwnerUser)
                .WithMany(u => u.Documents)
                .HasForeignKey(d => d.OwnerUserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // DocumentVersion entity
        modelBuilder.Entity<DocumentVersion>(entity =>
        {
            entity.HasKey(v => v.VersionId);
            entity.Property(v => v.VersionId).HasMaxLength(50);
            entity.Property(v => v.DocumentId).HasMaxLength(50);
            entity.Property(v => v.FileHash).HasMaxLength(64);
            entity.Property(v => v.BlobUrl).HasMaxLength(2000);
            entity.Property(v => v.FileName).HasMaxLength(255);
            entity.Property(v => v.ContentType).HasMaxLength(100);
            entity.Property(v => v.EncryptionKeyId).HasMaxLength(100);
            entity.Property(v => v.UploadedByUserId).HasMaxLength(50);
            entity.Property(v => v.CreatedAt).IsRequired();
            entity.HasOne(v => v.Document)
                .WithMany(d => d.Versions)
                .HasForeignKey(v => v.DocumentId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
