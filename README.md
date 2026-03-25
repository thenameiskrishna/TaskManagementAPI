# Task Management API

A **production-ready** ASP.NET Core Web API demonstrating clean architecture, JWT authentication, repository pattern, audit logging, and Swagger.

> Supports both **InMemory (no setup required)** and **SQL Server (production-ready)**.

---

## Tech Stack

| Concern   | Library / Version           |
| --------- | --------------------------- |
| Framework | ASP.NET Core (.NET 10)      |
| ORM       | Entity Framework Core 9     |
| Database  | InMemory (dev) / SQL Server |
| Auth      | JWT Bearer                  |
| Logging   | Serilog                     |
| API Docs  | Swagger (Swashbuckle)       |

---

## Architecture

```
TaskManagementAPI/
├── Controllers/
├── Services/
│   ├── Interfaces/
│   └── Implementations/
├── Repositories/
│   ├── Interfaces/
│   └── Implementations/
├── Entities/
├── DTOs/
├── Data/
├── Middleware/
├── Helpers/
└── Common/
```

**Patterns used:**

* Repository Pattern
* Service Layer
* Clean Architecture
* Global Exception Handling
* Audit Logging

---

## 🚀 Quick Start (No Database Required)

### 1. Clone

```bash
git clone <repo-url>
cd TaskManagementAPI
```

---

### 2. Restore packages

```bash
dotnet restore
```

---

### 3. Install InMemory provider

```bash
dotnet add package Microsoft.EntityFrameworkCore.InMemory
```

---

### 4. Run the API

```bash
dotnet run
```

Open:

```
http://localhost:5000/
```

👉 Swagger UI will load
👉 No SQL Server required

---

## ⚡ Development Mode (Default)

* Uses **InMemory database**
* No setup needed
* Data resets on restart

---

## 🔁 Switch to SQL Server (Production)

### 1. Install SQL Server package

```bash
dotnet add package Microsoft.EntityFrameworkCore.SqlServer
```

---

### 2. Update `Program.cs`

Replace:

```csharp
options.UseInMemoryDatabase("TaskManagementDb");
```

With:

```csharp
options.UseSqlServer(
    builder.Configuration.GetConnectionString("DefaultConnection")
);
```

---

### 3. Add connection string

`appsettings.Development.json`

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=TaskManagementDB;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

---

### 4. Install EF tools (if needed)

```bash
dotnet tool install --global dotnet-ef
```

---

### 5. Run migrations

```bash
dotnet ef migrations add InitialCreate
dotnet ef database update
```

---

### 6. Run the API

```bash
dotnet run
```

---

## 🧠 Recommended Hybrid Setup

Automatically switch DB based on environment:

```csharp
builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (builder.Environment.IsDevelopment())
        options.UseInMemoryDatabase("TaskManagementDb");
    else
        options.UseSqlServer(
            builder.Configuration.GetConnectionString("DefaultConnection")
        );
});
```

---

## 🔐 Authentication Flow

1. Open Swagger → `http://localhost:5000/`
2. Use:

   * `POST /api/auth/login`
3. Copy `accessToken`
4. Click **Authorize**
5. Paste token → access secured APIs

---

## 📡 API Endpoints (Overview)

### Auth

* `POST /api/auth/register`
* `POST /api/auth/login`
* `GET /api/auth/me`

### Users

* `GET /api/users`
* `GET /api/users/{id}`
* `PUT /api/users/{id}`
* `DELETE /api/users/{id}`

### Projects

* `GET /api/projects`
* `POST /api/projects`
* `PUT /api/projects/{id}`
* `DELETE /api/projects/{id}`

### Tasks

* `GET /api/tasks/my`
* `POST /api/projects/{id}/tasks`
* `PUT /api/tasks/{id}`
* `DELETE /api/tasks/{id}`

---

## ⚠️ Common Issues

| Problem                       | Fix                                         |
| ----------------------------- | ------------------------------------------- |
| Swagger not loading           | Ensure `ASPNETCORE_ENVIRONMENT=Development` |
| `UseInMemoryDatabase` missing | Install InMemory package                    |
| App crashes on startup        | Ensure DbContext is registered              |
| Port already in use           | Change port in `launchSettings.json`        |

---

## 🔒 Security Notes

* JWT authentication
* Password hashing (BCrypt recommended)
* Token expiration enforced
* Role-based authorization

---

## 📦 Future Improvements

* SQL Server seed data
* Refresh tokens
* Docker support
* CI/CD pipeline

---

## ✅ Summary

| Mode       | Use Case              |
| ---------- | --------------------- |
| InMemory   | Development / Testing |
| SQL Server | Production            |

---
