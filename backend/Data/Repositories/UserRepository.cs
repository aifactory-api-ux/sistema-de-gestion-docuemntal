using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using DocumentManagementSystem.Data;

namespace DocumentManagementSystem.Data.Repositories;

/// <summary>
/// Repository interface for User entity operations.
/// </summary>
public interface IUserRepository
{
    /// <summary>
    /// Retrieves a user by their unique identifier.
    /// </summary>
    /// <param name="userId">The unique identifier of the user.</param>
    /// <returns>The user entity if found, otherwise null.</returns>
    Task<User?> GetByIdAsync(string userId);

    /// <summary>
    /// Retrieves a user by their username.
    /// </summary>
    /// <param name="username">The username to search for.</param>
    /// <returns>The user entity if found, otherwise null.</returns>
    Task<User?> GetByUsernameAsync(string username);

    /// <summary>
    /// Retrieves all users in the system.
    /// </summary>
    /// <returns>A list of all users.</returns>
    Task<List<User>> GetAllAsync();

    /// <summary>
    /// Adds a new user to the database.
    /// </summary>
    /// <param name="user">The user entity to add.</param>
    /// <returns>The added user entity.</returns>
    Task<User> AddAsync(User user);

    /// <summary>
    /// Updates an existing user in the database.
    /// </summary>
    /// <param name="user">The user entity to update.</param>
    /// <returns>The updated user entity.</returns>
    Task<User> UpdateAsync(User user);

    /// <summary>
    /// Deletes a user from the database.
    /// </summary>
    /// <param name="userId">The unique identifier of the user to delete.</param>
    /// <returns>True if the user was deleted, otherwise false.</returns>
    Task<bool> DeleteAsync(string userId);

    /// <summary>
    /// Checks if a username already exists in the database.
    /// </summary>
    /// <param name="username">The username to check.</param>
    /// <returns>True if the username exists, otherwise false.</returns>
    Task<bool> UsernameExistsAsync(string username);

    /// <summary>
    /// Updates the MFA secret for a user.
    /// </summary>
    /// <param name="userId">The unique identifier of the user.</param>
    /// <param name="mfaSecret">The MFA secret to store.</param>
    /// <returns>True if the update was successful, otherwise false.</returns>
    Task<bool> UpdateMfaSecretAsync(string userId, string mfaSecret);

    /// <summary>
    /// Updates the password hash for a user.
    /// </summary>
    /// <param name="userId">The unique identifier of the user.</param>
    /// <param name="newPasswordHash">The new password hash.</param>
    /// <param name="newSalt">The new salt for password hashing.</param>
    /// <returns>True if the update was successful, otherwise false.</returns>
    Task<bool> UpdatePasswordAsync(string userId, string newPasswordHash, string newSalt);
}

/// <summary>
/// Repository implementation for User entity operations using Entity Framework Core.
/// </summary>
public class UserRepository : IUserRepository
{
    private readonly DocumentDbContext _context;

    /// <summary>
    /// Initializes a new instance of the UserRepository class.
    /// </summary>
    /// <param name="context">The database context.</param>
    public UserRepository(DocumentDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    /// <inheritdoc/>
    public async Task<User?> GetByIdAsync(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("UserId cannot be null or empty.", nameof(userId));
        }

        return await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.UserId == userId);
    }

    /// <inheritdoc/>
    public async Task<User?> GetByUsernameAsync(string username)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            throw new ArgumentException("Username cannot be null or empty.", nameof(username));
        }

        return await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Username == username);
    }

    /// <inheritdoc/>
    public async Task<List<User>> GetAllAsync()
    {
        return await _context.Users
            .AsNoTracking()
            .ToListAsync();
    }

    /// <inheritdoc/>
    public async Task<User> AddAsync(User user)
    {
        if (user == null)
        {
            throw new ArgumentNullException(nameof(user));
        }

        if (string.IsNullOrWhiteSpace(user.UserId))
        {
            throw new ArgumentException("UserId cannot be null or empty.", nameof(user));
        }

        if (string.IsNullOrWhiteSpace(user.Username))
        {
            throw new ArgumentException("Username cannot be null or empty.", nameof(user));
        }

        await _context.Users.AddAsync(user);
        await _context.SaveChangesAsync();
        return user;
    }

    /// <inheritdoc/>
    public async Task<User> UpdateAsync(User user)
    {
        if (user == null)
        {
            throw new ArgumentNullException(nameof(user));
        }

        if (string.IsNullOrWhiteSpace(user.UserId))
        {
            throw new ArgumentException("UserId cannot be null or empty.", nameof(user));
        }

        var existingUser = await _context.Users
            .FirstOrDefaultAsync(u => u.UserId == user.UserId);

        if (existingUser == null)
        {
            throw new InvalidOperationException($"User with ID '{user.UserId}' not found.");
        }

        existingUser.Username = user.Username;
        existingUser.PasswordHash = user.PasswordHash;
        existingUser.Salt = user.Salt;
        existingUser.MfaSecret = user.MfaSecret;
        existingUser.MfaEnabled = user.MfaEnabled;
        existingUser.Email = user.Email;
        existingUser.FullName = user.FullName;
        existingUser.Role = user.Role;
        existingUser.IsActive = user.IsActive;
        existingUser.LastLoginAt = user.LastLoginAt;
        existingUser.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return existingUser;
    }

    /// <inheritdoc/>
    public async Task<bool> DeleteAsync(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("UserId cannot be null or empty.", nameof(userId));
        }

        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.UserId == userId);

        if (user == null)
        {
            return false;
        }

        _context.Users.Remove(user);
        await _context.SaveChangesAsync();
        return true;
    }

    /// <inheritdoc/>
    public async Task<bool> UsernameExistsAsync(string username)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            throw new ArgumentException("Username cannot be null or empty.", nameof(username));
        }

        return await _context.Users
            .AnyAsync(u => u.Username == username);
    }

    /// <inheritdoc/>
    public async Task<bool> UpdateMfaSecretAsync(string userId, string mfaSecret)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("UserId cannot be null or empty.", nameof(userId));
        }

        if (string.IsNullOrWhiteSpace(mfaSecret))
        {
            throw new ArgumentException("MfaSecret cannot be null or empty.", nameof(mfaSecret));
        }

        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.UserId == userId);

        if (user == null)
        {
            return false;
        }

        user.MfaSecret = mfaSecret;
        user.MfaEnabled = true;
        user.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return true;
    }

    /// <inheritdoc/>
    public async Task<bool> UpdatePasswordAsync(string userId, string newPasswordHash, string newSalt)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("UserId cannot be null or empty.", nameof(userId));
        }

        if (string.IsNullOrWhiteSpace(newPasswordHash))
        {
            throw new ArgumentException("NewPasswordHash cannot be null or empty.", nameof(newPasswordHash));
        }

        if (string.IsNullOrWhiteSpace(newSalt))
        {
            throw new ArgumentException("NewSalt cannot be null or empty.", nameof(newSalt));
        }

        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.UserId == userId);

        if (user == null)
        {
            return false;
        }

        user.PasswordHash = newPasswordHash;
        user.Salt = newSalt;
        user.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return true;
    }
}
