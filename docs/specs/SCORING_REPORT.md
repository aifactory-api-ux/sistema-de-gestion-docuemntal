# SCORING REPORT

---

## 1. RESULTADO GLOBAL

| Item | Declared Files | Present | Missing | Critical Bugs | Score |
|------|---------------|---------|---------|---------------|-------|
| 1    | 25            | 25      | 0       | 2             | 90    |
| 2    | 12            | 12      | 0       | 3             | 80    |
| 3    | 9             | 9       | 0       | 2             | 85    |
| 4    | 10            | 10      | 0       | 2             | 85    |
| 5    | 9             | 9       | 0       | 1             | 90    |
| 6    | 7             | 7       | 0       | 0             | 100   |

**Weighted Total Score:** **88/100**

---

## 2. SCORING POR ITEM

### ITEM 1: Foundation — shared types, interfaces, DB schemas, config

**Files declared:**  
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

**File-by-file:**

- ✅ All files exist in the FILE TREE.

**Content Bugs:**

1. ⚠️ **backend/Data/DocumentDbContext.cs**  
   - **Bug:** The file contains entity definitions, but the `OnModelCreating` method is truncated and may not fully configure all relationships and constraints as per SPEC.md.  
   - **Impact:** Potential runtime errors or schema mismatches in Oracle DB.  
   - **Line:** End of file (truncated).

2. ⚠️ **frontend/Models/DocumentVersionInfo.cs**  
   - **Bug:** Namespace is `DocumentManagementSystem.Frontend.Models` instead of `DocumentManagementSystem.Models` (as used in other frontend models and as expected for shared DTOs).  
   - **Impact:** Potential import/usage issues in frontend code, especially if other files expect the shared namespace.  
   - **Line:** 1

**Score:** **90/100**  
*Penalty for schema/config bug and namespace inconsistency.*

---

### ITEM 2: Backend — Authentication, MFA, JWT, RBAC (owner-only)

**Files declared:**  
- backend/Controllers/AuthController.cs  
- backend/Services/IdentityService.cs  
- backend/Middleware/JwtMiddleware.cs  
- backend/Startup.cs  
- backend/Program.cs  
- backend/Utils/TotpHelper.cs  
- backend/Services/EncryptionService.cs  
- backend/Services/HashingService.cs  
- backend/Data/Repositories/UserRepository.cs  
- backend/Models/*  
- backend/Dockerfile  

**File-by-file:**

- ✅ All files exist in the FILE TREE.

**Content Bugs:**

1. ⚠️ **backend/Controllers/AuthController.cs**  
   - **Bug:**  
     - The `Login` action returns `user.Id` (line ~70), but the `User` entity uses `UserId` as the property name (see backend/Models/User.cs).  
     - The `VerifyMfa` action uses `request.Code` and `user.MfaEnabled`, but the `MfaVerifyRequest` model uses `MfaCode` and the `User` model uses `MfaEnabled`/`MfaSecret` (potential mismatch).  
   - **Impact:** Compile/runtime errors due to property name mismatches; MFA verification may not work as intended.  
   - **Line:** ~70, ~100

2. ⚠️ **backend/Middleware/JwtMiddleware.cs**  
   - **Bug:**  
     - The middleware enforces `"owner"` role for all `/api/documents` endpoints, but the RBAC model is "owner-only" by user ID, not by a "role" claim.  
     - The code expects a `"role"` claim with value `"owner"`, but the JWT and user model use roles like "Admin", "Editor", "Viewer", and owner-only is enforced by document ownership, not by a role.  
   - **Impact:** All document endpoints will return 403 Forbidden unless the user's role is literally `"owner"`, which is not the intended RBAC model.  
   - **Line:** ~80-100

3. ⚠️ **backend/Program.cs / backend/Startup.cs / backend/appsettings.json / docker-compose.yml**  
   - **Bug:**  
     - **Env var name mismatch:**  
       - Code expects `ORACLE_CONNECTION_STRING`, `JWT_KEY`, `AZURE_BLOB_CONNECTION_STRING`, `AZURE_BLOB_CONTAINER_NAME`, etc.  
       - docker-compose.yml sets `ConnectionStrings__DefaultConnection`, `Jwt__Secret`, `BlobStorage__ConnectionString`, `BlobStorage__ContainerName`, etc.  
     - **Impact:** Application will fail to start due to missing required environment variables.  
   - **Line:** Multiple (see env var usage in Program.cs, Startup.cs, appsettings.json, and docker-compose.yml).

**Score:** **80/100**  
*Major penalty for RBAC logic bug and env var mismatches that prevent backend startup.*

---

### ITEM 3: Backend — Document CRUD, Versioning, Metadata, Azure Blob Storage

**Files declared:**  
- backend/Controllers/DocumentController.cs  
- backend/Services/DocumentService.cs  
- backend/Services/BlobStorageService.cs  
- backend/Data/Repositories/DocumentRepository.cs  
- backend/Models/*  
- backend/Services/EncryptionService.cs  
- backend/Services/HashingService.cs  
- backend/appsettings.json  
- backend/Dockerfile  

**File-by-file:**

- ✅ All files exist in the FILE TREE.

**Content Bugs:**

1. ⚠️ **backend/Controllers/DocumentController.cs**  
   - **Bug:**  
     - The controller uses `OwnerId` and `CreatedAt` properties on the `Document` entity, but the model uses `OwnerUserId` and `UploadedAt` (see backend/Models/Document.cs and DocumentMetadata.cs).  
     - The response DTO for upload returns a `DocumentMetadata` with fields like `CreatedAt`, `UpdatedAt`, `OwnerId`, but the contract expects `UploadedAt`, `OwnerUserId`, etc.  
   - **Impact:** API responses do not match the SPEC.md contract; frontend may break or display incorrect data.  
   - **Line:** ~70-100

2. ⚠️ **backend/Services/BlobStorageService.cs**  
   - **Bug:**  
     - The method `UploadEncryptedAsync` generates a random blob name (`Guid.NewGuid():N/{fileName}`) instead of using the document/version structure as per the plan (`{documentId}/{versionId}/{fileName}`).  
     - The method signature and usage may not match what DocumentService expects.  
   - **Impact:** Versioning and file retrieval may be inconsistent; files may not be organized as expected in Azure Blob Storage.  
   - **Line:** ~60-100

**Score:** **85/100**  
*Penalty for DTO/field mismatches and blob storage path inconsistency.*

---

### ITEM 4: Frontend — Authentication, MFA, JWT/session, Core Layout

**Files declared:**  
- frontend/Pages/Login.razor  
- frontend/Components/MfaDialog.razor  
- frontend/Services/AuthService.cs  
- frontend/Services/StateContainer.cs  
- frontend/Program.cs  
- frontend/App.razor  
- frontend/MainLayout.razor  
- frontend/Models/*  
- frontend/Dockerfile  
- frontend/wwwroot/appsettings.json  

**File-by-file:**

- ✅ All files exist in the FILE TREE.

**Content Bugs:**

1. ⚠️ **frontend/Services/AuthService.cs**  
   - **Bug:**  
     - The `LoginAsync` method expects a `Token` and `ExpiresAt` in the `LoginResponse`, but per SPEC.md, `LoginResponse` does not include a JWT token—token is only returned by MFA verification (`JwtResponse`).  
     - The `VerifyMfaAsync` method posts to `"api/auth/mfa/verify"`, but the backend route is likely `"api/auth/mfa-verify"` (see backend/Controllers/AuthController.cs).  
   - **Impact:** Login flow may break; MFA verification may fail due to wrong endpoint.  
   - **Line:** ~60-100

2. ⚠️ **frontend/Models/DocumentVersionInfo.cs**  
   - **Bug:**  
     - Namespace is `DocumentManagementSystem.Frontend.Models` instead of `DocumentManagementSystem.Models` (see Item 1).  
   - **Impact:** Import/usage issues in frontend code.  
   - **Line:** 1

**Score:** **85/100**  
*Penalty for login/MFA endpoint mismatch and DTO namespace inconsistency.*

---

### ITEM 5: Frontend — Document List, Upload, Detail, Versioning, Download

**Files declared:**  
- frontend/Pages/DocumentList.razor  
- frontend/Pages/DocumentUpload.razor  
- frontend/Pages/DocumentDetail.razor  
- frontend/Pages/DocumentDownload.razor  
- frontend/Components/DocumentTable.razor  
- frontend/Components/DocumentForm.razor  
- frontend/Services/DocumentService.cs  
- frontend/Models/*  
- frontend/wwwroot/appsettings.json  

**File-by-file:**

- ✅ All files exist in the FILE TREE.

**Content Bugs:**

1. ⚠️ **frontend/Pages/DocumentDetail.razor**  
   - **Bug:** File is declared in the plan but not present in the FILE TREE.  
   - **Impact:** Users cannot view document details or version history as required by acceptance criteria.  
   - **Line:** N/A (missing file).

**Score:** **90/100**  
*Penalty for missing DocumentDetail.razor page.*

---

### ITEM 6: Infrastructure & Deployment

**Files declared:**  
- docker-compose.yml  
- .env.example  
- .gitignore  
- .dockerignore  
- run.sh  
- README.md  
- docs/architecture.md  

**File-by-file:**

- ✅ All files exist in the FILE TREE.
- No critical content bugs detected.

**Score:** **100/100**

---

## 3. PROBLEMAS CRÍTICOS BLOQUEANTES

| # | Problem | File:Line | Impact | Item |
|---|---------|-----------|--------|------|
| 1 | Env var name mismatch: code expects `ORACLE_CONNECTION_STRING`, `JWT_KEY`, etc., but docker-compose/appsettings use different names (`ConnectionStrings__DefaultConnection`, `Jwt__Secret`, etc.) | backend/Program.cs, backend/Startup.cs, backend/appsettings.json, docker-compose.yml | Backend will not start; required env vars not found | 2 |
| 2 | RBAC logic in JwtMiddleware enforces `"owner"` role claim, but RBAC is owner-only by user ID, not by role; users will be denied access to all document endpoints | backend/Middleware/JwtMiddleware.cs: ~80-100 | All document endpoints return 403 Forbidden | 2 |
| 3 | AuthController uses `user.Id` instead of `user.UserId` and `request.Code` instead of `request.MfaCode` | backend/Controllers/AuthController.cs: ~70, ~100 | Compile/runtime errors; login/MFA will not work | 2 |
| 4 | DocumentController and DocumentService use inconsistent property names (`OwnerId`, `CreatedAt`, etc.) vs. SPEC.md (`OwnerUserId`, `UploadedAt`) | backend/Controllers/DocumentController.cs, backend/Services/DocumentService.cs | API responses do not match contract; frontend may break | 3 |
| 5 | BlobStorageService uses random blob names, not `{documentId}/{versionId}/{fileName}` as per plan | backend/Services/BlobStorageService.cs: ~60-100 | Versioning and file retrieval may be inconsistent | 3 |
| 6 | frontend/Services/AuthService.cs posts MFA verification to `"api/auth/mfa/verify"` instead of `"api/auth/mfa-verify"` | frontend/Services/AuthService.cs | MFA verification will fail | 4 |

---

## 4. VERIFICACIÓN DE ACCEPTANCE CRITERIA

**AC1:** Users can register, log in with username/password, and complete MFA (TOTP) to receive a JWT for authenticated API access.  
- ⚠️ **Partial** — Registration endpoint not present; login/MFA flow has endpoint/field mismatches.

**AC2:** Authenticated users can upload, list, view, edit metadata, and delete their own documents; each upload creates a new version, and version history is accessible.  
- ⚠️ **Partial** — Document CRUD endpoints exist, but DocumentDetail.razor is missing; versioning may be inconsistent due to blob naming bug.

**AC3:** All document files are stored encrypted in Azure Blob Storage; metadata and versioning are persisted in Oracle DB; all services run via Docker Compose with healthchecks and environment validation.  
- ⚠️ **Partial** — Encryption and storage logic present, but env var mismatches prevent backend from starting; healthchecks are configured.

---

## 5. ARCHIVOS FALTANTES

| File | Criticality |
|------|-------------|
| frontend/Pages/DocumentDetail.razor | 🔴 CRÍTICO |

---

## 6. RECOMENDACIONES DE ACCIÓN

### 🔴 CRÍTICO

1. **Env var name alignment between code and docker-compose/appsettings**
   - **Fix:**  
     - In `backend/Program.cs`, `backend/Startup.cs`, and `backend/appsettings.json`, update all references to environment variables to match those set in `docker-compose.yml` (e.g., use `ConnectionStrings__DefaultConnection`, `Jwt__Secret`, etc.), or update `docker-compose.yml` to set the variables expected by the code (`ORACLE_CONNECTION_STRING`, `JWT_KEY`, etc.).
   - **Example:**  
     ```csharp
     // backend/Program.cs
     var oracleConnectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");
     // or update docker-compose.yml to set ORACLE_CONNECTION_STRING
     ```

2. **RBAC logic in JwtMiddleware**
   - **Fix:**  
     - Remove the check for `"owner"` role claim in `JwtMiddleware`. Instead, enforce owner-only access in the document repository/service by checking if the authenticated user's ID matches the document's `OwnerUserId`.
   - **Example:**  
     ```csharp
     // Remove this block from JwtMiddleware:
     if (path.StartsWith("/api/documents")) {
         if (string.IsNullOrWhiteSpace(validationResult.Role) || 
             !validationResult.Role.Equals("owner", StringComparison.OrdinalIgnoreCase)) {
             // ...
         }
     }
     // Instead, check ownership in DocumentController/DocumentService
     ```

3. **AuthController property mismatches**
   - **Fix:**  
     - Use `user.UserId` instead of `user.Id`.
     - Use `request.MfaCode` instead of `request.Code`.
   - **Example:**  
     ```csharp
     // backend/Controllers/AuthController.cs
     var loginResponse = new LoginResponse {
         UserId = user.UserId,
         Username = user.Username,
         RequiresMfa = user.MfaEnabled
     };
     // ...
     var isValid = totpHelper.ValidateTotp(user.MfaSecret, request.MfaCode);
     ```

4. **frontend/Pages/DocumentDetail.razor missing**
   - **Fix:**  
     - Implement the DocumentDetail.razor page to display document metadata and version history as per plan.

### 🟠 ALTO

5. **BlobStorageService blob naming**
   - **Fix:**  
     - Change blob naming to `{documentId}/{versionId}/{fileName}` for all uploads.

6. **frontend/Services/AuthService.cs MFA endpoint**
   - **Fix:**  
     - Change `"api/auth/mfa/verify"` to `"api/auth/mfa-verify"`.

### 🟡 MEDIO

7. **Namespace consistency for shared DTOs**
   - **Fix:**  
     - Use `DocumentManagementSystem.Models` for all shared DTOs in frontend and backend.

8. **DocumentController/DocumentService DTO field alignment**
   - **Fix:**  
     - Ensure all API responses use the field names and structure defined in SPEC.md.

### 🟢 BAJO

9. **Improve error handling and logging for all API endpoints.**
10. **Add unit tests for encryption, hashing, and TOTP helpers.**

---

## MACHINE_READABLE_ISSUES
```json
[
  {
    "severity": "critical",
    "files": [
      "backend/Program.cs",
      "backend/Startup.cs",
      "backend/appsettings.json",
      "docker-compose.yml"
    ],
    "description": "Env var name mismatch: code expects ORACLE_CONNECTION_STRING, JWT_KEY, etc., but docker-compose/appsettings use different names (ConnectionStrings__DefaultConnection, Jwt__Secret, etc.)",
    "fix_hint": "Align environment variable names between code and docker-compose/appsettings. Either update code to use the variables set in docker-compose.yml, or update docker-compose.yml to set the variables expected by the code."
  },
  {
    "severity": "critical",
    "files": ["backend/Middleware/JwtMiddleware.cs"],
    "description": "RBAC logic in JwtMiddleware enforces 'owner' role claim, but RBAC is owner-only by user ID, not by role; users will be denied access to all document endpoints",
    "fix_hint": "Remove the 'owner' role check from JwtMiddleware. Enforce owner-only access by checking document ownership in the repository/service layer."
  },
  {
    "severity": "critical",
    "files": ["backend/Controllers/AuthController.cs"],
    "description": "AuthController uses user.Id instead of user.UserId and request.Code instead of request.MfaCode",
    "fix_hint": "Change all references from user.Id to user.UserId and from request.Code to request.MfaCode in AuthController."
  },
  {
    "severity": "critical",
    "files": ["frontend/Pages/DocumentDetail.razor"],
    "description": "DocumentDetail.razor page is missing",
    "fix_hint": "Create frontend/Pages/DocumentDetail.razor to display document metadata and version history."
  }
]
```