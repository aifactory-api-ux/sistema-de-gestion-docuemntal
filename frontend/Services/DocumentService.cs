using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using DocumentManagementSystem.Models;
using Blazored.LocalStorage;

namespace DocumentManagementSystem.Services;

/// <summary>
/// Interface for document service operations.
/// </summary>
public interface IDocumentService
{
    /// <summary>
    /// Gets all documents for the current user (owner-only access).
    /// </summary>
    Task<List<DocumentListItem>> GetDocumentsAsync();

    /// <summary>
    /// Gets a specific document by its ID.
    /// </summary>
    /// <param name="documentId">The document ID.</param>
    Task<DocumentMetadata?> GetDocumentAsync(string documentId);

    /// <summary>
    /// Uploads a new document.
    /// </summary>
    /// <param name="request">The upload request with metadata and file.</param>
    Task<DocumentMetadata?> UploadDocumentAsync(DocumentUploadRequest request);

    /// <summary>
    /// Uploads a new version of an existing document.
    /// </summary>
    /// <param name="documentId">The document ID.</param>
    /// <param name="file">The new file version.</param>
    Task<DocumentVersionInfo?> UploadNewVersionAsync(string documentId, IBrowserFile file);

    /// <summary>
    /// Gets all versions of a document.
    /// </summary>
    /// <param name="documentId">The document ID.</param>
    Task<List<DocumentVersionInfo>> GetDocumentVersionsAsync(string documentId);

    /// <summary>
    /// Downloads a document file.
    /// </summary>
    /// <param name="documentId">The document ID.</param>
    Task<byte[]?> DownloadDocumentAsync(string documentId);

    /// <summary>
    /// Downloads a specific version of a document.
    /// </summary>
    /// <param name="documentId">The document ID.</param>
    /// <param name="version">The version number.</param>
    Task<byte[]?> DownloadVersionAsync(string documentId, int version);

    /// <summary>
    /// Deletes a document.
    /// </summary>
    /// <param name="documentId">The document ID.</param>
    Task<bool> DeleteDocumentAsync(string documentId);

    /// <summary>
    /// Updates document metadata.
    /// </summary>
    /// <param name="documentId">The document ID.</param>
    /// <param name="title">New title.</param>
    /// <param name="description">New description.</param>
    /// <param name="category">New category.</param>
    Task<bool> UpdateDocumentMetadataAsync(string documentId, string title, string description, string category);
}

/// <summary>
/// Service for document management operations.
/// Handles all document CRUD, versioning, and download operations.
/// </summary>
public class DocumentService : IDocumentService
{
    private readonly HttpClient _httpClient;
    private readonly ILocalStorageService _localStorage;
    private readonly NavigationManager _navigation;
    private const string TokenKey = "auth_token";
    private const string ApiBaseUrl = "api/documents";

    /// <summary>
    /// Initializes a new instance of the DocumentService.
    /// </summary>
    /// <param name="httpClient">The HTTP client for API calls.</param>
    /// <param name="localStorage">The local storage service for JWT token.</param>
    /// <param name="navigation">The navigation manager.</param>
    public DocumentService(HttpClient httpClient, ILocalStorageService localStorage, NavigationManager navigation)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _localStorage = localStorage ?? throw new ArgumentNullException(nameof(localStorage));
        _navigation = navigation ?? throw new ArgumentNullException(nameof(navigation));
    }

    /// <summary>
    /// Configures the HTTP client with authentication header.
    /// </summary>
    private async Task ConfigureAuthHeaderAsync()
    {
        var token = await _localStorage.GetItemAsync<string>(TokenKey);
        if (!string.IsNullOrEmpty(token))
        {
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
    }

    /// <inheritdoc/>
    public async Task<List<DocumentListItem>> GetDocumentsAsync()
    {
        try
        {
            await ConfigureAuthHeaderAsync();
            var response = await _httpClient.GetAsync(ApiBaseUrl);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<List<DocumentListItem>>();
                return result ?? new List<DocumentListItem>();
            }
            
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                await _localStorage.RemoveItemAsync(TokenKey);
                _navigation.NavigateTo("/login", forceLoad: true);
            }
            
            return new List<DocumentListItem>();
        }
        catch (Exception)
        {
            return new List<DocumentListItem>();
        }
    }

    // ... other methods ...
}
