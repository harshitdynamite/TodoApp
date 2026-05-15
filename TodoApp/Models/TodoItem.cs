namespace TodoApp.Models;

public enum TodoStatus
{
    Pending,
    InProgress,
    Completed,
    Cancelled
}

public enum TodoPriority
{
    Low,
    Medium,
    High,
    Critical
}

public class TodoItem
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public string? Description { get; set; }
    public TodoStatus Status { get; set; } = TodoStatus.Pending;
    public TodoPriority Priority { get; set; } = TodoPriority.Medium;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DueDate { get; set; }
}
