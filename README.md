# Project & Task Management API

A REST API built with C# and ASP.NET Core for managing users, projects,
tasks and user assignments. Tasks support priorities, due dates and defined
status transitions between Todo, InProgress and Completed. Unit tests cover
service logic, including status transition rules and assignment validation.
HTTP integration tests exercise API behavior with mocked persistence.

## Technology Stack

- C# / .NET 10
- ASP.NET Core Web API
- Entity Framework Core
- SQL Server
- xUnit and Moq
- Docker Compose
- OpenAPI

## Implemented Features

### Users

- Create, list, retrieve and update users through the REST API.
- Enforce unique user emails, ignoring case and surrounding whitespace.
- Validate user names and email addresses and return Problem Details errors.
- Restrict deletion of users who own projects and clear task assignments
  when an assigned user is deleted.

### Projects

- Create, list, retrieve, update and delete projects through the REST API.
- Require an existing project owner and list projects owned by a user.
- Validate project requests and return Problem Details errors.
- Cascade project deletion to its tasks.

### Tasks

- Create tasks in existing projects, retrieve tasks by ID and list tasks
  within a project through the REST API.
- Support priorities, optional due dates and optional assignment to existing users.
- Set new tasks to Todo and convert supplied due dates to UTC.
- Implement full task updates, listing by assignee and user assignment or
  unassignment in Core services.
- Enforce allowed status transitions in Core services: Todo to InProgress,
  InProgress to Todo or Completed and Completed to InProgress.
- Map tasks to a required project and an optional assignee using database
  constraints and migrations.
- Validate task creation requests, return 201 with a retrievable Location
  header and report missing projects, assignees or tasks with Problem Details.

## Planned Features

- Create, view, and update users.
- Manage projects with mandatory ownership.
- Add task listing, updates and deletion.
- Assign tasks to users and manage priorities and due dates.
- Enforce valid task status transitions.
- Add, retrieve, and delete task comments.
- Validate requests and return consistent HTTP error responses.

## Task API

| Method | Path | Description |
| --- | --- | --- |
| POST | `/api/v1/projects/{projectId}/tasks` | Create a task with an optional existing assignee. |
| GET | `/api/v1/tasks/{id}` | Retrieve a task by ID. |

Task creation accepts `title`, optional `description`, `priority`, `dueDate`
and `assignedToId`. Priority uses numeric values: 0 for Low, 1 for Medium
and 2 for High. Omitted priority defaults to Medium. Status starts at Todo
(0) and supplied due dates are converted to UTC. IDs and creation timestamps
are assigned by the server.

Creation returns 201 with a response DTO and a Location header. Invalid
requests return 400. Missing projects, assignees or tasks return 404.
Errors use Problem Details.

## CORS

The ASP.NET Core backend API allows browser requests from the SPA origins
configured in `Cors:AllowedOrigins`.

- **Development** uses the local SPA origin configured in
  `appsettings.Development.json`.
- **Production** uses the GitHub Actions repository variable `SPA_ORIGIN`.
  Set it to `<production-spa-origin>` without a trailing slash. The Azure
  deployment workflow writes it to `Cors__AllowedOrigins__0` and stops if
  `SPA_ORIGIN` is empty.

When Azure API Management handles CORS preflight requests, its CORS policy
must allow the same production SPA origin.

## HTTP Integration Tests

Run the HTTP integration tests:

```bash
dotnet test tests/ProjectTaskManagement.IntegrationTests/ProjectTaskManagement.IntegrationTests.csproj
```

Task HTTP tests exercise routing, request validation, controllers and real
services through the ASP.NET Core test host. They cover task creation,
retrieval, invalid input and missing resources. Persistence interfaces are
mocked, so these tests do not access SQL Server or verify database constraints.

## Architecture

The application uses a layered monolith architecture:

- **API** — Controllers, request and response DTOs, request validation,
  and HTTP error handling.
- **Core** — Entities, business rules, services, and persistence interfaces.
- **Infrastructure** — Database access through EF Core, entity mappings,
  constraints, and migrations.
- **Tests** — Unit tests and API/database integration tests.

Core defines persistence interfaces, while Infrastructure implements
them using EF Core. Dependencies are connected through ASP.NET Core's
built-in dependency injection.

Database configuration uses EF Core Fluent API to define table mappings,
required fields, unique email constraints, foreign keys, and deletion
behavior.
Features are implemented incrementally across these layers.
