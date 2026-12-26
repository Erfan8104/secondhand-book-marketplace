using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace BookMarketplace.Tests.Integration.Support;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // In Development the auth cookies are not marked Secure,
        // so they work over the in-memory http connection.
        builder.UseEnvironment("Development");

        builder.ConfigureTestServices(services =>
        {
            // Let MVC discover TestProbeController from this test assembly.
            services.AddControllers()
                .AddApplicationPart(typeof(ApiFactory).Assembly);
        });
    }
}