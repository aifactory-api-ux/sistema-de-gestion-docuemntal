using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using DocumentManagementSystem.Client.Models;
using Microsoft.AspNetCore.Components.Authorization;
using Blazored.LocalStorage;
using MudBlazor;
using System.Text.Json;
using Microsoft.AspNetCore.Components;

namespace DocumentManagementSystem.Client.Services;

/// <summary>
/// Service for handling authentication operations including login, MFA verification, and JWT token management.
/// </summary>
public class AuthService
{
    private readonly HttpClient _httpClient;
    private readonly ILocalStorageService _localStorage;
    private readonly AuthenticationStateProvider _authStateProvider;
    private readonly ISnackbar _snackbar;
    private readonly NavigationManager _navigation;
    
    private const string TokenKey = "authToken";
    private const string UserIdKey = "userId";
    private const string UsernameKey = "username";
    private const string TokenExpiryKey = "expiresAt";
    
    /// <summary>
    /// Initializes a new instance of the AuthService.
    /// </summary>
    /// <param name="httpClient">The HTTP client for API calls.</param>
    /// <param name="localStorage">The local storage service for JWT persistence.</param>
    /// <param name="authStateProvider">The authentication state provider.</param>
    /// <param name="snackbar">The snackbar for notifications.</param>
    /// <param name="navigation">The navigation manager.</param>
    public AuthService(
        HttpClient httpClient,
        ILocalStorageService localStorage,
        AuthenticationStateProvider authStateProvider,
        ISnackbar snackbar,
        NavigationManager navigation)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _localStorage = localStorage ?? throw new ArgumentNullException(nameof(localStorage));
        _authStateProvider = authStateProvider ?? throw new ArgumentNullException(nameof(authStateProvider));
        _snackbar = snackbar ?? throw new ArgumentNullException(nameof(snackbar));
        _navigation = navigation ?? throw new ArgumentNullException(nameof(navigation));
    }

    /// <summary>
    /// Authenticates a user with username and password.
    /// </summary>
    /// <param name="request">The login request containing username and password.</param>
    /// <returns>The login response indicating if MFA is required.</returns>
    public async Task<LoginResponse?> LoginAsync(LoginRequest request)
    {
        if (request == null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        if (string.IsNullOrWhiteSpace(request.Username))
        {
            _snackbar.Add("El nombre de usuario es requerido.", Severity.Error);
            return null;
        }

        if (string.IsNullOrWhiteSpace(request.Password))
        {
            _snackbar.Add("La contraseña es requerida.", Severity.Error);
            return null;
        }

        try
        {
            var response = await _httpClient.PostAsJsonAsync("api/auth/login", request);
            
            if (response.IsSuccessStatusCode)
            {
                var loginResult = await response.Content.ReadFromJsonAsync<LoginResponse>();
                
                if (loginResult != null)
                {
                    if (loginResult.RequiresMfa)
                    {
                        _snackbar.Add("Se requiere verificación de dos factores.", Severity.Info);
                    }
                    else
                    {
                        // Store user info for MFA step
                        await _localStorage.SetItemAsync(UserIdKey, loginResult.UserId);
                        await _localStorage.SetItemAsync(UsernameKey, loginResult.Username);
                        // Store token and expiry if present
                        if (!string.IsNullOrEmpty(loginResult.Token))
                        {
                            await _localStorage.SetItemAsync(TokenKey, loginResult.Token);
                        }
                        if (loginResult.ExpiresAt != null)
                        {
                            await _localStorage.SetItemAsync(TokenExpiryKey, loginResult.ExpiresAt);
                        }
                    }
                }
                
                return loginResult;
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                _snackbar.Add("Usuario o contraseña incorrectos.", Severity.Warning);
            }
            else if ((int)response.StatusCode == 423) // HttpStatusCode.Locked is not available in .NET Standard
            {
                _snackbar.Add("Cuenta bloqueada. Contacte al administrador.", Severity.Error);
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _snackbar.Add($"Error al iniciar sesión: {response.StatusCode}", Severity.Error);
            }
        }
        catch (HttpRequestException ex)
        {
            _snackbar.Add($"Error de conexión: {ex.Message}", Severity.Error);
        }
        catch (JsonException ex)
        {
            _snackbar.Add($"Error al procesar la respuesta: {ex.Message}", Severity.Error);
        }
        catch (Exception ex)
        {
            _snackbar.Add($"Error inesperado: {ex.Message}", Severity.Error);
        }

        return null;
    }

    /// <summary>
    /// Verifies the MFA code and completes authentication.
    /// </summary>
    /// <param name="mfaRequest">The MFA verification request.</param>
    /// <returns>The JWT response if successful, otherwise null.</returns>
    public async Task<JwtResponse?> VerifyMfaAsync(MfaVerifyRequest mfaRequest)
    {
        if (mfaRequest == null)
        {
            throw new ArgumentNullException(nameof(mfaRequest));
        }

        try
        {
            var response = await _httpClient.PostAsJsonAsync("api/auth/mfa/verify", mfaRequest);
            if (response.IsSuccessStatusCode)
            {
                var jwtResponse = await response.Content.ReadFromJsonAsync<JwtResponse>();
                if (jwtResponse != null)
                {
                    await _localStorage.SetItemAsync(TokenKey, jwtResponse.Token);
                    await _localStorage.SetItemAsync(UserIdKey, jwtResponse.UserId);
                    await _localStorage.SetItemAsync(UsernameKey, jwtResponse.Username);
                    await _localStorage.SetItemAsync(TokenExpiryKey, jwtResponse.ExpiresAt);
                }
                return jwtResponse;
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                _snackbar.Add("Código MFA incorrecto.", Severity.Warning);
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _snackbar.Add($"Error al verificar MFA: {response.StatusCode}", Severity.Error);
            }
        }
        catch (HttpRequestException ex)
        {
            _snackbar.Add($"Error de conexión: {ex.Message}", Severity.Error);
        }
        catch (JsonException ex)
        {
            _snackbar.Add($"Error al procesar la respuesta: {ex.Message}", Severity.Error);
        }
        catch (Exception ex)
        {
            _snackbar.Add($"Error inesperado: {ex.Message}", Severity.Error);
        }

        return null;
    }

    /// <summary>
    /// Logs out the current user and clears authentication data.
    /// </summary>
    public async Task LogoutAsync()
    {
        await _localStorage.RemoveItemAsync(TokenKey);
        await _localStorage.RemoveItemAsync(UserIdKey);
        await _localStorage.RemoveItemAsync(UsernameKey);
        await _localStorage.RemoveItemAsync(TokenExpiryKey);
        if (_authStateProvider is CustomAuthenticationStateProvider customProvider)
        {
            await customProvider.MarkUserAsLoggedOut();
        }
        _navigation.NavigateTo("/login", true);
    }
}
