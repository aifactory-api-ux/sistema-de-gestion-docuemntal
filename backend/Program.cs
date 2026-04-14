using System;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.Metrics;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Newtonsoft.Json;
using DocumentManagementSystem.Data;
using DocumentManagementSystem.Data.Repositories;
using DocumentManagementSystem.Services;
using DocumentManagementSystem.Utils;

namespace DocumentManagementSystem;

/// <summary>
/// Main entry point for the Document Management System application.
/// Configures all services, middleware, and pipeline components.
/// </summary>
public class Program
{
    private static IConfiguration? _configuration;
    private static ILogger<Program>? _logger;

    /// <summary>
    /// Application entry point. Validates environment variables and starts the web host.
    /// </summary>
    /// <param name="args">Command line arguments.</param>
    public static async Task Main(string[] args)
    {
        // Build configuration from appsettings.json and environment variables
        var builder = WebApplication.CreateBuilder(args);
        _configuration = builder.Configuration;

        // Validate critical environment variables at startup
        ValidateEnvironmentVariables();

        // Configure logging
        builder.Logging.ClearProviders();
        builder.Logging.AddConsole();
        builder.Logging.AddDebug();

        // Configure JSON serialization
        builder.Services.AddControllers()
            .AddNewtonsoftJson(options =>
            {
                options.SerializerSettings.ReferenceLoopHandling = ReferenceLoopHandling.Ignore;
                options.SerializerSettings.NullValueHandling = NullValueHandling.Ignore;
                options.SerializerSettings.DateTimeZoneHandling = DateTimeZoneHandling.Utc;
            });

        // Configure API behavior
        builder.Services.Configure<ApiBehaviorOptions>(options =>
        {
            options.InvalidModelStateResponseFactory = context =>
            {
                var errors = context.ModelState
                    .Where(e => e.Value?.Errors.Count > 0)
                    .ToDictionary(
                        kvp => kvp.Key,
                        kvp => kvp.Value!.Errors.Select(e => e.ErrorMessage).ToArray()
                    );

                var result = new
                {
                    success = false,
                    message = "Validation failed",
                    errors = errors
                };

                return new BadRequestObjectResult(result);
            };
        });

        // Configure database context with Oracle
        var oracleConnectionString = Environment.GetEnvironmentVariable("ConnectionStrings__OracleConnection")
            ?? throw new InvalidOperationException("ConnectionStrings__OracleConnection environment variable is required.");

        builder.Services.AddDbContext<DocumentDbContext>(options =>
        {
            options.UseOracle(oracleConnectionString, oracleOptions =>
            {
                oracleOptions.CommandTimeout(30);
                oracleOptions.EnableRetryOnFailure(3);
            });
            
            // Enable detailed errors in development
            if (builder.Environment.IsDevelopment())
            {
                options.EnableSensitiveDataLogging();
                options.EnableDetailedErrors();
            }
        });

        // Configure JWT Authentication
        ConfigureJwtAuthentication(builder.Services);

        // Configure CORS
        ConfigureCors(builder.Services);

        // Register repositories
        RegisterRepositories(builder.Services);

        // Register application services
        RegisterApplicationServices(builder.Services);

        // Configure health checks
        builder.Services.AddHealthChecks()
            .AddDbContextCheck<DocumentDbContext>("oracle_db");

        // Configure Swagger/OpenAPI
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc("v1", new()
            {
                Title = "Document Management System API",
                Version = "v1",
                Description = "API for managing documents with authentication and versioning support."
            });

            // Add JWT authentication to Swagger
            c.AddSecurityDefinition("Bearer", new()
            {
                Description = "JWT Authorization header using the Bearer scheme. Enter 'Bearer' [space] and then your token.",
                Name = "Authorization",
                In = Microsoft.OpenApi.Models.ParameterLocation.Header,
                Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
                Scheme = "Bearer"
            });

            c.AddSecurityRequirement(new()
            {
                {
                    new()
                    {
                        Reference = new()
                        {
                            Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                    },
                    Array.Empty<string>()
                }
            });
        });

        // Build the application
        var app = builder.Build();

        // Get logger for startup messages
        _logger = app.Services.GetRequiredService<ILogger<Program>>();

        // Configure the HTTP request pipeline
        await ConfigurePipeline(app);

        // Log startup information
        _logger.LogInformation(
            "Document Management System started. Environment: {Environment}",
            app.Environment.EnvironmentName);

        // Run the application
        await app.RunAsync();
    }

    /// <summary>
    /// Validates all required environment variables at startup.
    /// Throws InvalidOperationException if any required variable is missing.
    /// </summary>
    private static void ValidateEnvironmentVariables()
    {
        var requiredVariables = new[]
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

        var missingVariables = new List<string>();

        foreach (var variable in requiredVariables)
        {
            var value = Environment.GetEnvironmentVariable(variable);
            if (string.IsNullOrWhiteSpace(value))
            {
                missingVariables.Add(variable);
            }
        }

        if (missingVariables.Count > 0)
        {
            var errorMessage = $"Missing required environment variables: {string.Join(", ", missingVariables)}";
            Console.Error.WriteLine($"ERROR: {errorMessage}");
            throw new InvalidOperationException(errorMessage);
        }

        // Validate JWT key length (minimum 256 bits)
        var jwtKey = Environment.GetEnvironmentVariable("Jwt__Key");
        if (jwtKey != null && jwtKey.Length < 32)
        {
            throw new InvalidOperationException("Jwt__Key must be at least 32 characters (256 bits) for HS256.");
        }

        // Validate encryption key format (Base64)
        var encryptionKey = Environment.GetEnvironmentVariable("Encryption__Key");
        if (encryptionKey != null)
        {
            try
            {
                var keyBytes = Convert.FromBase64String(encryptionKey);
                if (keyBytes.Length != 32)
                {
                    throw new InvalidOperationException("Encryption__Key must be 32 bytes (256 bits) Base64-encoded.");
                }
            }
            catch (FormatException)
            {
                throw new InvalidOperationException("Encryption__Key must be a valid Base64 string.");
            }
        }
    }

    private static void ConfigureJwtAuthentication(IServiceCollection services)
    {
        var jwtKey = Environment.GetEnvironmentVariable("Jwt__Key");
        var jwtIssuer = Environment.GetEnvironmentVariable("Jwt__Issuer");
        var jwtAudience = Environment.GetEnvironmentVariable("Jwt__Audience");
        var expiryMinutesStr = Environment.GetEnvironmentVariable("Jwt__ExpiryMinutes");
        int expiryMinutes = 60;
        if (!string.IsNullOrWhiteSpace(expiryMinutesStr) && int.TryParse(expiryMinutesStr, out var parsedExpiry))
        {
            expiryMinutes = parsedExpiry;
        }

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = "Bearer";
            options.DefaultChallengeScheme = "Bearer";
        })
        .AddJwtBearer("Bearer", options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = jwtIssuer,
                ValidAudience = jwtAudience,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey ?? string.Empty)),
                ClockSkew = TimeSpan.FromMinutes(2)
            };
        });
    }

    private static void ConfigureCors(IServiceCollection services)
    {
        var allowedOrigins = Environment.GetEnvironmentVariable("Cors__AllowedOrigins") ?? "*";
        services.AddCors(options =>
        {
            options.AddPolicy("DefaultCorsPolicy", builder =>
            {
                if (allowedOrigins == "*")
                {
                    builder.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
                }
                else
                {
                    builder.WithOrigins(allowedOrigins.Split(",", StringSplitOptions.RemoveEmptyEntries))
                        .AllowAnyHeader()
                        .AllowAnyMethod();
                }
            });
        });
    }

    private static void RegisterRepositories(IServiceCollection services)
    {
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IDocumentRepository, DocumentRepository>();
    }

    private static void RegisterApplicationServices(IServiceCollection services)
    {
        services.AddScoped<IIdentityService, IdentityService>();
        services.AddScoped<IDocumentService, DocumentService>();
        services.AddScoped<IEncryptionService, EncryptionService>();
        services.AddScoped<IHashingService, HashingService>();
        services.AddScoped<IBlobStorageService, BlobStorageService>();
    }

    private static async Task ConfigurePipeline(WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
            app.UseSwagger();
            app.UseSwaggerUI();
        }
        else
        {
            app.UseExceptionHandler("/error");
        }

        app.UseHttpsRedirection();
        app.UseRouting();
        app.UseCors("DefaultCorsPolicy");
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        app.MapHealthChecks("/health");
        await Task.CompletedTask;
    }
}
