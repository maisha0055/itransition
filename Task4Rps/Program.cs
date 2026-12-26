using Task4Rps.Models;
using Task4Rps.Services;

var builder = WebApplication.CreateBuilder(args);

var port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = ".Task4Rps.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.IdleTimeout = TimeSpan.FromHours(2);
});

builder.Services.AddSingleton<GameRulesService>();
builder.Services.AddSingleton<HmacCommitmentService>();
builder.Services.AddSingleton<GameSessionService>();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseSession();

// Health check endpoint for hosting providers
app.MapGet("/health", () => Results.Text("OK", "text/plain"));

// Start a new round (generates computer move + secret key + HMAC commitment on server)
app.MapPost("/api/game/round/start", (HttpContext context, GameSessionService sessionService) =>
{
    StartRoundResponse round = sessionService.StartRound(context.Session);
    return Results.Ok(round);
});

// Resolve the current pending round with the player's move
app.MapPost("/api/game/round/play", (HttpContext context, PlayRoundRequest request, GameSessionService sessionService) =>
{
    var (statusCode, response, error) = sessionService.PlayRound(context.Session, request);
    if (statusCode != StatusCodes.Status200OK || response is null)
    {
        return Results.Json(new { error }, statusCode: statusCode);
    }

    return Results.Ok(response);
});

// Independently verify HMAC-SHA256 using revealed commitment, secret key, and canonical message
app.MapPost("/api/game/verify", (VerifyHmacRequest request, HmacCommitmentService hmacService) =>
{
    VerifyHmacResponse result = hmacService.VerifyCommitment(
        request.Commitment,
        request.SecretKey,
        request.CanonicalMessage);
    return Results.Ok(result);
});

// Get current move configuration for this session
app.MapGet("/api/settings", (HttpContext context, GameSessionService sessionService) =>
{
    IReadOnlyList<string> moves = sessionService.GetMoves(context.Session);
    return Results.Ok(new { moves });
});

// Update move configuration for this session
app.MapPost("/api/settings", (HttpContext context, UpdateSettingsRequest request, GameSessionService sessionService) =>
{
    MoveValidationResult result = sessionService.UpdateMoves(context.Session, request.Moves);
    if (!result.IsValid)
    {
        return Results.BadRequest(new { error = result.ErrorMessage });
    }

    return Results.Ok(new { moves = result.NormalizedMoves });
});

// Generate a meaningful random move name not already in the provided list
app.MapPost("/api/settings/random-name", (UpdateSettingsRequest request, GameRulesService rules) =>
{
    string name = rules.GenerateRandomMoveName(request.Moves ?? Array.Empty<string>());
    return Results.Ok(new { name });
});

app.Run();
