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

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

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
