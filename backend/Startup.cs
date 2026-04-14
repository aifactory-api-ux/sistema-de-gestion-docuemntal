using System;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.Metrics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Newtonsoft.Json;
using DocumentManagementSystem.Data;
using DocumentManagementSystem.Data.Repositories;
using DocumentManagementSystem.Services;
using DocumentManagementSystem.Utils;

namespace DocumentManagementSystem;

/// <summary>
/// Configuration settings for JWT authentication.
/// </summary>
public class JwtSettings
{
    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int ExpiryMinutes { get; set; } = 60;
    public int RefreshTokenExpiryDays { get; set; } = 7;
}

/// <summary>
/// Azure Blob Storage configuration settings.
/// </summary>
public class AzureBlobStorageSettings
{
    public string ConnectionString { get; set; } = string.Empty;
    public string ContainerName { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
}

/// <summary>
/// Redis configuration settings.
/// </summary>
public class RedisSettings
{
    public string ConnectionString { get; set; } = string.Empty;
    public string InstanceName { get; set; } = string.Empty;
}

/// <summary>
/// Encryption configuration settings.
/// </summary>
public class EncryptionSettings
{
    public string KeyId { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
}

/// <summary>
/// MFA configuration settings.
/// </summary>
public class MfaSettings
{
    public string Issuer { get; set; } = string.Empty;
    public int CodeValiditySeconds { get; set; } = 30;
}

/// <summary>
/// CORS configuration settings.
/// </summary>
public class CorsSettings
{
    public string AllowedOrigins { get; set; } = string.Empty;
}

/// <summary>
/// Application configuration settings.
/// </summary>
public class ApplicationSettings
{
    public string Name { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public int MaxUploadSizeMb { get; set; } = 100;
    public string AllowedFileExtensions { get; set; } = string.Empty;
}

/// <summary>
/// Health check configuration settings.
/// </summary>
public class HealthCheckSettings
{
    public bool Enabled { get; set; } = true;
    public bool DetailedErrors { get; set; } = true;
}

/// <summary>
/// Startup configuration class for the application.
/// Configures all services, middleware, and dependency injection.
/// </summary>
public class Startup
{
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<Startup> _logger;

    /// <summary>
    /// Initializes a new instance of the Startup class.
    /// </summary>
    /// <param name="configuration">Application configuration.</param>
    /// <param name="environment">Hosting environment.</param>
    /// <param name="logger">Logger instance.</param>
    public Startup(IConfiguration configuration, IWebHostEnvironment environment, ILogger<Startup> logger)
    {
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _environment = environment ?? throw new ArgumentNullException(nameof(environment));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Configures all application services via dependency injection.
    /// </summary>
    /// <param name="services">The service collection to configure.</param>
    public void ConfigureServices(IServiceCollection services)
    {
        // Validate required environment variables
        ValidateEnvironmentVariables();

        // Configure options from configuration
        ConfigureOptions(services);

        // Configure database context with Oracle
        ConfigureDatabase(services);

        // Configure repositories
        ConfigureRepositories(services);

        // Configure services
        ConfigureApplicationServices(services);

        // Configure authentication
        ConfigureAuthentication(services);

        // Configure health checks
        ConfigureHealthChecks(services);

        // Configure CORS
        ConfigureCors(services);

        // Configure MVC and API controllers
        services.AddControllers()
            .AddNewtonsoftJson(options =>
            {
                options.SerializerSettings.ReferenceLoopHandling = ReferenceLoopHandling.Ignore;
                options.SerializerSettings.DateFormatHandling = DateFormatHandling.IsoDateFormat;
                options.SerializerSettings.Formatting = Formatting.Indented;
            });

        // Configure Swagger/OpenAPI
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
            {
                Title = "Document Management System API",
                Version = "v1",
                Description = "API for managing documents with authentication, versioning, and Azure Blob Storage integration."
            });

            // Configure JWT authentication in Swagger
            c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Description = "JWT Authorization header using the Bearer scheme. Enter 'Bearer' [space] and then your token.",
                Name = "Authorization",
                In = Microsoft.OpenApi.Models.ParameterLocation.Header,
                Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
                Scheme = "Bearer"
            });

            c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
            {
                {
                    new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                    {
                        Reference = new Microsoft.OpenApi.Models.OpenApiReference
                        {
                            Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                    },
                    Array.Empty<string>()
                }
            });
        });

        // Configure request size limits for file uploads
        services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
        {
            var maxUploadSizeMb = _configuration.GetValue<int>("Application:MaxUploadSizeMb", 100);
            options.MultipartBodyLengthLimit = maxUploadSizeMb * 1024 * 1024;
        });

        _logger.LogInformation("Application services configured successfully");
    }

    /// <summary>
    /// Validates required environment variables at startup.
    /// </summary>
    private void ValidateEnvironmentVariables()
    {
        var requiredVars = new[]
        {
            "ConnectionStrings__OracleConnection",
            "Jwt__Key",
            "Jwt__Issuer",
            "Jwt__Audience",
            "AzureBlobStorage__ConnectionString",
            "AzureBlobStorage__ContainerName",
            "AzureBlobStorage__AccountName",
            "Redis__ConnectionString",
            "Encryption__Key"
        };

        var missingVars = new System.Collections.Generic.List<string>();

        foreach (var varName in requiredVars)
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(varName)))
            {
                missingVars.Add(varName);
            }
        }

        if (missingVars.Count > 0)
        {
            var errorMessage = $"Missing required environment variables: {string.Join(", ", missingVars)}";
            _logger.LogError(errorMessage);
            throw new InvalidOperationException(errorMessage);
        }
    }

    // ... rest of Startup class ...
}
