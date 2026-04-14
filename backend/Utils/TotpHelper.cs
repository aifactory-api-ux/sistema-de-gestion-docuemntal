using System;
using System.Collections.Generic;
using System.Linq;
using OtpNet;

namespace DocumentManagementSystem.Utils
{
    /// <summary>
    /// Helper class for TOTP (Time-based One-Time Password) operations.
    /// Used for multi-factor authentication (MFA).
    /// </summary>
    public static class TotpHelper
    {
        /// <summary>
        /// Default time step in seconds for TOTP (30 seconds as per RFC 6238).
        /// </summary>
        public const int DefaultTimeStep = 30;

        /// <summary>
        /// Default OTP code length (6 digits).
        /// </summary>
        public const int DefaultCodeLength = 6;

        /// <summary>
        /// Generates a new TOTP secret key.
        /// </summary>
        /// <param name="secretSize">Size of the secret in bytes. Default is 20 bytes (160 bits).</param>
        /// <returns>Base32 encoded string of the secret.</returns>
        public static string GenerateSecret(int secretSize = 20)
        {
            if (secretSize < 16)
            {
                throw new ArgumentException("Secret size must be at least 16 bytes for adequate security.", nameof(secretSize));
            }

            var secret = new byte[secretSize];
            using var rng = System.Security.Cryptography.RandomNumberGenerator.Create();
            rng.GetBytes(secret);
            return Base32Encoding.ToString(secret);
        }

        /// <summary>
        /// Generates a TOTP code for the given secret.
        /// </summary>
        /// <param name="secret">Base32 encoded secret string.</param>
        /// <param name="timeStep">Time step in seconds. Default is 30.</param>
        /// <param name="codeLength">Length of the OTP code. Default is 6.</param>
        /// <param name="timestamp">Optional timestamp in UTC. If null, uses current UTC time.</param>
        /// <returns>Generated OTP code as a string.</returns>
        public static string GenerateCode(
            string secret,
            int timeStep = DefaultTimeStep,
            int codeLength = DefaultCodeLength,
            DateTime? timestamp = null)
        {
            if (string.IsNullOrWhiteSpace(secret))
            {
                throw new ArgumentException("Secret cannot be null or empty.", nameof(secret));
            }

            try
            {
                var secretBytes = Base32Encoding.ToBytes(secret.Trim().ToUpperInvariant());
                var totp = new Totp(secretBytes, timeStep, OtpHashMode.Sha1, codeLength);
                return totp.ComputeTotp(timestamp ?? DateTime.UtcNow);
            }
            catch (Exception ex)
            {
                throw new ArgumentException("Invalid secret format. Must be valid Base32 encoded string.", nameof(secret), ex);
            }
        }

        /// <summary>
        /// Validates a TOTP code against the given secret.
        /// </summary>
        /// <param name="secret">Base32 encoded secret string.</param>
        /// <param name="code">The OTP code to validate.</param>
        /// <param name="timeStep">Time step in seconds. Default is 30.</param>
        /// <param name="codeLength">Length of the OTP code. Default is 6.</param>
        /// <param name="window">Number of time steps before and after current time to check. Default is 1.</param>
        /// <returns>True if the code is valid, false otherwise.</returns>
        public static bool ValidateCode(
            string secret,
            string code,
            int timeStep = DefaultTimeStep,
            int codeLength = DefaultCodeLength,
            int window = 1)
        {
            if (string.IsNullOrWhiteSpace(secret))
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(code))
            {
                return false;
            }

            try
            {
                var secretBytes = Base32Encoding.ToBytes(secret.Trim().ToUpperInvariant());
                var totp = new Totp(secretBytes, timeStep, OtpHashMode.Sha1, codeLength);
                return totp.VerifyTotp(code, out _);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Validates a TOTP code with specific timestamp (for testing/debugging).
        /// </summary>
        /// <param name="secret">Base32 encoded secret string.</param>
        /// <param name="code">The OTP code to validate.</param>
        /// <param name="timestamp">The timestamp to validate against (UTC).</param>
        /// <param name="timeStep">Time step in seconds. Default is 30.</param>
        /// <param name="codeLength">Length of the OTP code. Default is 6.</param>
        /// <returns>True if the code is valid for the given timestamp, false otherwise.</returns>
        public static bool ValidateCodeWithTimestamp(
            string secret,
            string code,
            DateTime timestamp,
            int timeStep = DefaultTimeStep,
            int codeLength = DefaultCodeLength)
        {
            if (string.IsNullOrWhiteSpace(secret) || string.IsNullOrWhiteSpace(code))
            {
                return false;
            }

            try
            {
                var secretBytes = Base32Encoding.ToBytes(secret.Trim().ToUpperInvariant());
                var totp = new Totp(secretBytes, timeStep, OtpHashMode.Sha1, codeLength);
                return totp.VerifyTotp(timestamp, out _);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Gets the remaining seconds until the current TOTP code expires.
        /// </summary>
        /// <param name="timeStep">Time step in seconds. Default is 30.</param>
        /// <returns>Seconds remaining until the next code.</returns>
        public static int GetRemainingSeconds(int timeStep = DefaultTimeStep)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            return timeStep - (int)(now % timeStep);
        }

        /// <summary>
        /// Gets the current time step for TOTP generation.
        /// </summary>
        /// <param name="timeStep">Time step in seconds. Default is 30.</param>
        /// <returns>Current time step value.</returns>
        public static long GetCurrentTimeStep(int timeStep = DefaultTimeStep)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            return now / timeStep;
        }

        /// <summary>
        /// Generates a list of potential TOTP codes around the current time.
        /// Useful for validation with time drift tolerance.
        /// </summary>
        /// <param name="secret">Base32 encoded secret string.</param>
        /// <param name="window">Number of time steps before and after current time.</param>
        /// <param name="timeStep">Time step in seconds. Default is 30.</param>
        /// <param name="codeLength">Length of the OTP code. Default is 6.</param>
        /// <returns>List of potential valid codes.</returns>
        public static List<string> GetPotentialCodes(
            string secret,
            int window = 1,
            int timeStep = DefaultTimeStep,
            int codeLength = DefaultCodeLength)
        {
            var codes = new List<string>();
            var currentStep = GetCurrentTimeStep(timeStep);

            for (int i = -window; i <= window; i++)
            {
                var timestamp = DateTimeOffset.FromUnixTimeSeconds((currentStep + i) * timeStep).UtcDateTime;
                codes.Add(GenerateCode(secret, timeStep, codeLength, timestamp));
            }

            return codes.Distinct().ToList();
        }
    }
}
