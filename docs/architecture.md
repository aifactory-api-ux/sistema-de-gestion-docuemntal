# Sistema de Gestión Documental - Arquitectura Técnica

## Visión General del Sistema

El Sistema de Gestión Documental (SGD) es una solución completa para administrar el ciclo de vida completo de los documentos de la organización. El sistema está diseñado siguiendo principios de Clean Architecture para garantizar mantenibilidad y separación de responsabilidades.

## Arquitectura de Capas

### Capa de Presentación (Frontend - Blazor WebAssembly)

La interfaz de usuario está construida con Blazor WebAssembly y MudBlazor, proporcionando una experiencia moderna y responsiva. Los componentes principales incluyen:

- **Login.razor**: Página de autenticación con soporte para login básico y MFA
- **DocumentList.razor**: Listado de documentos con búsqueda y filtrado
- **DocumentUpload.razor**: Formulario para subir nuevos documentos
- **DocumentDetail.razor**: Vista detallada de documento con metadatos y versiones
- **DocumentDownload.razor**: Descarga de documentos con desencriptado automático

### Capa de Aplicación (Backend - ASP.NET Core Web API)

El backend expone una API REST robusta con los siguientes controladores:

- **AuthController**: Manejo de autenticación, MFA, y emisión de JWT
- **DocumentController**: CRUD de documentos, versioning, upload, y download

### Capa de Dominio

Contiene las entidades del negocio y lógica de dominio:

- **User**: Entidad de usuario con información de autenticación y MFA
- **Document**: Entidad de documento con metadatos y versiones
- **DocumentVersion**: Control de versiones de documentos

### Capa de Infraestructura

Implementa los detalles técnicos del sistema:

- **Oracle Database**: Persistencia de metadatos y entidades
- **Azure Blob Storage**: Almacenamiento escalable de archivos
- **Redis**: Cacheo de sesiones y datos temporales
- **Entity Framework Core**: ORM para acceso a datos

## Stack Tecnológico

| Componente | Tecnología | Versión |
|------------|------------|--------|
| Lenguaje backend | C# | 12 |
| Framework | .NET 8 | 8.0 |
| API | ASP.NET Core | Web API |
| ORM | Entity Framework Core | 8.x |
| Base de datos | Oracle Database | 19c |
| Almacenamiento | Azure Blob Storage | v12.x |
| Frontend | Blazor WebAssembly | .NET 8 |
| UI Components | MudBlazor | 8.x |
| Autenticación | JWT Bearer | - |
| MFA | Otp.NET | - |
| Cache | StackExchangeRedis | 8.x |

## Configuración de Servicios

### Puerto de Servicios

| Servicio | Puerto | Descripción |
|----------|-------|-------------|
| backend | 5000 | API REST del backend |
| frontend | 5173 | Interfaz Blazor WebAssembly |
| oracle-db | 1521 | Oracle Database (solo contenedor) |
| redis | 6379 | Redis Cache (solo contenedor) |

### Variables de Entorno

Las variables de entorno se configuran en el archivo `.env` siguiendo el template `.env.example`:

#### Base de Datos
- `ORACLE_HOST`: Host de Oracle Database
- `ORACLE_PORT`: Puerto de Oracle (default: 1521)
- `ORACLE_USER`: Usuario de base de datos
- `ORACLE_PASSWORD`: Contraseña de base de datos
- `ORACLE_SERVICE`: Nombre del servicio Oracle

#### Azure Storage
- `AZURE_STORAGE_CONNECTION_STRING`: String de conexión de Azure Blob Storage
- `AZURE_BLOB_CONTAINER_NAME`: Nombre del contenedor de blobs

#### Autenticación JWT
- `JWT_SECRET_KEY`: Clave secreta para firmar tokens JWT
- `JWT_EXPIRATION_MINUTES`: Tiempo de expiración del token en minutos

#### Redis
- `REDIS_HOST`: Host de Redis
- `REDIS_PORT`: Puerto de Redis

#### Aplicación
- `ASPNETCORE_ENVIRONMENT`: Entorno de ejecución (Development/Production)
- `ENCRYPTION_KEY`: Clave de encriptación AES-256

## Seguridad

### Autenticación y Autorización

- **JWT (JSON Web Tokens)**: Tokens firmados digitalmente para autenticación stateless
- **MFA (Multi-Factor Authentication)**: Soporte para TOTP con apps como Google Authenticator
- **RBAC (Role-Based Access Control)**: Control de acceso basado en roles (Admin, Editor, User, Auditor)

- **Owner-only**: Los usuarios solo pueden acceder a sus propios documentos

### Encriptación

- **AES-256**: Encriptación de archivos en Azure Blob Storage
- **SHA-256**: Hash de archivos para verificación de integridad
- **TLS/SSL**: Encriptación en tránsito para todas las comunicaciones

## Despliegue con Docker

### Estructura de Contenedores

```
docker-compose.yml
├── backend (ASP.NET Core Web API)
├── frontend (Blazor WebAssembly)
├── oracle-db (Oracle Database 19c)
└── redis (StackExchange Redis)
```

### Orden de Inicio

1. **oracle-db**: Base de datos Oracle (esperar a que esté healthy)
2. **redis**: Cache de Redis (esperar a que esté healthy)
3. **backend**: API del backend (ejecutar migraciones primero, luego iniciar)
4. **frontend**: Interfaz de usuario Blazor

### Healthchecks

Cada servicio tiene un healthcheck configurado para garantizar su disponibilidad antes de iniciar las dependencias:


- **oracle-db**: `pg_isready` (verificación de PostgreSQL/Oracle)
- **redis**: Verificación de conexión Redis
- **backend**: Endpoint `/health` en la API
- **frontend**: Verificación de disponibilidad estática

## Patrones de Diseño

### Repository Pattern

Abstrae el acceso a datos proporcionando una interfaz consistente:

- `IDocumentRepository`: Operaciones CRUD para documentos
- `IUserRepository`: Operaciones CRUD para usuarios

### Unit of Work

Gestiona transacciones y múltiples operaciones de repositorio:

- `DocumentDbContext`: Contexto unificado de base de datos

### Service Layer

Contiene la lógica de negocio separada de la capa de presentación:


- `IdentityService`: Autenticación, MFA, JWT
- `DocumentService`: Lógica de documentos y versiones
- `BlobStorageService`: Integración con Azure Blob Storage
- `EncryptionService`: Encriptación AES-256
- `HashingService`: Hash SHA-256

## Flujo de Autenticación

```
1. Usuario ejecuta login con username/password
2. Backend valida credenciales contra Oracle DB
3. Si MFA habilitado → retorna requiere MFA
4. Usuario ingresa código TOTP
5. Backend valida código y emite JWT
6. Frontend almacena JWT en localStorage
7. Todas las solicitudes subsecuentes incluyen JWT en header Authorization
```

## Flujo de Gestión de Documentos

```
1. Usuario autenticado selecciona archivo para subir
2. Frontend envía archivo con metadatos al backend
3. Backend:
   a. Genera hash SHA-256 del archivo
   b. Encripta archivo con AES-256
   c. Sube a Azure Blob Storage
   d. Guarda metadatos en Oracle DB
   e. Crea registro de versión inicial
4. Retorna metadata del documento
5. Usuario puede ver, editar, versionar, o eliminar documentos
```


## Roadmap de Fases

### Fase 1: MVP (Completado)

- Autenticación básica y MFA
- CRUD de documentos
- Versionamiento básico
- Almacenamiento en Azure Blob
- Encriptación de archivos

### Fase 2: Versionamiento Avanzado
- Historial completo de versiones
- Comparación de versiones
- Restauración de versiones anteriores

### Fase 3: Workflows Avanzados
- Flujos de aprobación
- Notificaciones
- Compartir documentos

### Fase 4: Integraciones y IA
- Integración con sistemas externos
- Búsqueda con IA
- Clasificación automática
- OCR de documentos escaneados

## Recuperación ante Desastres

### Respaldo de Base de Datos

- Backups automáticos diarios
- Retención de 30 días
- Restauración point-in-time disponible

### Alta Disponibilidad

- Oracle Data Guard para replicación
- Redis Sentinel para cacheo
- Balanceador de carga para frontend

## Monitoreo y Logging

### Logs

- Estructurados en formato JSON
- Niveles: Debug, Information, Warning, Error, Critical
- Rotación automática de archivos

### Métricas

- Uptime de servicios
- Tiempo de respuesta de API
- Uso de almacenamiento
- Transacciones por segundo

## Guía de Desarrollo Local

### Requisitos

- Docker 24.x
- docker-compose 1.29+
- .NET 8 SDK
- Azure CLI

### Inicio Rápido

```bash
# Clonar repositorio
git clone <repo-url>
cd document-management-system

# Crear archivo de configuración
cp .env.example .env

# Iniciar servicios
./run.sh

# Acceder a la aplicación
# Backend: http://localhost:5000
# Frontend: http://localhost:5173
# Swagger: http://localhost:5000/swagger
```

### Comandos Útiles

```bash
# Ver logs de un servicio específico
docker-compose logs -f backend

# Detener servicios
docker-compose down

# Reconstruir servicios
docker-compose build --no-cache

# Ejecutar pruebas
dotnet test
```

## Referencias

- [Documentación oficial de .NET 8](https://docs.microsoft.com/dotnet/)
- [Oracle Database Documentation](https://docs.oracle.com/)
- [Azure Blob Storage SDK for .NET](https://docs.microsoft.com/azure/storage/blobs/)
- [Blazor Documentation](https://docs.microsoft.com/aspnet/core/blazor/)
- [Entity Framework Core](https://docs.microsoft.com/ef/core/)
