namespace TodoApp.Models;

public record CreateTodoRequest(
    string Title,
    string? Description = null,
    TodoPriority Priority = TodoPriority.Medium,
    DateTime? DueDate = null);

public record UpdateTodoRequest(
    string? Title = null,
    string? Description = null,
    TodoStatus? Status = null,
    TodoPriority? Priority = null,
    DateTime? DueDate = null);
