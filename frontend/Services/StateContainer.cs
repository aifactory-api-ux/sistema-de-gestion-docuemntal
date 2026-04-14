using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.Tasks;
using Blazored.LocalStorage;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Logging;
using DocumentManagementSystem.Client.Models;

namespace DocumentManagementSystem.Client.Services;

/// <summary>
/// State container for managing authentication state and JWT/session data.
/// Uses Blazored.LocalStorage for persistence and implements AuthenticationStateProvider.
/// </summary>
public class StateContainer : AuthenticationStateProvider, IDisposable
{
    private readonly ILocalStorageService _localStorage;
    private readonly ILogger<StateContainer> _logger;
    
    private const string TokenKey = "authToken";
    private const string UserIdKey = "userId";
    private const string UsernameKey = "username";
    private const string ExpiresAtKey = "expiresAt";
    private const string IsAuthenticatedKey = "isAuthenticated";
    
    private AuthenticationState _authenticationState;
    private bool _disposed;

    /// <summary>
    /// Event raised when authentication state changes.
    /// </summary>
    public event EventHandler<AuthenticationState>? AuthenticationStateChanged;

    /// <summary>
    /// Initializes a new instance of the StateContainer.
    /// </summary>
    /// <param name="localStorage">Local storage service for persisting session data.</param>
    /// <param name="logger">Logger for diagnostic messages.</param>
    public StateContainer(ILocalStorageService localStorage, ILogger<StateContainer> logger)
    {
        _localStorage = localStorage ?? throw new ArgumentNullException(nameof(localStorage));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        
        _authenticationState = new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
        
        _logger.LogInformation("StateContainer initialized successfully");
    }

    /// <inheritdoc/>
    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        try
        {
            // Check if we have a valid stored authentication state
            var isAuthenticated = await _localStorage.GetItemAsync<bool>(IsAuthenticatedKey);
            
            if (!isAuthenticated)
            {
                _logger.LogDebug("No authenticated session found in local storage");
                return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
            }
            
            // Retrieve stored token and validate expiration
            var token = await _localStorage.GetItemAsync<string>(TokenKey);
            var expiresAt = await _localStorage.GetItemAsync<DateTime>(ExpiresAtKey);
            
            if (string.IsNullOrWhiteSpace(token))
            {
                _logger.LogDebug("No token found in local storage");
                return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
            }
            
            // Check if token has expired
            if (DateTime.UtcNow >= expiresAt)
            {
                _logger.LogWarning("Token has expired. Clearing session.");
                await ClearSessionAsync();
                return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
            }
            
            // Reconstruct the authentication state with claims
            var userId = await _localStorage.GetItemAsync<string>(UserIdKey);
            var username = await _localStorage.GetItemAsync<string>(UsernameKey);
            
            var claims = new List<Claim>();
            
            if (!string.IsNullOrWhiteSpace(userId))
            {
                claims.Add(new Claim(ClaimTypes.NameIdentifier, userId));
            }
            
            if (!string.IsNullOrWhiteSpace(username))
            {
                claims.Add(new Claim(ClaimTypes.Name, username));
            }
            
            // Add token as a claim for API requests
            claims.Add(new Claim("token", token));
            
            var identity = new ClaimsIdentity(claims, "jwt");
            var principal = new ClaimsPrincipal(identity);
            
            _logger.LogInformation("Authentication state restored for user: {Username}", username);
            
            return new AuthenticationState(principal);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving authentication state from local storage");
            return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
        }
    }

    /// <summary>
    /// Saves authentication data to local storage and updates authentication state.
    /// </summary>
    /// <param name="jwtResponse">JWT response containing token and user information.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    public async Task SaveSessionAsync(JwtResponse jwtResponse)
    {
        if (jwtResponse == null)
            throw new ArgumentNullException(nameof(jwtResponse));
        await _localStorage.SetItemAsync(TokenKey, jwtResponse.Token);
        await _localStorage.SetItemAsync(UserIdKey, jwtResponse.UserId);
        await _localStorage.SetItemAsync(UsernameKey, jwtResponse.Username);
        await _localStorage.SetItemAsync(ExpiresAtKey, jwtResponse.ExpiresAt);
        await _localStorage.SetItemAsync(IsAuthenticatedKey, true);
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    /// <summary>
    /// Clears authentication/session data from local storage and updates authentication state.
    /// </summary>
    public async Task ClearSessionAsync()
    {
        await _localStorage.RemoveItemAsync(TokenKey);
        await _localStorage.RemoveItemAsync(UserIdKey);
        await _localStorage.RemoveItemAsync(UsernameKey);
        await _localStorage.RemoveItemAsync(ExpiresAtKey);
        await _localStorage.SetItemAsync(IsAuthenticatedKey, false);
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    /// <summary>
    /// Notifies listeners that the authentication state has changed.
    /// </summary>
    /// <param name="stateTask">The new authentication state task.</param>
    private void NotifyAuthenticationStateChanged(Task<AuthenticationState> stateTask)
    {
        base.NotifyAuthenticationStateChanged(stateTask);
        AuthenticationStateChanged?.Invoke(this, stateTask.Result);
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
        }
    }
}
