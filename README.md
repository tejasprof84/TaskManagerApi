# Task Manager API

A REST API where users sign up, log in and manage their own tasks. Built with ASP.NET Core 10, Entity Framework Core and JWT authentication, with unit and integration tests.

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![EF Core 10](https://img.shields.io/badge/EF%20Core-10-512BD4) ![SQLite](https://img.shields.io/badge/SQLite-database-003B57) ![xUnit](https://img.shields.io/badge/tests-xUnit-5E1F87)

## Features

- Sign up and log in with hashed passwords and signed JWT tokens
- Create, read, update and delete tasks with a status, priority and due date
- Filter by status and priority, search by title, and page through results
- Each user can only see and change their own tasks
- Input validation, with errors in the standard Problem Details format
- Request logging with status code and duration
- 15 automated tests

## Architecture

```mermaid
flowchart TD
    Client["Client"] -->|"HTTP + JSON"| MW["Middleware: request timing, error handling, JWT authentication, authorization"]
    MW --> AC["AuthController"]
    MW --> TC["TasksController"]
    AC --> AS["AuthService"]
    TC --> TS["TaskService"]
    AS --> TK["TokenService"]
    AS --> DB["AppDbContext - EF Core"]
    TS --> DB
    DB --> SQL[("SQLite")]
```

| Layer | Responsibility |
|---|---|
| **Middleware** | Work that applies to every request: timing, errors, authentication |
| **Controllers** | HTTP only: routes, status codes, reading the user id from the token |
| **Services** | Business logic, with no knowledge of HTTP |
| **Data** | EF Core context, table configuration and migrations |

### A logged-in request

```mermaid
sequenceDiagram
    participant C as Client
    participant M as JWT middleware
    participant T as TasksController
    participant S as TaskService
    participant D as Database
    C->>M: GET /api/tasks with Bearer token
    alt Token is missing or invalid
        M-->>C: 401 Unauthorized
    else Token is valid
        M->>T: Request with user claims
        T->>S: GetAllAsync(userId, query)
        S->>D: SELECT filtered by UserId
        D-->>S: Rows
        S-->>T: Page of tasks
        T-->>C: 200 OK with JSON
    end
```

### Data model

```mermaid
erDiagram
    USER ||--o{ TASK : owns
    USER {
        int Id PK
        string Email UK
        string PasswordHash
    }
    TASK {
        int Id PK
        string Title
        string Description
        int Status
        int Priority
        date DueDate
        datetime CreatedAtUtc
        int UserId FK
    }
```

## Design decisions

| Decision | Reason |
|---|---|
| The user id comes from the token, never from the request | A client cannot ask for someone else's data |
| Another user's task returns 404, not 403 | The API does not reveal that the task exists |
| A unique index enforces one account per email | Safe even when two sign-ups arrive at the same moment |
| Separate request and response types (DTOs) | Database fields such as `PasswordHash` are never exposed |
| `DbContext` is used directly, with no extra repository layer | EF Core already provides the repository and unit of work patterns |
| The app will not start without a strong JWT key | A configuration mistake is found at startup, not in production traffic |
| Tests use in-memory SQLite, not the EF in-memory provider | Real SQL and real constraints are tested |

## Endpoints

| Method | Route | Login | Description | Success |
|---|---|---|---|---|
| POST | `/api/auth/register` | No | Create an account and get a token | 200 |
| POST | `/api/auth/login` | No | Get a token | 200 |
| GET | `/api/tasks` | Yes | List tasks (`status`, `priority`, `search`, `page`, `pageSize`) | 200 |
| GET | `/api/tasks/{id}` | Yes | Get one task | 200 |
| POST | `/api/tasks` | Yes | Create a task | 201 |
| PUT | `/api/tasks/{id}` | Yes | Replace a task's details | 200 |
| DELETE | `/api/tasks/{id}` | Yes | Delete a task | 204 |

Example response from `GET /api/tasks?status=Todo&page=1&pageSize=10`:

```json
{
  "items": [
    {
      "id": 1,
      "title": "Revise dependency injection",
      "description": null,
      "status": "Todo",
      "priority": "High",
      "dueDate": "2027-01-15",
      "createdAtUtc": "2026-12-29T07:19:01.9282737Z"
    }
  ],
  "page": 1,
  "pageSize": 10,
  "totalCount": 1
}
```

## Run it

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) or later.

```
git clone https://github.com/tejasprof84/TaskManagerApi.git
cd TaskManagerApi
dotnet user-secrets set "Jwt:Key" "replace-with-your-own-random-text-32-chars-or-more" --project src/TaskManagerApi
dotnet run --project src/TaskManagerApi
```

The API runs at `http://localhost:5080` and creates its SQLite database on first start. There is no home page: send the ready-made requests in [TaskManagerApi.http](src/TaskManagerApi/TaskManagerApi.http) from Visual Studio or VS Code. The OpenAPI description is at `/openapi/v1.json`.

## Tests

```
dotnet test
```

- **Service tests** check the business logic: filters, search, paging and task ownership.
- **API tests** start the whole app in memory and send real HTTP requests through validation, login and the database.

## Project structure

```
TaskManagerApi/
├── src/TaskManagerApi/
│   ├── Controllers/    HTTP endpoints
│   ├── Services/       Business logic and token creation
│   ├── Data/           EF Core context and migrations
│   ├── Models/         Database entities
│   ├── Dtos/           Request and response types
│   ├── Middleware/     Request timing
│   └── Program.cs      Dependency injection and pipeline setup
└── tests/TaskManagerApi.Tests/
```

## Possible next steps

- Refresh tokens and login rate limiting
- PostgreSQL or SQL Server for production
- Docker image and a GitHub Actions build