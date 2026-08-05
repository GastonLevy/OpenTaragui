using Microsoft.EntityFrameworkCore;
using OpenTaragui.Api.Data;
using OpenTaragui.Api.DTOs.MikrotikInterface;
using OpenTaragui.Api.Services.Auth;
using OpenTaragui.Api.Services.Mikro;
using OpenTaragui.Api.Services.MikrotikInterface;
using OpenTaragui.Api.Services.MikrotikInterface.Bridge;
using OpenTaragui.Api.Services.MikrotikInterface.Vlan;
using OpenTaragui.Api.Services.Security;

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

builder.Services.AddDataProtection();

builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<CookieService>();
builder.Services.AddScoped<AuthSessionService>();
builder.Services.AddScoped<MikrotikValidationService>();
builder.Services.AddScoped<
    MikrotikVirtualInterfaceCreator<MikrotikCreateVlanRequest>,
    MikrotikVlanInterfaceCreator>();
builder.Services.AddScoped<MikrotikInterfaceService>();
builder.Services.AddScoped<MikrotikPasswordEncryptionService>();
builder.Services.AddScoped<MikrotikInterfaceSyncService>();
builder.Services.AddScoped<MikrotikVirtualBridgeCreator>();
builder.Services.AddScoped<MikrotikBridgeManager>();
builder.Services.AddScoped<MikrotikBridgeComparison>();
builder.Services.AddScoped<MikrotikBridgeSynchronization>();
builder.Services.AddScoped<MikrotikBridgeRemoval>();
builder.Services.AddScoped<MikrotikBridgeDelete>();

builder.Services
    .AddHttpClient<MikrotikApiClient>()
    .ConfigurePrimaryHttpMessageHandler(() =>
        new HttpClientHandler
        {
            CheckCertificateRevocationList = false
        }
    );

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

public partial class Program
{
}