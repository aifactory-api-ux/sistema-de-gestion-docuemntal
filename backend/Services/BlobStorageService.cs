using System;
using System.IO;
using System.Threading.Tasks;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Logging;

namespace DocumentManagementSystem.Services;

/// <summary>
/// Interface for Azure Blob Storage operations with encryption support.
/// </summary>
public interface IBlobStorageService
{
    /// <summary>
    /// Uploads an encrypted file to Azure Blob Storage.
    /// </summary>
    /// <param name="stream">The file stream to upload.</param>
    /// <param name="fileName">The name of the file to store in blob storage.</param>
    /// <param name="contentType">The MIME type of the file.</param>
    /// <returns>A tuple containing the BlobUrl and the computed file hash.</returns>
    Task<(string BlobUrl, string FileHash)> UploadEncryptedAsync(Stream stream, string fileName, string contentType);

    /// <summary>
    /// Downloads and decrypts a file from Azure Blob Storage.
    /// </summary>
    /// <param name="blobUrl">The URL of the blob to download.</param>
    /// <param name="encryptionKeyId">The encryption key identifier used for decryption.</param>
    /// <returns>A stream containing the decrypted file data.</returns>
    Task<Stream> DownloadAndDecryptAsync(string blobUrl, string encryptionKeyId);

    /// <summary>
    /// Deletes a blob from Azure Blob Storage.
    /// </summary>
    /// <param name="blobUrl">The URL of the blob to delete.</param>
    Task DeleteAsync(string blobUrl);

    /// <summary>
    /// Checks if a blob exists in Azure Blob Storage.
    /// </summary>
    /// <param name="blobUrl">The URL of the blob to check.</param>
    /// <returns>True if the blob exists, otherwise false.</returns>
    Task<bool> ExistsAsync(string blobUrl);
}

/// <summary>
/// Service for Azure Blob Storage operations with file encryption.
/// Handles encryption before upload and decryption after download using AES-256.
/// </summary>
public class BlobStorageService : IBlobStorageService
{
    private readonly ILogger<BlobStorageService> _logger;
    private readonly BlobServiceClient _blobServiceClient;
    private readonly BlobContainerClient _containerClient;
    private readonly EncryptionService _encryptionService;
    private readonly HashingService _hashingService;
    private readonly string _containerName;
    private const int BufferSize = 81920; // 80KB buffer for streaming

    /// <summary>
    /// Initializes a new instance of the BlobStorageService.
    /// </summary>
    /// <param name="logger">Logger instance for diagnostic messages.</param>
    /// <param name="encryptionService">Service for AES-256 encryption/decryption.</param>
    /// <param name="hashingService">Service for SHA-256 file hashing.</param>
    /// <exception cref="InvalidOperationException">Thrown when required environment variables are missing.</exception>
    public BlobStorageService(
        ILogger<BlobStorageService> logger,
        EncryptionService encryptionService,
        HashingService hashingService)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _encryptionService = encryptionService ?? throw new ArgumentNullException(nameof(encryptionService));
        _hashingService = hashingService ?? throw new ArgumentNullException(nameof(hashingService));

        // Read Azure Blob Storage configuration from environment variables
        var connectionString = Environment.GetEnvironmentVariable("AZURE_BLOB_CONNECTION_STRING");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            const string errorMessage = "AZURE_BLOB_CONNECTION_STRING environment variable is not set. Please configure the Azure Blob Storage connection string.";
            _logger.LogError(errorMessage);
            throw new InvalidOperationException(errorMessage);
        }

        _containerName = Environment.GetEnvironmentVariable("AZURE_BLOB_CONTAINER_NAME") ?? "documents";
        if (string.IsNullOrWhiteSpace(_containerName))
        {
            _logger.LogWarning("AZURE_BLOB_CONTAINER_NAME not set, using default: 'documents'");
            _containerName = "documents";
        }

        try
        {
            _blobServiceClient = new BlobServiceClient(connectionString);
            _containerClient = _blobServiceClient.GetBlobContainerClient(_containerName);
            _logger.LogInformation("Azure Blob Storage client initialized with container: {ContainerName}", _containerName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize Azure Blob Storage client");
            throw new InvalidOperationException("Failed to initialize Azure Blob Storage client.", ex);
        }
    }

    /// <inheritdoc/>
    public async Task<(string BlobUrl, string FileHash)> UploadEncryptedAsync(Stream stream, string fileName, string contentType)
    {
        if (stream == null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new ArgumentException("File name cannot be null or empty.", nameof(fileName));
        }

        try
        {
            // Ensure container exists
            await _containerClient.CreateIfNotExistsAsync(PublicAccessType.None);
            _logger.LogDebug("Container '{ContainerName}' ensured to exist", _containerName);

            // Generate unique blob name
            var blobName = $"{Guid.NewGuid():N}/{fileName}";
            var blobClient = _containerClient.GetBlobClient(blobName);

            // Reset stream position for reading
            stream.Position = 0;

            // Compute SHA-256 hash of the original file
            var fileHash = await _hashingService.ComputeHashAsync(stream);
            _logger.LogDebug("Computed SHA-256 hash: {FileHash}", fileHash);

            // Reset stream position again after hashing
            stream.Position = 0;

            // Encrypt the stream using AES-256
            var encryptedStream = await _encryptionService.EncryptStreamAsync(stream);
            _logger.LogDebug("File encrypted successfully using AES-256");

            // Configure blob upload options
            var blobUploadOptions = new BlobUploadOptions
            {
                HttpHeaders = new BlobHttpHeaders
                {
                    ContentType = contentType ?? "application/octet-stream"
                },
                Metadata = new Dictionary<string, string>
                {
                    { "original-filename", fileName },
                    { "file-hash", fileHash },
                    { "encrypted", "true" }
                }
            };

            // Upload encrypted file to Azure Blob Storage
            await blobClient.UploadAsync(encryptedStream, blobUploadOptions);
            _logger.LogInformation("File uploaded successfully to Azure Blob Storage: {BlobName}", blobName);

            // Get the URI of the uploaded blob
            var blobUrl = blobClient.Uri.ToString();

            return (blobUrl, fileHash);
        }
        catch (Azure.RequestFailedException ex)
        {
            _logger.LogError(ex, "Azure Blob Storage upload failed: {ErrorCode} - {ErrorMessage}", ex.ErrorCode, ex.Message);
            throw new InvalidOperationException("BlobUploadFailed: Failed to upload file to Azure Blob Storage.", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during file upload");
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<Stream> DownloadAndDecryptAsync(string blobUrl, string encryptionKeyId)
    {
        if (string.IsNullOrWhiteSpace(blobUrl))
        {
            throw new ArgumentException("Blob URL cannot be null or empty.", nameof(blobUrl));
        }

        if (string.IsNullOrWhiteSpace(encryptionKeyId))
        {
            throw new ArgumentException("Encryption key ID cannot be null or empty.", nameof(encryptionKeyId));
        }

        try
        {
            // Parse blob URL and get blob client
            var blobClient = new BlobClient(new Uri(blobUrl));

            // Check if blob exists
            if (!await blobClient.ExistsAsync())
            {
                _logger.LogWarning("Blob not found: {BlobUrl}", blobUrl);
                throw new InvalidOperationException($"Blob not found: {blobUrl}");
            }

            _logger.LogDebug("Downloading blob from: {BlobUrl}", blobUrl);

            // Download the encrypted stream
            var encryptedStream = new MemoryStream();
            await blobClient.DownloadToAsync(encryptedStream);
            encryptedStream.Position = 0;

            _logger.LogDebug("Blob downloaded, attempting decryption with key ID: {EncryptionKeyId}", encryptionKeyId);

            // Decrypt the stream using AES-256
            var decryptedStream = await _encryptionService.DecryptStreamAsync(encryptedStream);
            _logger.LogInformation("File decrypted successfully");

            return decryptedStream;
        }
        catch (Azure.RequestFailedException ex)
        {
            _logger.LogError(ex, "Azure Blob Storage download failed: {ErrorCode} - {ErrorMessage}", ex.ErrorCode, ex.Message);
            throw new InvalidOperationException("BlobDownloadFailed: Failed to download file from Azure Blob Storage.", ex);
        }
        catch (System.Security.Cryptography.CryptographicException ex)
        {
            _logger.LogError(ex, "Decryption failed - likely incorrect encryption key. KeyId: {EncryptionKeyId}", encryptionKeyId);
            throw new InvalidOperationException("DecryptionFailed: Decryption failed due to incorrect encryption key.", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during file download and decryption");
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task DeleteAsync(string blobUrl)
    {
        if (string.IsNullOrWhiteSpace(blobUrl))
        {
            throw new ArgumentException("Blob URL cannot be null or empty.", nameof(blobUrl));
        }

        try
        {
            var blobClient = new BlobClient(new Uri(blobUrl));

            if (await blobClient.ExistsAsync())
            {
                await blobClient.DeleteAsync();
                _logger.LogInformation("Blob deleted successfully: {BlobUrl}", blobUrl);
            }
            else
            {
                _logger.LogWarning("Attempted to delete non-existent blob: {BlobUrl}", blobUrl);
            }
        }
        catch (Azure.RequestFailedException ex)
        {
            _logger.LogError(ex, "Azure Blob Storage delete failed: {ErrorCode} - {ErrorMessage}", ex.ErrorCode, ex.Message);
            throw new InvalidOperationException("BlobDeleteFailed: Failed to delete blob from Azure Blob Storage.", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during blob deletion");
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<bool> ExistsAsync(string blobUrl)
    {
        if (string.IsNullOrWhiteSpace(blobUrl))
        {
            return false;
        }

        try
        {
            var blobClient = new BlobClient(new Uri(blobUrl));
            return await blobClient.ExistsAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking blob existence: {BlobUrl}", blobUrl);
            return false;
        }
    }
}
