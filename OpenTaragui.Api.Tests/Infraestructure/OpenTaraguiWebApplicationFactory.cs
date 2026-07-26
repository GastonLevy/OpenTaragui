using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MySql.Data.MySqlClient;
using OpenTaragui.Api.Data;
using Testcontainers.MySql;
using Xunit;

namespace OpenTaragui.Api.Tests.Infrastructure
{
    public class OpenTaraguiWebApplicationFactory
        : WebApplicationFactory<Program>, IAsyncLifetime
    {
        private readonly MySqlContainer _mySqlContainer =
            new MySqlBuilder("mysql:8.4")
                .WithDatabase("open_taragui_tests")
                .WithUsername("test_user")
                .WithPassword("test_password")
                .Build();

        public async Task InitializeAsync()
        {
            await _mySqlContainer.StartAsync();

            using IServiceScope scope =
                Services.CreateScope();

            OpenTaraguiContext context =
                scope.ServiceProvider
                    .GetRequiredService<OpenTaraguiContext>();

            await context.Database.MigrateAsync();
        }

        public new async Task DisposeAsync()
        {
            await base.DisposeAsync();
            await _mySqlContainer.DisposeAsync();
        }

        protected override void ConfigureWebHost(
            IWebHostBuilder builder
        )
        {
            builder.UseEnvironment("Testing");

            builder.ConfigureServices(services =>
            {
                ServiceDescriptor? dbContextDescriptor =
                    services.SingleOrDefault(
                        service =>
                            service.ServiceType ==
                            typeof(
                                DbContextOptions<
                                    OpenTaraguiContext
                                >
                            )
                    );

                if (dbContextDescriptor != null)
                {
                    services.Remove(
                        dbContextDescriptor
                    );
                }

                string connectionString =
                    _mySqlContainer
                        .GetConnectionString();

                MySqlConnectionStringBuilder
                    connectionStringBuilder =
                        new MySqlConnectionStringBuilder(
                            connectionString
                        )
                        {
                            SslMode =
                                MySqlSslMode.Disabled
                        };

                services.AddDbContext<
                    OpenTaraguiContext
                >(options =>
                {
                    options.UseMySQL(
                        connectionStringBuilder
                            .ConnectionString
                    );
                });
            });
        }
    }
}