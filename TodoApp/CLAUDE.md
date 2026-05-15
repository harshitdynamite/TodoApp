# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Build & Run

```bash
dotnet build              # Build the project
dotnet run                # Run the app (default: http://localhost:5146)
```

No test project exists yet. When one is added, use `dotnet test`.

## Architecture

This is an ASP.NET Core minimal API (.NET 10) todo application using EF Core with an in-memory database. All data is lost on restart.

- **Program.cs** — App entry point. Registers services (DbContext) and defines all API endpoints inline under the `/api/todos` route group. CRUD operations with optional filtering by `status` and `priority` query parameters on the list endpoint.
- **Models/** — `TodoItem` entity with `TodoStatus` and `TodoPriority` enums. DTOs (`CreateTodoRequest`, `UpdateTodoRequest`) are records used for request binding.
- **Data/TodoDbContext.cs** — Single `DbSet<TodoItem>` context using primary constructor syntax.
- **Middleware/** — Custom middleware classes. `AIAgentHeaderMiddleware` adds an `AIAgent: ClaudeCode` header to every response. Middleware is registered in `Program.cs` via `app.UseMiddleware<T>()`.
- **Validators/** — FluentValidation validators for request DTOs. Registered via `AddValidatorsFromAssemblyContaining<Program>()` (assembly scanning). Validators are injected into endpoints and return `ValidationProblem` (400) on failure.

## Key Design Decisions

- Minimal API style (no controllers) — all routing is in `Program.cs`.
- Enums are serialized as integers in JSON (e.g., `Priority: 2` = `High`).
- Status values: `Pending(0)`, `InProgress(1)`, `Completed(2)`, `Cancelled(3)`.
- Priority values: `Low(0)`, `Medium(1)`, `High(2)`, `Critical(3)`.
- List results are ordered by priority descending, then due date ascending.
- Validation uses FluentValidation — add new validators in `Validators/` inheriting `AbstractValidator<T>`. They are auto-discovered at startup.
