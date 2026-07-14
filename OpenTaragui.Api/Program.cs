using Microsoft.EntityFrameworkCore;
using OpenTaragui.Api.Data;
using OpenTaragui.Api.Services.Auth;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' not found."
        );

builder.Services.AddDbContext<OpenTaraguiContext>(options =>
    options.UseMySQL(connectionString)
);

builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<CookieService>();
builder.Services.AddScoped<AuthSessionService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
