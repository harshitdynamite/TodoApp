namespace TodoApp.Middleware;

public class AIAgentHeaderMiddleware
{
    private readonly RequestDelegate _next;

    public AIAgentHeaderMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            context.Response.Headers["AIAgent"] = "ClaudeCode";
            return Task.CompletedTask;
        });

        await _next(context);
    }
}
