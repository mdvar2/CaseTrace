using System.Text.Json.Serialization;
using CaseTrace.Infrastructure.Data;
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

app.UseAuthorization();
app.MapControllers();

app.Run();

// Lets the tests start the API in memory with WebApplicationFactory.
public partial class Program;
