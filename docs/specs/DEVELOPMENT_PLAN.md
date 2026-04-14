# DEVELOPMENT PLAN: Sistema de gestion docuemntal

## 1. ARCHITECTURE OVERVIEW

**System Components:**
- **Backend (ASP.NET Core Web API, .NET 8):**
  - Handles authentication (JWT, MFA), document CRUD, versioning, metadata, Azure Blob Storage integration, and RBAC (owner-only access).
  - Uses Entity Framework Core 8 (Oracle provider) for Oracle DB.
  - Implements AES-256 encryption for files, SHA-256 for file hashes.
  - Redis for caching/session.
  - Exposes RESTful API endpoints as per SPEC.md.
- **Frontend (Blazor WebAssembly, .NET 8):**
  - Provides UI for login (with MFA), document upload, listing, detail, version history, and download.
  - Uses MudBlazor for UI, Blazored.LocalStorage for JWT/session.
  - Calls backend API endpoints.
- **Infrastructure:**
  - Dockerized services (backend, frontend, Oracle DB, Redis).
  - docker-compose for orchestration.
  - Azure Blob Storage for document files.
  - .env for configuration.
  - Healthchecks, structured logging, and environment validation are mandatory.

**Data Models:**
- User, Document, DocumentVersion, DocumentMetadata, RBAC (owner-only), MFA (TOTP), JWT.
- All models and DTOs as defined in SPEC.md §2.

**API Endpoints:**
- As per SPEC.md §3 (authentication, document CRUD, versioning, download).

**Folder Structure:**
- As per SPEC.md §4 and architecture notes.

## 2. ACCEPTANCE CRITERIA

1. Users can register, log in with username/password, and complete MFA (TOTP) to receive a JWT for authenticated API access.
2. Authenticated users can upload, list, view, edit metadata, and delete their own documents; each upload creates a new version, and version history is accessible.
3. All document files are stored encrypted in Azure Blob Storage; metadata and versioning are persisted in Oracle DB; all services run via Docker Compose with healthchecks and environment validation.

---

## TEAM SCOPE (MANDATORY — PARSED BY THE PIPELINE)
- **Role:** role-tl (technical_lead)
- **Role:** role-be (backend_developer)
- **Role:** role-fe (frontend_developer)
- **Role:** role-devops (devops_support)

---

## 3. EXECUTABLE ITEMS

---

### ITEM 1: Foundation — shared types, interfaces, DB schemas, config

**Goal:**  
Create all shared code, models, DTOs, interfaces, and configuration required by backend and frontend. Define Oracle DB schema for all entities (User, Document, DocumentVersion, DocumentMetadata, RBAC owner-only). Provide shared constants, environment validation, and utility functions for encryption, hashing, and TOTP.

**Files to create:**
- backend/Models/LoginRequest.cs
- backend/Models/LoginResponse.cs
- backend/Models/MfaVerifyRequest.cs
- backend/Models/JwtResponse.cs
- backend/Models/DocumentUploadRequest.cs
- backend/Models/DocumentMetadata.cs
- backend/Models/DocumentListItem.cs
- backend/Models/DocumentVersionInfo.cs
- backend/Data/DocumentDbContext.cs
- backend/Data/Repositories/DocumentRepository.cs
- backend/Data/Repositories/UserRepository.cs
- backend/Services/EncryptionService.cs
- backend/Services/HashingService.cs
- backend/Utils/TotpHelper.cs
- backend/appsettings.json
- frontend/Models/LoginRequest.cs
- frontend/Models/LoginResponse.cs
- frontend/Models/MfaVerifyRequest.cs
- frontend/Models/JwtResponse.cs
- frontend/Models/DocumentUploadRequest.cs
- frontend/Models/DocumentMetadata.cs
- frontend/Models/DocumentListItem.cs
- frontend/Models/DocumentVersionInfo.cs

**Dependencies:** None

**Validation:**  
- All models compile and match SPEC.md contracts.
- DB context and repositories compile and map to Oracle schema.
- Encryption, hashing, and TOTP helpers are unit-testable and reusable.

**Role:** role-tl (technical_lead)

---

### ITEM 2: Backend — Authentication, MFA, JWT, RBAC (owner-only)

**Goal:**  
Implement authentication endpoints (`POST /api/auth/login`, `POST /api/auth/mfa-verify`), JWT issuance/validation, TOTP MFA, and RBAC (owner-only access). Integrate with Oracle DB for user validation and MFA secret storage. Use AES-256 for password hashing and secure JWT secret management. Enforce owner-only access for all document endpoints.

**Files to create:**
- backend/Controllers/AuthController.cs
- backend/Services/IdentityService.cs
- backend/Middleware/JwtMiddleware.cs
- backend/Startup.cs
- backend/Program.cs
- backend/Utils/TotpHelper.cs (imported from Item 1)
- backend/Services/EncryptionService.cs (imported from Item 1)
- backend/Services/HashingService.cs (imported from Item 1)
- backend/Data/Repositories/UserRepository.cs (imported from Item 1)
- backend/Models/* (imported from Item 1)
- backend/Dockerfile (multi-stage, EXPOSE 5000, runs ASP.NET Core on port 5000)

**Dependencies:** Item 1

**Validation:**  
- User can log in with username/password, receive MFA challenge, and complete TOTP to get JWT.
- JWT is required for all protected endpoints; RBAC enforces owner-only access.
- Healthcheck endpoint returns service status.

**Role:** role-be (backend_developer)

---

### ITEM 3: Backend — Document CRUD, Versioning, Metadata, Azure Blob Storage

**Goal:**  
Implement all document management endpoints (`POST /api/documents`, `GET /api/documents`, `GET /api/documents/{id}`, `GET /api/documents/{id}/download`, `GET /api/documents/{id}/versions`, `POST /api/documents/{id}/new-version`, `DELETE /api/documents/{id}`) with versioning, metadata editing, and Azure Blob Storage integration. Enforce owner-only access. Encrypt files before upload, hash files, and store all metadata/version info in Oracle DB.

**Files to create:**
- backend/Controllers/DocumentController.cs
- backend/Services/DocumentService.cs
- backend/Services/BlobStorageService.cs
- backend/Data/Repositories/DocumentRepository.cs (imported from Item 1)
- backend/Models/* (imported from Item 1)
- backend/Services/EncryptionService.cs (imported from Item 1)
- backend/Services/HashingService.cs (imported from Item 1)
- backend/appsettings.json (imported from Item 1)
- backend/Dockerfile (imported from Item 2)

**Dependencies:** Item 1

**Validation:**  
- Authenticated user can upload, list, view, edit metadata, delete, and download their own documents.
- Each upload creates a new version; version history is accessible.
- Files are encrypted and stored in Azure Blob Storage; metadata/versioning in Oracle DB.

**Role:** role-be (backend_developer)

---

### ITEM 4: Frontend — Authentication, MFA, JWT/session, Core Layout

**Goal:**  
Implement Blazor WebAssembly frontend for login (with MFA), JWT/session management, and main layout. Integrate with backend authentication endpoints. Use MudBlazor for UI and Blazored.LocalStorage for session/JWT storage.

**Files to create:**
- frontend/Pages/Login.razor
- frontend/Components/MfaDialog.razor
- frontend/Services/AuthService.cs
- frontend/Services/StateContainer.cs
- frontend/Program.cs
- frontend/App.razor
- frontend/MainLayout.razor
- frontend/Models/* (imported from Item 1)
- frontend/Dockerfile (multi-stage, EXPOSE 5173, runs Blazor WASM on port 5173)
- frontend/wwwroot/appsettings.json

**Dependencies:** Item 1

**Validation:**  
- User can log in, complete MFA, and receive JWT stored in local storage.
- Main layout renders and routes to authenticated pages.

**Role:** role-fe (frontend_developer)

---

### ITEM 5: Frontend — Document List, Upload, Detail, Versioning, Download

**Goal:**  
Implement Blazor pages and components for document listing, upload, detail view, version history, and download. Integrate with backend document endpoints. Enforce owner-only access in UI.

**Files to create:**
- frontend/Pages/DocumentList.razor
- frontend/Pages/DocumentUpload.razor
- frontend/Pages/DocumentDetail.razor
- frontend/Pages/DocumentDownload.razor
- frontend/Components/DocumentTable.razor
- frontend/Components/DocumentForm.razor
- frontend/Services/DocumentService.cs
- frontend/Models/* (imported from Item 1)
- frontend/wwwroot/appsettings.json (imported from Item 4)

**Dependencies:** Item 1

**Validation:**  
- Authenticated user can upload, list, view, edit metadata, delete, and download their own documents.
- Version history is displayed and previous versions can be downloaded.

**Role:** role-fe (frontend_developer)

---

### ITEM 6: Infrastructure & Deployment

**Goal:**  
Provide complete Docker orchestration and documentation for local and cloud deployment. All services (backend, frontend, Oracle DB, Redis) are containerized, healthchecked, and started in correct order. Environment variables are documented. Provide run script and documentation.

**Files to create:**
- docker-compose.yml
- .env.example
- .gitignore
- .dockerignore
- run.sh
- README.md
- docs/architecture.md

**Dependencies:** Items 1–5

**Validation:**  
- `./run.sh` builds and starts all services, waits for health, prints access URL.
- All endpoints and UI are accessible and functional at localhost.
- Healthchecks pass for all containers.

**Role:** role-devops (devops_support)

---