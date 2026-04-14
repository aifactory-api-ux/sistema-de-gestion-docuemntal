# SPEC.md

## 1. TECHNOLOGY STACK

- **Backend**
  - C# 12
  - .NET 8 (ASP.NET Core Web API)
  - Entity Framework Core 8 (Oracle provider)
  - Oracle Database 19c
  - Azure Blob Storage SDK for .NET (v12.x)
  - Azure.Identity (for secure blob access)
  - Microsoft.Extensions.Caching.StackExchangeRedis (v8.x)
  - StackExchange.Redis (v3.x)
  - System.Security.Cryptography (for AES-256/SHA-256)
  - JWT Bearer Authentication (Microsoft.AspNetCore.Authentication.JwtBearer)
  - Otp.NET (for TOTP MFA)
- **Frontend**
  - Blazor WebAssembly (.NET 8)
  - MudBlazor (UI components)
  - Blazored.LocalStorage (JWT/session storage)
  - C# 12 (all frontend code)
- **Infrastructure**
  - Docker 24.x
  - docker-compose 1.29+
  - Azure CLI (for deployment)
  - PowerShell 7.x (for scripts)
- **CI/CD**
  - GitHub Actions (YAML workflows)
- **Other**
  - .env files for configuration
  - RESTful API (JSON over HTTP)
  - OpenAPI/Swagger (Swashbuckle.AspNetCore)

---

## 2. DATA CONTRACTS

### C# Data Models (Backend & Blazor Frontend)

```csharp
// User authentication and profile
public class LoginRequest
{
    public string Username { get; set; }
    public string Password { get; set; }
}

public class LoginResponse
{
    public string UserId { get; set; }
    public string Username { get; set; }
    public bool RequiresMfa { get; set; }
}

public class MfaVerifyRequest
{
    public string UserId { get; set; }
    public string MfaCode { get; set; }
}

public class JwtResponse
{
    public string Token { get; set; }
    public string UserId { get; set; }
    public string Username { get; set; }
    public DateTime ExpiresAt { get; set; }
}

// Document upload and metadata
public class DocumentUploadRequest
{
    public string Title { get; set; }
    public string Description { get; set; }
    public string Category { get; set; }
    public IFormFile File { get; set; }
}

public class DocumentMetadata
{
    public string DocumentId { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
    public string Category { get; set; }
    public string OwnerUserId { get; set; }
    public DateTime UploadedAt { get; set; }
    public string BlobUrl { get; set; }
    public string FileHash { get; set; }
    public string EncryptionKeyId { get; set; }
    public int Version { get; set; }
}

public class DocumentListItem
{
    public string DocumentId { get; set; }
    public string Title { get; set; }
    public string Category { get; set; }
    public DateTime UploadedAt { get; set; }
    public int Version { get; set; }
}

public class DocumentVersionInfo
{
    public int Version { get; set; }
    public DateTime CreatedAt { get; set; }
    public string FileHash { get; set; }
    public string BlobUrl { get; set; }
}
```

---

## 3. API ENDPOINTS

### Authentication

- **POST /api/auth/login**
  - Request: `LoginRequest`
  - Response: `LoginResponse`
- **POST /api/auth/mfa-verify**
  - Request: `MfaVerifyRequest`
  - Response: `JwtResponse`

### Document Management

- **POST /api/documents**
  - Request: `multipart/form-data` with fields:
    - `Title` (string)
    - `Description` (string)
    - `Category` (string)
    - `File` (IFormFile)
  - Response: `DocumentMetadata`
- **GET /api/documents**
  - Request: none
  - Response: `List<DocumentListItem>`
- **GET /api/documents/{documentId}**
  - Request: none
  - Response: `DocumentMetadata`
- **GET /api/documents/{documentId}/download**
  - Request: none
  - Response: File stream (application/octet-stream)
- **GET /api/documents/{documentId}/versions**
  - Request: none
  - Response: `List<DocumentVersionInfo>`
- **POST /api/documents/{documentId}/new-version**
  - Request: `multipart/form-data` with field:
    - `File` (IFormFile)
  - Response: `DocumentVersionInfo`
- **DELETE /api/documents/{documentId}**
  - Request: none
  - Response: `{ "success": true }`

---

## 4. FILE STRUCTURE

```
/
├── docker-compose.yml                # Multi-container orchestration for backend, frontend, Oracle, Redis
├── .env.example                     # Template for environment variables
├── .gitignore                       # Git ignore rules
├── README.md                        # Project documentation
├── run.sh                           # Startup script for local development
├── backend/
│   ├── Dockerfile                   # Backend service Dockerfile (EXPOSE 5000)
│   ├── Program.cs                   # ASP.NET Core entry point
│   ├── Startup.cs                   # Service configuration and DI
│   ├── appsettings.json             # Default backend configuration
│   ├── Controllers/
│   │   ├── AuthController.cs        # Handles login, MFA, JWT issuance
│   │   └── DocumentController.cs    # Handles document CRUD, upload, download
│   ├── Models/
│   │   ├── LoginRequest.cs
│   │   ├── LoginResponse.cs
│   │   ├── MfaVerifyRequest.cs
│   │   ├── JwtResponse.cs
│   │   ├── DocumentUploadRequest.cs
│   │   ├── DocumentMetadata.cs
│   │   ├── DocumentListItem.cs
│   │   └── DocumentVersionInfo.cs
│   ├── Services/
│   │   ├── IdentityService.cs       # User validation, MFA, JWT
│   │   ├── DocumentService.cs       # Business logic for documents
│   │   ├── BlobStorageService.cs    # Azure Blob Storage integration
│   │   ├── EncryptionService.cs     # AES-256 encryption/decryption
│   │   └── HashingService.cs        # SHA-256 file hashing
│   ├── Data/
│   │   ├── DocumentDbContext.cs     # EF Core context for Oracle
│   │   └── Repositories/
│   │       ├── DocumentRepository.cs
│   │       └── UserRepository.cs
│   ├── Middleware/
│   │   └── JwtMiddleware.cs         # JWT validation for requests
│   ├── Utils/
│   │   └── TotpHelper.cs            # TOTP generation/validation
│   └── Properties/
│       └── launchSettings.json      # Local launch profiles
├── frontend/
│   ├── Dockerfile                   # Frontend service Dockerfile (EXPOSE 5173)
│   ├── Program.cs                   # Blazor WebAssembly entry point
│   ├── wwwroot/
│   │   ├── index.html               # Main HTML file
│   │   └── favicon.ico
│   ├── App.razor                    # Root Blazor component
│   ├── MainLayout.razor             # Main layout
│   ├── Pages/
│   │   ├── Login.razor              # Login and MFA UI
│   │   ├── DocumentList.razor       # List/search documents
│   │   ├── DocumentUpload.razor     # Upload new document
│   │   ├── DocumentDetail.razor     # View document metadata and versions
│   │   └── DocumentDownload.razor   # Download document
│   ├── Components/
│   │   ├── DocumentTable.razor      # Table of documents
│   │   ├── DocumentForm.razor       # Upload/edit form
│   │   └── MfaDialog.razor          # MFA code entry dialog
│   ├── Services/
│   │   ├── AuthService.cs           # Handles login, JWT, MFA
│   │   ├── DocumentService.cs       # Calls document API endpoints
│   │   └── StateContainer.cs        # Shared state for user/session
│   ├── Models/
│   │   ├── LoginRequest.cs
│   │   ├── LoginResponse.cs
│   │   ├── MfaVerifyRequest.cs
│   │   ├── JwtResponse.cs
│   │   ├── DocumentUploadRequest.cs
│   │   ├── DocumentMetadata.cs
│   │   ├── DocumentListItem.cs
│   │   └── DocumentVersionInfo.cs
│   └── wwwroot/
│       └── appsettings.json         # Frontend config (API base URL, etc.)
```

### PORT TABLE

| Service   | Listening Port | Path             |
|-----------|---------------|------------------|
| backend   | 5000          | backend/         |
| frontend  | 5173          | frontend/        |
| oracle-db | 1521          | (container only) |
| redis     | 6379          | (container only) |

---

## 5. ENVIRONMENT VARIABLES

| Name                        | Type    | Description                                         | Example Value                    |
|-----------------------------|---------|-----------------------------------------------------|----------------------------------|
| ASPNETCORE_ENVIRONMENT      | string  | ASP.NET Core environment                            | Development                      |
| ORACLE_CONN_STRING          | string  | Oracle DB connection string                         | User Id=sgd;Password=xxx;...     |
| AZURE_BLOB_CONNECTION       | string  | Azure Blob Storage connection string                | DefaultEndpointsProtocol=...     |
| AZURE_BLOB_CONTAINER        | string  | Blob container name                                 | sgd-documents                    |
| JWT_SECRET                  | string  | Secret for JWT signing                              | supersecretkey                   |
| JWT_ISSUER                  | string  | JWT issuer                                          | sgd-backend                      |
| JWT_AUDIENCE                | string  | JWT audience                                        | sgd-users                        |
| REDIS_CONN_STRING           | string  | Redis connection string                             | redis:6379                       |
| MFA_OTP_SECRET_LENGTH       | int     | Length of TOTP secret (bytes)                       | 32                               |
| ENCRYPTION_KEY              | string  | AES-256 encryption key (base64)                     | bXl2ZXJ5c2VjdXJla2V5bG9uZ2tleQ== |
| FRONTEND_API_BASE_URL       | string  | API base URL for frontend                           | http://localhost:5000            |
| BLAZOR_ENV                  | string  | Blazor environment                                  | Development                      |

---

## 6. IMPORT CONTRACTS

### Backend

- `from Models.LoginRequest import LoginRequest`
- `from Models.LoginResponse import LoginResponse`
- `from Models.MfaVerifyRequest import MfaVerifyRequest`
- `from Models.JwtResponse import JwtResponse`
- `from Models.DocumentUploadRequest import DocumentUploadRequest`
- `from Models.DocumentMetadata import DocumentMetadata`
- `from Models.DocumentListItem import DocumentListItem`
- `from Models.DocumentVersionInfo import DocumentVersionInfo`
- `from Services.IdentityService import IdentityService`
- `from Services.DocumentService import DocumentService`
- `from Services.BlobStorageService import BlobStorageService`
- `from Services.EncryptionService import EncryptionService`
- `from Services.HashingService import HashingService`
- `from Data.DocumentDbContext import DocumentDbContext`
- `from Data.Repositories.DocumentRepository import DocumentRepository`
- `from Data.Repositories.UserRepository import UserRepository`
- `from Middleware.JwtMiddleware import JwtMiddleware`
- `from Utils.TotpHelper import TotpHelper`

### Frontend

- `using Models.LoginRequest`
- `using Models.LoginResponse`
- `using Models.MfaVerifyRequest`
- `using Models.JwtResponse`
- `using Models.DocumentUploadRequest`
- `using Models.DocumentMetadata`
- `using Models.DocumentListItem`
- `using Models.DocumentVersionInfo`
- `using Services.AuthService`
- `using Services.DocumentService`
- `using Services.StateContainer`
- `using Components.DocumentTable`
- `using Components.DocumentForm`
- `using Components.MfaDialog`

---

## 7. FRONTEND STATE & COMPONENT CONTRACTS

### Shared State Primitives

- **StateContainer** (singleton service)
  - Properties:
    - `UserId: string`
    - `Username: string`
    - `JwtToken: string`
    - `IsAuthenticated: bool`
    - `RequiresMfa: bool`
    - `SetUser(userId: string, username: string, jwtToken: string): void`
    - `ClearUser(): void`

- **AuthService**
  - Methods:
    - `LoginAsync(LoginRequest request): Task<LoginResponse>`
    - `VerifyMfaAsync(MfaVerifyRequest request): Task<JwtResponse>`
    - `Logout(): void`
    - `IsAuthenticated: bool`
    - `JwtToken: string`

- **DocumentService**
  - Methods:
    - `GetDocumentsAsync(): Task<List<DocumentListItem>>`
    - `GetDocumentAsync(string documentId): Task<DocumentMetadata>`
    - `UploadDocumentAsync(DocumentUploadRequest request): Task<DocumentMetadata>`
    - `DownloadDocumentAsync(string documentId): Task<Stream>`
    - `GetVersionsAsync(string documentId): Task<List<DocumentVersionInfo>>`
    - `UploadNewVersionAsync(string documentId, IFormFile file): Task<DocumentVersionInfo>`
    - `DeleteDocumentAsync(string documentId): Task<bool>`

### Reusable Components

- **DocumentTable**
  - Props: `{ documents: List<DocumentListItem>, onSelect: Action<string>, onDelete: Action<string> }`
- **DocumentForm**
  - Props: `{ onSubmit: Func<DocumentUploadRequest, Task>, loading: bool }`
- **MfaDialog**
  - Props: `{ onVerify: Func<string, Task>, loading: bool, error: string }`

---

## 8. FILE EXTENSION CONVENTION

- **Frontend files:** `.razor` (Blazor components), `.cs` (C# code-behind and models)
- **Backend files:** `.cs` (C#)
- **Infrastructure:** `.yml` (docker-compose), `.sh` (scripts), `.json` (config)
- **Entry point:** `/frontend/wwwroot/index.html` loads Blazor WebAssembly, which boots from `/frontend/Program.cs`
- **Project language:** C# only (no JavaScript/TypeScript)
- **No mixing of file extensions. All frontend logic and models are in `.cs` and `.razor` files.**

---