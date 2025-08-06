# ProjectManagement API

A simple RESTful API for a project management system, built with .NET, CQRS, and DynamoDB.

## Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [Docker Desktop](https://www.docker.com/products/docker-desktop)

## How to Run

The easiest way to get the application and its local DynamoDB dependency running is by using Docker Compose.

### 1. Configuration

The project uses `appsettings.Development.json` for local configuration. The `docker-compose.yml` file is set up to work with the default settings for a local DynamoDB instance.

**`src/ProjectManagement.Api/appsettings.Development.json`:**
```json
{
  "DynamoDB": {
    "ServiceURL": "http://localhost:8000",
  }
}
```

### 2. Run with Docker Compose

From the root directory of the project (where `docker-compose.yml` is located), run the following command:

```bash
docker-compose up --build
```

This command will build the API's Docker image, start the API container, and also start a local DynamoDB container for the API to connect to. The API will then be accessible at `http://localhost:5000`.