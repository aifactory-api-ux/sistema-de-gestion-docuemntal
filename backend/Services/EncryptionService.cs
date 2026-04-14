using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace DocumentManagementSystem.Services;

/// <summary>
/// Service for encrypting and decrypting data using AES-256.
/// Provides file encryption, stream encryption, and string encryption capabilities.
/// </summary>
public class EncryptionService
{
    private readonly ILogger<EncryptionService> _logger;
    private readonly byte[] _encryptionKey;
    private readonly byte[] _iv;
    private const int KeySizeBytes = 32; // 256 bits
    private const int IvSizeBytes = 16;  // 128 bits
    private const int BufferSize = 81920; // 80KB buffer for streaming

    /// <summary>
    /// Initializes a new instance of the EncryptionService.
    /// </summary>
    /// <param name="logger">Logger instance for diagnostic messages.</param>
    /// <exception cref="InvalidOperationException">Thrown when required environment variables are missing or invalid.</exception>
    public EncryptionService(ILogger<EncryptionService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        
        // Read encryption key from environment variable
        var encryptionKeyBase64 = Environment.GetEnvironmentVariable("ENCRYPTION_KEY");
        if (string.IsNullOrWhiteSpace(encryptionKeyBase64))
        {
            const string errorMessage = "ENCRYPTION_KEY environment variable is not set. Please configure the encryption key.";
            _logger.LogError(errorMessage);
            throw new InvalidOperationException(errorMessage);
        }
        
        try
        {
            _encryptionKey = Convert.FromBase64String(encryptionKeyBase64);
        }
        catch (FormatException ex)
        {
            _logger.LogError(ex, "ENCRYPTION_KEY is not a valid Base64 string");
            throw new InvalidOperationException("ENCRYPTION_KEY must be a valid Base64-encoded string.", ex);
        }
        
        if (_encryptionKey.Length != KeySizeBytes)
        {
            var errorMessage = $"ENCRYPTION_KEY must be exactly {KeySizeBytes} bytes (256 bits). Provided length: {_encryptionKey.Length}";
            _logger.LogError(errorMessage);
            throw new InvalidOperationException(errorMessage);
        }
        
        _logger.LogInformation("Encryption key loaded successfully");
        
        // Read IV from environment variable, or generate a new one
        var ivBase64 = Environment.GetEnvironmentVariable("ENCRYPTION_IV");
        
        if (string.IsNullOrWhiteSpace(ivBase64))
        {
            // Generate a new IV if not provided
            using var aes = Aes.Create();
            aes.Key = _encryptionKey;
            aes.GenerateIV();
            _iv = aes.IV;
            _logger.LogWarning("ENCRYPTION_IV not provided. Generated a new IV. Note: Documents encrypted with different IVs cannot be decrypted with this IV.");
        }
        else
        {
            try
            {
                _iv = Convert.FromBase64String(ivBase64);
            }
            catch (FormatException ex)
            {
                _logger.LogError(ex, "ENCRYPTION_IV is not a valid Base64 string");
                throw new InvalidOperationException("ENCRYPTION_IV must be a valid Base64-encoded string.", ex);
            }
            
            if (_iv.Length != IvSizeBytes)
            {
                var errorMessage = $"ENCRYPTION_IV must be exactly {IvSizeBytes} bytes (128 bits). Provided length: {_iv.Length}";
                _logger.LogError(errorMessage);
                throw new InvalidOperationException(errorMessage);
            }
        }
        
        _logger.LogInformation("Encryption IV loaded successfully");
    }

    /// <summary>
    /// Encrypts a plain text string using AES-256-CBC.
    /// </summary>
    /// <param name="plaintext">The plain text to encrypt.</param>
    /// <returns>Base64-encoded encrypted string.</returns>
    /// <exception cref="ArgumentNullException">Thrown when plaintext is null.</exception>
    /// <exception cref="ArgumentException">Thrown when plaintext is empty.</exception>
    public string EncryptString(string plaintext)
    {
        if (plaintext == null)
        {
            throw new ArgumentNullException(nameof(plaintext));
        }
        
        if (string.IsNullOrEmpty(plaintext))
        {
            throw new ArgumentException("Plaintext cannot be empty.", nameof(plaintext));
        }

        try
        {
            using var aes = CreateAesCryptoService();
            using var encryptor = aes.CreateEncryptor();
            
            var plaintextBytes = System.Text.Encoding.UTF8.GetBytes(plaintext);
            var encryptedBytes = encryptor.TransformFinalBlock(plaintextBytes, 0, plaintextBytes.Length);
            
            _logger.LogDebug("String encrypted successfully");
            return Convert.ToBase64String(encryptedBytes);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to encrypt string");
            throw new CryptographicException("Failed to encrypt string.", ex);
        }
    }

    /// <summary>
    /// Decrypts a Base64-encoded encrypted string using AES-256-CBC.
    /// </summary>
    /// <param name="ciphertext">Base64-encoded encrypted string.</param>
    /// <returns>Decrypted plain text.</returns>
    /// <exception cref="ArgumentNullException">Thrown when ciphertext is null.</exception>
    /// <exception cref="ArgumentException">Thrown when ciphertext is empty.</exception>
    public string DecryptString(string ciphertext)
    {
        if (ciphertext == null)
        {
            throw new ArgumentNullException(nameof(ciphertext));
        }
        
        if (string.IsNullOrEmpty(ciphertext))
        {
            throw new ArgumentException("Ciphertext cannot be empty.", nameof(ciphertext));
        }

        try
        {
            using var aes = CreateAesCryptoService();
            using var decryptor = aes.CreateDecryptor();
            
            var encryptedBytes = Convert.FromBase64String(ciphertext);
            var decryptedBytes = decryptor.TransformFinalBlock(encryptedBytes, 0, encryptedBytes.Length);
            
            _logger.LogDebug("String decrypted successfully");
            return System.Text.Encoding.UTF8.GetString(decryptedBytes);
        }
        catch (FormatException ex)
        {
            _logger.LogError(ex, "Invalid Base64 string provided for decryption");
            throw new ArgumentException("Invalid ciphertext format. Must be a valid Base64 string.", nameof(ciphertext), ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to decrypt string");
            throw new CryptographicException("Failed to decrypt string. The ciphertext may be corrupted or encrypted with a different key.", ex);
        }
    }

    /// <summary>
    /// Encrypts a file and writes the encrypted content to the output stream.
    /// Uses chunked encryption for memory efficiency with large files.
    /// </summary>
    /// <param name="inputStream">Stream containing the plain text file content.</param>
    /// <param name="outputStream">Stream to write the encrypted content to.</param>
    /// <param name="closeStreams">Whether to close both streams after encryption. Default is true.</param>
    /// <exception cref="ArgumentNullException">Thrown when inputStream or outputStream is null.</exception>
    public async Task EncryptFileAsync(Stream inputStream, Stream outputStream, bool closeStreams = true)
    {
        if (inputStream == null)
        {
            throw new ArgumentNullException(nameof(inputStream));
        }
        
        if (outputStream == null)
        {
            throw new ArgumentNullException(nameof(outputStream));
        }

        try
        {
            using var aes = CreateAesCryptoService();
            using var encryptor = aes.CreateEncryptor();
            
            // Write IV at the beginning of the encrypted file for future decryption
            await outputStream.WriteAsync(_iv, 0, _iv.Length).ConfigureAwait(false);
            
            var buffer = new byte[BufferSize];
            int bytesRead;
            
            while ((bytesRead = await inputStream.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(false)) > 0)
            {
                var encryptedChunk = encryptor.TransformFinalBlock(buffer, 0, bytesRead);
                await outputStream.WriteAsync(encryptedChunk, 0, encryptedChunk.Length).ConfigureAwait(false);
            }
            
            _logger.LogInformation("File encrypted successfully. Size: {InputSize} bytes", inputStream.Length);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to encrypt file");
            throw new CryptographicException("Failed to encrypt file.", ex);
        }
        finally
        {
            if (closeStreams)
            {
                inputStream.Close();
                outputStream.Close();
            }
        }
    }

    /// <summary>
    /// Decrypts a file and writes the decrypted content to the output stream.
    /// Uses chunked decryption for memory efficiency with large files.
    /// </summary>
    /// <param name="inputStream">Stream containing the encrypted file content (IV prepended).</param>
    /// <param name="outputStream">Stream to write the decrypted content to.</param>
    /// <param name="closeStreams">Whether to close both streams after decryption. Default is true.</param>
    /// <exception cref="ArgumentNullException">Thrown when inputStream or outputStream is null.</exception>
    public async Task DecryptFileAsync(Stream inputStream, Stream outputStream, bool closeStreams = true)
    {
        if (inputStream == null)
        {
            throw new ArgumentNullException(nameof(inputStream));
        }
        
        if (outputStream == null)
        {
            throw new ArgumentNullException(nameof(outputStream));
        }

        try
        {
            // Read IV from the beginning of the encrypted file
            var ivFromFile = new byte[IvSizeBytes];
            var bytesRead = await inputStream.ReadAsync(ivFromFile, 0, ivFromFile.Length).ConfigureAwait(false);
            if (bytesRead != IvSizeBytes)
            {
                throw new CryptographicException("Invalid encrypted file format. Missing or incomplete IV header.");
            }
            
            using var aes = CreateAesCryptoService();
            aes.IV = ivFromFile;
            using var decryptor = aes.CreateDecryptor();
            
            var buffer = new byte[BufferSize];
            
            while ((bytesRead = await inputStream.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(false)) > 0)
            {
                var decryptedChunk = decryptor.TransformFinalBlock(buffer, 0, bytesRead);
                await outputStream.WriteAsync(decryptedChunk, 0, decryptedChunk.Length).ConfigureAwait(false);
            }
            
            _logger.LogInformation("File decrypted successfully. Output size: {OutputSize} bytes", outputStream.Length);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to decrypt file");
            throw new CryptographicException("Failed to decrypt file. The file may be corrupted or encrypted with a different key.", ex);
        }
        finally
        {
            if (closeStreams)
            {
                inputStream.Close();
                outputStream.Close();
            }
        }
    }

    /// <summary>
    /// Generates a new random AES-256 encryption key.
    /// </summary>
    /// <returns>Base64-encoded 256-bit encryption key.</returns>
    public static string GenerateKey()
    {
        using var aes = Aes.Create();
        aes.KeySize = KeySizeBytes * 8;
        aes.GenerateKey();
        return Convert.ToBase64String(aes.Key);
    }

    /// <summary>
    /// Generates a new random AES-128 IV.
    /// </summary>
    /// <returns>Base64-encoded 128-bit IV.</returns>
    public static string GenerateIv()
    {
        using var aes = Aes.Create();
        aes.GenerateIV();
        return Convert.ToBase64String(aes.IV);
    }

    /// <summary>
    /// Creates a configured AesCryptoServiceProvider instance.
    /// </summary>
    /// <returns>Configured Aes instance.</returns>
    private Aes CreateAesCryptoService()
    {
        var aes = Aes.Create();
        aes.Key = _encryptionKey;
        aes.IV = _iv;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        return aes;
    }
}
