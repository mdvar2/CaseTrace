using System.Text.Json.Serialization;
using CaseTrace.Api.Auth;
using CaseTrace.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// The connection string comes from user secrets (local) or environment variables (Docker, hosting).
// It is never committed.
var connectionString = builder.Configuration.GetConnectionString("CaseTraceDb")
    ?? throw new InvalidOperationException("Connection string 'CaseTraceDb' is not set.");

builder.Services.AddDbContext<CaseTraceDbContext>(options =>
    options.UseNpgsql(connectionString, npgsql =>
        npgsql.MigrationsAssembly(typeof(CaseTraceDbContext).Assembly.GetName().Name)));

// One clock for the whole app, so tests can control time.
builder.Services.AddSingleton(TimeProvider.System);

// Sign-in: the API issues and checks signed tokens. The key comes from configuration, never from Git.
var jwt = JwtOptions.Load(builder.Configuration);
builder.Services.AddSingleton(jwt);
builder.Services.AddSingleton<TokenService>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false; // keep "sub" as "sub"
        options.TokenValidationParameters = jwt.ValidationParameters;
    });
builder.Services.AddAuthorization();

// Membership check for every endpoint with a {caseId}: non-members get 404.
builder.Services.AddScoped<CaseMemberFilter>();

// Every error is problem+json with a correlationId, so a user can quote it and we can find the request.
builder.Services.AddProblemDetails(options =>
    options.CustomizeProblemDetails = context =>
        context.ProblemDetails.Extensions["correlationId"] = context.HttpContext.TraceIdentifier);

// Enums travel as text ("Cctv"), never as numbers.
builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// The OpenAPI document reads these options (not the controller ones above),
// so enums must be text here too, or the contract would say they are numbers.
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

// Render's health check: no database, no sign-in, nothing about cases.
app.MapGet("/health", () => Results.Ok(new { status = "ok" })).ExcludeFromDescription();

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Lets the tests start the API in memory with WebApplicationFactory.
public partial class Program;