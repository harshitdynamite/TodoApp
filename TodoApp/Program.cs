using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Primitives;
using TodoApp.Data;
using TodoApp.Middleware;
using TodoApp.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<TodoDbContext>(options =>
    options.UseInMemoryDatabase("TodoDb"));

builder.Services.AddMemoryCache();

builder.Services.AddValidatorsFromAssemblyContaining<Program>();

var app = builder.Build();

var cacheExpiry = TimeSpan.FromMinutes(5);
var evictionTokenSource = new CancellationTokenSource();

void InvalidateTodoCache()
{
    var previous = Interlocked.Exchange(ref evictionTokenSource, new CancellationTokenSource());
    previous.Cancel();
    previous.Dispose();
}

MemoryCacheEntryOptions CacheOptions() => new MemoryCacheEntryOptions()
    .SetAbsoluteExpiration(cacheExpiry)
    .AddExpirationToken(new CancellationChangeToken(evictionTokenSource.Token));

app.UseMiddleware<AIAgentHeaderMiddleware>();
app.UseHttpsRedirection();

var todos = app.MapGroup("/api/todos");

todos.MapGet("/", async (TodoDbContext db, IMemoryCache cache, TodoStatus? status, TodoPriority? priority) =>
{
    var key = $"todos:list:status={status?.ToString() ?? "any"}:priority={priority?.ToString() ?? "any"}";

    return await cache.GetOrCreateAsync(key, async entry =>
    {
        entry.SetOptions(CacheOptions());

        var query = db.Todos.AsQueryable();

        if (status.HasValue)
            query = query.Where(t => t.Status == status.Value);

        if (priority.HasValue)
            query = query.Where(t => t.Priority == priority.Value);

        return await query.OrderByDescending(t => t.Priority).ThenBy(t => t.DueDate).ToListAsync();
    });
});

todos.MapGet("/{id:int}", async (int id, TodoDbContext db, IMemoryCache cache) =>
{
    var key = $"todos:item:{id}";

    var todo = await cache.GetOrCreateAsync(key, async entry =>
    {
        entry.SetOptions(CacheOptions());
        return await db.Todos.FindAsync(id);
    });

    return todo is not null ? Results.Ok(todo) : Results.NotFound();
});

todos.MapPost("/", async (CreateTodoRequest request, IValidator<CreateTodoRequest> validator, TodoDbContext db) =>
{
    var result = await validator.ValidateAsync(request);

    if (!result.IsValid)
        return Results.ValidationProblem(result.ToDictionary());

    var todo = new TodoItem
    {
        Title = request.Title,
        Description = request.Description,
        Priority = request.Priority,
        DueDate = request.DueDate
    };

    db.Todos.Add(todo);
    await db.SaveChangesAsync();
    InvalidateTodoCache();

    return Results.Created($"/api/todos/{todo.Id}", todo);
});

todos.MapPut("/{id:int}", async (int id, UpdateTodoRequest request, IValidator<UpdateTodoRequest> validator, TodoDbContext db) =>
{
    var result = await validator.ValidateAsync(request);
    if (!result.IsValid)
        return Results.ValidationProblem(result.ToDictionary());

    var todo = await db.Todos.FindAsync(id);
    if (todo is null) return Results.NotFound();

    if (request.Title is not null) todo.Title = request.Title;
    if (request.Description is not null) todo.Description = request.Description;
    if (request.Status.HasValue) todo.Status = request.Status.Value;
    if (request.Priority.HasValue) todo.Priority = request.Priority.Value;
    if (request.DueDate.HasValue) todo.DueDate = request.DueDate.Value;

    await db.SaveChangesAsync();
    InvalidateTodoCache();
    return Results.Ok(todo);
});

todos.MapDelete("/{id:int}", async (int id, TodoDbContext db) =>
{
    var todo = await db.Todos.FindAsync(id);
    if (todo is null) return Results.NotFound();

    db.Todos.Remove(todo);
    await db.SaveChangesAsync();
    InvalidateTodoCache();
    return Results.NoContent();
});

app.Run();
