using System;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
using Blazored.LocalStorage;
using DocumentManagementSystem.Client;
using DocumentManagementSystem.Client.Services;
using DocumentManagementSystem.Client.Shared;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Microsoft.AspNetCore.Components;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

// Configure root components
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Configure services
ConfigureServices(builder.Services, builder.Configuration);

// Build and run the application
var host = builder.Build();

// Initialize application services
await InitializeApplicationAsync(host);

await host.RunAsync();


static void ConfigureServices(IServiceCollection services, IConfiguration configuration)
{
    // Add MudBlazor services for UI components
    services.AddMudServices();
    
    // Add Blazored LocalStorage for JWT/session persistence
    services.AddBlazoredLocalStorage();
    
    // Configure HttpClient for API communication
    ConfigureHttpClient(services, configuration);
    
    // Add application services
    services.AddSingleton<AuthService>();
    services.AddSingleton<StateContainer>();
    // Add other services as needed
    // services.AddSingleton<DocumentService>();
    
    // Add Cascading Authentication State
    // You may want to use StateContainer as the AuthenticationStateProvider
    services.AddScoped<AuthenticationStateProvider, StateContainer>();
    
    // Configure options
    services.AddOptions();
    
    // Add navigation manager for routing
    // NavigationManager is registered by default in Blazor
    
    // Add JSInterop for browser integrations
    // IJSRuntime is registered by default in Blazor
    
    Console.WriteLine("[" + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss.fff") + "] Services configured successfully");
}

static void ConfigureHttpClient(IServiceCollection services, IConfiguration configuration)
{
    // Get API base URL from configuration
    var apiBaseUrl = configuration["Api:BaseUrl"] ?? configuration["ApiBaseUrl"] ?? "http://localhost:5000";
    
    // Validate API URL
    if (string.IsNullOrWhiteSpace(apiBaseUrl))
    {
        throw new InvalidOperationException("API base URL is not configured. Please set ApiBaseUrl in appsettings.json or appsettings.Development.json.");
    }
    
    // Ensure API URL has proper scheme
    if (!Uri.TryCreate(apiBaseUrl, UriKind.Absolute, out var apiUri))
    {
        throw new InvalidOperationException($"Invalid API base URL: {apiBaseUrl}. Must be a valid absolute URI.");
    }
    
    // Configure base address for HttpClient
    services.AddScoped(sp =>
    {
        var handler = new HttpClientHandler();
        
        // Configure CORS if needed (for development)
        // Note: In production, use proper CORS configuration on the backend
        
        var client = new HttpClient(handler)
        {
            BaseAddress = apiUri
        };
        
        // Set default request headers
        client.DefaultRequestHeaders.Add("Accept", "application/json");
        client.DefaultRequestHeaders.Add("Accept-Encoding", "gzip, deflate, br");
        client.DefaultRequestHeaders.Add("Accept-Language", "en-US,en;q=0.9");
        
        // Add user agent header
        client.DefaultRequestHeaders.Add("User-Agent", "DocumentManagementSystem-Blazor/1.0.0");
        
        Console.WriteLine($"[" + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss.fff") + "] HTTP Client configured with base address: {apiBaseUrl}");
        
        return client;
    });
}

static async Task InitializeApplicationAsync(WebAssemblyHost host)
{
    var logger = host.Services.GetRequiredService<ILoggerFactory>()?.CreateLogger("Program");
    
    logger?.LogInformation("Initializing Document Management System Frontend...");
    
    try
    {
        // Initialize local storage service
        var localStorage = host.Services.GetRequiredService<ILocalStorageService>();
        
        // Check for existing JWT token
        var existingToken = await localStorage.GetItemAsync<string>("authToken");
        if (!string.IsNullOrEmpty(existingToken))
        {
            logger?.LogInformation("Existing authentication token found in local storage");
            
            // Validate token expiration
            var tokenExpiry = await localStorage.GetItemAsync<DateTime>("expiresAt");
            if (tokenExpiry > DateTime.UtcNow)
            {
                logger?.LogInformation("Token is valid until {ExpiryTime}", tokenExpiry);
            }
            else
            {
                logger?.LogWarning("Token has expired. Clearing authentication state.");
                await localStorage.RemoveItemAsync("authToken");
                await localStorage.RemoveItemAsync("expiresAt");
                await localStorage.RemoveItemAsync("userId");
                await localStorage.RemoveItemAsync("username");
            }
        }
    }
    catch (Exception ex)
    {
        logger?.LogError(ex, "Error initializing application state");
    }
}
