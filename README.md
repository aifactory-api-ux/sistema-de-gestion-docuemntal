# Document Management System

A comprehensive Document Management System (DMS) built with .NET 8, Blazor, Oracle Database, and Azure Blob Storage. This system provides secure document storage, versioning, and access control with multi-factor authentication.

## Features

- **Secure Authentication**: JWT-based authentication with TOTP MFA support
- **Document Management**: Upload, download, list, search, and delete documents
- **Version Control**: Automatic versioning for all document uploads
- **Role-Based Access**: Owner-only access control (RBAC)
- **Encryption**: AES-256 file encryption for secure storage
- **Azure Blob Storage**: Scalable cloud storage for documents
- **Docker Support**: Full containerization for easy deployment

## Technology Stack

- **Backend**: ASP.NET Core 8 Web API
- **Frontend**: Blazor WebAssembly 8
- **Database**: Oracle Database 21c (Express Edition)
- **Storage**: Azure Blob Storage
- **Cache**: Redis 7
- **UI Components**: MudBlazor
- **Authentication**: JWT + TOTP MFA

## Prerequisites

- Docker 24.x or higher
- Docker Compose 1.29 or higher
- 4GB RAM minimum (for Oracle DB)
- 20GB disk space

## Quick Start

### 1. Clone and Setup

```bash
# Clone the repository
git clone <repository-url>
cd document-management-system

# The run.sh script will automatically create .env from .env.example
```

### 2. Start the Application

```bash
# Make the script executable
chmod +x run.sh

# Run the application
./run.sh
```

This will:
- Create `.env` from `.env.example` if not exists
- Build all Docker images
- Start all services (Oracle, Redis, Backend, Frontend)
- Wait for all services to be healthy
- Display access URLs

### 3. Access the Application

| Service | URL |
|---------|-----|
| Frontend UI | http://localhost:5173 |
| Backend API | http://localhost:5000 |
| API Documentation | http://localhost:5000/swagger |

**Default Credentials:**
- Username: `admin`
- Password: `Admin123!`

## Configuration

All configuration is managed through environment variables. The `.env.example` file contains all available options.

### Key Environment Variables

| Variable | Description | Default |
|----------|-------------|---------|
| `ASPNETCORE_ENVIRONMENT` | Application environment | Development |
| `ORACLE_PASSWORD` | Oracle SYSTEM password | OraclePass123 |
| `JWT_SECRET` | JWT signing secret | (32+ chars) |
| `AZURE_STORAGE_CONNECTION` | Azure Storage connection string | (Azure portal) |
| `ENCRYPTION_KEY` | Base64 AES-256 key | (generated) |

## Project Structure

```
document-management-system/
├── docker-compose.yml     # Container orchestration
├── run.sh                 # Startup script
├── .env.example          # Environment template
├── backend/              # ASP.NET Core API
│   ├── Controllers/      # API endpoints
│   ├── Services/         # Business logic
│   ├── Data/             # EF Core + Repositories
│   ├── Models/           # DTOs and entities
│   └── Dockerfile        # Backend container
├── frontend/             # Blazor WebAssembly
│   ├── Pages/            # Blazor pages
│   ├── Components/       # UI components
│   ├── Services/         # API client services
│   └── Dockerfile        # Frontend container
└── README.md             # This file
```

## API Endpoints

### Authentication

- `POST /api/auth/login` - User login
- `POST /api/auth/mfa-verify` - MFA verification

### Documents

- `POST /api/documents` - Upload document
- `GET /api/documents` - List documents
- `GET /api/documents/{id}` - Get document metadata
- `GET /api/documents/{id}/download` - Download document
- `GET /api/documents/{id}/versions` - Get version history
- `POST /api/documents/{id}/new-version` - Upload new version
- `DELETE /api/documents/{id}` - Delete document

## Development

### Running Locally Without Docker

1. **Backend**:
```bash
cd backend
dotnet restore
dotnet run
```

2. **Frontend**:
```bash
cd frontend
dotnet restore
dotnet run
```

### Database Migration

Migrations run automatically on container startup. To manually run:

```bash
cd backend
dotnet ef database update
```

### Viewing Logs

```bash
# All services
docker-compose logs -f

# Specific service
docker-compose logs -f backend
docker-compose logs -f frontend
```

## Azure Configuration

### 1. Create Azure Storage Account

1. Go to Azure Portal
2. Create Storage Account
3. Note the connection string
4. Create a blob container named `documents`

### 2. Update Environment

Update `.env` with your Azure configuration:
```env
AZURE_STORAGE_CONNECTION=DefaultEndpointsProtocol=https;AccountName=youraccount;AccountKey=yourkey;EndpointSuffix=core.windows.net
AZURE_BLOB_CONTAINER=documents
```

## Security

- **Password Hashing**: SHA-256 with salt
- **File Encryption**: AES-256-CBC
- **Authentication**: JWT tokens with 60-minute expiration
- **MFA**: TOTP (Time-based One-Time Password)
- **Network**: All services communicate via internal Docker network
- **HTTPS**: Use reverse proxy (nginx/traefik) for production

## Troubleshooting

### Oracle Database Issues

```bash
# Check Oracle logs
docker-compose logs oracle-db

# Oracle may take 2-3 minutes to initialize on first run
```

### Backend Connection Issues

```bash
# Verify Oracle is healthy
docker-compose ps oracle-db

# Check connection string in .env
```

### Frontend API Connection

- Ensure backend is healthy: `docker-compose ps backend`
- Check API_URL in frontend environment

## License

This project is proprietary software. All rights reserved.

## Support

For issues and questions, please contact the development team.
