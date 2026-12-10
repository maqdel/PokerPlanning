using Backend.Hubs;
using Backend.DTOs;
using Backend.Services;
using Microsoft.AspNetCore.SignalR;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddSignalR();
builder.Services.AddSingleton<SessionManager>();
builder.Services.AddHostedService<SessionCleanupService>();

var configuredOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? [];

var allowedOrigins = configuredOrigins
    .Append("http://localhost:5173")
    .Append("http://127.0.0.1:5173")
    .Where(origin => !string.IsNullOrWhiteSpace(origin))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("Frontend");

app.MapGet("/api/health", () => Results.Ok(new
{
    status = "healthy",
    service = "Poker Planning API"
}));

app.MapPost("/api/sessions", (CreateSessionRequest request, SessionManager sessions) =>
{
    try
    {
        return Results.Ok(sessions.CreateSession(request.Name));
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
    catch (InvalidOperationException)
    {
        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }
});

app.MapPost("/api/sessions/{sessionId}/join", (
    string sessionId,
    JoinSessionRequest request,
    SessionManager sessions,
    IHubContext<SessionHub> hubContext) =>
{
    try
    {
        var response = sessions.JoinSession(sessionId, request.Name);
        _ = hubContext.Clients.Group(sessionId).SendAsync(
            "ParticipantJoined",
            response.Session);
        return Results.Ok(response);
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
    catch (SessionNotFoundException)
    {
        return Results.NotFound(new { error = "Session not found." });
    }
    catch (SessionAlreadyEndedException)
    {
        return Results.Conflict(new { error = "This session has already ended." });
    }
    catch (DuplicateParticipantNameException)
    {
        return Results.Conflict(new { error = "This name is already in use." });
    }
});

app.MapGet("/api/sessions/{sessionId}", (string sessionId, SessionManager sessions) =>
{
    try
    {
        return Results.Ok(sessions.GetPublicSession(sessionId));
    }
    catch (SessionNotFoundException)
    {
        return Results.NotFound(new { error = "Session not found." });
    }
});

app.MapHub<SessionHub>("/hubs/session");

app.Run();
