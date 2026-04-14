# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy project files
COPY frontend/*.csproj ./frontend/
RUN dotnet restore ./frontend/frontend.csproj

# Copy all source files
COPY frontend/ ./frontend/

# Set working directory to frontend project
WORKDIR /src/frontend

# Build the Blazor WebAssembly app for Release
RUN dotnet publish -c Release -o /app/dist

# Stage 2: Runtime - Serve static files with nginx
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Install nginx
RUN apt-get update && apt-get install -y --no-install-recommends nginx \
    && apt-get clean \
    && rm -rf /var/lib/apt/lists/*


# Copy published Blazor static files
COPY --from=build /app/dist .


# Create nginx configuration for Blazor WebAssembly
# Configure nginx to serve static files and handle client-side routing
RUN echo 'server {\n' \
    '    listen 5173;\n' \
    '    root /app/wwwroot;\n' \
    '    index index.html;\n' \
    '    location / {\n' \
    '        try_files $uri $uri/ /index.html;\n' \
    '    }\n' \
    '    location /_framework {\n' \
    '        proxy_pass http://localhost:5000;\n' \
    '        proxy_http_version 1.1;\n' \
    '        proxy_set_header Upgrade $http_upgrade;\n' \
    '        proxy_set_header Connection keep-alive;\n' \
    '        proxy_set_header Host $host;\n' \
    '        proxy_cache_bypass $http_upgrade;\n' \
    '    }\n' \
    '    location /api {\n' \
    '        proxy_pass http://backend:5000;\n' \
    '        proxy_http_version 1.1;\n' \
    '        proxy_set_header Upgrade $http_upgrade;\n' \
    '        proxy_set_header Connection keep-alive;\n' \
    '        proxy_set_header Host $host;\n' \
    '        proxy_cache_bypass $http_upgrade;\n' \
    '    }\n' \
    '}' > /etc/nginx/sites-available/default

# Remove default nginx config
RUN rm -f /etc/nginx/sites-enabled/default

# Create non-root user
RUN useradd -m -u 1000 appuser \
    && chown -R appuser:appuser /app

# Set ownership
RUN chown -R appuser:appuser /app

# Switch to non-root user
USER appuser

# Expose the port nginx listens on
EXPOSE 5173

# Health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=5s --retries=3 \
    CMD curl -f http://localhost:5173/ || exit 1

# Start nginx
CMD ["nginx", "-g", "daemon off;"]