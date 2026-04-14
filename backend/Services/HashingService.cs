using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;

namespace DocumentManagementSystem.Services
{
    /// <summary>
    /// Service for computing SHA-256 hashes for file integrity verification.
    /// </summary>
    public interface IHashingService
    {
        /// <summary>
        /// Computes SHA-256 hash from a stream.
        /// </summary>
        /// <param name="stream">The stream to hash.</param>
        /// <returns>Hexadecimal string representation of the hash.</returns>
        string ComputeSha256Hash(Stream stream);

        /// <summary>
        /// Computes SHA-256 hash from a byte array.
        /// </summary>
        /// <param name="data">The byte array to hash.</param>
        /// <returns>Hexadecimal string representation of the hash.</returns>
        string ComputeSha256Hash(byte[] data);

        /// <summary>
        /// Computes SHA-256 hash from a text string.
        /// </summary>
        /// <param name="text">The text to hash.</param>
        /// <returns>Hexadecimal string representation of the hash.</returns>
        string ComputeSha256Hash(string text);

        /// <summary>
        /// Verifies that a stream matches the expected hash.
        /// </summary>
        /// <param name="stream">The stream to verify.</param>
        /// <param name="expectedHash">The expected SHA-256 hash in hexadecimal format.</param>
        /// <returns>True if the hashes match, otherwise false.</returns>
        bool VerifyHash(Stream stream, string expectedHash);

        /// <summary>
        /// Computes SHA-256 hash from a stream asynchronously with progress reporting.
        /// </summary>
        /// <param name="stream">The stream to hash.</param>
        /// <param name="bufferSize">The buffer size for reading.</param>
        /// <param name="progressCallback">Optional progress callback (bytes processed).</param>
        /// <returns>Hexadecimal string representation of the hash.</returns>
        Task<string> ComputeSha256HashAsync(Stream stream, int bufferSize = 81920, IProgress<long>? progressCallback = null);
    }

    /// <summary>
    /// Implementation of SHA-256 hashing service for file integrity verification.
    /// </summary>
    public class HashingService : IHashingService
    {
        private const int DefaultBufferSize = 81920; // 80KB buffer

        /// <summary>
        /// Computes SHA-256 hash from a stream.
        /// </summary>
        /// <param name="stream">The stream to hash.</param>
        /// <returns>Hexadecimal string representation of the hash.</returns>
        public string ComputeSha256Hash(Stream stream)
        {
            if (stream == null)
                throw new ArgumentNullException(nameof(stream));

            if (!stream.CanRead)
                throw new ArgumentException("Stream is not readable.", nameof(stream));

            // Reset stream position if it supports seeking
            if (stream.CanSeek)
                stream.Position = 0;

            using var sha256 = SHA256.Create();
            var hashBytes = sha256.ComputeHash(stream);
            
            // Reset stream position after reading for caller convenience
            if (stream.CanSeek)
                stream.Position = 0;

            return ConvertToHexString(hashBytes);
        }

        /// <summary>
        /// Computes SHA-256 hash from a byte array.
        /// </summary>
        /// <param name="data">The byte array to hash.</param>
        /// <returns>Hexadecimal string representation of the hash.</returns>
        public string ComputeSha256Hash(byte[] data)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            if (data.Length == 0)
                throw new ArgumentException("Data array cannot be empty.", nameof(data));

            using var sha256 = SHA256.Create();
            var hashBytes = sha256.ComputeHash(data);
            return ConvertToHexString(hashBytes);
        }

        /// <summary>
        /// Computes SHA-256 hash from a text string.
        /// </summary>
        /// <param name="text">The text to hash.</param>
        /// <returns>Hexadecimal string representation of the hash.</returns>
        public string ComputeSha256Hash(string text)
        {
            if (string.IsNullOrEmpty(text))
                throw new ArgumentException("Text cannot be null or empty.", nameof(text));

            var data = System.Text.Encoding.UTF8.GetBytes(text);
            using var sha256 = SHA256.Create();
            var hashBytes = sha256.ComputeHash(data);
            return ConvertToHexString(hashBytes);
        }

        /// <summary>
        /// Verifies that a stream matches the expected hash.
        /// </summary>
        /// <param name="stream">The stream to verify.</param>
        /// <param name="expectedHash">The expected SHA-256 hash in hexadecimal format.</param>
        /// <returns>True if the hashes match, otherwise false.</returns>
        public bool VerifyHash(Stream stream, string expectedHash)
        {
            if (stream == null)
                throw new ArgumentNullException(nameof(stream));

            if (string.IsNullOrWhiteSpace(expectedHash))
                throw new ArgumentException("Expected hash cannot be null or empty.", nameof(expectedHash));


            // Normalize the expected hash (remove hyphens and convert to lowercase)
            var normalizedExpected = NormalizeHash(expectedHash);
            var computedHash = ComputeSha256Hash(stream);
            
            return string.Equals(computedHash, normalizedExpected, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Computes SHA-256 hash from a stream asynchronously with progress reporting.
        /// </summary>
        /// <param name="stream">The stream to hash.</param>
        /// <param name="bufferSize">The buffer size for reading.</param>
        /// <param name="progressCallback">Optional progress callback (bytes processed).</param>
        /// <returns>Hexadecimal string representation of the hash.</returns>
        public async Task<string> ComputeSha256HashAsync(Stream stream, int bufferSize = DefaultBufferSize, IProgress<long>? progressCallback = null)
        {
            if (stream == null)
                throw new ArgumentNullException(nameof(stream));

            if (!stream.CanRead)
                throw new ArgumentException("Stream is not readable.", nameof(stream));

            if (bufferSize <= 0)
                throw new ArgumentException("Buffer size must be greater than zero.", nameof(bufferSize));

            // Reset stream position if it supports seeking
            if (stream.CanSeek)
                stream.Position = 0;

            using var sha256 = SHA256.Create();
            var buffer = new byte[bufferSize];
            var totalBytesRead = 0;
            int bytesRead;
            
            while ((bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length)) > 0)
            {
                // Hash only the bytes that were actually read
                var dataToHash = bytesRead == buffer.Length 
                    ? buffer 
                    : buffer.AsSpan(0, bytesRead);
                
                if (dataToHash is byte[] byteArray)
                {
                    sha256.TransformBlock(byteArray, 0, bytesRead, null, 0);
                }
                else
                {
                    var tempArray = dataToHash.ToArray();
                    sha256.TransformBlock(tempArray, 0, tempArray.Length, null, 0);
                }
                
                totalBytesRead += bytesRead;
                progressCallback?.Report(totalBytesRead);
            }

            // Finalize the hash computation
            sha256.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
            
            // Reset stream position after reading for caller convenience
            if (stream.CanSeek)
                stream.Position = 0;

            return ConvertToHexString(sha256.Hash!);
        }

        /// <summary>
        /// Converts a byte array to a hexadecimal string representation.
        /// </summary>
        private static string ConvertToHexString(byte[] hashBytes)
        {
            if (hashBytes == null || hashBytes.Length == 0)
                throw new ArgumentException("Hash bytes cannot be null or empty.", nameof(hashBytes));

            return BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();
        }

        /// <summary>
        /// Normalizes a hash string by removing hyphens and converting to lowercase.
        /// </summary>
        private static string NormalizeHash(string hash)
        {
            if (string.IsNullOrWhiteSpace(hash))
                return string.Empty;

            return hash.Replace("-", "").Replace(" ", "").ToLowerInvariant();
        }
    }
}
